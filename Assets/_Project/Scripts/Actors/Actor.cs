using System;
using System.Collections.Generic;
using UnityEngine;

namespace PMW.Actors
{
    public enum ActorKind { Character = 0, Vehicle = 1, Animal = 2 }

    /// <summary>
    /// Exchangeable control source of an actor: player input, AI, or recorded playback.
    /// Swapping the driver is how the same character works in game mode and in film mode.
    /// </summary>
    public interface IActorDriver
    {
        string Name { get; }
        void Attach(Actor actor);
        void Detach();
        void Tick(float deltaTime);
    }

    /// <summary>Everything that moves and can be recorded: characters and vehicles. Created by ActorFactory.</summary>
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class Actor : MonoBehaviour
    {
        public string Id;
        public string DisplayName;
        public ActorKind Kind;
        public string DefinitionId;
        [Tooltip("Included in take recordings.")]
        public bool Recordable = true;

        static int s_FallbackIdCounter;

        public IActorDriver Driver { get; private set; }
        public bool Visible { get; private set; } = true;
        public Transform Model { get; internal set; }
        public Animator Animator { get; internal set; }
        public CharacterMotor Motor { get; private set; }
        public VehicleController Vehicle { get; private set; }

        /// <summary>Vehicle this character currently sits in (null if on foot).</summary>
        public VehicleController CurrentVehicle { get; internal set; }

        void Awake()
        {
            Motor = GetComponent<CharacterMotor>();
            Vehicle = GetComponent<VehicleController>();
            // GetInstanceID() is a compile error from Unity 6.6 on (replaced by EntityId) – use our own counter.
            if (string.IsNullOrEmpty(Id)) Id = "actor_" + (++s_FallbackIdCounter);
        }

        void OnEnable() => ActorRegistry.Add(this);
        void OnDisable() => ActorRegistry.Remove(this);

        void OnDestroy()
        {
            if (Driver != null) { var d = Driver; Driver = null; d.Detach(); }
        }

        void Update() => Driver?.Tick(Time.deltaTime);

        /// <summary>Replaces the current driver. Pass null to freeze the actor.</summary>
        public void SetDriver(IActorDriver driver)
        {
            if (ReferenceEquals(Driver, driver)) return;
            var old = Driver;
            Driver = null;
            old?.Detach();
            Driver = driver;
            if (Motor != null)
            {
                Motor.ClearInput();
                // Simulation runs for live drivers; frozen / playback actors are posed directly.
                bool live = driver != null && !(driver is IPosingDriver);
                Motor.SetSimulated(live && CurrentVehicle == null);
            }
            if (Vehicle != null) Vehicle.SetSimulated(driver != null && !(driver is IPosingDriver));
            // Posed actors are evaluated explicitly (Animator.Play + Update(0)); stop them advancing on their own.
            if (Animator != null) Animator.speed = driver is IPosingDriver ? 0f : 1f;
            driver?.Attach(this);
        }

        public void SetVisible(bool visible)
        {
            if (Visible == visible) return;
            Visible = visible;
            var root = Model != null ? Model : transform;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        }

        public string Label => string.IsNullOrEmpty(DisplayName) ? name : DisplayName;

        /// <summary>Characters and animals: walk, have needs, play activities.</summary>
        public bool IsLiving => Kind == ActorKind.Character || Kind == ActorKind.Animal;
    }

    /// <summary>Marker for drivers that receive player input (used e.g. to show needs of the controlled character).</summary>
    public interface IPlayerControlled { }

    /// <summary>Marker for drivers that set the pose directly (playback / frozen) instead of simulating physics.</summary>
    public interface IPosingDriver : IActorDriver { }

    /// <summary>Live but without input: gravity and idle animation keep running (non-player cast in game mode).</summary>
    public sealed class IdleDriver : IActorDriver
    {
        public static readonly IdleDriver Instance = new IdleDriver();
        public string Name => "Idle";
        public void Attach(Actor actor) { }
        public void Detach() { }
        public void Tick(float dt) { }
    }

    /// <summary>Marks an actor as driven by a recorded take (poses are applied by the sequence/take player).</summary>
    public sealed class PlaybackDriver : IPosingDriver
    {
        public static readonly PlaybackDriver Instance = new PlaybackDriver();
        public string Name => "Playback";
        public void Attach(Actor actor) { }
        public void Detach() { }
        public void Tick(float dt) { }
    }

    /// <summary>Holds the actor still; used in Director mode.</summary>
    public sealed class FrozenDriver : IPosingDriver
    {
        public static readonly FrozenDriver Instance = new FrozenDriver();
        public string Name => "Frozen";
        public void Attach(Actor actor) { }
        public void Detach() { }
        public void Tick(float dt) { }
    }

    public static class ActorRegistry
    {
        static readonly List<Actor> s_Actors = new List<Actor>();
        public static event Action<Actor> Added;
        public static event Action<Actor> Removed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Actors.Clear(); Added = null; Removed = null; }

        public static IReadOnlyList<Actor> All => s_Actors;

        internal static void Add(Actor a)
        {
            if (a == null || s_Actors.Contains(a)) return;
            s_Actors.Add(a);
            Added?.Invoke(a);
        }

        internal static void Remove(Actor a)
        {
            if (s_Actors.Remove(a)) Removed?.Invoke(a);
        }

        public static Actor Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < s_Actors.Count; i++)
                if (s_Actors[i] != null && s_Actors[i].Id == id) return s_Actors[i];
            return null;
        }

        public static string UniqueId(string baseId)
        {
            string id = string.IsNullOrEmpty(baseId) ? "actor" : baseId;
            if (Get(id) == null) return id;
            for (int n = 2; ; n++)
                if (Get(id + "_" + n) == null) return id + "_" + n;
        }
    }
}
