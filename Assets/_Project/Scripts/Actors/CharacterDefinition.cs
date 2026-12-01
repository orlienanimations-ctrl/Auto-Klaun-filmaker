using System.Collections.Generic;
using UnityEngine;

namespace PMW.Actors
{
    [System.Serializable]
    public sealed class AttachmentSlot
    {
        public string Name = "Zubehör";
        public GameObject Prefab;
        public HumanBodyBones Bone = HumanBodyBones.Head;
        public Vector3 Position;
        public Vector3 Euler;
        public Vector3 Scale = Vector3.one;
        [Tooltip("Beim Erzeugen der Figur sichtbar.")]
        public bool DefaultOn = true;
    }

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

        [Header("Kleidung & Zubehör")]
        [Tooltip("Hüte, Brillen, Taschen, Rucksäcke … an Knochen befestigt. Im Charakter-Editor ein-/ausschaltbar.")]
        public List<AttachmentSlot> Attachments = new List<AttachmentSlot>();

        public string Label => string.IsNullOrEmpty(DisplayName) ? name : DisplayName;
    }
}
