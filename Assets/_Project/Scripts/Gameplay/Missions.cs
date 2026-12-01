using System;
using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using UnityEngine;

namespace PMW.Gameplay
{
    public enum ObjectiveType
    {
        ReachMarker = 0,   // TargetId = MissionMarker.Id
        Interact = 1,      // TargetId = Interactable.Id
        EnterVehicle = 2,  // TargetId = vehicle definition id (empty = any)
        Emote = 3,         // TargetId = emote number (empty = any)
        RecordTake = 4,    // Value = minimum seconds
        CreateShots = 5,   // Value = minimum shot count
        ExportMovie = 6,
    }

    [Serializable]
    public sealed class Objective
    {
        public string Description = "Ziel";
        public ObjectiveType Type;
        public string TargetId;
        public float Value;
    }

    /// <summary>A mission: ordered objectives that can span game AND film actions (e.g. "drive to X, record it, cut it").</summary>
    [CreateAssetMenu(menuName = "PMW/Mission", fileName = "Mission_New")]
    public sealed class MissionDefinition : ScriptableObject
    {
        public string Id;
        public string Title = "Neue Mission";
        [TextArea] public string Description;
        public List<Objective> Objectives = new List<Objective>();
        [Tooltip("Unlock ids granted on completion (props, characters, vehicles with matching RequiredUnlock).")]
        public List<string> Unlocks = new List<string>();
        [Tooltip("Mission started automatically after this one.")]
        public MissionDefinition Next;
    }

    [Serializable]
    public sealed class GameProgressData
    {
        public string ActiveMissionId;
        public int ObjectiveIndex;
        public List<string> CompletedMissions = new List<string>();
        public List<string> Unlocks = new List<string>();
    }

    /// <summary>Place in the map as a mission target. Menu: PMW > World > Add Mission Marker at Scene View.</summary>
    public sealed class MissionMarker : MonoBehaviour
    {
        public string Id = "marker";
        public float Radius = 4f;
        public bool ShowBeacon = true;
        GameObject _beacon;
        bool _inside;

        public bool Highlighted { get; private set; }

        public void SetHighlighted(bool on)
        {
            Highlighted = on;
            if (on && ShowBeacon && _beacon == null)
            {
                _beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                DestroyImmediate(_beacon.GetComponent<Collider>());
                _beacon.name = "Beacon";
                _beacon.transform.SetParent(transform, false);
                _beacon.transform.localPosition = Vector3.up * 15f;
                _beacon.transform.localScale = new Vector3(Radius * 0.3f, 15f, Radius * 0.3f);
                var r = _beacon.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.sharedMaterial = new Material(r.sharedMaterial) { color = new Color(1f, 0.8f, 0.1f) };
            }
            if (_beacon != null) _beacon.SetActive(on);
        }

