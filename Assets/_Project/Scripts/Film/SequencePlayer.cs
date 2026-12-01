using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using PMW.Media;
using PMW.Recording;
using PMW.World;
using UnityEngine;

namespace PMW.Film
{
    /// <summary>
    /// Evaluates the sequence at a time: poses all actors from their takes, picks the camera on air,
    /// previews audio while playing. Same code path for preview, layered recording and export.
    /// </summary>
    [DefaultExecutionOrder(800)]
    public sealed class SequencePlayer : MonoBehaviour, ICameraPoseSource
    {
        public SequenceData Data = new SequenceData();
        public TakeLibrary Library;
        public FilmCameraService Cameras;

        public float Time { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool Loop;
        /// <summary>When true, the camera on air drives the main camera (playback, "view through shot").</summary>
        public bool CameraOnAir;
        public bool AudioPreview = true;

        /// <summary>Actors excluded from posing (e.g. the actor the player controls during layered recording).</summary>
        public readonly HashSet<string> ExcludedActors = new HashSet<string>();

        public event System.Action<float> TimeChanged;
        public event System.Action Finished;

        public float Duration => Data != null ? Data.Duration : 0f;
        public float FadeAlpha => Data != null ? Data.FadeAlpha(Time) : 0f;

        readonly HashSet<string> _startedCues = new HashSet<string>();
        readonly Dictionary<string, Selection> _selection = new Dictionary<string, Selection>();

        struct Selection { public int Priority; public float Key; public ActorTrack Track; public float Local; }

        void Awake()
        {
            Services.Register(this);
            CameraRig.Register(this);
        }

        void OnDestroy()
        {
            Services.Unregister(this);
            CameraRig.Unregister(this);
        }

        // ---- Transport ------------------------------------------------------------------------

        public void Play()
        {
            if (Duration <= 0f) return;
            if (Time >= Duration - 0.01f) Time = 0f;
            IsPlaying = true;
            _startedCues.Clear();
            StartOverlappingCues();
        }

        public void Pause()
        {
            IsPlaying = false;
            StopAudio();
        }

        public void TogglePlay() { if (IsPlaying) Pause(); else Play(); }

        public void Seek(float t)
        {
            Time = Mathf.Clamp(t, 0f, Mathf.Max(0f, Duration));
            Evaluate(Time);
            if (IsPlaying) { StopAudio(); _startedCues.Clear(); StartOverlappingCues(); }
            TimeChanged?.Invoke(Time);
        }

        void Update()
        {
            if (!IsPlaying) return;
            Time += UnityEngine.Time.deltaTime;
            float d = Duration;
            if (Time >= d)
            {
                if (Loop && d > 0f) { Time = 0f; _startedCues.Clear(); StopAudio(); }
                else { Time = d; IsPlaying = false; Evaluate(Time); StopAudio(); TimeChanged?.Invoke(Time); Finished?.Invoke(); return; }
            }
            Evaluate(Time);
            if (AudioPreview) TriggerCues();
            TimeChanged?.Invoke(Time);
        }

        // ---- Evaluation ---------------------------------------------------------------------

        /// <summary>Poses every actor that appears in the sequence for time t.</summary>
        public void Evaluate(float t)
        {
            if (Data == null || Library == null) return;
            _selection.Clear();

            for (int ci = 0; ci < Data.Clips.Count; ci++)
            {
                var clip = Data.Clips[ci];
                if (clip.Muted) continue;
                var take = Library.Get(clip.TakeId);
                if (take == null) continue;
                float local = t - clip.Start;
                float dur = take.Duration;

                foreach (var tr in take.Tracks)
                {
                    if (ExcludedActors.Contains(tr.ActorId)) continue;
                    // Priority: 3 = clip covers t (later clips win), 2 = clip ended (latest end wins),
                    //           1 = clip upcoming (earliest start wins).
                    int prio; float key;
                    if (local >= 0f && local <= dur) { prio = 3; key = ci; }
                    else if (local > dur) { prio = 2; key = clip.Start + dur; }
                    else { prio = 1; key = -clip.Start; }

                    if (_selection.TryGetValue(tr.ActorId, out var cur) && (cur.Priority > prio || (cur.Priority == prio && cur.Key > key)))
                        continue;
                    _selection[tr.ActorId] = new Selection { Priority = prio, Key = key, Track = tr, Local = Mathf.Clamp(local, 0f, dur) };
                }
            }

            // Object states (doors, fridge, notes, held objects …): later clips override earlier ones.
            for (int ci = 0; ci < Data.Clips.Count; ci++)
            {
                var clip = Data.Clips[ci];
                if (clip.Muted || t < clip.Start) continue;
                var take = Library.Get(clip.TakeId);
                if (take == null) continue;
                foreach (var kv in take.StatesAt(t - clip.Start))
                {
                    var st = ObjectState.Find(kv.Key.obj);
                    if (st != null) st.SetSilently(kv.Key.key, kv.Value, instant: true);
                }
            }

            foreach (var kv in _selection)
            {
                var actor = ActorRegistry.Get(kv.Key);
                if (actor == null) continue;
                if (!(actor.Driver is IPosingDriver)) actor.SetDriver(PlaybackDriver.Instance);
                var f = kv.Value.Track.Sample(kv.Value.Local);
                ActorPoser.Apply(actor, f);
            }
        }

        /// <summary>Ids of all actors that appear in any (unmuted) clip.</summary>
        public HashSet<string> ActorsInSequence()
        {
            var set = new HashSet<string>();
            if (Data == null || Library == null) return set;
            foreach (var c in Data.Clips)
            {
                if (c.Muted) continue;
                var take = Library.Get(c.TakeId);
                if (take == null) continue;
                foreach (var tr in take.Tracks) set.Add(tr.ActorId);
            }
            return set;
        }

        public void EnsureActorsExist()
        {
            if (Data == null || Library == null) return;
            foreach (var c in Data.Clips) TakeLibrary.EnsureActorsExist(Library.Get(c.TakeId));
        }

        public TakeClip AddTake(Take take, float start)
        {
            var clip = new TakeClip
            {
                Id = PMWId.New("clip"),
                TakeId = take.Id,
                Label = take.Name,
                Start = Mathf.Max(0f, start),
                Duration = take.Duration
            };
            Data.Clips.Add(clip);
            return clip;
        }

        // ---- Camera on air (ICameraPoseSource) ------------------------------------------------

        public int Priority => 60;
        public bool IsActive => CameraOnAir && Data != null && Cameras != null && Data.ShotAt(Time) != null;
        public bool CutOnActivate => true;

        public bool TryGetPose(float dt, out CameraPose pose) => TryGetShotPose(Time, out pose);

        public bool TryGetShotPose(float t, out CameraPose pose)
        {
            pose = default;
            var shot = Data?.ShotAt(t);
            if (shot == null || Cameras == null) return false;
            var cam = Cameras.Find(shot.CameraId);
            if (cam == null) return false;
            float progress = shot.Duration > 0f ? (t - shot.Start) / shot.Duration : 0f;
            pose = cam.Evaluate(progress, t, shot.Dolly);
            return true;
        }

        public FilmCamera CameraOnAirAt(float t)
        {
            var shot = Data?.ShotAt(t);
            return shot != null && Cameras != null ? Cameras.Find(shot.CameraId) : null;
        }

        // ---- Audio preview ------------------------------------------------------------------

        void StartOverlappingCues()
        {
            if (!AudioPreview || !Services.TryGet<AudioService>(out var audio)) return;
            foreach (var c in Data.Cues)
                if (Time >= c.Start && Time < c.End)
                {
                    audio.PlayCue(c.ClipId, Time - c.Start, c.Volume);
                    _startedCues.Add(c.Id);
                }
        }

        void TriggerCues()
        {
            if (!Services.TryGet<AudioService>(out var audio)) return;
            foreach (var c in Data.Cues)
            {
                if (_startedCues.Contains(c.Id)) continue;
                if (Time >= c.Start && Time < c.End)
                {
                    audio.PlayCue(c.ClipId, Time - c.Start, c.Volume);
                    _startedCues.Add(c.Id);
                }
            }
        }

        void StopAudio()
        {
            if (Services.TryGet<AudioService>(out var audio)) audio.StopAllCues();
        }
    }
}
