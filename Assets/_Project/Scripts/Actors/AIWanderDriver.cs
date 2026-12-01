using UnityEngine;
using UnityEngine.AI;

namespace PMW.Actors
{
    /// <summary>
    /// NPC/extra behaviour: walks between random NavMesh points around its home position.
    /// Uses NavMesh.CalculatePath (no NavMeshAgent component) so it never fights the CharacterController.
    /// Requires a baked NavArea in the world.
    /// </summary>
    public sealed class AIWanderDriver : IActorDriver
    {
        public string Name => "AI";
        public Vector3 Home;
        public float Radius = 25f;
        public float MinWait = 1f, MaxWait = 5f;
        public bool Run;

        Actor _actor;
        CharacterMotor _motor;
        readonly NavMeshPath _path = new NavMeshPath();
        Vector3[] _corners = new Vector3[0];
        int _corner;
        float _wait;
        float _stuckTimer;
        Vector3 _lastPos;

        public AIWanderDriver(Vector3 home, float radius = 25f)
        {
            Home = home;
            Radius = radius;
        }

        public void Attach(Actor actor)
        {
            _actor = actor;
            _motor = actor.Motor;
            _wait = Random.Range(0f, MaxWait);
            _corners = new Vector3[0];
            _lastPos = actor.transform.position;
        }

        public void Detach()
        {
            if (_motor != null) _motor.SetMoveInput(Vector3.zero, false);
            _actor = null;
            _motor = null;
        }

        public void Tick(float dt)
        {
            if (_motor == null) return;

            if (_corner >= _corners.Length)
            {
                _motor.SetMoveInput(Vector3.zero, false);
                _wait -= dt;
                if (_wait <= 0f) PickDestination();
                return;
            }

            Vector3 pos = _actor.transform.position;
            Vector3 to = _corners[_corner] - pos;
            to.y = 0f;
            if (to.magnitude < 0.6f)
            {
                _corner++;
                if (_corner >= _corners.Length) _wait = Random.Range(MinWait, MaxWait);
                return;
            }
            _motor.SetMoveInput(to.normalized * (Run ? 1f : 0.5f), Run);

            // Stuck detection: give up the path if barely moving for 2s.
            _stuckTimer += dt;
            if (_stuckTimer > 2f)
            {
                if ((pos - _lastPos).sqrMagnitude < 0.25f) _corner = _corners.Length;
                _lastPos = pos;
                _stuckTimer = 0f;
            }
        }

        void PickDestination()
        {
            _wait = Random.Range(MinWait, MaxWait);
            if (!NavMesh.SamplePosition(_actor.transform.position, out var start, 3f, NavMesh.AllAreas)) return;
            for (int i = 0; i < 6; i++)
            {
                var candidate = Home + Random.insideUnitSphere * Radius;
                if (!NavMesh.SamplePosition(candidate, out var hit, 5f, NavMesh.AllAreas)) continue;
                if (NavMesh.CalculatePath(start.position, hit.position, NavMesh.AllAreas, _path) &&
                    _path.status == NavMeshPathStatus.PathComplete)
                {
                    _corners = _path.corners;
                    _corner = 1;
                    _stuckTimer = 0f;
                    _lastPos = _actor.transform.position;
                    return;
                }
            }
        }
    }
}
