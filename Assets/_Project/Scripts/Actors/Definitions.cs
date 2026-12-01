using System.Collections.Generic;
using UnityEngine;

namespace PMW.Actors
{
    /// <summary>One playable/castable character (usually one Synty character prefab).
    /// Create in bulk: select prefabs, PMW > Content > Create Character Definitions from Selection.</summary>
    [CreateAssetMenu(menuName = "PMW/Character Definition", fileName = "CharacterDefinition_New")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        [Tooltip("Character model prefab (e.g. SM_Chr_... / Character_...). Must be a Humanoid rig.")]
        public GameObject ModelPrefab;
        [Tooltip("Only needed if the model prefab has no Animator with an Avatar.")]
        public Avatar AvatarOverride;
        [Tooltip("Optional. Empty = the default PMW humanoid controller from PMWSettings.")]
        public RuntimeAnimatorController ControllerOverride;

        [Header("Capsule")]
        public float Height = 1.8f;
        public float Radius = 0.3f;

        [Header("Movement")]
        public float WalkSpeed = 2f;
        public float RunSpeed = 5.5f;
        public float JumpHeight = 1.1f;

        [Tooltip("Optional unlock id granted by a mission. Empty = always available.")]
        public string RequiredUnlock;

        public string Label => string.IsNullOrEmpty(DisplayName) ? name : DisplayName;
    }

    [CreateAssetMenu(menuName = "PMW/Vehicle Definition", fileName = "VehicleDefinition_New")]
    public sealed class VehicleDefinition : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        [Tooltip("Vehicle model prefab (e.g. SM_Veh_...). Forward = +Z.")]
        public GameObject ModelPrefab;

        [Header("Handling")]
        public float Mass = 1200f;
        public float MaxSpeed = 28f;
        public float ReverseSpeed = 8f;
        public float Acceleration = 9f;
        public float BrakeDeceleration = 25f;
        public float SteerDegreesPerSecond = 90f;
        [Range(0f, 20f)] public float Grip = 6f;
        public bool SpinWheels = true;

        [Header("Seats (local space)")]
        public Vector3 DriverSeat = new Vector3(-0.4f, 0.4f, 0.1f);
        public Vector3 ExitPoint = new Vector3(-2.2f, 0.2f, 0f);
        public float CameraDistance = 8f;
        public float CameraHeight = 2.5f;

        public string RequiredUnlock;

        public string Label => string.IsNullOrEmpty(DisplayName) ? name : DisplayName;
    }

    /// <summary>All characters and vehicles available in the project.</summary>
    [CreateAssetMenu(menuName = "PMW/Actor Catalog", fileName = "ActorCatalog")]
    public sealed class ActorCatalog : ScriptableObject
    {
        public List<CharacterDefinition> Characters = new List<CharacterDefinition>();
        public List<VehicleDefinition> Vehicles = new List<VehicleDefinition>();

        public CharacterDefinition FindCharacter(string id)
        {
            foreach (var c in Characters) if (c != null && c.Id == id) return c;
            return null;
        }

        public VehicleDefinition FindVehicle(string id)
        {
            foreach (var v in Vehicles) if (v != null && v.Id == id) return v;
            return null;
        }
    }
}
