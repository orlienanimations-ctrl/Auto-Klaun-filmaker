using System.Collections.Generic;
using PMW.Actors;
using PMW.Core;
using PMW.Recording;
using UnityEngine;

namespace PMW.Film
{
    public enum ShotSize { Wide = 0, Medium = 1, Close = 2 }

    /// <summary>
    /// Rule-based automatic editing: creates follow/look-at cameras for the main actors and cuts between them
    /// (dialogue → close-up of the speaker, actions → medium, otherwise alternating wide/medium).
    /// </summary>
    public static class AutoDirector
    {
        public struct Beat
        {
            public float Time;
            public float Duration;
            public string ActorId;
            public ShotSize Size;
            public int Importance; // higher wins when beats overlap
        }

        public struct PlannedShot
        {
            public float Start;
            public float End;
            public string ActorId;
            public ShotSize Size;
        }

        public sealed class Options
        {
            public float MinShot = 1.8f;
            public float MaxShot = 6f;
            public float DefaultShot = 4f;
            public int MaxActors = 3;
        }

        /// <summary>Pure planning step (no scene access) – unit-tested.</summary>
        public static List<PlannedShot> Plan(float duration, IList<Beat> beats, IList<string> actors, Options o)
        {
            var result = new List<PlannedShot>();
            if (duration <= 0f || actors == null || actors.Count == 0) return result;

            var sorted = new List<Beat>(beats ?? new List<Beat>());
            sorted.Sort((a, b) => a.Time.CompareTo(b.Time));

            float t = 0f;
            int alt = 0;
            int bi = 0;
            while (t < duration - 0.01f)
            {
                // Skip beats that are already over.
                while (bi < sorted.Count && sorted[bi].Time + Mathf.Max(o.MinShot, sorted[bi].Duration) <= t) bi++;

                PlannedShot shot;
                if (bi < sorted.Count && sorted[bi].Time <= t + 0.01f)
                {
                    var b = sorted[bi];
                    float end = Mathf.Max(b.Time + b.Duration, t + o.MinShot);
                    end = Mathf.Min(end, t + o.MaxShot);
                    shot = new PlannedShot { Start = t, End = end, ActorId = b.ActorId, Size = b.Size };
                    bi++;
                }
                else
                {
                    float next = bi < sorted.Count ? sorted[bi].Time : duration;
                    float len = Mathf.Min(o.DefaultShot, next - t);
                    if (len < o.MinShot) len = Mathf.Min(o.MinShot, duration - t);
                    string actor = actors[(alt / 2) % actors.Count];
                    var size = alt % 2 == 0 ? ShotSize.Wide : ShotSize.Medium;
                    alt++;
                    shot = new PlannedShot { Start = t, End = t + len, ActorId = actor, Size = size };
                }

                shot.End = Mathf.Min(shot.End, duration);
                if (shot.End - shot.Start < 0.01f) break;

                // Merge with previous if identical framing.
                if (result.Count > 0)
                {
                    var prev = result[result.Count - 1];
                    if (prev.ActorId == shot.ActorId && prev.Size == shot.Size && shot.End - prev.Start <= o.MaxShot)
                    {
                        prev.End = shot.End;
                        result[result.Count - 1] = prev;
                        t = shot.End;
                        continue;
                    }
                }
                result.Add(shot);
                t = shot.End;
            }

            // A final sliver shorter than MinShot is absorbed by the previous shot.
            if (result.Count > 1)
            {
                var last = result[result.Count - 1];
                if (last.End - last.Start < o.MinShot)
                {
                    var prev = result[result.Count - 2];
                    prev.End = last.End;
                    result[result.Count - 2] = prev;
                    result.RemoveAt(result.Count - 1);
                }
            }
            return result;
        }

