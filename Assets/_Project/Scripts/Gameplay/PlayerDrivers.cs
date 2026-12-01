using PMW.Actors;
using PMW.Core;
using UnityEngine;

namespace PMW.Gameplay
{
    /// <summary>Player input → character motor (camera-relative). Emotes are published so takes record them.</summary>
    public sealed class PlayerCharacterDriver : IActorDriver, IPlayerControlled
    {
        public string Name => "Spieler";
        /// <summary>True while an in-game menu (interaction menu) takes the input.</summary>
        public static bool Suspended;
        Actor _actor;
        CharacterMotor _motor;
        CharacterAnimatorBridge _bridge;

        public void Attach(Actor actor)
        {
            _actor = actor;
            _motor = actor.Motor;
            _bridge = actor.Model != null ? actor.Model.GetComponent<CharacterAnimatorBridge>() : null;
        }

        public void Detach()
        {
            if (_motor != null) _motor.SetMoveInput(Vector3.zero, false);
            _actor = null; _motor = null; _bridge = null;
        }

        public void Tick(float dt)
        {
            if (_motor == null) return;
            if (Suspended) { _motor.SetMoveInput(Vector3.zero, false); return; }
            var cam = Camera.main;
            Vector2 mv = PMWInput.MoveVector;
            Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
            fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 0.001f ? fwd.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            _motor.SetMoveInput(fwd * mv.y + right * mv.x, PMWInput.Held(PMWInput.Sprint));
            if (_motor.Flying)
            {
                _motor.SetVerticalInput((PMWInput.Held(PMWInput.Jump) ? 1f : 0f) - (PMWInput.Held(PMWInput.FlyDescend) ? 1f : 0f));
            }
            else if (PMWInput.Pressed(PMWInput.Jump))
            {
                _motor.RequestJump();
                EventBus.Publish(new ActorActionEvent { ActorId = _actor.Id, Action = ActorActions.Jump });
            }

            int emote = PMWInput.Pressed(PMWInput.Emote1) ? 1 : PMWInput.Pressed(PMWInput.Emote2) ? 2 :
                        PMWInput.Pressed(PMWInput.Emote3) ? 3 : PMWInput.Pressed(PMWInput.Emote4) ? 4 : 0;
            if (emote > 0)
            {
                _bridge?.PlayEmote(emote);
                EventBus.Publish(new ActorActionEvent { ActorId = _actor.Id, Action = ActorActions.Emote, Payload = emote.ToString() });
            }
        }
    }

    /// <summary>Player input → vehicle. W/S throttle, A/D steer, Space brake.</summary>
    public sealed class PlayerVehicleDriver : IActorDriver, IPlayerControlled
    {
        public string Name => "Player (Fahrzeug)";
        VehicleController _v;

        public void Attach(Actor actor) => _v = actor.Vehicle;

        public void Detach()
        {
            if (_v != null) { _v.Throttle = 0f; _v.Steer = 0f; _v.Brake = true; }
            _v = null;
        }

        public void Tick(float dt)
        {
            if (_v == null) return;
            Vector2 mv = PMWInput.MoveVector;
            _v.Throttle = mv.y;
            _v.Steer = mv.x;
            _v.Brake = PMWInput.Held(PMWInput.Jump);
        }
    }
}