        void Update()
        {
            if (!Services.TryGet<PlayerController>(out var pc) || !pc.Active || pc.Controlled == null) { _inside = false; return; }
            bool inside = Vector3.Distance(pc.Controlled.transform.position, transform.position) <= Radius;
            if (inside && !_inside) EventBus.Publish(new MarkerReachedEvent { MarkerId = Id, ActorId = pc.Character.Id });
            _inside = inside;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, Radius);
        }
    }

    /// <summary>Tracks the active mission, listens to game + film events, grants unlocks.</summary>
    public sealed class MissionService : IDisposable
    {
        readonly List<MissionDefinition> _missions;
        readonly SubscriptionBag _subs = new SubscriptionBag();
        public GameProgressData Progress { get; private set; } = new GameProgressData();
        public Func<string> PlayerActorId = () => null;

        public MissionService(List<MissionDefinition> missions)
        {
            _missions = missions ?? new List<MissionDefinition>();
            _subs.Add(EventBus.Subscribe<MarkerReachedEvent>(e => Check(ObjectiveType.ReachMarker, e.MarkerId, 0f, e.ActorId)));
            _subs.Add(EventBus.Subscribe<ActorActionEvent>(OnAction));
            _subs.Add(EventBus.Subscribe<TakeRecordedEvent>(e => Check(ObjectiveType.RecordTake, null, e.Duration, null)));
            _subs.Add(EventBus.Subscribe<ShotsChangedEvent>(e => Check(ObjectiveType.CreateShots, null, e.ShotCount, null)));
            _subs.Add(EventBus.Subscribe<ExportFinishedEvent>(e => { if (e.Success) Check(ObjectiveType.ExportMovie, null, 0f, null); }));
        }

        public void Dispose() => _subs.Dispose();

        public IReadOnlyList<MissionDefinition> Missions => _missions;
        public MissionDefinition Active => Find(Progress.ActiveMissionId);
        public Objective ActiveObjective
        {
            get
            {
                var m = Active;
                return m != null && Progress.ObjectiveIndex < m.Objectives.Count ? m.Objectives[Progress.ObjectiveIndex] : null;
            }
        }

        public MissionDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var m in _missions) if (m != null && m.Id == id) return m;
            return null;
        }

        public bool IsUnlocked(string unlockId) => string.IsNullOrEmpty(unlockId) || Progress.Unlocks.Contains(unlockId);
        public bool IsCompleted(string missionId) => Progress.CompletedMissions.Contains(missionId);

        public void SetProgress(GameProgressData data)
        {
            Progress = data ?? new GameProgressData();
            if (Active == null && _missions.Count > 0 && Progress.CompletedMissions.Count == 0 && _missions[0] != null)
                Start(_missions[0]);
            RefreshMarkers();
        }

        public void Start(MissionDefinition m)
        {
            if (m == null) return;
            Progress.ActiveMissionId = m.Id;
            Progress.ObjectiveIndex = 0;
            EventBus.Publish(new MissionStartedEvent { MissionId = m.Id });
            Notify.Show("Neue Mission: " + m.Title, 4f);
            RefreshMarkers();
        }

        void OnAction(ActorActionEvent e)
        {
            string player = PlayerActorId();
            if (!string.IsNullOrEmpty(player) && e.ActorId != player) return;
            switch (e.Action)
            {
                case ActorActions.Interact: Check(ObjectiveType.Interact, e.Payload, 0f, e.ActorId); break;
                case ActorActions.Emote: Check(ObjectiveType.Emote, e.Payload, 0f, e.ActorId); break;
                case ActorActions.EnterVehicle:
                    var v = ActorRegistry.Get(e.Payload);
                    Check(ObjectiveType.EnterVehicle, v != null ? v.DefinitionId : e.Payload, 0f, e.ActorId);
                    break;
            }
        }

        void Check(ObjectiveType type, string id, float value, string actorId)
        {
            var obj = ActiveObjective;
            if (obj == null || obj.Type != type) return;
            if (type == ObjectiveType.ReachMarker)
            {
                string player = PlayerActorId();
                if (!string.IsNullOrEmpty(player) && actorId != player) return;
            }
            bool idOk = string.IsNullOrEmpty(obj.TargetId) || obj.TargetId == id;
            bool valueOk = (type != ObjectiveType.RecordTake && type != ObjectiveType.CreateShots) || value >= obj.Value;
            if (!idOk || !valueOk) return;
            Advance();
        }

        void Advance()
        {
            var m = Active;
            if (m == null) return;
            Progress.ObjectiveIndex++;
            if (Progress.ObjectiveIndex < m.Objectives.Count)
            {
                Notify.Show("Ziel erreicht! Nächstes: " + m.Objectives[Progress.ObjectiveIndex].Description, 4f);
                RefreshMarkers();
                return;
            }
            if (!Progress.CompletedMissions.Contains(m.Id)) Progress.CompletedMissions.Add(m.Id);
            foreach (var u in m.Unlocks)
                if (!string.IsNullOrEmpty(u) && !Progress.Unlocks.Contains(u))
                {
                    Progress.Unlocks.Add(u);
                    EventBus.Publish(new UnlockedEvent { UnlockId = u });
                }
            Progress.ActiveMissionId = null;
            Progress.ObjectiveIndex = 0;
            EventBus.Publish(new MissionCompletedEvent { MissionId = m.Id });
            Notify.Show("Mission abgeschlossen: " + m.Title + (m.Unlocks.Count > 0 ? " – Neues freigeschaltet!" : ""), 5f);
            if (m.Next != null) Start(m.Next);
            else RefreshMarkers();
        }

        void RefreshMarkers()
        {
            var obj = ActiveObjective;
            foreach (var mk in PMW.World.WorldRoot.FindAll<MissionMarker>())
                mk.SetHighlighted(obj != null && obj.Type == ObjectiveType.ReachMarker && obj.TargetId == mk.Id);
        }
    }

    /// <summary>Spawns AI extras (NPCs) on the NavMesh around a point.</summary>
    public static class ExtrasSpawner
    {
        public static List<Actor> Spawn(IList<CharacterDefinition> pool, int count, Vector3 center, float radius)
        {
            var list = new List<Actor>();
            if (pool == null || pool.Count == 0 || count <= 0) return list;
            for (int i = 0; i < count; i++)
            {
                if (!PMW.World.NavArea.RandomPoint(center, radius, out var p))
                {
                    PMWLog.Warn("Keine NavMesh gefunden – Statisten benötigen eine gebackene Nav Area.");
                    break;
                }
                var def = pool[UnityEngine.Random.Range(0, pool.Count)];
                if (def == null) continue;
                var a = ActorFactory.SpawnCharacter(def, "extra", p, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
                if (a == null) continue;
                a.DisplayName = "Statist " + (i + 1);
                a.SetDriver(new AIWanderDriver(p, radius * 0.5f));
                list.Add(a);
            }
            return list;
        }
    }
}
