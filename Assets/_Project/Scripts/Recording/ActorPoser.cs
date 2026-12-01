using PMW.Actors;
using UnityEngine;

namespace PMW.Recording
{
    /// <summary>Reads an actor's state into a frame and applies frames back. Shared by recorder, playback and snapshots.</summary>
    public static class ActorPoser
    {
        public static ActorFrame Capture(Actor actor, float time)
        {
            var t = actor.transform;
            var f = new ActorFrame { Time = time, Position = t.position, Rotation = t.rotation };
            if (actor.Visible) f.Flags |= FrameFlags.Visible;

            if (actor.Kind == ActorKind.Character)
            {
                var motor = actor.Motor;
                if (motor != null)
                {
                    f.Speed = motor.AnimatorSpeed;
                    if (motor.Grounded || !motor.Simulated) f.Flags |= FrameFlags.Grounded;
                }
                if (actor.CurrentVehicle != null) f.Flags |= FrameFlags.Seated;
                var anim = actor.Animator;
                if (anim != null && anim.isActiveAndEnabled && anim.runtimeAnimatorController != null)
                {
                    var st = anim.GetCurrentAnimatorStateInfo(0);
                    f.StateHash = st.fullPathHash;
                    f.NormalizedTime = st.normalizedTime;
                }
            }
            else if (actor.Vehicle != null)
            {
                f.Speed = actor.Vehicle.ForwardSpeed;
                f.Flags |= FrameFlags.Grounded;
            }
            return f;
        }

        public static void Apply(Actor actor, in ActorFrame f)
        {
            if (actor == null) return;
            if (actor.CurrentVehicle != null) actor.CurrentVehicle.ReleaseOccupantSilently();

            var t = actor.transform;
            if (actor.Kind == ActorKind.Vehicle && actor.Vehicle != null && actor.Vehicle.Body != null && actor.Vehicle.Body.isKinematic)
            {
                actor.Vehicle.Body.position = f.Position;
                actor.Vehicle.Body.rotation = f.Rotation;
                t.SetPositionAndRotation(f.Position, f.Rotation);
                actor.Vehicle.SetPosedSpeed(f.Speed);
            }
            else if (actor.Motor != null && actor.Motor.Simulated)
            {
                actor.Motor.Teleport(f.Position, f.Rotation);
            }
            else
            {
                t.SetPositionAndRotation(f.Position, f.Rotation);
            }

            actor.SetVisible(f.Has(FrameFlags.Visible));

            if (actor.Kind == ActorKind.Character)
            {
                if (actor.Motor != null) actor.Motor.SetPosedSpeed(f.Speed);
                var anim = actor.Animator;
                if (anim != null && anim.runtimeAnimatorController != null && anim.isActiveAndEnabled)
                {
                    var bridge = actor.Model != null ? actor.Model.GetComponent<CharacterAnimatorBridge>() : null;
                    if (bridge != null) bridge.ApplyPosedParameters(f.Speed, f.Has(FrameFlags.Grounded), f.Has(FrameFlags.Seated));
                    if (f.StateHash != 0 && anim.HasState(0, f.StateHash))
                        anim.Play(f.StateHash, 0, f.NormalizedTime);
                    anim.Update(0f);
                }
            }
        }
    }
}
