using System.Collections.Generic;
using PMW.Actors;
using UnityEngine;
using UnityEngine.Events;

namespace PMW.Life
{
    [System.Serializable] public sealed class ActivityEvent : UnityEvent<string> { }

    /// <summary>
    /// Makes any object interactive: lists the activities it offers and the slots where characters perform them.
    /// Used by the player's interaction menu (E) and by the NPC decision system alike.
    /// Add manually (Add Component → SmartObject), via PMW → Leben → Interaktionsobjekt aus Auswahl, or let the
    /// Smart Object Rules attach it at runtime.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SmartObject : MonoBehaviour
    {
        static readonly List<SmartObject> s_All = new List<SmartObject>();
        public static IReadOnlyList<SmartObject> All => s_All;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();

        public string Id;
        public string DisplayName;
        public List<ActivityDefinition> Activities = new List<ActivityDefinition>();
        [Tooltip("Baustein-Interaktionen (PMW → Interaktions-Editor), z. B. Tür öffnen, Etwas aus dem Kühlschrank nehmen.")]
        public List<InteractionDefinition> Interactions = new List<InteractionDefinition>();
        [Tooltip("Wie nah der Spieler sein muss, damit das Objekt im Menü erscheint (m).")]
        public float InteractionRange = 3f;
        [Tooltip("Slot-Anordnung, falls keine SmartObjectSlot-Kinder vorhanden sind.")]
        public SlotLayout AutoLayout = SlotLayout.Front;
        public float AutoFrontDistance = 0.45f;

        public ActivityEvent OnActivityStarted = new ActivityEvent();
        public ActivityEvent OnActivityFinished = new ActivityEvent();

        readonly Dictionary<SmartObjectSlot, string> _reserved = new Dictionary<SmartObjectSlot, string>();
        readonly List<SmartObjectSlot> _slots = new List<SmartObjectSlot>();

        public string Label => string.IsNullOrEmpty(DisplayName) ? name : DisplayName;
        public IReadOnlyList<SmartObjectSlot> Slots { get { EnsureSlots(); return _slots; } }

        void OnEnable()
        {
            if (string.IsNullOrEmpty(Id)) Id = "so_" + name + "_" + s_All.Count;
            if (!s_All.Contains(this)) s_All.Add(this);
        }

        void OnDisable() => s_All.Remove(this);

        public void EnsureSlots()
        {
            _slots.RemoveAll(s => s == null);
            if (_slots.Count > 0) return;
            _slots.AddRange(GetComponentsInChildren<SmartObjectSlot>());
            if (_slots.Count == 0) _slots.AddRange(SmartObjectBuilder.CreateSlots(this, AutoLayout, AutoFrontDistance));
        }

        public bool Offers(ActivityDefinition a) => a != null && Activities.Contains(a);

        public int FreeSlotCount(ActivityDefinition a)
        {
            int n = 0;
            foreach (var s in Slots) if (s.Supports(a) && !_reserved.ContainsKey(s)) n++;
            return n;
        }

        /// <summary>Reserves the free slot closest to <paramref name="from"/>.</summary>
        public SmartObjectSlot Reserve(Actor actor, ActivityDefinition a, Vector3 from)
        {
            SmartObjectSlot best = null;
            float bestD = float.MaxValue;
            foreach (var s in Slots)
            {
                if (!s.Supports(a)) continue;
                if (_reserved.TryGetValue(s, out var owner) && owner != actor.Id && ActorRegistry.Get(owner) != null) continue;
                float d = (s.ApproachPosition - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = s; }
            }
            if (best != null) { _reserved[best] = actor.Id; UpdateOccupiedState(); }
            return best;
        }

        public void Release(Actor actor)
        {
            var remove = new List<SmartObjectSlot>();
            foreach (var kv in _reserved) if (actor == null || kv.Value == actor.Id) remove.Add(kv.Key);
            foreach (var s in remove) _reserved.Remove(s);
            if (remove.Count > 0) UpdateOccupiedState();
        }

        /// <summary>Mirrors occupancy into the object state "besetzt" (ja/nein) if the object has an ObjectState.</summary>
        void UpdateOccupiedState()
        {
            var st = GetComponent<PMW.World.ObjectState>();
            if (st != null) st.Set("besetzt", _reserved.Count > 0 ? "ja" : "nein");
        }

        public bool IsUsedBy(Actor actor)
        {
            foreach (var kv in _reserved) if (kv.Value == actor.Id) return true;
            return false;
        }

        public void NotifyBegin(Actor actor, ActivityDefinition a)
        {
            foreach (var b in GetComponents<IInteractionBehaviour>()) b.OnActivityBegin(actor, a);
            OnActivityStarted?.Invoke(a.Id);
        }

        public void NotifyEnd(Actor actor, ActivityDefinition a)
        {
            foreach (var b in GetComponents<IInteractionBehaviour>()) b.OnActivityEnd(actor, a);
            OnActivityFinished?.Invoke(a.Id);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, InteractionRange);
        }
    }
}
