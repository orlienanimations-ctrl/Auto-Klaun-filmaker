using UnityEngine;
using UnityEngine.AI;

namespace PMW.Actors
{
    public enum NavState { Idle, Moving, Arrived, Failed }

    /// <summary>
    /// Path finding + local avoidance for characters. A NavMeshAgent plans the path and avoids other agents
    /// (updatePosition = false); the CharacterMotor/CharacterController performs the actual movement, so characters
    /// never pass through walls or each other. Stuck detection re-plans and finally reports Failed, so the caller
    /// (AI brain, activity runner) can choose another goal instead of walking into a wall forever.
    /// Added to every character automatically by ActorFactory.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(CharacterMotor))]
    public sealed class CharacterNavigator : MonoBehaviour
    {
        [Tooltip("Abstand zum Ziel, ab dem es als erreicht gilt (m).")]
        public float StoppingDistance = 0.3f;
        [Tooltip("Sekunden ohne Fortschritt, bis neu geplant wird.")]
        public float StuckSeconds = 2f;
        [Tooltip("Neuplanungen, bevor das Ziel als blockiert gilt.")]
        public int MaxRepaths = 3;
        [Tooltip("Maximale Entfernung, in der ein Ziel auf das NavMesh projiziert wird (m).")]
        public float SampleRadius = 2f;

        public NavState State { get; private set; } = NavState.Idle;
        public string FailReason { get; private set; }
        public Vector3 Destination { get; private set; }
        public bool Run { get; private set; }
        public bool HasNavMesh => _agent != null && _agent.enabled && _agent.isOnNavMesh;
        public float RemainingDistance => State == NavState.Moving ? Flat(Destination - transform.position).magnitude : 0f;

        NavMeshAgent _agent;
        CharacterMotor _motor;
        float _bestDist, _stuckTimer, _nudgeTimer, _retryAgentTimer;
        int _repaths;
        Vector3 _nudge;

        void Awake()
        {
            _motor = GetComponent<CharacterMotor>();
            var cc = GetComponent<CharacterController>();
            _agent = GetComponent<NavMeshAgent>();
            if (_agent == null) _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.updatePosition = false;
            _agent.updateRotation = false;
            _agent.radius = cc != null ? Mathf.Max(0.2f, cc.radius) : 0.3f;
            _agent.height = cc != null ? cc.height : 1.8f;
            _agent.baseOffset = 0f;
            _agent.acceleration = 20f;
            _agent.angularSpeed = 720f;
            _agent.autoBraking = true;
            _agent.autoRepath = true;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            _agent.avoidancePriority = Random.Range(30, 70);
            _agent.enabled = false;
        }

        /// <summary>Starts walking to a world position. Returns false (State = Failed) if no path is possible.</summary>
        public bool SetDestination(Vector3 target, bool run = false, float stoppingDistance = -1f)
        {
            Run = run;
            if (!EnsureAgent()) return Fail("Kein NavMesh unter der Figur (Nav Area backen).");
            if (!NavMesh.SamplePosition(target, out var hit, SampleRadius, NavMesh.AllAreas))
                return Fail("Ziel liegt nicht auf dem NavMesh.");
            Destination = hit.position;
            _agent.stoppingDistance = stoppingDistance >= 0f ? stoppingDistance : StoppingDistance;
            _agent.speed = run ? _motor.RunSpeed : _motor.WalkSpeed;
            if (!_agent.SetDestination(Destination)) return Fail("Kein Weg zum Ziel.");
            State = NavState.Moving;
            FailReason = null;
            _bestDist = Flat(Destination - transform.position).magnitude;
            _stuckTimer = 0f;
            _repaths = 0;
            return true;
        }

        public void Stop()
        {
            if (_agent.enabled && _agent.isOnNavMesh) _agent.ResetPath();
            if (State == NavState.Moving) State = NavState.Idle;
            _motor.SetMoveInput(Vector3.zero, false);
        }

        /// <summary>Acknowledge Arrived/Failed so the next request starts clean.</summary>
        public void ClearState()
        {
            if (State != NavState.Moving) State = NavState.Idle;
            FailReason = null;
        }

