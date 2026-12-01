using System;
using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using PMW.World;
using UnityEngine;
using UnityEngine.AI;

namespace PMW.Life
{
    // =============================================================================================
    //  VORAUSSETZUNG
    // =============================================================================================

    [Serializable]
    public sealed class RequireStateStep : InteractionStep, IPrecondition
    {
        public StepTarget Target = StepTarget.Objekt;
        public string Child;
        public string Key = "tuer";
        public CompareOp Op = CompareOp.Gleich;
        public string Value = "geschlossen";
        [Tooltip("Meldung, wenn die Voraussetzung fehlt.")]
        public string FailMessage = "Geht gerade nicht.";

        public override StepCategory Category => StepCategory.Voraussetzung;
        public override string DisplayName => "Zustand prüfen";
        public override string Summary() => $"{Target}{(Target == StepTarget.KindObjekt ? "/" + Child : "")}.{Key} {Op} {Value}";

        public bool Check(InteractionContext ctx, out string reason)
        {
            var c = new StepCondition { Target = Target, Child = Child, Key = Key, Op = Op, Value = Value };
            reason = c.Evaluate(ctx) ? null : ctx.Resolve(FailMessage);
            return reason == null;
        }

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            if (Check(ctx, out var reason)) return StepStatus.Done;
            ctx.FailReason = reason;
            return StepStatus.Failed;
        }
    }

    [Serializable]
    public sealed class RequireItemStep : InteractionStep, IPrecondition
    {
        [Tooltip("Gegenstand, den die Figur im Inventar haben muss (z. B. Schlüssel).")]
        public string Item = "Schlüssel";
        public string FailMessage = "Dir fehlt: {item}";

        public override StepCategory Category => StepCategory.Voraussetzung;
        public override string DisplayName => "Gegenstand nötig";
        public override string Summary() => Item;

        public bool Check(InteractionContext ctx, out string reason)
        {
            var st = ctx.StateOf(StepTarget.Figur, null, create: false);
            bool has = st != null && st.GetList(GiveItemStep.InventoryKey).Exists(x => string.Equals(x, ctx.Resolve(Item), StringComparison.OrdinalIgnoreCase));
            reason = has ? null : ctx.Resolve(FailMessage).Replace("{item}", Item);
            return has;
        }

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            if (Check(ctx, out var reason)) return StepStatus.Done;
            ctx.FailReason = reason;
            return StepStatus.Failed;
        }
    }

    // =============================================================================================
    //  BEWEGUNG
    // =============================================================================================

    [Serializable]
    public sealed class WalkToSlotStep : InteractionStep
    {
        [Tooltip("An: exakt auf den Platz gleiten (Sitzen/Liegen). Aus: davor stehen bleiben.")]
        public bool AlignToSlot = true;
        public bool Run;
        [Tooltip("Ziel ist ein Kind-Objekt (Name) statt eines Interaktionsplatzes.")]
        public string ChildTarget;

        public override StepCategory Category => StepCategory.Bewegung;
        public override string DisplayName => "Zum Platz gehen";
        public override string Summary() => (string.IsNullOrEmpty(ChildTarget) ? "Interaktionsplatz" : ChildTarget) + (AlignToSlot ? ", ausrichten" : "");

        float _align;
        Vector3 _fromPos;
        Quaternion _fromRot;
        Pose _goal;
        bool _aligning, _started;

        public override void Begin(InteractionContext ctx)
        {
            _aligning = false;
            _started = false;
            _align = 0f;
            Vector3 approach;
            if (!string.IsNullOrEmpty(ChildTarget))
            {
                var go = ctx.Resolve(StepTarget.KindObjekt, ChildTarget);
                var t = go != null ? go.transform : ctx.Target.transform;
                approach = t.position;
                _goal = new Pose(t.position, Quaternion.Euler(0f, t.eulerAngles.y, 0f));
            }
            else
            {
                if (ctx.Slot == null && ctx.Smart != null) ctx.Slot = ctx.Smart.Reserve(ctx.Actor, null, ctx.Actor.transform.position);
                if (ctx.Slot == null)
                {
                    var p = ctx.Target != null ? ctx.Target.transform.position : ctx.Actor.transform.position;
                    approach = p; _goal = new Pose(p, ctx.Actor.transform.rotation);
                }
                else { approach = ctx.Slot.ApproachPosition; _goal = ctx.Slot.UsePose; }
            }
            ctx.ExitPosition = approach;
            var nav = ctx.Nav;
            if (nav == null || Flat(approach - ctx.Actor.transform.position).magnitude < 0.4f) { StartAlign(ctx); return; }
            if (!nav.SetDestination(approach, Run, 0.2f)) { ctx.FailReason = nav.FailReason; _started = false; }
            else _started = true;
        }

        void StartAlign(InteractionContext ctx)
        {
            _aligning = true;
            _align = 0f;
            _fromPos = ctx.Actor.transform.position;
            _fromRot = ctx.Actor.transform.rotation;
            ctx.Nav?.ClearState();
            if (AlignToSlot) { ctx.Actor.Motor?.SetSimulated(false); ctx.Aligned = true; }
        }

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            if (!_aligning)
            {
                var nav = ctx.Nav;
                if (!_started && ctx.FailReason != null) return StepStatus.Failed;
                if (nav == null || nav.State == NavState.Arrived || nav.State == NavState.Idle) StartAlign(ctx);
                else if (nav.State == NavState.Failed) { ctx.FailReason = nav.FailReason ?? "Weg blockiert."; return StepStatus.Failed; }
                else return StepStatus.Running;
            }
            _align += dt;
            float k = Mathf.Clamp01(_align / 0.35f);
            var t = ctx.Actor.transform;
            if (AlignToSlot) t.SetPositionAndRotation(Vector3.Lerp(_fromPos, _goal.position, k), Quaternion.Slerp(_fromRot, _goal.rotation, k));
            else
            {
                Vector3 look = ctx.Target != null ? ctx.Target.transform.position : _goal.position + _goal.forward;
                Vector3 d = Flat(look - t.position);
                if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.Slerp(_fromRot, Quaternion.LookRotation(d), k);
            }
            return k >= 1f ? StepStatus.Done : StepStatus.Running;
        }

        public override void Cancel(InteractionContext ctx) => ctx.Nav?.Stop();

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }

    [Serializable]
    public sealed class TurnTowardsStep : InteractionStep
    {
        public StepTarget Target = StepTarget.Objekt;
        public string Child;
        public override StepCategory Category => StepCategory.Bewegung;
        public override string DisplayName => "Zum Objekt drehen";
        public override string Summary() => Target == StepTarget.KindObjekt ? Child : Target.ToString();

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            var go = ctx.Resolve(Target, Child);
            if (go == null || ctx.Actor == null) return StepStatus.Done;
            var t = ctx.Actor.transform;
            Vector3 d = go.transform.position - t.position; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return StepStatus.Done;
            var goal = Quaternion.LookRotation(d);
            t.rotation = Quaternion.RotateTowards(t.rotation, goal, 360f * dt);
            return Quaternion.Angle(t.rotation, goal) < 3f ? StepStatus.Done : StepStatus.Running;
        }
    }

    [Serializable]
    public sealed class StepBackStep : InteractionStep
    {
        public override StepCategory Category => StepCategory.Bewegung;
        public override string DisplayName => "Aufstehen / zurücktreten";
        float _t;
        Vector3 _from, _to;

        public override void Begin(InteractionContext ctx)
        {
            _t = 0f;
            _from = ctx.Actor.transform.position;
            _to = ctx.ExitPosition == Vector3.zero ? _from : ctx.ExitPosition;
            if (NavMesh.SamplePosition(_to, out var hit, 1.5f, NavMesh.AllAreas)) _to = hit.position;
            ctx.Bridge?.SetActivity(ActivityAnim.None);
        }

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            _t += dt;
            float k = Mathf.Clamp01(_t / 0.45f);
            if (ctx.Aligned) ctx.Actor.transform.position = Vector3.Lerp(_from, _to, k * k * (3f - 2f * k));
            if (k < 1f) return StepStatus.Running;
            if (ctx.Aligned && ctx.Actor.Motor != null && !(ctx.Actor.Driver is IPosingDriver)) ctx.Actor.Motor.SetSimulated(true);
            ctx.Aligned = false;
            return StepStatus.Done;
        }
    }

    // =============================================================================================
    //  ANIMATION
    // =============================================================================================

    [Serializable]
    public sealed class PlayAnimationStep : InteractionStep
    {
        public ActivityAnim Animation = ActivityAnim.Use;
        [Tooltip("Sekunden warten (0 = Animation läuft weiter, nächster Baustein startet sofort).")]
        public float Seconds = 1.5f;
        [Tooltip("Nach der Wartezeit wieder in die Grundhaltung.")]
        public bool StopAfter;

        public override StepCategory Category => StepCategory.Animation;
        public override string DisplayName => "Animation abspielen";
        public override string Summary() => $"{Animation}, {Seconds:0.#} s" + (StopAfter ? ", danach stoppen" : "");
        float _t;

        public override void Begin(InteractionContext ctx)
        {
            _t = 0f;
            ctx.Bridge?.SetActivity(Animation);
        }

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            _t += dt;
            if (_t < Seconds) return StepStatus.Running;
            if (StopAfter) ctx.Bridge?.SetActivity(ActivityAnim.None);
            return StepStatus.Done;
        }
    }

    [Serializable]
    public sealed class StopAnimationStep : InteractionStep
    {
        public override StepCategory Category => StepCategory.Animation;
        public override string DisplayName => "Animation beenden";
        public override StepStatus Tick(InteractionContext ctx, float dt) { ctx.Bridge?.SetActivity(ActivityAnim.None); return StepStatus.Done; }
    }

    [Serializable]
    public sealed class WaitStep : InteractionStep
    {
        public float Seconds = 1f;
        public override StepCategory Category => StepCategory.Animation;
        public override string DisplayName => "Warten";
        public override string Summary() => $"{Seconds:0.#} s";
        float _t;
        public override void Begin(InteractionContext ctx) => _t = 0f;
        public override StepStatus Tick(InteractionContext ctx, float dt) { _t += dt; return _t >= Seconds ? StepStatus.Done : StepStatus.Running; }
    }

    // =============================================================================================
    //  OBJEKTAKTION
    // =============================================================================================

    [Serializable]
    public sealed class TakeInHandStep : InteractionStep
    {
        [Tooltip("Kind-Objekt, das genommen wird (z. B. Stift). Leer = das Objekt selbst.")]
        public string Child = "Stift";
        public HumanBodyBones Hand = HumanBodyBones.RightHand;

        public override StepCategory Category => StepCategory.Objektaktion;
        public override string DisplayName => "In die Hand nehmen";
        public override string Summary() => string.IsNullOrEmpty(Child) ? "Objekt" : Child;

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            var go = string.IsNullOrEmpty(Child) ? ctx.Target : ctx.Resolve(StepTarget.KindObjekt, Child);
            if (go == null) { ctx.FailReason = "Objekt „" + Child + "“ fehlt."; return StepStatus.Failed; }
            var st = ObjectState.On(go);
            var attach = go.GetComponent<StateAttach>();
            if (attach == null) { attach = go.AddComponent<StateAttach>(); attach.Bone = Hand; }
            st.Set(attach.Key, ctx.Actor.Id);
            return StepStatus.Done;
        }
    }

    [Serializable]
    public sealed class PutDownStep : InteractionStep
    {
        public string Child = "Stift";
        public override StepCategory Category => StepCategory.Objektaktion;
        public override string DisplayName => "Ablegen";
        public override string Summary() => string.IsNullOrEmpty(Child) ? "Objekt" : Child;

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            var go = string.IsNullOrEmpty(Child) ? ctx.Target : ctx.Resolve(StepTarget.KindObjekt, Child);
            var attach = go != null ? go.GetComponent<StateAttach>() : null;
            if (attach != null) ObjectState.On(go).Set(attach.Key, "");
            return StepStatus.Done;
        }

        public override void Cancel(InteractionContext ctx) => Tick(ctx, 0f);
    }

    [Serializable]
    public sealed class ShowHideStep : InteractionStep
    {
        public string Child = "Deckel";
        public bool Visible = true;
        public override StepCategory Category => StepCategory.Objektaktion;
        public override string DisplayName => "Ein-/ausblenden";
        public override string Summary() => Child + (Visible ? " zeigen" : " verstecken");

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            // Stored as a state so it is recorded and replayed in the film.
            var go = ctx.Resolve(StepTarget.KindObjekt, Child);
            if (go == null) return StepStatus.Done;
            var st = ObjectState.On(go);
            var vis = go.GetComponent<StateVisibility>();
            if (vis == null) vis = go.AddComponent<StateVisibility>();
            st.Set(StateVisibility.Key, Visible ? "ja" : "nein");
            return StepStatus.Done;
        }
    }

    [Serializable]
    public sealed class PlaySoundStep : InteractionStep
    {
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume = 1f;
        public override StepCategory Category => StepCategory.Objektaktion;
        public override string DisplayName => "Ton abspielen";
        public override string Summary() => Clip != null ? Clip.name : "(kein Clip)";

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            if (Clip != null) AudioSource.PlayClipAtPoint(Clip, ctx.Target != null ? ctx.Target.transform.position : ctx.Actor.transform.position, Volume);
            return StepStatus.Done;
        }
    }

    // =============================================================================================
    //  EINGABE
    // =============================================================================================

    [Serializable]
    public sealed class TextInputStep : InteractionStep
    {
        public string Prompt = "Was schreibst du?";
        [Tooltip("Variable, in der der Text landet (in späteren Bausteinen als {text} nutzbar).")]
        public string Variable = "text";
        public string Default = "";
        public int MaxLength = 200;

        public override StepCategory Category => StepCategory.Eingabe;
        public override string DisplayName => "Texteingabe";
        public override string Summary() => $"„{Prompt}“ → {{{Variable}}}";
        public override bool Cancellable => false;
        TextRequest _req;

        public override void Begin(InteractionContext ctx)
        {
            if (!ctx.IsPlayer) { ctx.Vars[Variable] = ctx.Resolve(Default); _req = null; return; }
            _req = new TextRequest { Prompt = ctx.Resolve(Prompt), Text = ctx.Resolve(Default), MaxLength = MaxLength };
            InteractionPrompt.Text = _req;
        }

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            if (_req == null) return StepStatus.Done;
            if (!_req.Done) return StepStatus.Running;
            if (InteractionPrompt.Text == _req) InteractionPrompt.Text = null;
            if (_req.Cancelled) { ctx.FailReason = "Abgebrochen."; return StepStatus.Failed; }
            ctx.Vars[Variable] = _req.Text ?? "";
            return StepStatus.Done;
        }

        public override void Cancel(InteractionContext ctx) { if (InteractionPrompt.Text == _req) InteractionPrompt.Text = null; }
    }

    [Serializable]
    public sealed class ChoiceStep : InteractionStep
    {
        public string Prompt = "Was nimmst du?";
        public string Variable = "auswahl";
        [Tooltip("Feste Auswahlmöglichkeiten …")]
        public List<string> Options = new List<string>();
        [Tooltip("… oder aus einer Zustandsliste des Objekts, z. B. inhalt (Werte mit ; getrennt).")]
        public string FromStateList = "inhalt";
        public string EmptyMessage = "Nichts da.";

        public override StepCategory Category => StepCategory.Eingabe;
        public override string DisplayName => "Auswahlmenü";
        public override string Summary() => $"„{Prompt}“ " + (string.IsNullOrEmpty(FromStateList) ? string.Join("/", Options) : "aus " + FromStateList) + $" → {{{Variable}}}";
        public override bool Cancellable => false;
        ChoiceRequest _req;

        public override void Begin(InteractionContext ctx)
        {
            var options = new List<string>(Options);
            if (!string.IsNullOrEmpty(FromStateList))
            {
                var st = ctx.StateOf(StepTarget.Objekt, null, create: false);
                if (st != null) options.AddRange(st.GetList(FromStateList));
            }
            _req = new ChoiceRequest { Prompt = ctx.Resolve(Prompt), Options = options };
            if (options.Count == 0) { _req.Done = true; _req.Cancelled = true; return; }
            if (!ctx.IsPlayer) { _req.Selected = UnityEngine.Random.Range(0, options.Count); _req.Done = true; return; }
            InteractionPrompt.Choice = _req;
        }

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            if (!_req.Done) return StepStatus.Running;
            if (InteractionPrompt.Choice == _req) InteractionPrompt.Choice = null;
            if (_req.Cancelled || _req.Selected < 0) { ctx.FailReason = _req.Options.Count == 0 ? ctx.Resolve(EmptyMessage) : "Abgebrochen."; return StepStatus.Failed; }
            ctx.Vars[Variable] = _req.Options[_req.Selected];
            return StepStatus.Done;
        }

        public override void Cancel(InteractionContext ctx) { if (InteractionPrompt.Choice == _req) InteractionPrompt.Choice = null; }
    }

    // =============================================================================================
    //  ZUSTAND
    // =============================================================================================

    [Serializable]
    public sealed class SetStateStep : InteractionStep
    {
        public StepTarget Target = StepTarget.Objekt;
        public string Child;
        public string Key = "tuer";
        [Tooltip("Neuer Wert – Variablen wie {text} sind erlaubt.")]
        public string Value = "offen";

        public override StepCategory Category => StepCategory.Zustand;
        public override string DisplayName => "Zustand setzen";
        public override string Summary() => $"{Target}{(Target == StepTarget.KindObjekt ? "/" + Child : "")}.{Key} = {Value}";

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            var st = ctx.StateOf(Target, Child, create: true);
            if (st == null) { ctx.FailReason = "Ziel für Zustand fehlt (" + Child + ")."; return StepStatus.Failed; }
            st.Set(Key, ctx.Resolve(Value));
            return StepStatus.Done;
        }
    }

    [Serializable]
    public sealed class ListChangeStep : InteractionStep
    {
        public StepTarget Target = StepTarget.Objekt;
        public string Child;
        public string Key = "inhalt";
        public bool Remove = true;
        public string Item = "{auswahl}";

        public override StepCategory Category => StepCategory.Zustand;
        public override string DisplayName => "Liste ändern";
        public override string Summary() => $"{Key} {(Remove ? "−" : "+")} {Item}";

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            var st = ctx.StateOf(Target, Child, create: true);
            if (st == null) return StepStatus.Done;
            string item = ctx.Resolve(Item);
            if (Remove) st.RemoveFromList(Key, item); else st.AddToList(Key, item);
            return StepStatus.Done;
        }
    }

    [Serializable]
    public sealed class ChangeNeedStep : InteractionStep
    {
        public string NeedId = "hunger";
        public float Amount = 20f;
        public override StepCategory Category => StepCategory.Zustand;
        public override string DisplayName => "Bedürfnis ändern";
        public override string Summary() => $"{NeedId} {(Amount >= 0 ? "+" : "")}{Amount:0}";
        public override StepStatus Tick(InteractionContext ctx, float dt) { ctx.Life?.Add(NeedId, Amount); return StepStatus.Done; }
    }

    // =============================================================================================
    //  ERGEBNIS
    // =============================================================================================

    [Serializable]
    public sealed class GiveItemStep : InteractionStep
    {
        public const string InventoryKey = "inventar";
        public string Item = "{auswahl}";
        public bool Remove;
        public override StepCategory Category => StepCategory.Ergebnis;
        public override string DisplayName => "Gegenstand geben/nehmen";
        public override string Summary() => (Remove ? "nimmt weg: " : "gibt: ") + Item;

        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            var st = ctx.StateOf(StepTarget.Figur, null, create: true);
            if (st == null) return StepStatus.Done;
            if (Remove) st.RemoveFromList(InventoryKey, ctx.Resolve(Item)); else st.AddToList(InventoryKey, ctx.Resolve(Item));
            return StepStatus.Done;
        }
    }

    [Serializable]
    public sealed class MessageStep : InteractionStep
    {
        [TextArea] public string Text = "{figur} nimmt {auswahl}.";
        public float Seconds = 3f;
        [Tooltip("Nur dem Spieler zeigen (nicht bei NPCs).")]
        public bool PlayerOnly = true;
        public override StepCategory Category => StepCategory.Ergebnis;
        public override string DisplayName => "Meldung anzeigen";
        public override string Summary() => Text;
        public override StepStatus Tick(InteractionContext ctx, float dt)
        {
            if (!PlayerOnly || ctx.IsPlayer) Notify.Show(ctx.Resolve(Text), Seconds);
            return StepStatus.Done;
        }
    }

    // =============================================================================================
    //  ABSCHLUSS
    // =============================================================================================

    [Serializable]
    public sealed class EndStep : InteractionStep
    {
        [Tooltip("Bedürfnis-Effekte der Interaktion anwenden (Feld „Effects“).")]
        public bool ApplyEffects = true;
        public override StepCategory Category => StepCategory.Abschluss;
        public override string DisplayName => "Interaktion beenden";
        public override StepStatus Tick(InteractionContext ctx, float dt) => StepStatus.Done;
    }
}
