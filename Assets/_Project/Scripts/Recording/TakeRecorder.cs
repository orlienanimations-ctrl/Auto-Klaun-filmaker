using System;
using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using PMW.World;
using UnityEngine;

namespace PMW.Recording
{
    /// <summary>
    /// Samples actors at a fixed rate into a <see cref="Take"/>. Sampling happens in LateUpdate, after
    /// movement and animation of the frame, so poses are final.
    /// </summary>
    [DefaultExecutionOrder(900)]
    public sealed class TakeRecorder : MonoBehaviour
    {
        public float SampleRate = 30f;
        [Tooltip("Hard limit to protect against forgotten recordings.")]
        public float MaxSeconds = 600f;

        public bool IsRecording { get; private set; }
        public float Elapsed { get; private set; }
        public Take Current { get; private set; }

        Func<Actor, bool> _filter;
        readonly Dictionary<string, ActorTrack> _tracks = new Dictionary<string, ActorTrack>();
        float _nextSample;
        IDisposable _actionSub, _stateSub;

        void Awake() => Services.Register(this);
        void OnDestroy() { Services.Unregister(this); _actionSub?.Dispose(); _stateSub?.Dispose(); }

        /// <param name="filter">Which actors to record. Null = every recordable actor.</param>
        public void StartRecording(string takeName, Func<Actor, bool> filter = null, bool layered = false)
        {
            if (IsRecording) StopRecording();
            _filter = filter;
            _tracks.Clear();
            Current = new Take
            {
                Id = PMWId.New("take"),
                Name = string.IsNullOrEmpty(takeName) ? "Take" : takeName,
                CreatedUtc = TakeSerializer.NowUtc(),
                SampleRate = SampleRate
            };
            Elapsed = 0f;
            _nextSample = 0f;
            IsRecording = true;
            _actionSub = EventBus.Subscribe<ActorActionEvent>(OnActorAction);
            _stateSub = EventBus.Subscribe<ObjectStateChangedEvent>(OnStateChanged);
            // Starting point of every object state, so playback/scrubbing restores the world exactly.
            foreach (var st in ObjectState.All)
                if (st != null)
                    foreach (var kv in st.Values)
                        Current.Events.Add(new TakeEvent { Time = 0f, ActorId = st.Id, Action = ActorActions.State, Payload = kv.Key + "=" + kv.Value });
            SampleAll(0f);
            EventBus.Publish(new RecordingStartedEvent { Layered = layered });
        }

        /// <summary>Stops and returns the finished take (null if nothing was recorded).</summary>
        public Take StopRecording()
        {
            if (!IsRecording) return null;
            SampleAll(Elapsed);
            IsRecording = false;
            _actionSub?.Dispose();
            _actionSub = null;
            _stateSub?.Dispose();
            _stateSub = null;

            var take = Current;
            Current = null;
            take.Tracks.RemoveAll(t => t.Frames.Count < 2);
            if (take.Tracks.Count == 0) { PMWLog.Warn("Recording contained no actors."); return null; }
            EventBus.Publish(new TakeRecordedEvent { TakeId = take.Id, Duration = take.Duration, ActorCount = take.Tracks.Count });
            return take;
        }

        public void Cancel()
        {
            IsRecording = false;
            _actionSub?.Dispose();
            _actionSub = null;
            _stateSub?.Dispose();
            _stateSub = null;
            Current = null;
        }

        void LateUpdate()
        {
            if (!IsRecording) return;
            Elapsed += Time.deltaTime;
            if (Elapsed >= _nextSample)
            {
                SampleAll(Elapsed);
                float step = 1f / Mathf.Max(1f, SampleRate);
                _nextSample += step;
                if (_nextSample < Elapsed) _nextSample = Elapsed + step; // after hitches
            }
            if (Elapsed >= MaxSeconds)
            {
                Notify.Show("Maximale Aufnahmelänge erreicht – Aufnahme gestoppt.");
                StopRecording();
            }
        }

        bool Accept(Actor a) => a != null && a.Recordable && (_filter == null || _filter(a));

        void SampleAll(float time)
        {
            var all = ActorRegistry.All;
            for (int i = 0; i < all.Count; i++)
            {
                var a = all[i];
                if (!Accept(a)) continue;
                if (!_tracks.TryGetValue(a.Id, out var track))
                {
                    track = new ActorTrack { ActorId = a.Id, DisplayName = a.Label, Kind = a.Kind, DefinitionId = a.DefinitionId };
                    _tracks[a.Id] = track;
                    Current.Tracks.Add(track);
                }
                var f = ActorPoser.Capture(a, time);
                // Skip exact duplicates of the time stamp (e.g. stop right after a sample).
                if (track.Frames.Count > 0 && Mathf.Approximately(track.Frames[track.Frames.Count - 1].Time, time)) continue;
                track.Frames.Add(f);
            }
        }

        void OnStateChanged(ObjectStateChangedEvent e)
        {
            if (!IsRecording) return;
            Current.Events.Add(new TakeEvent { Time = Elapsed, ActorId = e.ObjectId, Action = ActorActions.State, Payload = e.Key + "=" + e.Value });
        }

        void OnActorAction(ActorActionEvent e)
        {
            if (!IsRecording) return;
            var a = ActorRegistry.Get(e.ActorId);
            if (a != null && !Accept(a)) return;
            Current.Events.Add(new TakeEvent { Time = Elapsed, ActorId = e.ActorId, Action = e.Action, Payload = e.Payload });
        }
    }
}
