using System.Collections.Generic;
using UnityEngine;

namespace PMW.Actors
{
    /// <summary>
    /// An animal (Hund, Katze, Vogel …). Uses its own Animator Controller (generic rigs allowed); PMW sets the float
    /// parameter "Speed" (m/s) and – if present – "Activity"/"InActivity". Create: Assets → Create → PMW → Tier,
    /// or drag animal prefabs onto the Control Center → Content Manager.
    /// </summary>
    [CreateAssetMenu(menuName = "PMW/Tier", fileName = "AnimalDefinition_New")]
    public sealed class AnimalDefinition : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public GameObject ModelPrefab;
        [Tooltip("Animator Controller des Tiers (Parameter „Speed“ float empfohlen).")]
        public RuntimeAnimatorController Controller;

        [Header("Körper (0 = aus dem Modell berechnen)")]
        public float Height;
        public float Radius;

        [Header("Bewegung")]
        public float WalkSpeed = 1.2f;
        public float RunSpeed = 4f;

        [Header("Leben")]
        [Tooltip("Welche Bedürfnisse das Tier hat (Ids aus LifeSettings, z. B. hunger, thirst, energy, fun). Leer = hunger, thirst, energy.")]
        public List<string> NeedIds = new List<string>();
        [Tooltip("Stichworte, z. B. hund, haustier, wild.")]
        public List<string> Tags = new List<string>();
        public string RequiredUnlock;

        public string Label => string.IsNullOrEmpty(DisplayName) ? name : DisplayName;
    }
}