        /// <summary>Generates shots for the whole sequence (replaces existing shots).</summary>
        public static int Direct(SequenceData seq, TakeLibrary lib, FilmCameraService cams, Options o = null)
        {
            o = o ?? new Options();
            float duration = seq.Duration;
            if (duration <= 0f) return 0;

            // 1. Main actors = most movement / presence across all clips.
            var score = new Dictionary<string, float>();
            var beats = new List<Beat>();
            foreach (var clip in seq.Clips)
            {
                if (clip.Muted) continue;
                var take = lib.Get(clip.TakeId);
                if (take == null) continue;
                foreach (var tr in take.Tracks)
                {
                    float s = tr.Kind == ActorKind.Character ? 10f : 5f;
                    for (int i = 1; i < tr.Frames.Count; i++) s += (tr.Frames[i].Position - tr.Frames[i - 1].Position).magnitude;
                    score[tr.ActorId] = (score.TryGetValue(tr.ActorId, out var cur) ? cur : 0f) + s;
                }
                foreach (var e in take.Events)
                {
                    if (e.Action == ActorActions.Emote || e.Action == ActorActions.Interact || e.Action == ActorActions.EnterVehicle)
                        beats.Add(new Beat { Time = clip.Start + e.Time, Duration = 2.5f, ActorId = e.ActorId, Size = ShotSize.Medium, Importance = 1 });
                    else if (e.Action == ActorActions.Speak)
                        beats.Add(new Beat { Time = clip.Start + e.Time, Duration = 3f, ActorId = e.ActorId, Size = ShotSize.Close, Importance = 2 });
                }
            }
            foreach (var cue in seq.Cues)
                if (!string.IsNullOrEmpty(cue.SpeakerActorId))
                    beats.Add(new Beat { Time = cue.Start, Duration = cue.Duration, ActorId = cue.SpeakerActorId, Size = ShotSize.Close, Importance = 2 });

            var actors = new List<string>(score.Keys);
            actors.Sort((a, b) => score[b].CompareTo(score[a]));
            if (actors.Count > o.MaxActors) actors.RemoveRange(o.MaxActors, actors.Count - o.MaxActors);
            beats.RemoveAll(b => !actors.Contains(b.ActorId));
            if (actors.Count == 0) { Notify.Show("Auto-Regie: keine Figuren in der Sequenz."); return 0; }

            // 2. Plan.
            var plan = Plan(duration, beats, actors, o);

            // 3. Cameras + shots.
            seq.Shots.Clear();
            foreach (var p in plan)
            {
                var cam = EnsureAutoCamera(cams, p.ActorId, p.Size);
                if (cam == null) continue;
                var prev = seq.Shots.Count > 0 ? seq.Shots[seq.Shots.Count - 1] : null;
                seq.Shots.Add(new Shot
                {
                    Id = PMWId.New("shot"),
                    CameraId = cam.Id,
                    Start = p.Start,
                    End = p.End,
                    TransitionIn = prev == null ? ShotTransition.Fade : ShotTransition.Cut
                });
            }
            EventBus.Publish(new ShotsChangedEvent { ShotCount = seq.Shots.Count });
            return seq.Shots.Count;
        }

        static FilmCamera EnsureAutoCamera(FilmCameraService cams, string actorId, ShotSize size)
        {
            string id = "auto_" + actorId + "_" + size.ToString().ToLowerInvariant();
            var cam = cams.Find(id);
            var actor = ActorRegistry.Get(actorId);
            if (actor == null) return cam;

            Vector3 fwd = actor.transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);

            Vector3 offset; float focal; float look = actor.Kind == ActorKind.Vehicle ? 0.8f : 1.5f;
            switch (size)
            {
                case ShotSize.Close: offset = fwd * 1.8f + right * 0.5f + Vector3.up * 1.6f; focal = 85f; break;
                case ShotSize.Medium: offset = -fwd * 3.5f + right * 1.2f + Vector3.up * 1.8f; focal = 40f; break;
                default: offset = -fwd * 10f + right * 4f + Vector3.up * 5f; focal = 24f; break;
            }
            if (actor.Kind == ActorKind.Vehicle) offset *= 1.8f;

            if (cam == null)
            {
                var pose = new CameraPose(actor.transform.position + offset, Quaternion.LookRotation(-offset), FilmCamera.FocalToFov(focal));
                cam = cams.Create(pose, focal, $"Auto {actor.Label} {SizeName(size)}", id);
            }
            cam.Data.FollowActorId = actorId;
            cam.Data.FollowOffset = offset;
            cam.Data.LookAtActorId = actorId;
            cam.Data.LookHeight = look;
            cam.Data.FocalLength = focal;
            cam.Data.Handheld = size == ShotSize.Close ? 0.4f : 0.15f;
            return cam;
        }

        static string SizeName(ShotSize s) => s == ShotSize.Wide ? "Totale" : s == ShotSize.Medium ? "Halbnah" : "Nah";
    }
}
