using System;
using PMW.Actors;
using PMW.Core;

namespace PMW.Life
{
    /// <summary>
    /// Player-side activity: the controlled character walks to the slot, performs the activity and gives control
    /// back afterwards. Moving, jumping or pressing Interact again cancels it.
    /// </summary>
    public sealed class ActivityDriver : IActorDriver, IPlayerControlled
    {
        public string Name => "Spieler (Aktivität)";
        readonly ActivityDefinition _activity;
        readonly SmartObject _target;
        readonly Conversation _conversation;
        readonly Action<bool> _finished;
        ActivityRunner _runner;
        bool _reported;
        float _age;

        public ActivityRunner Runner => _runner;

        public ActivityDriver(ActivityDefinition activity, SmartObject target, Action<bool> finished)
        {
            _activity = activity;
            _target = target;
            _finished = finished;
        }

        public ActivityDriver(Conversation conversation, Action<bool> finished)
        {
            _conversation = conversation;
            _activity = conversation.Activity;
            _finished = finished;
        }

        public void Attach(Actor actor)
        {
            _runner = new ActivityRunner(actor);
            _reported = false;
            _age = 0f;
            bool ok;
            if (_conversation != null) ok = _runner.StartConversation(_conversation);
            else if (_target != null) ok = _runner.StartAtObject(_activity, _target, _activity.PlayerUntilCancelled);
            else ok = _runner.StartInPlace(_activity, _activity.PlayerUntilCancelled);
            if (!ok) Notify.Show(_activity.Label + " nicht möglich: " + _runner.FailReason, 3f);
        }

        public void Detach() => _runner?.Abort();

        public void Tick(float dt)
        {
            if (_runner == null || _reported) return;
            _age += dt;
            if (_age > 0.25f && (_runner.Phase == RunnerPhase.Approach || _runner.Phase == RunnerPhase.Perform))
            {
                bool cancel = PMWInput.MoveVector.sqrMagnitude > 0.25f || PMWInput.Pressed(PMWInput.Jump) ||
                              PMWInput.Pressed(PMWInput.Interact);
                if (cancel) _runner.Cancel();
            }
            _runner.Tick(dt);
            if (_runner.Phase == RunnerPhase.Done || _runner.Phase == RunnerPhase.Failed)
            {
                _reported = true;
                _finished?.Invoke(_runner.Phase == RunnerPhase.Done);
            }
        }
    }
}
