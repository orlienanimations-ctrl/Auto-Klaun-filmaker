using PMW.Actors;
using PMW.Core;
using PMW.World;
using UnityEngine;
using UnityEngine.Events;

namespace PMW.Gameplay
{
    /// <summary>
    /// Something the player can use with the Interact key (F / gamepad X). Add it to any object in your map.
    /// The interaction is recorded into takes and can complete mission objectives.
    /// </summary>
    public sealed class Interactable : MonoBehaviour
    {
        public string Id = "interactable";
        public string Prompt = "Benutzen";
        public float Radius = 2.5f;
        public UnityEvent OnInteract = new UnityEvent();

        public void Interact(Actor by)
        {
            OnInteract?.Invoke();
            EventBus.Publish(new ActorActionEvent { ActorId = by != null ? by.Id : "", Action = ActorActions.Interact, Payload = Id });
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, Radius);
        }
    }

    /// <summary>
    /// Owns the player-controlled actor in game mode: possess/unpossess, enter/exit vehicles, interactions.
    /// </summary>
    public sealed class PlayerController : MonoBehaviour
    {
        public bool Active;
        public float VehicleEnterRadius = 4f;

        public Actor Character { get; private set; }
        public Actor Vehicle => Character != null && Character.CurrentVehicle != null ? Character.CurrentVehicle.GetComponent<Actor>() : null;
        /// <summary>The actor currently receiving input (vehicle while driving).</summary>
        public Actor Controlled => Vehicle != null ? Vehicle : Character;
        public string Prompt { get; private set; }

        readonly PlayerCharacterDriver _charDriver = new PlayerCharacterDriver();
        readonly PlayerVehicleDriver _vehDriver = new PlayerVehicleDriver();
        ThirdPersonCamera _cam;
        Interactable _nearInteractable;
        VehicleController _nearVehicle;

        void Awake() => Services.Register(this);
        void OnDestroy() => Services.Unregister(this);

        public void Init(ThirdPersonCamera cam) => _cam = cam;

        /// <summary>Gives control of a character to the player (does not change Active).</summary>
        public void Possess(Actor character)
        {
            if (Character != null && Character != character && Character.Driver == (IActorDriver)_charDriver) Character.SetDriver(null);
            Character = character;
            if (Character == null) return;
            if (Character.CurrentVehicle != null)
            {
                var vActor = Character.CurrentVehicle.GetComponent<Actor>();
                vActor.SetDriver(_vehDriver);
            }
            else Character.SetDriver(_charDriver);
            if (_cam != null) { _cam.Target = Controlled; _cam.SnapBehindTarget(); }
        }

        public void ReleaseControl()
        {
            if (Character == null) return;
            if (Vehicle != null && Vehicle.Driver == (IActorDriver)_vehDriver) Vehicle.SetDriver(null);
            if (Character.Driver == (IActorDriver)_charDriver) Character.SetDriver(null);
        }

        void Update()
        {
            Prompt = null;
            if (!Active || Character == null) return;

            if (Vehicle != null)
            {
                Prompt = "[F] Aussteigen";
                if (PMWInput.Pressed(PMWInput.Interact)) ExitVehicle();
                return;
            }

            FindNearby();
            if (_nearInteractable != null) Prompt = "[F] " + _nearInteractable.Prompt;
            else if (_nearVehicle != null) Prompt = "[F] Einsteigen: " + (_nearVehicle.Definition != null ? _nearVehicle.Definition.Label : "Fahrzeug");

            if (PMWInput.Pressed(PMWInput.Interact))
            {
                if (_nearInteractable != null) _nearInteractable.Interact(Character);
                else if (_nearVehicle != null) EnterVehicle(_nearVehicle);
            }

            if (Services.TryGet<WorldRoot>(out var world) && Character.transform.position.y < world.KillHeight)
            {
                var p = world.PlayerSpawnPose;
                Character.Motor?.Teleport(p.position, p.rotation);
                Notify.Show("Zurück zum Startpunkt.");
            }
        }

        void FindNearby()
        {
            _nearInteractable = null;
            _nearVehicle = null;
            Vector3 p = Character.transform.position;
            float best = float.MaxValue;
            foreach (var hit in Physics.OverlapSphere(p, VehicleEnterRadius, ~0, QueryTriggerInteraction.Collide))
            {
                var it = hit.GetComponentInParent<Interactable>();
                if (it != null)
                {
                    float d = Vector3.Distance(p, it.transform.position);
                    if (d <= it.Radius && d < best) { best = d; _nearInteractable = it; }
                }
            }
            if (_nearInteractable != null) return;
            best = float.MaxValue;
            foreach (var a in ActorRegistry.All)
            {
                if (a == null || a.Vehicle == null || a.Vehicle.Occupant != null) continue;
                float d = Vector3.Distance(p, a.transform.position);
                if (d < VehicleEnterRadius && d < best) { best = d; _nearVehicle = a.Vehicle; }
            }
        }

        public void EnterVehicle(VehicleController v)
        {
            if (v == null || Character == null) return;
            Character.SetDriver(null);
            if (!v.Enter(Character)) { Character.SetDriver(_charDriver); return; }
            var vActor = v.GetComponent<Actor>();
            vActor.SetDriver(_vehDriver);
            if (_cam != null) { _cam.Target = vActor; _cam.SnapBehindTarget(); }
            EventBus.Publish(new ActorActionEvent { ActorId = Character.Id, Action = ActorActions.EnterVehicle, Payload = vActor.Id });
        }

        public void ExitVehicle()
        {
            var vActor = Vehicle;
            if (vActor == null) return;
            vActor.SetDriver(null);
            vActor.Vehicle.Exit();
            Character.SetDriver(_charDriver);
            if (_cam != null) { _cam.Target = Character; _cam.SnapBehindTarget(); }
            EventBus.Publish(new ActorActionEvent { ActorId = Character.Id, Action = ActorActions.ExitVehicle, Payload = vActor.Id });
        }
    }
}
