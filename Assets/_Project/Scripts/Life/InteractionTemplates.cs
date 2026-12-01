using System.Collections.Generic;
using PMW.Actors;
using PMW.World;
using UnityEngine;

namespace PMW.Life
{
    /// <summary>
    /// Ready-made building-block interactions (the examples from the specification) and helpers that equip an object
    /// so the template works immediately (states, visuals, pen/note children). The editor saves these as assets in
    /// Data/Interactions, where they can be changed in the Interaktions-Editor.
    /// </summary>
    public static class InteractionTemplates
    {
        public const string DoorKey = "tuer";

        static InteractionDefinition New(string id, string label, string category, params InteractionStep[] steps)
        {
            var d = ScriptableObject.CreateInstance<InteractionDefinition>();
            d.name = "Interaction_" + id;
            d.Id = id;
            d.MenuLabel = label;
            d.Category = category;
            d.Steps = new List<InteractionStep>(steps);
            return d;
        }

        static RequireStateStep Require(string key, CompareOp op, string value, string msg) =>
            new RequireStateStep { Key = key, Op = op, Value = value, FailMessage = msg };

        public static List<InteractionDefinition> CreateAll()
        {
            var list = new List<InteractionDefinition>();
            list.AddRange(CreateDoorSet());
            list.Add(CreateFridgeTake());
            list.Add(CreateWriteNote());
            list.Add(CreatePetAnimal());
            return list;
        }

        // ---- Türen -----------------------------------------------------------------------------

        public static List<InteractionDefinition> CreateDoorSet()
        {
            var open = New("door_open", "Tür öffnen", "Türen",
                Require(DoorKey, CompareOp.Ungleich, "offen", "Die Tür ist schon offen."),
                Require(DoorKey, CompareOp.Ungleich, "abgeschlossen", "Die Tür ist abgeschlossen."),
                new WalkToSlotStep { AlignToSlot = false },
                new PlayAnimationStep { Animation = ActivityAnim.Use, Seconds = 0.6f },
                new SetStateStep { Key = DoorKey, Value = "offen" },
                new StopAnimationStep());
            open.AllowNPC = false;
            var close = New("door_close", "Tür schließen", "Türen",
                Require(DoorKey, CompareOp.Gleich, "offen", "Die Tür ist schon zu."),
                new WalkToSlotStep { AlignToSlot = false },
                new PlayAnimationStep { Animation = ActivityAnim.Use, Seconds = 0.6f },
                new SetStateStep { Key = DoorKey, Value = "geschlossen" },
                new StopAnimationStep());
            var lockDoor = New("door_lock", "Tür abschließen", "Türen",
                Require(DoorKey, CompareOp.Gleich, "geschlossen", "Erst die Tür schließen."),
                new WalkToSlotStep { AlignToSlot = false },
                new PlayAnimationStep { Animation = ActivityAnim.Use, Seconds = 1.2f },
                new SetStateStep { Key = DoorKey, Value = "abgeschlossen" },
                new StopAnimationStep(),
                new MessageStep { Text = "Abgeschlossen.", Seconds = 2f });
            var unlockDoor = New("door_unlock", "Tür aufschließen", "Türen",
                Require(DoorKey, CompareOp.Gleich, "abgeschlossen", "Die Tür ist nicht abgeschlossen."),
                new WalkToSlotStep { AlignToSlot = false },
                new PlayAnimationStep { Animation = ActivityAnim.Use, Seconds = 1.2f },
                new SetStateStep { Key = DoorKey, Value = "geschlossen" },
                new StopAnimationStep(),
                new MessageStep { Text = "Aufgeschlossen.", Seconds = 2f });
            return new List<InteractionDefinition> { open, close, lockDoor, unlockDoor };
        }

        // ---- Kühlschrank ------------------------------------------------------------------------

