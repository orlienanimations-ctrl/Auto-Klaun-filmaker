using System.Collections.Generic;
using UnityEngine;

namespace PMW.Actors
{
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
}
