using System.Collections.Generic;
using PMW.Actors;
using UnityEngine;

namespace PMW.Life
{
    /// <summary>
    /// Needs and personal settings of one character. Added automatically to every character by the LifeSystem;
    /// values are visible (and editable) in the Inspector while playing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterLife : MonoBehaviour
    {
        [System.Serializable]
        public sealed class NeedState
        {
            public string Id;
            [Range(0f, 100f)] public float Value = 80f;
            [Tooltip("Persönliche Gewichtung (1 = normal).")]
            [Range(0.2f, 2f)] public float Personality = 1f;
        }

        [Tooltip("Persönlicher Tagesablauf (leer = Standard aus LifeSettings).")]
        public DailyRoutine Routine;
        [Tooltip("Zuhause (Standard: Spawn-Position). Wichtig für „in der Nähe bleiben“-Blöcke des Tagesablaufs.")]
        public Vector3 Home;
        public List<NeedState> Needs = new List<NeedState>();

        public Actor Actor { get; private set; }
        public string CurrentActivity { get; internal set; }
        public string CurrentTarget { get; internal set; }
        LifeSettings _settings;

        public void Init(LifeSettings settings, Actor actor, IList<string> onlyNeeds = null)
        {
            _settings = settings;
            Actor = actor;
            Home = actor.transform.position;
            // Deterministic per actor id, so the same character always gets the same personality.
            var rng = new System.Random(actor.Id.GetHashCode());
            foreach (var n in settings.Needs)
            {
                if (n == null || Find(n.Id) != null) continue;
                if (onlyNeeds != null && onlyNeeds.Count > 0 && !onlyNeeds.Contains(n.Id)) continue;
                Needs.Add(new NeedState
                {
                    Id = n.Id,
                    Value = Mathf.Lerp(n.StartRange.x, n.StartRange.y, (float)rng.NextDouble()),
                    Personality = Mathf.Lerp(0.75f, 1.3f, (float)rng.NextDouble())
                });
            }
        }

        public NeedState Find(string id)
        {
            foreach (var n in Needs) if (n.Id == id) return n;
            return null;
        }

        public float Get(string id) => Find(id)?.Value ?? 100f;

        public void Add(string id, float delta)
        {
            var n = Find(id);
            if (n != null) n.Value = Mathf.Clamp(n.Value + delta, 0f, 100f);
        }

        public void Set(string id, float value)
        {
            var n = Find(id);
            if (n != null) n.Value = Mathf.Clamp(value, 0f, 100f);
        }

        /// <summary>Lowers all needs according to their decay rates.</summary>
        public void Decay(float gameHours)
        {
            if (_settings == null || gameHours <= 0f) return;
            foreach (var def in _settings.Needs)
            {
                if (def == null) continue;
                var n = Find(def.Id);
                if (n != null) n.Value = Mathf.Clamp(n.Value - def.DecayPerHour * gameHours, 0f, 100f);
            }
        }

        /// <summary>The most urgent need (for HUD / debugging).</summary>
        public NeedDefinition MostUrgent(out float value)
        {
            value = 100f;
            NeedDefinition best = null;
            float bestU = -1f;
            if (_settings == null) return null;
            foreach (var def in _settings.Needs)
            {
                if (def == null) continue;
                float v = Get(def.Id);
                float u = def.UrgencyOf(v) * def.Weight;
                if (u > bestU) { bestU = u; best = def; value = v; }
            }
            return best;
        }

        public List<float> Snapshot()
        {
            var l = new List<float>();
            foreach (var n in Needs) l.Add(n.Value);
            return l;
        }
    }
}