        public static InteractionDefinition CreateFridgeTake()
        {
            var d = New("fridge_take", "Etwas aus dem Kühlschrank nehmen", "Küche",
                Require("inhalt", CompareOp.NichtLeer, "", "Der Kühlschrank ist leer."),
                new WalkToSlotStep { AlignToSlot = false },
                new PlayAnimationStep { Animation = ActivityAnim.Use, Seconds = 0.5f },
                new SetStateStep { Key = DoorKey, Value = "offen", Note = "Kühlschranktür öffnen" },
                new PlayAnimationStep { Animation = ActivityAnim.Use, Seconds = 1.0f, Note = "hineinschauen" },
                new ChoiceStep { Prompt = "Was nimmst du?", Variable = "auswahl", FromStateList = "inhalt", EmptyMessage = "Der Kühlschrank ist leer." },
                new ListChangeStep { Key = "inhalt", Remove = true, Item = "{auswahl}" },
                new GiveItemStep { Item = "{auswahl}" },
                new SetStateStep { Key = DoorKey, Value = "geschlossen", Note = "Tür schließen" },
                new StopAnimationStep(),
                new MessageStep { Text = "{figur} nimmt: {auswahl}" });
            d.AllowNPC = true;
            d.Effects.Add(new NeedEffect { NeedId = "hunger", Amount = 30f });
            d.Tags.Add("food");
            return d;
        }

        // ---- Stift und Zettel ------------------------------------------------------------------

        public static InteractionDefinition CreateWriteNote()
        {
            var d = New("write_note", "Etwas aufschreiben", "Schreiben",
                new WalkToSlotStep { AlignToSlot = true, Note = "zum Tisch gehen" },
                new PlayAnimationStep { Animation = ActivityAnim.Sit, Seconds = 0.8f, Note = "hinsetzen" },
                new TakeInHandStep { Child = "Stift" },
                new PlayAnimationStep { Animation = ActivityAnim.Use, Seconds = 0f, Note = "Schreibanimation läuft weiter" },
                new TextInputStep { Prompt = "Was schreibst du auf den Zettel?", Variable = "text", MaxLength = 160 },
                new SetStateStep { Target = StepTarget.KindObjekt, Child = "Zettel", Key = "text", Value = "{text}" },
                new PlayAnimationStep { Animation = ActivityAnim.Use, Seconds = 1f },
                new PutDownStep { Child = "Stift" },
                new StepBackStep { Note = "aufstehen" },
                new EndStep());
            d.Tags.Add("fun");
            return d;
        }

        // ---- Tiere ---------------------------------------------------------------------------

        public static InteractionDefinition CreatePetAnimal()
        {
            var d = New("pet_animal", "Streicheln", "Tiere",
                new TurnTowardsStep(),
                new PlayAnimationStep { Animation = ActivityAnim.Use, Seconds = 2.5f, StopAfter = true },
                new ChangeNeedStep { NeedId = "fun", Amount = 10f },
                new ChangeNeedStep { NeedId = "social", Amount = 6f });
            return d;
        }

        // ---- Objekte ausstatten -------------------------------------------------------------------

        public static SmartObject EnsureSmartObject(GameObject go, SlotLayout layout, float front, string label)
        {
            var so = go.GetComponent<SmartObject>();
            if (so == null) so = go.AddComponent<SmartObject>();
            so.AutoLayout = layout;
            so.AutoFrontDistance = front;
            if (string.IsNullOrEmpty(so.DisplayName)) so.DisplayName = label;
            return so;
        }

        static void AddInitial(ObjectState st, string key, string value)
        {
            if (!st.Initial.Exists(e => e.Key == key)) st.Initial.Add(new StateEntry { Key = key, Value = value });
            // At runtime the component is already initialised – apply the start value directly.
            if (string.IsNullOrEmpty(st.Get(key)) && !string.IsNullOrEmpty(value)) st.SetSilently(key, value);
        }

        /// <summary>Door: states + rotation of the door itself (pivot must be on the hinge).</summary>
        public static void SetupDoor(GameObject go, IEnumerable<InteractionDefinition> doorSet, float openAngle = 95f)
        {
            var so = EnsureSmartObject(go, SlotLayout.Front, 0.6f, "Tür");
            foreach (var d in doorSet) if (d != null && !so.Interactions.Contains(d)) so.Interactions.Add(d);
            var st = ObjectState.On(go);
            AddInitial(st, DoorKey, "geschlossen");
            var vis = go.GetComponent<StateVisual>();
            if (vis == null) vis = go.AddComponent<StateVisual>();
            if (!vis.Rules.Exists(r => r.Key == DoorKey))
                vis.Rules.Add(new StateVisualRule { Key = DoorKey, Value = "offen", Mode = StateVisualMode.Rotation, Vector = go.transform.localEulerAngles + new Vector3(0f, openAngle, 0f), Target = go.transform });
        }

