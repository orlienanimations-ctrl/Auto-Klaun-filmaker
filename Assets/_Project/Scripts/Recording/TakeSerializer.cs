using System;
using System.IO;
using System.Text;
using PMW.Actors;
using UnityEngine;

namespace PMW.Recording
{
    /// <summary>Compact, versioned binary format for takes ("PMWT").</summary>
    public static class TakeSerializer
    {
        const uint Magic = 0x54574D50; // "PMWT" little-endian
        public const int Version = 1;

        public static void Write(Stream stream, Take take)
        {
            using (var w = new BinaryWriter(stream, Encoding.UTF8, true))
            {
                w.Write(Magic);
                w.Write(Version);
                w.Write(take.Id ?? "");
                w.Write(take.Name ?? "");
                w.Write(take.CreatedUtc ?? "");
                w.Write(take.SampleRate);

                w.Write(take.Tracks.Count);
                foreach (var tr in take.Tracks)
                {
                    w.Write(tr.ActorId ?? "");
                    w.Write(tr.DisplayName ?? "");
                    w.Write((int)tr.Kind);
                    w.Write(tr.DefinitionId ?? "");
                    w.Write(tr.Frames.Count);
                    foreach (var f in tr.Frames)
                    {
                        w.Write(f.Time);
                        w.Write(f.Position.x); w.Write(f.Position.y); w.Write(f.Position.z);
                        w.Write(f.Rotation.x); w.Write(f.Rotation.y); w.Write(f.Rotation.z); w.Write(f.Rotation.w);
                        w.Write(f.StateHash);
                        w.Write(f.NormalizedTime);
                        w.Write(f.Speed);
                        w.Write((byte)f.Flags);
                    }
                }

                w.Write(take.Events.Count);
                foreach (var e in take.Events)
                {
                    w.Write(e.Time);
                    w.Write(e.ActorId ?? "");
                    w.Write(e.Action ?? "");
                    w.Write(e.Payload ?? "");
                }
            }
        }

        public static Take Read(Stream stream)
        {
            using (var r = new BinaryReader(stream, Encoding.UTF8, true))
            {
                if (r.ReadUInt32() != Magic) throw new InvalidDataException("Not a PMW take file.");
                int version = r.ReadInt32();
                if (version > Version) throw new InvalidDataException($"Take version {version} is newer than supported ({Version}).");

                var take = new Take
                {
                    Id = r.ReadString(),
                    Name = r.ReadString(),
                    CreatedUtc = r.ReadString(),
                    SampleRate = r.ReadSingle()
                };

                int trackCount = r.ReadInt32();
                for (int i = 0; i < trackCount; i++)
                {
                    var tr = new ActorTrack
                    {
                        ActorId = r.ReadString(),
                        DisplayName = r.ReadString(),
                        Kind = (ActorKind)r.ReadInt32(),
                        DefinitionId = r.ReadString()
                    };
                    int frames = r.ReadInt32();
                    tr.Frames.Capacity = frames;
                    for (int k = 0; k < frames; k++)
                    {
                        var f = new ActorFrame
                        {
                            Time = r.ReadSingle(),
                            Position = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()),
                            Rotation = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()),
                            StateHash = r.ReadInt32(),
                            NormalizedTime = r.ReadSingle(),
                            Speed = r.ReadSingle(),
                            Flags = (FrameFlags)r.ReadByte()
                        };
                        tr.Frames.Add(f);
                    }
                    take.Tracks.Add(tr);
                }

                int evCount = r.ReadInt32();
                for (int i = 0; i < evCount; i++)
                {
                    take.Events.Add(new TakeEvent
                    {
                        Time = r.ReadSingle(),
                        ActorId = r.ReadString(),
                        Action = r.ReadString(),
                        Payload = r.ReadString()
                    });
                }
                return take;
            }
        }

        public static byte[] ToBytes(Take take)
        {
            using (var ms = new MemoryStream())
            {
                Write(ms, take);
                return ms.ToArray();
            }
        }

        public static Take FromBytes(byte[] bytes)
        {
            using (var ms = new MemoryStream(bytes)) return Read(ms);
        }

        public static string NowUtc() => DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
    }
}
