using PMW.Actors;
using PMW.Core;
using UnityEngine;
using UnityEngine.AI;

namespace PMW.Life
{
    public enum RunnerPhase { Idle, Approach, Align, Perform, Exit, Done, Failed }

    /// <summary>Shared state of two characters talking to each other.</summary>
    public sealed class Conversation
    {
        public Actor Initiator, Partner;
        public ActivityDefinition Activity;
        public float Duration;
        public bool Started;
        public bool Ended;
        public float Elapsed;
        public Vector3 MeetPoint;
    }

    /// <summary>
    /// Executes one activity for one character: walk to the slot (CharacterNavigator), take the exact position and
    /// rotation, play the activity animation, apply need effects, then step out and give control back.
    /// Used by the NPC brain (LifeAIDriver) and by the player (ActivityDriver) – identical behaviour for both.
    /// </summary>
    public sealed class ActivityRunner
    {
        public RunnerPhase Phase { get; private set; } = RunnerPhase.Idle;
        public ActivityDefinition Activity { get; private set; }
        public SmartObject Target { get; private set; }
        public Conversation Conversation { get; private set; }
        public string FailReason { get; private set; }
        public float Elapsed { get; private set; }
        public float Duration { get; private set; }
        public bool Indefinite { get; private set; }

        readonly Actor _actor;
        readonly CharacterNavigator _nav;
        readonly CharacterMotor _motor;
        readonly CharacterAnimatorBridge _bridge;
        readonly CharacterLife _life;
        SmartObjectSlot _slot;
        Vector3 _alignFromPos, _exitPos;
        Quaternion _alignFromRot;
        float _phaseTime, _speakTimer;
        bool _cancelRequested;

        const float AlignSeconds = 0.35f;
        const float ExitSeconds = 0.45f;

        public ActivityRunner(Actor actor)
        {
            _actor = actor;
            _nav = actor.GetComponent<CharacterNavigator>();
            _motor = actor.Motor;
            _bridge = actor.Model != null ? actor.Model.GetComponent<CharacterAnimatorBridge>() : null;
            _life = actor.GetComponent<CharacterLife>();
        }

        public bool IsBusy => Phase == RunnerPhase.Approach || Phase == RunnerPhase.Align || Phase == RunnerPhase.Perform || Phase == RunnerPhase.Exit;
        public bool CanBeInterruptedForChat => Phase == RunnerPhase.Idle || Phase == RunnerPhase.Done || Phase == RunnerPhase.Failed ||
                                               (Activity != null && Activity.Kind == ActivityKind.Stroll);

        // ---- Start --------------------------------------------------------------------------

        public bool StartAtObject(ActivityDefinition a, SmartObject so, bool indefinite)
        {
            Reset(a);
            if (so == null || _nav == null) return Fail("Kein Ziel.");
            _slot = so.Reserve(_actor, a, _actor.transform.position);
            if (_slot == null) return Fail("Alle Plätze belegt.");
            Target = so;
            Indefinite = indefinite;
            Duration = indefinite ? float.PositiveInfinity : a.RandomDuration();
            SetStatus(a.Label, so.Label);
            return BeginApproach(_slot.ApproachPosition, a.Run, 0.2f);
        }

        public bool StartStroll(ActivityDefinition a, Vector3 target)
        {
            Reset(a);
            Duration = a.RandomDuration();
            SetStatus(a.Label, "");
            return BeginApproach(target, false, 0.6f);
        }

        public bool StartInPlace(ActivityDefinition a, bool indefinite)
        {
            Reset(a);
            Indefinite = indefinite;
            Duration = indefinite ? float.PositiveInfinity : a.RandomDuration();
            SetStatus(a.Label, "");
            BeginPerform();
            return true;
        }

        public bool StartConversation(Conversation c)
        {
            Reset(c.Activity);
            Conversation = c;
            Duration = c.Duration;
            var other = c.Initiator == _actor ? c.Partner : c.Initiator;
            SetStatus(c.Activity.Label, other != null ? other.Label : "");
            if (c.Initiator == _actor)
            {
                Vector3 dir = other.transform.position - _actor.transform.position; dir.y = 0f;
                Vector3 goal = other.transform.position - (dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward) * 1.2f;
                return BeginApproach(goal, false, 0.25f);
            }
            // Partner: stop and wait, facing the initiator.
            _nav?.Stop();
            Phase = RunnerPhase.Approach;
            return true;
        }

