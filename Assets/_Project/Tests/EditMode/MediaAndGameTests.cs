using System.Collections.Generic;
using NUnit.Framework;
using PMW.App;
using PMW.Core;
using PMW.Gameplay;
using PMW.Media;
using UnityEngine;

namespace PMW.Tests
{
    public class MediaTests
    {
        [Test]
        public void Mixdown_MonoSourceIsCenteredAndOffset()
        {
            var src = new AudioMixdown.Source { Samples = new[] { 0.5f, 0.5f, 0.5f, 0.5f }, Channels = 1, Frequency = 4, StartTime = 0.5f, Volume = 1f };
            var outBuf = AudioMixdown.Mix(new[] { src }, 2f, 4); // 8 frames stereo
            Assert.AreEqual(16, outBuf.Length);
            Assert.AreEqual(0f, outBuf[0]);             // before start
            Assert.AreEqual(0.5f, outBuf[2 * 2], 1e-5f); // frame 2 = 0.5s, left
            Assert.AreEqual(0.5f, outBuf[2 * 2 + 1], 1e-5f);
            Assert.AreEqual(0f, outBuf[7 * 2]);          // after the clip ended
        }

        [Test]
        public void Mixdown_SumsAndClamps()
        {
            var a = new AudioMixdown.Source { Samples = new[] { 0.8f, 0.8f }, Channels = 2, Frequency = 1, Volume = 1f };
            var outBuf = AudioMixdown.Mix(new[] { a, a }, 1f, 1);
            Assert.AreEqual(1f, outBuf[0], 1e-5f);
        }

        [Test]
        public void Mixdown_ResamplesByRatio()
        {
            var src = new AudioMixdown.Source { Samples = new[] { 0f, 1f }, Channels = 1, Frequency = 1, Volume = 1f };
            var outBuf = AudioMixdown.Mix(new[] { src }, 1f, 2); // 2 output frames per source frame
            Assert.AreEqual(0f, outBuf[0], 1e-5f);
            Assert.AreEqual(0.5f, outBuf[2], 1e-5f);
        }

        [Test]
        public void Wav_HeaderAndSize()
        {
            var bytes = WavWriter.Encode(new float[] { 0f, 0.5f, -0.5f, 1f }, 2, 48000);
            Assert.AreEqual(44 + 8, bytes.Length);
            Assert.AreEqual((byte)'R', bytes[0]);
            Assert.AreEqual((byte)'W', bytes[8]);
            Assert.AreEqual(48000, System.BitConverter.ToInt32(bytes, 24));
        }
    }

    public class GameTests
    {
        [SetUp] public void SetUp() => EventBus.Clear();
        [TearDown] public void TearDown() => EventBus.Clear();

        [Test]
        public void Mission_AdvancesThroughGameAndFilmEvents_AndGrantsUnlock()
        {
            var m = ScriptableObject.CreateInstance<MissionDefinition>();
            m.Id = "m1";
            m.Objectives = new List<Objective>
            {
                new Objective { Type = ObjectiveType.ReachMarker, TargetId = "set_1" },
                new Objective { Type = ObjectiveType.RecordTake, Value = 5f },
                new Objective { Type = ObjectiveType.CreateShots, Value = 3f },
            };
            m.Unlocks = new List<string> { "u1" };
            var svc = new MissionService(new List<MissionDefinition> { m });
            svc.PlayerActorId = () => "player";
            svc.SetProgress(new GameProgressData());
            Assert.AreEqual("m1", svc.Progress.ActiveMissionId);

            EventBus.Publish(new MarkerReachedEvent { MarkerId = "set_1", ActorId = "npc" }); // wrong actor
            Assert.AreEqual(0, svc.Progress.ObjectiveIndex);
            EventBus.Publish(new MarkerReachedEvent { MarkerId = "set_1", ActorId = "player" });
            Assert.AreEqual(1, svc.Progress.ObjectiveIndex);
            EventBus.Publish(new TakeRecordedEvent { Duration = 2f }); // too short
            Assert.AreEqual(1, svc.Progress.ObjectiveIndex);
            EventBus.Publish(new TakeRecordedEvent { Duration = 6f });
            EventBus.Publish(new ShotsChangedEvent { ShotCount = 4 });

            Assert.IsTrue(svc.IsCompleted("m1"));
            Assert.IsTrue(svc.IsUnlocked("u1"));
            Assert.IsTrue(svc.IsUnlocked(""));
            Assert.IsFalse(svc.IsUnlocked("other"));
            svc.Dispose();
            Object.DestroyImmediate(m);
        }

        [Test]
        public void Production_JsonRoundTrip()
        {
            var p = new ProductionData { Name = "Test", SceneName = "SA", PlayerActorId = "player" };
            p.Cast.Add(new CastEntry { ActorId = "player", DefinitionId = "clown", Position = new Vector3(1, 2, 3) });
            p.Sequence.Shots.Add(new PMW.Film.Shot { Id = "s", CameraId = "c", Start = 1f, End = 3f, Dolly = true });
            p.Cameras.Add(new PMW.Film.FilmCameraData { Id = "c", FocalLength = 85f, FollowActorId = "player" });
            p.Progress.Unlocks.Add("u1");
            var q = JsonUtility.FromJson<ProductionData>(JsonUtility.ToJson(p));
            Assert.AreEqual("Test", q.Name);
            Assert.AreEqual(new Vector3(1, 2, 3), q.Cast[0].Position);
            Assert.IsTrue(q.Sequence.Shots[0].Dolly);
            Assert.AreEqual(85f, q.Cameras[0].FocalLength);
            Assert.AreEqual("u1", q.Progress.Unlocks[0]);
        }
    }
}
