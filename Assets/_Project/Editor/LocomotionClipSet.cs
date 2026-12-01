using UnityEngine;

namespace PMW.EditorTools
{
    /// <summary>
    /// Animation clips for the generated humanoid controller. Fill via "Clips automatisch suchen" in the
    /// Setup Wizard (works with Synty Animation packs, Mixamo or any humanoid clips), then "Controller bauen".
    /// </summary>
    [CreateAssetMenu(menuName = "PMW/Locomotion Clip Set", fileName = "LocomotionClipSet")]
    public sealed class LocomotionClipSet : ScriptableObject
    {
        [Header("Locomotion (required)")]
        public AnimationClip Idle;
        public AnimationClip Walk;
        public AnimationClip Run;

        [Header("Air")]
        public AnimationClip Jump;
        public AnimationClip Fall;

        [Header("Vehicles")]
        public AnimationClip Sit;

        [Header("Aktivitäten (Leben / Interaktionen)")]
        [Tooltip("Liegen/Schlafen (Bett).")] public AnimationClip Lie;
        public AnimationClip Eat;
        public AnimationClip Drink;
        public AnimationClip Talk;
        [Tooltip("Etwas benutzen/bedienen (Herd, Kühlschrank, Tür).")] public AnimationClip Use;
        [Tooltip("Entspannt sitzen/lehnen (Sofa, Fernsehen).")] public AnimationClip Relax;
        [Tooltip("Waschen/Duschen.")] public AnimationClip Wash;

        [Header("Emotes (keys 1-4)")]
        public AnimationClip Emote1;
        public AnimationClip Emote2;
        public AnimationClip Emote3;
        public AnimationClip Emote4;

        public float WalkSpeed = 2f;
        public float RunSpeed = 5.5f;
    }
}
