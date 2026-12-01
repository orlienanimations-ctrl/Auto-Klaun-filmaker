using System;
using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using UnityEngine;

namespace PMW.Gameplay
{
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
}
