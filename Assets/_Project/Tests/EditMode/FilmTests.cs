using System.Collections.Generic;
using NUnit.Framework;
using PMW.Film;

namespace PMW.Tests
{
    public class FilmTests
    {
        static SequenceData Seq()
        {
            var s = new SequenceData { FadeSeconds = 1f, FadeOutAtEnd = true };
            s.Clips.Add(new TakeClip { Id = "c1", TakeId = "t1", Start = 0f, Duration = 10f });
            s.Shots.Add(new Shot { Id = "s1", CameraId = "A", Start = 0f, End = 4f, TransitionIn = ShotTransition.Fade });
            s.Shots.Add(new Shot { Id = "s2", CameraId = "B", Start = 4f, End = 10f });
            return s;
        }

        [Test]
        public void ShotAt_FindsCorrectShot()
        {
            var s = Seq();
            Assert.AreEqual("A", s.ShotAt(0f).CameraId);
            Assert.AreEqual("A", s.ShotAt(3.99f).CameraId);
            Assert.AreEqual("B", s.ShotAt(4f).CameraId);
            Assert.IsNull(s.ShotAt(10f));
        }

        [Test]
        public void InsertCut_SplitsCurrentShot()
        {
            var s = Seq();
            var shot = s.InsertCut(6f, "C");
            Assert.AreEqual(3, s.Shots.Count);
            Assert.AreEqual(6f, s.ShotAt(5.9f).End, 1e-4f);
            Assert.AreEqual("C", s.ShotAt(7f).CameraId);
            Assert.AreEqual(10f, shot.End, 1e-4f);
        }

        [Test]
        public void InsertCut_AtShotStart_ReplacesCamera()
        {
            var s = Seq();
            s.InsertCut(4f, "C");
            Assert.AreEqual(2, s.Shots.Count);
            Assert.AreEqual("C", s.ShotAt(5f).CameraId);
        }

        [Test]
        public void RemoveShot_PreviousShotFillsGap()
        {
            var s = Seq();
            s.RemoveShot(s.Shots[1]);
            Assert.AreEqual(1, s.Shots.Count);
            Assert.AreEqual(10f, s.Shots[0].End, 1e-4f);
        }

        [Test]
        public void FadeAlpha_FadeInAndOut()
        {
            var s = Seq();
            Assert.AreEqual(1f, s.FadeAlpha(0f), 1e-4f);
            Assert.AreEqual(0.5f, s.FadeAlpha(0.5f), 1e-4f);
            Assert.AreEqual(0f, s.FadeAlpha(5f), 1e-4f);
            Assert.AreEqual(0.5f, s.FadeAlpha(9.5f), 1e-4f);
        }

        [Test]
        public void Duration_IsMaxOfClipsShotsCues()
        {
            var s = Seq();
            s.Cues.Add(new AudioCue { Start = 9f, Duration = 5f });
            Assert.AreEqual(14f, s.Duration, 1e-4f);
            s.Clips[0].Muted = true;
            Assert.AreEqual(14f, s.Duration, 1e-4f);
        }

        [Test]
        public void AutoDirector_Plan_CoversWholeDurationWithoutGaps()
        {
            var o = new AutoDirector.Options();
            var plan = AutoDirector.Plan(23f, new List<AutoDirector.Beat>(), new[] { "a", "b" }, o);
            Assert.Greater(plan.Count, 2);
            Assert.AreEqual(0f, plan[0].Start, 1e-4f);
            Assert.AreEqual(23f, plan[plan.Count - 1].End, 1e-3f);
            for (int i = 1; i < plan.Count; i++) Assert.AreEqual(plan[i - 1].End, plan[i].Start, 1e-4f);
            foreach (var p in plan)
            {
                Assert.GreaterOrEqual(p.End - p.Start, o.MinShot - 1e-3f);
                Assert.LessOrEqual(p.End - p.Start, o.MaxShot + 1e-3f);
            }
        }

        [Test]
        public void AutoDirector_Plan_DialogueBeatGivesCloseUpOfSpeaker()
        {
            var beats = new List<AutoDirector.Beat>
            {
                new AutoDirector.Beat { Time = 8f, Duration = 3f, ActorId = "b", Size = ShotSize.Close, Importance = 2 }
            };
            var plan = AutoDirector.Plan(20f, beats, new[] { "a", "b" }, new AutoDirector.Options());
            var shotAt9 = plan.Find(p => p.Start <= 9f && p.End > 9f);
            Assert.AreEqual("b", shotAt9.ActorId);
            Assert.AreEqual(ShotSize.Close, shotAt9.Size);
        }

        [Test]
        public void AutoDirector_Plan_EmptyInputs()
        {
            Assert.AreEqual(0, AutoDirector.Plan(0f, null, new[] { "a" }, new AutoDirector.Options()).Count);
            Assert.AreEqual(0, AutoDirector.Plan(10f, null, new string[0], new AutoDirector.Options()).Count);
        }

        [Test]
        public void FocalToFov_MatchesPhysicalCamera()
        {
            Assert.AreEqual(37.85f, FilmCamera.FocalToFov(35f), 0.05f);
            Assert.AreEqual(19.46f, FilmCamera.FocalToFov(70f), 0.05f);
        }
    }
}
