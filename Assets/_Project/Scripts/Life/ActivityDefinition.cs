using System;
using System.Collections.Generic;
using PMW.Actors;
using UnityEngine;

namespace PMW.Life
{
    [Serializable]
    public struct NeedEffect
    {
        [Tooltip("Id des Bedürfnisses (z. B. hunger).")]
        public string NeedId;
        [Tooltip("Änderung über die gesamte Dauer (positiv = erfüllt das Bedürfnis).")]
        public float Amount;
    }

    public enum ActivityKind
    {
        [Tooltip("An einem Interaktionsobjekt (Stuhl, Bett, Kühlschrank …).")] AtObject = 0,
        [Tooltip("Gespräch mit einer anderen Figur.")] Conversation = 1,
        [Tooltip("Zu einem Punkt in der Nähe spazieren.")] Stroll = 2,
        [Tooltip("Ohne Objekt an der aktuellen Stelle.")] InPlace = 3,
    }

    /// <summary>
    /// Something a character can do. Create: Assets → Create → PMW → Leben → Aktivität.
    /// Register in LifeSettings → Activities and offer it on SmartObjects / in Smart Object Rules.
    /// </summary>
    [CreateAssetMenu(menuName = "PMW/Leben/Aktivität", fileName = "Activity_New")]
    public sealed class ActivityDefinition : ScriptableObject
    {
        public string Id = "activity";
        [Tooltip("Text im Interaktionsmenü, z. B. „Hinsetzen“.")]
        public string MenuLabel = "Benutzen";
        public ActivityKind Kind = ActivityKind.AtObject;
        public ActivityAnim Animation = ActivityAnim.Use;

        [Tooltip("Dauer in Sekunden (zufällig zwischen x und y).")]
        public Vector2 Duration = new Vector2(6f, 10f);
        [Tooltip("Spieler: läuft, bis du dich bewegst oder abbrichst (Sitzen, Schlafen …).")]
        public bool PlayerUntilCancelled;

        public List<NeedEffect> Effects = new List<NeedEffect>();
        [Tooltip("Stichworte für Tagesabläufe, z. B. food, sleep, rest, social, hygiene, fun.")]
        public List<string> Tags = new List<string>();

        [Header("Wer darf das?")]
        public bool AllowPlayer = true;
        public bool AllowNPC = true;
        [Tooltip("Tiere dürfen diese Aktivität nutzen.")]
        public bool AllowAnimals;
        [Tooltip("Nur für Tiere (z. B. aus dem Napf fressen).")]
        public bool AnimalsOnly;
        [Tooltip("Uhrzeit von–bis (Spielzeit). 0–24 = immer.")]
        public Vector2 Hours = new Vector2(0f, 24f);

        [Header("Positionierung")]
        [Tooltip("Figur rutscht exakt auf den Interaktionspunkt (Sitzen, Liegen). Aus = bleibt vor dem Objekt stehen.")]
        public bool AlignToSlot = true;
        [Tooltip("Zum Ziel rennen.")]
        public bool Run;

        public string Label => string.IsNullOrEmpty(MenuLabel) ? Id : MenuLabel;
        public float RandomDuration() => UnityEngine.Random.Range(Mathf.Max(0.2f, Duration.x), Mathf.Max(Duration.x, Duration.y));
        public float ReferenceDuration => Mathf.Max(0.5f, (Duration.x + Duration.y) * 0.5f);

        public bool HasTag(string tag)
        {
            foreach (var t in Tags) if (string.Equals(t, tag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public bool AvailableAt(float hour)
        {
            float from = Hours.x, to = Hours.y;
            if (to - from >= 24f || (from <= 0f && to >= 24f)) return true;
            return from <= to ? hour >= from && hour < to : hour >= from || hour < to;
        }

        public float EffectOn(string needId)
        {
            float sum = 0f;
            foreach (var e in Effects) if (e.NeedId == needId) sum += e.Amount;
            return sum;
        }
    }
}
