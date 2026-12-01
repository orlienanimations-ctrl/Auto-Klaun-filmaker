using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using UnityEngine;

namespace PMW.Life
{
    /// <summary>
    /// Executes an InteractionDefinition step by step for one actor and one target object. Identical for player and
    /// NPC. Every run uses its own copies of the steps, so many characters can use the same template at once.
    /// Guarantees a clean end: slot released, animation stopped, character steerable again.
    /// </summary>
    public sealed class InteractionRunner
    {
        public enum State { Idle, Running, Done, Failed, Cancelled }

        public State Status { get; private set; } = State.Idle;
        public InteractionContext Context { get; private set; }
        public InteractionStep CurrentStep => _index >= 0 && _index < _steps.Count ? _steps[_index] : null;
        public string FailReason => Context?.FailReason;
        public bool IsRunning => Status == State.Running;

        readonly List<InteractionStep> _steps = new List<InteractionStep>();
        int _index = -1;
        bool _cancelRequested;
        bool _begun;

        public bool Start(InteractionDefinition def, Actor actor, GameObject target, bool isPlayer)
        {
            Abort();
            _steps.Clear();
            Context = new InteractionContext
            {
                Actor = actor, Target = target, Definition = def, IsPlayer = isPlayer,
                Smart = target != null ? target.GetComponentInParent<SmartObject>() : null
            };
            if (def == null || actor == null) { Context.FailReason = "Keine Interaktion."; Status = State.Failed; return false; }
            if (!def.CanStart(Context, out var reason)) { Context.FailReason = reason; Status = State.Failed; return false; }
            foreach (var s in def.Steps) if (s != null) _steps.Add(s.CloneForRun());
            _index = 0;
            _begun = false;
            _cancelRequested = false;
            Status = State.Running;
            var life = Context.Life;
            if (life != null) { life.CurrentActivity = def.Label; life.CurrentTarget = Context.Smart != null ? Context.Smart.Label : target != null ? target.name : ""; }
            EventBus.Publish(new ActorActionEvent { ActorId = actor.Id, Action = ActorActions.Interaction, Payload = def.Id });
            return true;
        }

        /// <summary>Requests a clean cancel (only where the current step allows it).</summary>
        public void Cancel() => _cancelRequested = true;
        public bool CanCancelNow => CurrentStep == null || CurrentStep.Cancellable;

        public void Tick(float dt)
        {
            if (Status != State.Running) return;
            if (_cancelRequested && CanCancelNow) { Finish(State.Cancelled); return; }

            // Process several instant steps in one frame, but stop at the first running step.
            for (int guard = 0; guard < 32 && Status == State.Running; guard++)
            {
                if (_index >= _steps.Count) { Finish(State.Done); return; }
                var step = _steps[_index];
                if (!_begun)
                {
                    if (!step.ConditionMet(Context)) { _index++; continue; }
                    step.Begin(Context);
                    _begun = true;
                }
                var r = step.Tick(Context, dt);
                if (r == StepStatus.Running) return;
                if (r == StepStatus.Failed) { Finish(State.Failed); return; }
                if (step is EndStep) { Finish(State.Done); return; }
                _index++;
                _begun = false;
                dt = 0f;
            }
        }

        /// <summary>Back to Idle after a finished run (keeps nothing).</summary>
        public void Reset()
        {
            if (Status != State.Running) Status = State.Idle;
        }

        /// <summary>Immediate stop (driver replaced, mode change).</summary>
        public void Abort()
        {
            if (Status == State.Running) Finish(State.Cancelled);
        }

        void Finish(State result)
        {
            var ctx = Context;
            if (result != State.Done)
            {
                var step = CurrentStep;
                if (step != null && _begun) step.Cancel(ctx);
                // Put back anything still held.
                for (int i = 0; i < _steps.Count; i++) if (_steps[i] is TakeInHandStep th) new PutDownStep { Child = th.Child }.Tick(ctx, 0f);
            }
            else
            {
                bool apply = true;
                foreach (var s in _steps) if (s is EndStep e) apply = e.ApplyEffects;
                if (apply && ctx.Life != null) foreach (var e in ctx.Definition.Effects) ctx.Life.Add(e.NeedId, e.Amount);
            }

            ctx.Bridge?.SetActivity(ActivityAnim.None);
            ctx.Nav?.Stop();
            if (ctx.Aligned && ctx.Actor != null && ctx.Actor.Motor != null)
            {
                if (ctx.ExitPosition != Vector3.zero && UnityEngine.AI.NavMesh.SamplePosition(ctx.ExitPosition, out var hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas))
                    ctx.Actor.transform.position = hit.position;
                if (!(ctx.Actor.Driver is IPosingDriver)) ctx.Actor.Motor.SetSimulated(true);
                ctx.Aligned = false;
            }
            if (ctx.Smart != null && ctx.Actor != null) ctx.Smart.Release(ctx.Actor);
            if (InteractionPrompt.Text != null && ctx.IsPlayer) InteractionPrompt.Text = null;
            if (InteractionPrompt.Choice != null && ctx.IsPlayer) InteractionPrompt.Choice = null;
            var life = ctx.Life;
            if (life != null) { life.CurrentActivity = null; life.CurrentTarget = null; }
            Status = result;
        }
    }

    /// <summary>Player-side driver for a building-block interaction. Moving cancels (if the template allows it).</summary>
    public sealed class InteractionDriver : IActorDriver, IPlayerControlled
    {
        public string Name => "Spieler (Interaktion)";
        readonly InteractionDefinition _def;
        readonly GameObject _target;
        readonly System.Action<bool> _finished;
        bool _reported;
        float _age;

        public InteractionRunner Runner { get; } = new InteractionRunner();

        public InteractionDriver(InteractionDefinition def, GameObject target, System.Action<bool> finished)
        {
            _def = def;
            _target = target;
            _finished = finished;
        }

        public void Attach(Actor actor)
        {
            _reported = false;
            _age = 0f;
            if (!Runner.Start(_def, actor, _target, isPlayer: true))
                Notify.Show(_def.Label + ": " + Runner.FailReason, 3f);
        }

        public void Detach() => Runner.Abort();

        public void Tick(float dt)
        {
            if (_reported) return;
            _age += dt;
            if (_def.PlayerCanCancel && _age > 0.3f && !InteractionPrompt.IsOpen &&
                (PMWInput.MoveVector.sqrMagnitude > 0.25f || PMWInput.Pressed(PMWInput.Jump)))
                Runner.Cancel();
            Runner.Tick(dt);
            if (Runner.Status == InteractionRunner.State.Running) return;
            _reported = true;
            if (Runner.Status == InteractionRunner.State.Failed && !string.IsNullOrEmpty(Runner.FailReason))
                Notify.Show(Runner.FailReason, 3f);
            _finished?.Invoke(Runner.Status == InteractionRunner.State.Done);
        }
    }
}
