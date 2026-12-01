using System;
using System.Collections.Generic;
using PMW.Actors;
using UnityEngine;

namespace PMW.Recording
{
    [Flags]
    public enum FrameFlags : byte
    {
        None = 0,
        Grounded = 1,
        Visible = 2,
        Seated = 4,
    }

    /// <summary>One sample of one actor.</summary>
    [Serializable]
    public struct ActorFrame
    {
        public float Time;
        public Vector3 Position;
        public Quaternion Rotation;
        public int StateHash;        // Animator layer 0 fullPathHash
        public float NormalizedTime; // Animator layer 0 normalizedTime
        public float Speed;          // locomotion speed (characters) / forward speed (vehicles)
        public FrameFlags Flags;

        public bool Has(FrameFlags f) => (Flags & f) == f;
    }

    /// <summary>All samples of one actor inside a take.</summary>
    [Serializable]
    public sealed class ActorTrack
    {
        public string ActorId;
        public string DisplayName;
        public ActorKind Kind;
        public string DefinitionId;
        public List<ActorFrame> Frames = new List<ActorFrame>();

        public float StartTime => Frames.Count > 0 ? Frames[0].Time : 0f;
        public float EndTime => Frames.Count > 0 ? Frames[Frames.Count - 1].Time : 0f;

        /// <summary>Interpolated frame at time t (clamped to the track range).</summary>
        public ActorFrame Sample(float t)
        {
            int n = Frames.Count;
            if (n == 0) return default;
            if (t <= Frames[0].Time) return Frames[0];
            if (t >= Frames[n - 1].Time) return Frames[n - 1];

            // Binary search for the last frame with Time <= t.
            int lo = 0, hi = n - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (Frames[mid].Time <= t) lo = mid; else hi = mid;
            }
            var a = Frames[lo];
            var b = Frames[hi];
            float span = b.Time - a.Time;
            float k = span > 1e-6f ? (t - a.Time) / span : 0f;

            var r = a;
            r.Time = t;
            r.Position = Vector3.Lerp(a.Position, b.Position, k);
            r.Rotation = Quaternion.Slerp(a.Rotation, b.Rotation, k);
            r.Speed = Mathf.Lerp(a.Speed, b.Speed, k);
            if (a.StateHash == b.StateHash)
                r.NormalizedTime = Mathf.Lerp(a.NormalizedTime, b.NormalizedTime, k);
            else if (k > 0.5f)
            {
                r.StateHash = b.StateHash;
                r.NormalizedTime = b.NormalizedTime;
            }
            return r;
        }
    }

    [Serializable]
    public struct TakeEvent
    {
        public float Time;
        public string ActorId;
        public string Action;
        public string Payload;
    }

    /// <summary>A recording: tracks for several actors + discrete events. Stored as binary .take file.</summary>
    public sealed class Take
    {
        public string Id;
        public string Name;
        public string CreatedUtc;
        public float SampleRate = 30f;
        public List<ActorTrack> Tracks = new List<ActorTrack>();
        public List<TakeEvent> Events = new List<TakeEvent>();

        public float Duration
        {
            get
            {
                float d = 0f;
                foreach (var tr in Tracks) d = Mathf.Max(d, tr.EndTime);
                foreach (var e in Events) d = Mathf.Max(d, e.Time);
                return d;
            }
        }

        public ActorTrack FindTrack(string actorId)
        {
            foreach (var t in Tracks) if (t.ActorId == actorId) return t;
            return null;
        }

        public bool HasActor(string actorId) => FindTrack(actorId) != null;

        /// <summary>Object states at local time t (latest "state" event per object+key with time ≤ t).</summary>
        public Dictionary<(string obj, string key), string> StatesAt(float t)
        {
            var result = new Dictionary<(string, string), string>();
            foreach (var e in Events)
            {
                if (e.Action != PMW.Core.ActorActions.State || e.Time > t + 1e-4f || string.IsNullOrEmpty(e.Payload)) continue;
                int i = e.Payload.IndexOf('=');
                if (i <= 0) continue;
                result[(e.ActorId, e.Payload.Substring(0, i))] = e.Payload.Substring(i + 1); // events are in time order
            }
            return result;
        }
    }
}
