using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PMW.Media
{
    /// <summary>Offline mix of timeline audio cues into one stereo buffer (for the video export).</summary>
    public static class AudioMixdown
    {
        public struct Source
        {
            public float[] Samples;   // interleaved
            public int Channels;
            public int Frequency;
            public float StartTime;   // seconds on the output timeline
            public float Volume;
        }

        /// <summary>Pure mixing function (no Unity API) – unit-testable.</summary>
        public static float[] Mix(IList<Source> sources, float durationSeconds, int outRate = 48000)
        {
            int outFrames = Mathf.Max(0, Mathf.CeilToInt(durationSeconds * outRate));
            var output = new float[outFrames * 2];
            foreach (var s in sources)
            {
                if (s.Samples == null || s.Channels <= 0 || s.Frequency <= 0) continue;
                int srcFrames = s.Samples.Length / s.Channels;
                double step = (double)s.Frequency / outRate;
                int startFrame = Mathf.RoundToInt(s.StartTime * outRate);
                for (int o = Mathf.Max(0, startFrame); o < outFrames; o++)
                {
                    double srcPos = (o - startFrame) * step;
                    int i0 = (int)srcPos;
                    if (i0 >= srcFrames) break;
                    int i1 = Math.Min(i0 + 1, srcFrames - 1);
                    float k = (float)(srcPos - i0);
                    float l = Lerp(Get(s, i0, 0), Get(s, i1, 0), k);
                    float r = s.Channels > 1 ? Lerp(Get(s, i0, 1), Get(s, i1, 1), k) : l;
                    output[o * 2] += l * s.Volume;
                    output[o * 2 + 1] += r * s.Volume;
                }
            }
            for (int i = 0; i < output.Length; i++) output[i] = Mathf.Clamp(output[i], -1f, 1f);
            return output;
        }

        static float Get(in Source s, int frame, int ch) => s.Samples[frame * s.Channels + ch];
        static float Lerp(float a, float b, float t) => a + (b - a) * t;

        /// <summary>Reads clip samples. The clip must use Load Type "Decompress On Load" (the Setup Wizard sets this).</summary>
        public static bool TryRead(AudioClip clip, out Source src)
        {
            src = default;
            if (clip == null) return false;
            if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
            var data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0))
            {
                Debug.LogWarning($"[PMW] Cannot read audio data of '{clip.name}'. Set Load Type = Decompress On Load.");
                return false;
            }
            src = new Source { Samples = data, Channels = clip.channels, Frequency = clip.frequency, Volume = 1f };
            return true;
        }
    }

    public static class WavWriter
    {
        /// <summary>16-bit PCM WAV.</summary>
        public static byte[] Encode(float[] interleaved, int channels, int sampleRate)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                int dataBytes = interleaved.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + dataBytes);
                w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' });
                w.Write(16);
                w.Write((short)1);
                w.Write((short)channels);
                w.Write(sampleRate);
                w.Write(sampleRate * channels * 2);
                w.Write((short)(channels * 2));
                w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(dataBytes);
                for (int i = 0; i < interleaved.Length; i++)
                    w.Write((short)Mathf.RoundToInt(Mathf.Clamp(interleaved[i], -1f, 1f) * 32767f));
                w.Flush();
                return ms.ToArray();
            }
        }

        public static void Write(string path, float[] interleaved, int channels, int sampleRate) =>
            File.WriteAllBytes(path, Encode(interleaved, channels, sampleRate));
    }
}
