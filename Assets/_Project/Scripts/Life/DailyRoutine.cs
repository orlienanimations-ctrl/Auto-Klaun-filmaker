using System;
using System.Collections.Generic;
using UnityEngine;

namespace PMW.Life
{
    [Serializable]
    public sealed class RoutineBlock
    {
        public string Label = "Block";
        [Range(0f, 24f)] public float FromHour;
        [Range(0f, 24f)] public float ToHour = 24f;
        [Tooltip("Aktivitäten mit diesen Stichworten werden in diesem Zeitraum bevorzugt.")]
        public List<string> PreferredTags = new List<string>();
        [Tooltip("Wie stark bevorzugt (0 = gar nicht, 1 = sehr stark).")]
        [Range(0f, 1.5f)] public float Bonus = 0.3f;
        [Tooltip("In diesem Zeitraum in der Nähe des Zuhauses bleiben.")]
        public bool StayNearHome;

        public bool Contains(float hour) => FromHour <= ToHour ? hour >= FromHour && hour < ToHour : hour >= FromHour || hour < ToHour;
    }

    /// <summary>
    /// A daily schedule: which kinds of activities a character prefers at which time.
    /// Create: Assets → Create → PMW → Leben → Tagesablauf. Assign in LifeSettings (default) or per character.
    /// </summary>
    [CreateAssetMenu(menuName = "PMW/Leben/Tagesablauf", fileName = "Routine_New")]
    public sealed class DailyRoutine : ScriptableObject
    {
        public List<RoutineBlock> Blocks = new List<RoutineBlock>();

        /// <summary>Routine bonus for an activity at a given hour (sum over matching blocks).</summary>
        public float BonusFor(ActivityDefinition a, float hour)
        {
            float b = 0f;
            foreach (var block in Blocks)
            {
                if (block == null || !block.Contains(hour)) continue;
                foreach (var tag in block.PreferredTags)
                    if (a.HasTag(tag)) { b += block.Bonus; break; }
            }
            return b;
        }

        public float BonusForTags(IList<string> tags, float hour)
        {
            float b = 0f;
            if (tags == null) return b;
            foreach (var block in Blocks)
            {
                if (block == null || !block.Contains(hour)) continue;
                foreach (var tag in block.PreferredTags)
                    if (tags.Contains(tag)) { b += block.Bonus; break; }
            }
            return b;
        }

        public bool StayNearHome(float hour)
        {
            foreach (var block in Blocks) if (block != null && block.StayNearHome && block.Contains(hour)) return true;
            return false;
        }

        public string LabelAt(float hour)
        {
            foreach (var block in Blocks) if (block != null && block.Contains(hour)) return block.Label;
            return "";
        }
    }
}
