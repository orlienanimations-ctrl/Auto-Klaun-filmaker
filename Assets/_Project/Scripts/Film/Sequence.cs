using System;
using System.Collections.Generic;
using UnityEngine;

namespace PMW.Film
{
    public enum ShotTransition { Cut = 0, Fade = 1 }

    /// <summary>A take placed on the timeline.</summary>
    [Serializable]
    public sealed class TakeClip
    {
        public string Id;
        public string TakeId;
        public string Label;
        public float Start;
        public float Duration;   // cached take duration
        public bool Muted;

        public float End => Start + Duration;
    }

    /// <summary>"Camera X is on air from Start to End".</summary>
    [Serializable]
    public sealed class Shot
    {
        public string Id;
        public string CameraId;
        public float Start;
        public float End;
        public bool Dolly;
        public ShotTransition TransitionIn = ShotTransition.Cut;

        public float Duration => Mathf.Max(0f, End - Start);
    }

    /// <summary>A sound/dialogue line/music placed on the timeline.</summary>
    [Serializable]
    public sealed class AudioCue
    {
        public string Id;
        public string ClipId;
        public float Start;
        public float Duration;    // cached clip length
        [Range(0f, 1f)] public float Volume = 1f;
        public string SpeakerActorId; // dialogue: who speaks (used by auto-direction)

        public float End => Start + Duration;
    }

    /// <summary>The edited film: takes + camera cuts + audio. Serialized inside the production JSON.</summary>
    [Serializable]
    public sealed class SequenceData
    {
        public List<TakeClip> Clips = new List<TakeClip>();
        public List<Shot> Shots = new List<Shot>();
        public List<AudioCue> Cues = new List<AudioCue>();
        public float FadeSeconds = 0.6f;
        public bool FadeOutAtEnd = true;

        public float Duration
        {
            get
            {
                float d = 0f;
                foreach (var c in Clips) if (!c.Muted) d = Mathf.Max(d, c.End);
                foreach (var s in Shots) d = Mathf.Max(d, s.End);
                foreach (var a in Cues) d = Mathf.Max(d, a.End);
                return d;
            }
        }

        /// <summary>Shot on air at time t. Overlaps: the one that started last wins.</summary>
        public Shot ShotAt(float t)
        {
            Shot best = null;
            foreach (var s in Shots)
                if (t >= s.Start && t < s.End && (best == null || s.Start >= best.Start)) best = s;
            return best;
        }

        /// <summary>Fade-to-black amount (0 = picture, 1 = black).</summary>
        public float FadeAlpha(float t)
        {
            float alpha = 0f;
            var s = ShotAt(t);
            if (s != null && s.TransitionIn == ShotTransition.Fade && FadeSeconds > 0f)
                alpha = Mathf.Max(alpha, 1f - Mathf.Clamp01((t - s.Start) / FadeSeconds));
            if (FadeOutAtEnd && FadeSeconds > 0f)
            {
                float d = Duration;
                if (d > 0f) alpha = Mathf.Max(alpha, Mathf.Clamp01((t - (d - FadeSeconds)) / FadeSeconds));
            }
            return alpha;
        }

        public void SortShots() => Shots.Sort((a, b) => a.Start.CompareTo(b.Start));

        /// <summary>Inserts a cut at time t: the shot on air is split, the new camera takes over until the next shot.</summary>
        public Shot InsertCut(float t, string cameraId, bool dolly = false)
        {
            SortShots();
            var current = ShotAt(t);
            float end;
            if (current != null)
            {
                end = current.End;
                if (t - current.Start < 0.05f) { current.CameraId = cameraId; current.Dolly = dolly; return current; }
                current.End = t;
            }
            else
            {
                end = Duration;
                foreach (var s in Shots) if (s.Start > t) { end = s.Start; break; }
                if (end <= t + 0.05f) end = t + 3f;
            }
            var shot = new Shot { Id = PMW.Core.PMWId.New("shot"), CameraId = cameraId, Start = t, End = end, Dolly = dolly };
            Shots.Add(shot);
            SortShots();
            return shot;
        }

        public void RemoveShot(Shot s)
        {
            if (s == null) return;
            SortShots();
            int i = Shots.IndexOf(s);
            if (i < 0) return;
            // The previous shot fills the gap.
            if (i > 0 && Mathf.Approximately(Shots[i - 1].End, s.Start)) Shots[i - 1].End = s.End;
            Shots.RemoveAt(i);
        }
    }
}
