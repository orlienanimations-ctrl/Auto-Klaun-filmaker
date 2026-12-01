using System.Collections.Generic;
using UnityEngine;

namespace PMW.Life
{
    /// <summary>
    /// Everything about the life simulation in one place. Created by the Setup Wizard at
    /// Assets/_Project/Data/Life/LifeSettings.asset and referenced from PMWSettings → Life.
    /// </summary>
    [CreateAssetMenu(menuName = "PMW/Leben/Leben-Einstellungen", fileName = "LifeSettings")]
    public sealed class LifeSettings : ScriptableObject
    {
        [Header("Inhalte")]
        public List<NeedDefinition> Needs = new List<NeedDefinition>();
        public List<ActivityDefinition> Activities = new List<ActivityDefinition>();
        public DailyRoutine DefaultRoutine;
        public SmartObjectRules Rules;

        [Header("Zeit")]
        [Tooltip("Spielstunden pro echter Minute im Spielmodus (2 = ein Tag dauert 12 Minuten). Im Regiemodus steht die Zeit.")]
        [Min(0f)] public float HoursPerRealMinute = 2f;
        [Tooltip("Bedürfnisse der gesteuerten Figur sinken ebenfalls.")]
        public bool PlayerNeedsDecay = true;

        [Header("KI-Entscheidungen")]
        [Tooltip("Wie oft (Sekunden) eine laufende Tätigkeit auf kritische Bedürfnisse geprüft wird.")]
        [Min(0.5f)] public float ReconsiderSeconds = 4f;
        [Tooltip("Ein neues Ziel muss um so viel besser sein, damit die KI wechselt (verhindert Hin-und-her).")]
        [Range(0f, 2f)] public float SwitchMargin = 0.25f;
        [Tooltip("Punktabzug je 100 m Entfernung zum Ziel.")]
        [Range(0f, 3f)] public float DistancePenaltyPer100m = 0.6f;
        [Tooltip("Maximale Suchentfernung für Interaktionsobjekte (m).")]
        [Min(5f)] public float MaxSearchRadius = 80f;
        [Tooltip("Unter dieser Punktzahl wird gebummelt statt gezielt gehandelt.")]
        [Range(0f, 1f)] public float IdleThreshold = 0.08f;
        [Tooltip("Zufallsanteil, damit sich Figuren nicht alle gleich verhalten.")]
        [Range(0f, 0.5f)] public float Randomness = 0.06f;
        [Tooltip("So lange (s) wird ein unerreichbares Objekt gemieden.")]
        [Min(5f)] public float BlockedObjectCooldown = 60f;
        [Tooltip("Pause zwischen zwei Tätigkeiten (s).")]
        public Vector2 PauseBetween = new Vector2(0.5f, 2f);

        [Header("Soziales")]
        [Tooltip("Entfernung, in der Gesprächspartner gesucht werden (m).")]
        [Min(2f)] public float SocialRadius = 15f;
        [Tooltip("Ein angesprochener NPC sagt zu, wenn sein Sozial-Wert darunter liegt.")]
        [Range(0f, 100f)] public float AcceptConversationBelow = 85f;

        [Header("Spazieren")]
        public Vector2 StrollDistance = new Vector2(8f, 25f);
        [Tooltip("Radius um das Zuhause, wenn der Tagesablauf „in der Nähe bleiben“ verlangt (m).")]
        public float HomeRadius = 20f;

        [Header("Automatische Interaktionsobjekte (nur zur Laufzeit, Szene bleibt unverändert)")]
        public bool AutoTagSceneObjects = true;
        public bool AutoTagPlacedProps = true;
        [Min(0)] public int MaxAutoTagged = 3000;

        public NeedDefinition FindNeed(string id)
        {
            foreach (var n in Needs) if (n != null && n.Id == id) return n;
            return null;
        }

        public ActivityDefinition FindActivity(string id)
        {
            foreach (var a in Activities) if (a != null && a.Id == id) return a;
            return null;
        }
    }
}