        /// <summary>Fridge: content list + door state; a child with "door"/"tuer" in its name swings open.</summary>
        public static void SetupFridge(GameObject go, InteractionDefinition take, string content = "Apfel;Sandwich;Wasser;Joghurt;Saft")
        {
            var so = EnsureSmartObject(go, SlotLayout.Front, 0.5f, "Kühlschrank");
            if (take != null && !so.Interactions.Contains(take)) so.Interactions.Add(take);
            var st = ObjectState.On(go);
            AddInitial(st, DoorKey, "geschlossen");
            AddInitial(st, "inhalt", content);
            Transform door = null;
            foreach (var t in go.GetComponentsInChildren<Transform>())
            {
                var n = t.name.ToLowerInvariant();
                if (t != go.transform && (n.Contains("door") || n.Contains("tuer") || n.Contains("tür"))) { door = t; break; }
            }
            if (door != null)
            {
                var vis = go.GetComponent<StateVisual>();
                if (vis == null) vis = go.AddComponent<StateVisual>();
                if (!vis.Rules.Exists(r => r.Key == DoorKey))
                    vis.Rules.Add(new StateVisualRule { Key = DoorKey, Value = "offen", Mode = StateVisualMode.Rotation, Target = door, Vector = door.localEulerAngles + new Vector3(0f, -100f, 0f) });
            }
        }

        /// <summary>Writing desk: creates "Stift" and "Zettel" (with 3D text) on top of the table if missing.</summary>
        public static void SetupWritingDesk(GameObject go, InteractionDefinition write)
        {
            var so = EnsureSmartObject(go, SlotLayout.Front, 0.45f, "Schreibtisch");
            if (write != null && !so.Interactions.Contains(write)) so.Interactions.Add(write);
            var b = SmartObjectBuilder.LocalBounds(go.transform);
            Vector3 top = go.transform.TransformPoint(new Vector3(b.center.x, b.max.y, b.center.z));

            if (Child(go, "Zettel") == null)
            {
                var note = GameObject.CreatePrimitive(PrimitiveType.Cube);
                note.name = "Zettel";
                Object.DestroyImmediate(note.GetComponent<Collider>());
                note.transform.SetParent(go.transform, true);
                note.transform.position = top + go.transform.forward * 0.1f + Vector3.up * 0.003f;
                note.transform.rotation = go.transform.rotation;
                SetWorldScale(note.transform, new Vector3(0.21f, 0.004f, 0.297f));
                var st = ObjectState.On(note);
                AddInitial(st, "text", "");
                var text = note.AddComponent<StateText>();
                text.LocalPosition = new Vector3(0f, 0.6f, 0f);
            }
            if (Child(go, "Stift") == null)
            {
                var pen = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pen.name = "Stift";
                Object.DestroyImmediate(pen.GetComponent<Collider>());
                pen.transform.SetParent(go.transform, true);
                pen.transform.position = top + go.transform.right * 0.2f + Vector3.up * 0.006f;
                pen.transform.rotation = go.transform.rotation * Quaternion.Euler(0f, 0f, 90f);
                SetWorldScale(pen.transform, new Vector3(0.01f, 0.07f, 0.01f));
                ObjectState.On(pen);
                pen.AddComponent<StateAttach>();
            }
        }

        static Transform Child(GameObject go, string name)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        static void SetWorldScale(Transform t, Vector3 world)
        {
            var p = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(world.x / Mathf.Max(0.0001f, Mathf.Abs(p.x)), world.y / Mathf.Max(0.0001f, Mathf.Abs(p.y)), world.z / Mathf.Max(0.0001f, Mathf.Abs(p.z)));
        }
    }
}