        void Reset(ActivityDefinition a)
        {
            Activity = a;
            Target = null;
            Conversation = null;
            _slot = null;
            Elapsed = 0f;
            _phaseTime = 0f;
            _cancelRequested = false;
            FailReason = null;
            Indefinite = false;
            _nav?.ClearState();
        }

        bool BeginApproach(Vector3 pos, bool run, float stop)
        {
            if (_nav == null) return Fail("Keine Navigation.");
            if ((Flat(pos - _actor.transform.position)).magnitude <= stop + 0.1f) { BeginAlign(); return true; }
            if (!_nav.SetDestination(pos, run, stop)) return Fail(_nav.FailReason);
            Phase = RunnerPhase.Approach;
            return true;
        }

        // ---- Tick --------------------------------------------------------------------------

        public void Cancel() => _cancelRequested = true;

        public void Tick(float dt)
        {
            if (_actor == null) return;
            switch (Phase)
            {
                case RunnerPhase.Approach: TickApproach(dt); break;
                case RunnerPhase.Align: TickAlign(dt); break;
                case RunnerPhase.Perform: TickPerform(dt); break;
                case RunnerPhase.Exit: TickExit(dt); break;
            }
        }

        void TickApproach(float dt)
        {
            if (_cancelRequested) { _nav?.Stop(); Finish(); return; }
            if (Conversation != null && Conversation.Partner == _actor)
            {
                Face(Conversation.Initiator.transform.position, dt);
                if (Conversation.Ended) { Finish(); return; }
                if (Conversation.Started) BeginPerform();
                _phaseTime += dt;
                if (_phaseTime > 20f) { Conversation.Ended = true; Fail("Gesprächspartner kam nicht."); }
                return;
            }
            if (Conversation != null && (Conversation.Ended || Conversation.Partner == null)) { _nav?.Stop(); Fail("Gespräch abgebrochen."); return; }

            switch (_nav.State)
            {
                case NavState.Arrived: BeginAlign(); break;
                case NavState.Failed: Fail(_nav.FailReason ?? "Weg blockiert."); break;
                case NavState.Idle: BeginAlign(); break; // reached without moving
            }
        }

        void BeginAlign()
        {
            _nav?.ClearState();
            Phase = RunnerPhase.Align;
            _phaseTime = 0f;
            _alignFromPos = _actor.transform.position;
            _alignFromRot = _actor.transform.rotation;
            _exitPos = _actor.transform.position;
            if (_slot != null && Activity.AlignToSlot) _motor?.SetSimulated(false); // slide into the seat without collisions
        }

        void TickAlign(float dt)
        {
            _phaseTime += dt;
            float k = Mathf.Clamp01(_phaseTime / AlignSeconds);
            if (Conversation != null)
            {
                var other = Conversation.Initiator == _actor ? Conversation.Partner : Conversation.Initiator;
                if (other != null) Face(other.transform.position, dt * 3f);
                if (k >= 1f) { Conversation.Started = true; BeginPerform(); }
                return;
            }
            if (_slot != null)
            {
                var pose = _slot.UsePose;
                if (Activity.AlignToSlot)
                {
                    _actor.transform.SetPositionAndRotation(Vector3.Lerp(_alignFromPos, pose.position, k), Quaternion.Slerp(_alignFromRot, pose.rotation, k));
                }
                else
                {
                    Vector3 look = Target != null ? Target.transform.position : pose.position + pose.forward;
                    Face(look, dt * 4f);
                }
            }
            if (k >= 1f) BeginPerform();
        }

        void BeginPerform()
        {
            Phase = RunnerPhase.Perform;
            _phaseTime = 0f;
            _speakTimer = Random.Range(0f, 2f);
            _bridge?.SetActivity(Activity.Animation);
            if (Target != null) Target.NotifyBegin(_actor, Activity);
            EventBus.Publish(new ActorActionEvent { ActorId = _actor.Id, Action = ActorActions.Activity, Payload = Activity.Id });
        }

