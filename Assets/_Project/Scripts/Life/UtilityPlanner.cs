using System.Collections.Generic;
using UnityEngine;

namespace PMW.Life
{
    /// <summary>
    /// Pure scoring of activity options (no scene access – unit tested). Score =
    ///   Σ urgency(need) · weight · personality · useful gain / 100
    /// + routine bonus − distance penalty + commitment bonus (current activity) + small random jitter.
    /// Only the part of an effect that can actually be used counts (no "eat when full").
    /// </summary>
    public static class UtilityPlanner
    {
        public struct NeedInput
        {
            public string Id;
            public float Value;       // 0..100
            public float Urgency;     // 0..1
            public float Weight;      // need weight × personality
        }

        public struct Option
        {
            public ActivityDefinition Activity;
            public float Distance;
            public float RoutineBonus;
            public bool IsCurrent;
            public object Target;     // SmartObject, partner Actor, or null
            public InteractionDefinition Interaction; // building-block interaction instead of an activity

            public string Label => Interaction != null ? Interaction.Label : Activity != null ? Activity.Label : "?";
        }

        public sealed class Params
        {
            public float DistancePenaltyPer100m = 0.6f;
            public float CommitmentBonus = 0.15f;
            public float Randomness = 0.06f;
        }

        public static float NeedScore(ActivityDefinition a, IList<NeedInput> needs) => a == null ? 0f : NeedScore(a.Effects, needs);

        public static float NeedScore(IList<NeedEffect> effects, IList<NeedInput> needs)
        {
            float s = 0f;
            if (effects == null) return s;
            foreach (var n in needs)
            {
                float gain = 0f;
                foreach (var e in effects) if (e.NeedId == n.Id) gain += e.Amount;
                if (gain <= 0f) continue;
                float useful = Mathf.Min(gain, 100f - n.Value);
                if (useful <= 0f) continue;
                s += n.Urgency * n.Weight * useful / 100f;
            }
            return s;
        }

        public static float Score(in Option o, IList<NeedInput> needs, Params p, float jitter01)
        {
            float s = o.Interaction != null ? NeedScore(o.Interaction.Effects, needs) : NeedScore(o.Activity, needs);
            s += o.RoutineBonus * (0.5f + 0.5f * Mathf.Clamp01(s * 4f)); // routine matters more when there is also a need
            s -= o.Distance / 100f * p.DistancePenaltyPer100m;
            if (o.IsCurrent) s += p.CommitmentBonus;
            s += (jitter01 - 0.5f) * 2f * p.Randomness;
            return s;
        }

        public static int Best(IList<Option> options, IList<NeedInput> needs, Params p, System.Func<float> rand, out float bestScore)
        {
            bestScore = float.MinValue;
            int best = -1;
            for (int i = 0; i < options.Count; i++)
            {
                float s = Score(options[i], needs, p, rand != null ? rand() : 0.5f);
                if (s > bestScore) { bestScore = s; best = i; }
            }
            return best;
        }
    }
}
