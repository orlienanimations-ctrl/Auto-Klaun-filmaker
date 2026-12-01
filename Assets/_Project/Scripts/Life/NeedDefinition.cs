using UnityEngine;

namespace PMW.Life
{
    /// <summary>
    /// One need (Hunger, Durst, Energie …). Values run from 0 (dringend) to 100 (erfüllt).
    /// Create: Assets → Create → PMW → Leben → Bedürfnis. Register in LifeSettings → Needs.
    /// </summary>
    [CreateAssetMenu(menuName = "PMW/Leben/Bedürfnis", fileName = "Need_New")]
    public sealed class NeedDefinition : ScriptableObject
    {
        [Tooltip("Stabile Kennung, wird in Aktivitäten und Speicherständen verwendet (z. B. hunger).")]
        public string Id = "need";
        public string DisplayName = "Bedürfnis";
        public Color Color = new Color(0.4f, 0.8f, 0.4f);

        [Tooltip("Wie viele Punkte pro Spielstunde verloren gehen.")]
        [Min(0f)] public float DecayPerHour = 5f;
        [Tooltip("Startwert-Bereich neuer Figuren.")]
        public Vector2 StartRange = new Vector2(55f, 95f);
        [Tooltip("Unter diesem Wert gilt das Bedürfnis als kritisch: Die KI unterbricht dafür andere Tätigkeiten.")]
        [Range(0f, 100f)] public float CriticalBelow = 20f;
        [Tooltip("Wichtigkeit im Vergleich zu anderen Bedürfnissen.")]
        [Range(0f, 3f)] public float Weight = 1f;
        [Tooltip("Dringlichkeit (y, 0..1) abhängig vom Wert (x, 0..100). Standard: je leerer, desto dringender.")]
        public AnimationCurve Urgency = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(30f, 0.55f), new Keyframe(70f, 0.1f), new Keyframe(100f, 0f));

        public string Label => string.IsNullOrEmpty(DisplayName) ? Id : DisplayName;

        public float UrgencyOf(float value)
        {
            float u = Mathf.Clamp01(Urgency != null && Urgency.length > 0 ? Urgency.Evaluate(value) : 1f - value / 100f);
            return value < CriticalBelow ? Mathf.Min(1f, u * 1.5f + 0.2f) : u;
        }
    }
}
