using System.Collections.Generic;
using PMW.Actors;
using UnityEngine;

namespace PMW.Life
{
    /// <summary>
    /// Autonomous NPC driver (Sims-like). Decision loop:
    ///   Pause → Entscheiden (Bedürfnisse + Tagesablauf + Entfernung bewerten) → Ausführen (ActivityRunner) → Pause …
    /// Hysteresis: a running activity is only replaced when a critical need appears AND the alternative is clearly
    /// better (SwitchMargin). Unreachable objects are avoided for a while (BlockedObjectCooldown).
    /// </summary>
    public sealed class LifeAIDriver : IActorDriver
    {
        enum Mode { Pausing, Deciding, Running }

        public string Name => "KI (Bedürfnisse)";
        public string Status { get; private set; } = "";

        readonly LifeSystem _sys;
        Actor _actor;
        CharacterLife _life;
        ActivityRunner _runner;
        readonly InteractionRunner _interaction = new InteractionRunner();
        Mode _mode;
        float _pause, _reconsider, _currentScore;
        readonly Dictionary<string, float> _blocked = new Dictionary<string, float>();
        readonly List<UtilityPlanner.Option> _options = new List<UtilityPlanner.Option>();
        readonly List<UtilityPlanner.NeedInput> _needs = new List<UtilityPlanner.NeedInput>();
        readonly UtilityPlanner.Params _params = new UtilityPlanner.Params();

        public LifeAIDriver(LifeSystem system) { _sys = system; }

        public ActivityRunner Runner => _runner;
        public bool CanChat => _runner != null && _runner.CanBeInterruptedForChat && !_interaction.IsRunning;

        public void Attach(Actor actor)
        {
            _actor = actor;
            _life = actor.GetComponent<CharacterLife>();
            _runner = new ActivityRunner(actor);
            _mode = Mode.Pausing;
            _pause = Random.Range(0.2f, 1.5f);
            Status = "Startet";
        }

        public void Detach()
        {
            _runner?.Abort();
            _interaction.Abort();
            _actor = null;
        }

        public void Tick(float dt)
        {
            if (_actor == null || _life == null || _sys == null || !_sys.Running) return;
            var s = _sys.Settings;
            _params.DistancePenaltyPer100m = s.DistancePenaltyPer100m;
            _params.Randomness = s.Randomness;
            _params.CommitmentBonus = s.SwitchMargin;

            switch (_mode)
            {
                case Mode.Pausing:
                    _pause -= dt;
                    if (_pause <= 0f) _mode = Mode.Deciding;
                    break;
                case Mode.Deciding:
                    Decide();
                    break;
                case Mode.Running when _interaction.Status != InteractionRunner.State.Idle:
                    _interaction.Tick(dt);
                    if (_interaction.IsRunning) break;
                    if (_interaction.Status == InteractionRunner.State.Failed && _interaction.Context?.Smart != null)
                        _blocked[_interaction.Context.Smart.Id] = Time.time + s.BlockedObjectCooldown;
                    _interactionDone();
                    Pause(Random.Range(s.PauseBetween.x, s.PauseBetween.y));
                    break;
                case Mode.Running:
                    _runner.Tick(dt);
                    if (_runner.Phase == RunnerPhase.Done) { Pause(Random.Range(s.PauseBetween.x, s.PauseBetween.y)); break; }
                    if (_runner.Phase == RunnerPhase.Failed)
                    {
                        if (_runner.Target != null) _blocked[_runner.Target.Id] = Time.time + s.BlockedObjectCooldown;
                        Status = "Umplanen: " + _runner.FailReason;
                        Pause(0.5f);
                        break;
                    }
                    _reconsider -= dt;
                    if (_reconsider <= 0f) { _reconsider = s.ReconsiderSeconds; Reconsider(); }
                    break;
            }
        }

        void Pause(float seconds)
        {
            _mode = Mode.Pausing;
            _pause = seconds;
        }

        void BuildNeeds()
        {
            _needs.Clear();
            foreach (var def in _sys.Settings.Needs)
            {
                if (def == null) continue;
                var st = _life.Find(def.Id);
                float v = st != null ? st.Value : 100f;
                _needs.Add(new UtilityPlanner.NeedInput
                {
                    Id = def.Id, Value = v, Urgency = def.UrgencyOf(v),
                    Weight = def.Weight * (st != null ? st.Personality : 1f)
                });
            }
        }