        void TickPerform(float dt)
        {
            Elapsed += dt;
            _phaseTime += dt;
            ApplyEffects(dt);

            if (Conversation != null)
            {
                var other = Conversation.Initiator == _actor ? Conversation.Partner : Conversation.Initiator;
                if (other != null) Face(other.transform.position, dt * 2f);
                _speakTimer -= dt;
                if (_speakTimer <= 0f)
                {
                    _speakTimer = Random.Range(2.5f, 4.5f);
                    EventBus.Publish(new ActorActionEvent { ActorId = _actor.Id, Action = ActorActions.Speak, Payload = Activity.Id });
                }
                if (Conversation.Ended || Elapsed >= Duration || _cancelRequested) { Conversation.Ended = true; BeginExit(); }
                return;
            }

            bool done = _cancelRequested || Elapsed >= Duration;
            if (!done && !Indefinite && _life != null && Elapsed > 2f && AllEffectsSatisfied()) done = true;
            if (done) BeginExit();
        }

        void ApplyEffects(float dt)
        {
            if (_life == null || Activity == null) return;
            float refDur = Indefinite ? Activity.ReferenceDuration : Mathf.Max(0.5f, Duration);
            foreach (var e in Activity.Effects) _life.Add(e.NeedId, e.Amount * dt / refDur);
        }

        bool AllEffectsSatisfied()
        {
            bool any = false;
            foreach (var e in Activity.Effects)
            {
                if (e.Amount <= 0f) continue;
                any = true;
                if (_life.Get(e.NeedId) < 98f) return false;
            }
            return any;
        }

        void BeginExit()
        {
            Phase = RunnerPhase.Exit;
            _phaseTime = 0f;
            _bridge?.SetActivity(ActivityAnim.None);
            _alignFromPos = _actor.transform.position;
            if (_slot != null && Activity.AlignToSlot)
            {
                // Step back out to the approach point (on the NavMesh).
                _exitPos = _slot.ApproachPosition;
                if (NavMesh.SamplePosition(_exitPos, out var hit, 1.5f, NavMesh.AllAreas)) _exitPos = hit.position;
            }
            else _exitPos = _actor.transform.position;
        }

        void TickExit(float dt)
        {
            _phaseTime += dt;
            float k = Mathf.Clamp01(_phaseTime / ExitSeconds);
            if (_slot != null && Activity.AlignToSlot)
                _actor.transform.position = Vector3.Lerp(_alignFromPos, _exitPos, k * k * (3f - 2f * k));
            if (k >= 1f) Finish();
        }

        void Finish()
        {
            ReleaseTarget();
            Phase = RunnerPhase.Done;
            SetStatus(null, null);
        }

        bool Fail(string reason)
        {
            ReleaseTarget();
            if (Conversation != null) Conversation.Ended = true;
            FailReason = reason;
            Phase = RunnerPhase.Failed;
            SetStatus(null, null);
            return false;
        }

        /// <summary>Immediately stops everything (driver detached, mode change).</summary>
        public void Abort()
        {
            if (Phase == RunnerPhase.Idle || Phase == RunnerPhase.Done || Phase == RunnerPhase.Failed) return;
            _nav?.Stop();
            _bridge?.SetActivity(ActivityAnim.None);
            if (Conversation != null) Conversation.Ended = true;
            ReleaseTarget();
            Phase = RunnerPhase.Idle;
            SetStatus(null, null);
        }

        void ReleaseTarget()
        {
            if (Target != null)
            {
                if (Phase == RunnerPhase.Perform || Phase == RunnerPhase.Exit) Target.NotifyEnd(_actor, Activity);
                Target.Release(_actor);
            }
            if (_motor != null && !_motor.Simulated && !(_actor.Driver is IPosingDriver) && _actor.CurrentVehicle == null)
                _motor.SetSimulated(true);
            _slot = null;
        }

        void SetStatus(string activity, string target)
        {
            if (_life == null) return;
            _life.CurrentActivity = activity;
            _life.CurrentTarget = target;
        }

        void Face(Vector3 point, float dt)
        {
            Vector3 d = Flat(point - _actor.transform.position);
            if (d.sqrMagnitude < 0.01f) return;
            var target = Quaternion.LookRotation(d, Vector3.up);
            _actor.transform.rotation = Quaternion.RotateTowards(_actor.transform.rotation, target, 360f * dt);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
