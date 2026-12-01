using System.Collections.Generic;
using UnityEngine;

namespace PMW.Life
{
    /// <summary>
    /// A reusable interaction template built from steps (Bausteine) – edited in PMW → Interaktions-Editor without code.
    /// Assign it to any number of objects (SmartObject → Interactions). Players start it from the E menu; NPCs use it
    /// when "Allow NPC" is on and its effects fit their needs.
    /// </summary>
    [CreateAssetMenu(menuName = "PMW/Leben/Interaktion", fileName = "Interaction_New")]
    public sealed class InteractionDefinition : ScriptableObject
    {
        public string Id = "interaction";
        [Tooltip("Text im Interaktionsmenü.")]
        public string MenuLabel = "Benutzen";
        [TextArea] public string Description;
        [Tooltip("Ordner/Gruppe im Interaktions-Editor (z. B. Türen, Küche, Fahrzeuge).")]
        public string Category = "Allgemein";

        [Header("Auslöser")]
        public bool AllowPlayer = true;
        [Tooltip("NPCs dürfen die Interaktion selbstständig nutzen (Eingabe-Bausteine nehmen dann den Standardwert / die erste Auswahl).")]
        public bool AllowNPC;
        [Tooltip("Im Menü ausgegraut anzeigen, wenn Voraussetzungen fehlen (sonst ausblenden).")]
        public bool ShowWhenUnavailable = true;
        [Tooltip("Spieler kann durch Bewegen abbrechen.")]
        public bool PlayerCanCancel = true;

        [Header("Leben (für NPC-Entscheidungen und beim erfolgreichen Abschluss angewendet)")]
        public List<NeedEffect> Effects = new List<NeedEffect>();
        public List<string> Tags = new List<string>();

        [Header("Bausteine (Reihenfolge = Ablauf)")]
        [SerializeReference] public List<InteractionStep> Steps = new List<InteractionStep>();

        public string Label => string.IsNullOrEmpty(MenuLabel) ? name : MenuLabel;

        public bool HasInputSteps
        {
            get
            {
                foreach (var s in Steps) if (s is TextInputStep || s is ChoiceStep) return true;
                return false;
            }
        }

        /// <summary>
        /// Checks the leading Voraussetzung steps (before the first other step). Returns false with a reason when the
        /// interaction cannot start right now.
        /// </summary>
        public bool CanStart(InteractionContext ctx, out string reason)
        {
            reason = null;
            foreach (var s in Steps)
            {
                if (s == null) continue;
                if (s.Category != StepCategory.Voraussetzung) break;
                if (!s.ConditionMet(ctx)) continue;
                if (s is IPrecondition p && !p.Check(ctx, out reason)) return false;
            }
            return true;
        }
    }
}