        void Decide()
        {
            BuildNeeds();
            CleanBlocked();
            _sys.GatherOptions(_actor, _life, _blocked, _options);
            int best = UtilityPlanner.Best(_options, _needs, _params, () => Random.value, out float score);
            if (best < 0 || score < _sys.Settings.IdleThreshold)
            {
                // Nothing worth doing: a short stroll keeps the scene alive without aimless running.
                var stroll = _sys.FindStrollActivity();
                if (stroll != null && _runner.StartStroll(stroll, _sys.StrollPoint(_actor, _life)))
                {
                    _currentScore = 0f;
                    Status = "Bummelt";
                    _mode = Mode.Running;
                    return;
                }
                Status = "Wartet";
                Pause(2f);
                return;
            }

            var o = _options[best];
            if (o.Interaction != null)
            {
                var so = o.Target as SmartObject;
                if (so != null && _interaction.Start(o.Interaction, _actor, so.gameObject, isPlayer: false))
                {
                    Status = o.Interaction.Label + " – " + so.Label;
                    _currentScore = score;
                    _mode = Mode.Running;
                    return;
                }
                if (so != null) _blocked[so.Id] = Time.time + _sys.Settings.BlockedObjectCooldown;
                Pause(0.4f);
                return;
            }
            bool ok = StartOption(o);
            if (!ok)
            {
                if (o.Target is SmartObject so) _blocked[so.Id] = Time.time + _sys.Settings.BlockedObjectCooldown;
                Status = "Umplanen: " + _runner.FailReason;
                Pause(0.4f);
                return;
            }
            _currentScore = score;
            _reconsider = _sys.Settings.ReconsiderSeconds;
            Status = o.Label + (o.Target is SmartObject t ? " – " + t.Label : o.Target is Actor p ? " – " + p.Label : "");
            _mode = Mode.Running;
        }

        bool StartOption(UtilityPlanner.Option o)
        {
            switch (o.Activity.Kind)
            {
                case ActivityKind.AtObject:
                    return _runner.StartAtObject(o.Activity, o.Target as SmartObject, false);
                case ActivityKind.Conversation:
                    var c = _sys.TryStartConversation(_actor, o.Target as Actor, o.Activity, false);
                    return c != null && _runner.StartConversation(c);
                case ActivityKind.Stroll:
                    return _runner.StartStroll(o.Activity, _sys.StrollPoint(_actor, _life));
                default:
                    return _runner.StartInPlace(o.Activity, false);
            }
        }

        void _interactionDone() => _interaction.Reset();

        /// <summary>Interrupt only for a critical need that the current activity does not address.</summary>
        void Reconsider()
        {
            if (_runner.Activity == null || _runner.Phase == RunnerPhase.Exit) return;
            BuildNeeds();
            bool criticalUnaddressed = false;
            foreach (var def in _sys.Settings.Needs)
            {
                if (def == null) continue;
                if (_life.Get(def.Id) < def.CriticalBelow && _runner.Activity.EffectOn(def.Id) <= 0f) { criticalUnaddressed = true; break; }
            }
            if (!criticalUnaddressed) return;
            CleanBlocked();
            _sys.GatherOptions(_actor, _life, _blocked, _options);
            int best = UtilityPlanner.Best(_options, _needs, _params, null, out float score);
            if (best >= 0 && score > _currentScore + _sys.Settings.SwitchMargin && _options[best].Activity != _runner.Activity)
            {
                Status = "Unterbricht für " + _options[best].Label;
                _runner.Cancel(); // finishes cleanly (exit animation), next decision picks the urgent need
            }
        }

        void CleanBlocked()
        {
            if (_blocked.Count == 0) return;
            var expired = new List<string>();
            foreach (var kv in _blocked) if (kv.Value < Time.time) expired.Add(kv.Key);
            foreach (var k in expired) _blocked.Remove(k);
        }

        /// <summary>Called by LifeSystem when another character wants to talk. Returns true when accepted.</summary>
        public bool AcceptConversation(Conversation c, bool force)
        {
            if (_actor == null || _runner == null) return false;
            if (!force)
            {
                if (!_runner.CanBeInterruptedForChat) return false;
                var social = _sys.Settings.FindNeed("social");
                if (social != null && _life != null && _life.Get(social.Id) > _sys.Settings.AcceptConversationBelow) return false;
            }
            _runner.Abort();
            if (!_runner.StartConversation(c)) return false;
            Status = "Unterhält sich mit " + c.Initiator.Label;
            _currentScore = 1f;
            _mode = Mode.Running;
            return true;
        }
    }
}