        bool EnsureAgent()
        {
            if (!_motor.Simulated) return false;
            if (_agent.enabled && _agent.isOnNavMesh) return true;
            if (!NavMesh.SamplePosition(transform.position, out var hit, SampleRadius, NavMesh.AllAreas)) return false;
            _agent.enabled = true;
            _agent.Warp(hit.position);
            return _agent.isOnNavMesh;
        }

        bool Fail(string reason)
        {
            State = NavState.Failed;
            FailReason = reason;
            if (_agent.enabled && _agent.isOnNavMesh) _agent.ResetPath();
            _motor.SetMoveInput(Vector3.zero, false);
            return false;
        }

        void Update()
        {
            // Posed (playback / director) or seated characters do not navigate.
            if (!_motor.Simulated)
            {
                if (_agent.enabled) _agent.enabled = false;
                if (State == NavState.Moving) Fail("Bewegung unterbrochen.");
                return;
            }

            if (!_agent.enabled)
            {
                // Keep trying to join the NavMesh so the character takes part in avoidance.
                _retryAgentTimer -= Time.deltaTime;
                if (_retryAgentTimer > 0f && State != NavState.Moving) return;
                _retryAgentTimer = 1f;
                if (!EnsureAgent()) { if (State == NavState.Moving) Fail("Kein NavMesh unter der Figur."); return; }
            }

            if (State != NavState.Moving)
            {
                // Player-controlled or idle: publish our velocity so AI agents avoid us.
                if (_agent.isOnNavMesh) _agent.velocity = _motor.Velocity;
                return;
            }

            if (_agent.pathPending) return;
            if (_agent.pathStatus == NavMeshPathStatus.PathInvalid) { Fail("Kein gültiger Weg."); return; }

            float dist = Flat(Destination - transform.position).magnitude;
            if (dist <= _agent.stoppingDistance + 0.05f) { Arrive(); return; }

            if (_agent.pathStatus == NavMeshPathStatus.PathPartial &&
                Flat(_agent.pathEndPosition - Destination).magnitude > 1.5f &&
                Flat(_agent.pathEndPosition - transform.position).magnitude < 0.6f)
            {
                Fail("Ziel ist nicht erreichbar (Weg blockiert).");
                return;
            }

            Vector3 desired = Flat(_agent.desiredVelocity);
            float refSpeed = Run ? _motor.RunSpeed : _motor.WalkSpeed;
            Vector3 input = refSpeed > 0.01f ? desired / refSpeed : Vector3.zero;
            if (_nudgeTimer > 0f) { _nudgeTimer -= Time.deltaTime; input = Vector3.ClampMagnitude(input + _nudge, 1f); }
            _motor.SetMoveInput(Vector3.ClampMagnitude(input, 1f), Run);

            // Stuck detection: no real progress for StuckSeconds → re-plan with a side step, then give up.
            if (dist < _bestDist - 0.25f) { _bestDist = dist; _stuckTimer = 0f; }
            else _stuckTimer += Time.deltaTime;
            if (_stuckTimer > StuckSeconds)
            {
                _stuckTimer = 0f;
                _repaths++;
                if (_repaths > MaxRepaths) { Fail("Weg blockiert."); return; }
                _nudge = Quaternion.Euler(0f, Random.value < 0.5f ? 90f : -90f, 0f) * (desired.sqrMagnitude > 0.01f ? desired.normalized : transform.forward) * 0.8f;
                _nudgeTimer = 0.6f;
                _agent.ResetPath();
                _agent.SetDestination(Destination);
            }
        }

        void LateUpdate()
        {
            if (!_agent.enabled || !_agent.isOnNavMesh) return;
            // The CharacterController is authoritative; keep the agent's simulated position in sync.
            if ((_agent.nextPosition - transform.position).sqrMagnitude > 4f) _agent.Warp(transform.position);
            else _agent.nextPosition = transform.position;
        }

        void Arrive()
        {
            State = NavState.Arrived;
            _motor.SetMoveInput(Vector3.zero, false);
            if (_agent.isOnNavMesh) _agent.ResetPath();
        }

        void OnDisable()
        {
            if (_agent != null && _agent.enabled) _agent.enabled = false;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void OnDrawGizmosSelected()
        {
            if (State != NavState.Moving) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, Destination);
            Gizmos.DrawWireSphere(Destination, 0.25f);
        }
    }
}
