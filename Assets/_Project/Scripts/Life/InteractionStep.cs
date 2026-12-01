using System;
using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using PMW.World;
using UnityEngine;

namespace PMW.Life
{
    /// <summary>The building-block groups of the interaction editor (in the order a typical interaction uses them).</summary>
    public enum StepCategory { Voraussetzung, Bewegung, Animation, Objektaktion, Eingabe, Zustand, Ergebnis, Abschluss }

    public enum StepStatus { Running, Done, Failed }

    /// <summary>Which object a step refers to.</summary>
    public enum StepTarget
    {
        [Tooltip("Das Objekt, mit dem interagiert wird.")] Objekt = 0,
        [Tooltip("Ein Kind-Objekt des Objekts (Name im Feld „Kind-Objekt“).")] KindObjekt = 1,
        [Tooltip("Die handelnde Figur.")] Figur = 2,
    }

    public enum CompareOp { Gleich, Ungleich, Enthaelt, Leer, NichtLeer }

    /// <summary>"Nur ausführen, wenn …" – optional on every step. Empty key = always.</summary>
    [Serializable]
    public sealed class StepCondition
    {
        public StepTarget Target = StepTarget.Objekt;
        public string Child;
        public string Key;
        public CompareOp Op = CompareOp.Gleich;
        public string Value;

        public bool IsSet => !string.IsNullOrEmpty(Key);

        public bool Evaluate(InteractionContext ctx)
        {
            if (!IsSet) return true;
            var st = ctx.StateOf(Target, Child, create: false);
            string v = st != null ? st.Get(Key) : "";
            string want = ctx.Resolve(Value);
            switch (Op)
            {
                case CompareOp.Gleich: return string.Equals(v, want, StringComparison.OrdinalIgnoreCase);
                case CompareOp.Ungleich: return !string.Equals(v, want, StringComparison.OrdinalIgnoreCase);
                case CompareOp.Enthaelt: return st != null && st.GetList(Key).Exists(x => string.Equals(x, want, StringComparison.OrdinalIgnoreCase));
                case CompareOp.Leer: return string.IsNullOrWhiteSpace(v);
                default: return !string.IsNullOrWhiteSpace(v);
            }
        }

        public string Summary() => !IsSet ? "" : $"{Target}{(Target == StepTarget.KindObjekt ? "/" + Child : "")}.{Key} {Op} {Value}";
    }

    /// <summary>Implemented by Voraussetzung steps so the menu can grey out interactions before they start.</summary>
    public interface IPrecondition
    {
        bool Check(InteractionContext ctx, out string reason);
    }

    /// <summary>
    /// Base class of every building block. New block types only need a subclass with [Serializable];
    /// the interaction editor lists them automatically.
    /// </summary>
    [Serializable]
    public abstract class InteractionStep
    {
        [Tooltip("Eigene Notiz (nur zur Übersicht im Editor).")]
        public string Note;
        [Tooltip("Optional: Baustein nur ausführen, wenn dieser Zustand zutrifft.")]
        public StepCondition OnlyIf = new StepCondition();

        public abstract StepCategory Category { get; }
        public abstract string DisplayName { get; }
        public virtual string Summary() => "";

        public bool ConditionMet(InteractionContext ctx) => OnlyIf == null || OnlyIf.Evaluate(ctx);

        public virtual void Begin(InteractionContext ctx) { }
        public abstract StepStatus Tick(InteractionContext ctx, float dt);
        /// <summary>Cleanup when the interaction is cancelled while this step runs.</summary>
        public virtual void Cancel(InteractionContext ctx) { }
        /// <summary>Whether the player may cancel while this step runs.</summary>
        public virtual bool Cancellable => true;

        /// <summary>Steps keep run-time fields, so every execution works on its own copy of the template.</summary>
        public InteractionStep CloneForRun() => (InteractionStep)MemberwiseClone();
    }

    // ---- Prompts (text input / choice) shown by the UI -----------------------------------------

    public sealed class TextRequest
    {
        public string Prompt;
        public string Text;
        public int MaxLength = 200;
        public bool Done, Cancelled;
    }

    public sealed class ChoiceRequest
    {
        public string Prompt;
        public List<string> Options = new List<string>();
        public int Selected = -1;
        public bool Done, Cancelled;
    }

    /// <summary>The currently open player prompt (read and answered by the in-game UI).</summary>
    public static class InteractionPrompt
    {
        public static TextRequest Text;
        public static ChoiceRequest Choice;
        public static bool IsOpen => (Text != null && !Text.Done) || (Choice != null && !Choice.Done);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Text = null; Choice = null; }
    }

    /// <summary>Everything a running interaction needs: who, with what, variables, and shared helpers.</summary>
    public sealed class InteractionContext
    {
        public Actor Actor;
        public GameObject Target;
        public SmartObject Smart;
        public InteractionDefinition Definition;
        public bool IsPlayer;
        public readonly Dictionary<string, string> Vars = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public SmartObjectSlot Slot;
        public bool Aligned;
        public Vector3 ExitPosition;
        public string FailReason;

        public CharacterNavigator Nav => Actor != null ? Actor.GetComponent<CharacterNavigator>() : null;
        public CharacterAnimatorBridge Bridge => Actor != null && Actor.Model != null ? Actor.Model.GetComponent<CharacterAnimatorBridge>() : null;
        public CharacterLife Life => Actor != null ? Actor.GetComponent<CharacterLife>() : null;

        /// <summary>Replaces {name} with variables, plus {figur} and {objekt}.</summary>
        public string Resolve(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text ?? "";
            var sb = new System.Text.StringBuilder(text);
            foreach (var kv in Vars) sb.Replace("{" + kv.Key + "}", kv.Value);
            if (Actor != null) sb.Replace("{figur}", Actor.Label);
            if (Smart != null) sb.Replace("{objekt}", Smart.Label);
            return sb.ToString();
        }

        public GameObject Resolve(StepTarget target, string child)
        {
            switch (target)
            {
                case StepTarget.Figur: return Actor != null ? Actor.gameObject : null;
                case StepTarget.KindObjekt:
                    if (Target == null || string.IsNullOrEmpty(child)) return null;
                    foreach (var t in Target.GetComponentsInChildren<Transform>(true))
                        if (string.Equals(t.name, child, StringComparison.OrdinalIgnoreCase)) return t.gameObject;
                    return null;
                default: return Target;
            }
        }

        public ObjectState StateOf(StepTarget target, string child, bool create)
        {
            var go = Resolve(target, child);
            if (go == null) return null;
            var st = go.GetComponent<ObjectState>();
            if (st == null && create)
            {
                st = ObjectState.On(go);
                if (target == StepTarget.Figur && Actor != null) st.Id = "actor:" + Actor.Id;
            }
            return st;
        }
    }
}
