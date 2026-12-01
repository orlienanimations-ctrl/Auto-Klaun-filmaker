using NUnit.Framework;
using PMW.Actors;
using PMW.Recording;
using UnityEngine;

namespace PMW.Tests
{
    public class RecordingTests
    {
        static Take MakeTake()
        {
            var take = new Take { Id = "take_1", Name = "Test", CreatedUtc = "2026-01-01T00:00:00Z", SampleRate = 30f };
            var tr = new ActorTrack { ActorId = "player", DisplayName = "Spieler", Kind = ActorKind.Character, DefinitionId = "clown" };
            for (int i = 0; i <= 30; i++)
                tr.Frames.Add(new ActorFrame
                {
                    Time = i / 30f,
                    Position = new Vector3(i, 0f, 0f),
                    Rotation = Quaternion.Euler(0f, i * 3f, 0f),
                    StateHash = i < 15 ? 111 : 222,
                    NormalizedTime = i / 30f,
                    Speed = i * 0.1f,
                    Flags = FrameFlags.Visible | FrameFlags.Grounded
                });
            take.Tracks.Add(tr);
            take.Events.Add(new TakeEvent { Time = 0.5f, ActorId = "player", Action = "emote", Payload = "2" });
            return take;
        }

        [Test]
        public void Serializer_RoundTrip_PreservesEverything()
        {
            var a = MakeTake();
            var b = TakeSerializer.FromBytes(TakeSerializer.ToBytes(a));
            Assert.AreEqual(a.Id, b.Id);
            Assert.AreEqual(a.Name, b.Name);
            Assert.AreEqual(1, b.Tracks.Count);
            Assert.AreEqual(a.Tracks[0].Frames.Count, b.Tracks[0].Frames.Count);
            var fa = a.Tracks[0].Frames[17];
            var fb = b.Tracks[0].Frames[17];
            Assert.AreEqual(fa.Position, fb.Position);
            Assert.AreEqual(fa.StateHash, fb.StateHash);
            Assert.AreEqual(fa.Flags, fb.Flags);
            Assert.AreEqual(ActorKind.Character, b.Tracks[0].Kind);
            Assert.AreEqual("2", b.Events[0].Payload);
            Assert.AreEqual(a.Duration, b.Duration, 1e-5f);
        }

        [Test]
        public void Serializer_RejectsGarbage()
        {
            Assert.Throws<System.IO.InvalidDataException>(() => TakeSerializer.FromBytes(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));
        }

        [Test]
        public void Track_Sample_InterpolatesAndClamps()
        {
            var tr = MakeTake().Tracks[0];
            Assert.AreEqual(0f, tr.Sample(-1f).Position.x, 1e-4f);
            Assert.AreEqual(30f, tr.Sample(99f).Position.x, 1e-4f);
            var mid = tr.Sample(0.5f / 30f); // between frame 0 and 1
            Assert.AreEqual(0.5f, mid.Position.x, 1e-3f);
            Assert.AreEqual(0.05f, mid.Speed, 1e-3f);
        }

        [Test]
        public void Track_Sample_SwitchesAnimatorStateAtMidpoint()
        {
            var tr = MakeTake().Tracks[0];
            float t14 = 14f / 30f, t15 = 15f / 30f;
            Assert.AreEqual(111, tr.Sample(Mathf.Lerp(t14, t15, 0.3f)).StateHash);
            Assert.AreEqual(222, tr.Sample(Mathf.Lerp(t14, t15, 0.7f)).StateHash);
        }

        [Test]
        public void Take_FindTrack()
        {
            var t = MakeTake();
            Assert.IsNotNull(t.FindTrack("player"));
            Assert.IsNull(t.FindTrack("nobody"));
        }
    }
}
