using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Text;
using PMW.Core;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace PMW.Media
{
    public enum FrameFormat { Jpg, Png }

    [Serializable]
    public struct CaptureRequest
    {
        public string Name;
        public int Width;
        public int Height;
        public int Fps;
        public float Duration;
        public FrameFormat Format;
        [Range(1, 100)] public int JpgQuality;
        public bool EncodeVideo;     // needs ffmpeg
        public bool KeepFrames;      // keep the image sequence after encoding
        public float[] AudioStereo;  // optional mixdown (48 kHz stereo)

        public static CaptureRequest Default(string name, float duration) => new CaptureRequest
        {
            Name = name, Width = 1920, Height = 1080, Fps = 30, Duration = duration,
            Format = FrameFormat.Jpg, JpgQuality = 92, EncodeVideo = true, KeepFrames = false
        };
    }

    public struct CaptureResult
    {
        public bool Success;
        public string OutputPath;  // mp4 or frame folder
        public string Message;
    }

    /// <summary>
    /// Deterministic offline render: for every frame, the caller poses the scene for time t,
    /// the camera renders into a RenderTexture, pixels are written to disk. Afterwards ffmpeg
    /// (if found) encodes an MP4 with optional audio. Works in the Editor and in builds.
    /// </summary>
    public sealed class CaptureService : MonoBehaviour
    {
        [Tooltip("Optional absolute path to ffmpeg(.exe). Otherwise StreamingAssets/ffmpeg/ and PATH are searched.")]
        public string FfmpegPathOverride;

        public bool IsCapturing { get; private set; }
        public float Progress { get; private set; }
        public string Status { get; private set; } = "";
        public RenderTexture Preview { get; private set; }
        bool _cancel;

        void Awake() => Services.Register(this);
        void OnDestroy() => Services.Unregister(this);

        public void Cancel() => _cancel = true;

        /// <param name="poseFrame">Called with time in seconds; must pose actors/camera and return fade-to-black alpha (0..1).</param>
        public void Begin(CaptureRequest req, Func<float, float> poseFrame, Action<CaptureResult> done)
        {
            if (IsCapturing) { done?.Invoke(new CaptureResult { Message = "Export läuft bereits." }); return; }
            StartCoroutine(Run(req, poseFrame, done));
        }

        IEnumerator Run(CaptureRequest req, Func<float, float> poseFrame, Action<CaptureResult> done)
        {
            IsCapturing = true;
            _cancel = false;
            Progress = 0f;
            var cam = Camera.main;
            if (cam == null)
            {
                IsCapturing = false;
                done?.Invoke(new CaptureResult { Message = "Keine Main Camera gefunden." });
                yield break;
            }

            int w = Mathf.Max(16, req.Width), h = Mathf.Max(16, req.Height), fps = Mathf.Clamp(req.Fps, 1, 120);
            int frames = Mathf.Max(1, Mathf.CeilToInt(req.Duration * fps));
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string baseName = PMWId.Sanitize(req.Name) + "_" + stamp;
            string folder = Path.Combine(FileIO.ExportsRoot, baseName);
            string frameDir = Path.Combine(folder, "frames");
            Directory.CreateDirectory(frameDir);
            string ext = req.Format == FrameFormat.Png ? "png" : "jpg";

            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                // MSAA is resolved by the render pipeline (URP asset setting); the target itself stays single-sampled
                // so ReadPixels is always valid.
                antiAliasing = 1,
                name = "PMW_Capture"
            };
            rt.Create();
            Preview = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var prevTarget = cam.targetTexture;
            int prevCaptureFps = Time.captureFramerate;
            cam.targetTexture = rt;
            Time.captureFramerate = fps; // keeps particles/physics in step with the export clock

            string error = null;
            for (int i = 0; i < frames && !_cancel; i++)
            {
                float t = i / (float)fps;
                float fade = 0f;
                try { fade = poseFrame != null ? Mathf.Clamp01(poseFrame(t)) : 0f; }
                catch (Exception e) { error = e.Message; Debug.LogException(e); break; }

                yield return new WaitForEndOfFrame();

                var prevActive = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                RenderTexture.active = prevActive;
                if (fade > 0.001f) Darken(tex, 1f - fade);
                tex.Apply(false);

                byte[] bytes = req.Format == FrameFormat.Png ? tex.EncodeToPNG() : tex.EncodeToJPG(Mathf.Clamp(req.JpgQuality <= 0 ? 92 : req.JpgQuality, 1, 100));
                File.WriteAllBytes(Path.Combine(frameDir, $"frame_{i:D6}.{ext}"), bytes);
                Progress = (i + 1) / (float)frames * (req.EncodeVideo ? 0.9f : 1f);
                Status = $"Bild {i + 1}/{frames}";
            }

            cam.targetTexture = prevTarget;
            Time.captureFramerate = prevCaptureFps;
            Preview = null;
            rt.Release();
            Destroy(rt);
            Destroy(tex);

            if (_cancel || error != null)
            {
                IsCapturing = false;
                done?.Invoke(new CaptureResult { Success = false, OutputPath = folder, Message = error ?? "Export abgebrochen." });
                yield break;
            }

            string audioPath = null;
            if (req.AudioStereo != null && req.AudioStereo.Length > 0)
            {
                audioPath = Path.Combine(folder, "audio.wav");
                WavWriter.Write(audioPath, req.AudioStereo, 2, 48000);
            }

            var result = new CaptureResult { Success = true, OutputPath = frameDir, Message = $"{frames} Bilder exportiert." };
            if (req.EncodeVideo)
            {
                string ffmpeg = FindFfmpeg(FfmpegPathOverride);
                if (ffmpeg == null)
                {
                    result.Message += " ffmpeg nicht gefunden – nur Bildsequenz" + (audioPath != null ? " + audio.wav" : "") + " erstellt.";
                    result.OutputPath = folder;
                }
                else
                {
                    Status = "Video wird kodiert …";
                    string mp4 = Path.Combine(folder, baseName + ".mp4");
                    var args = new StringBuilder();
                    args.Append($"-y -framerate {fps} -i \"{Path.Combine(frameDir, "frame_%06d." + ext)}\" ");
                    if (audioPath != null) args.Append($"-i \"{audioPath}\" ");
                    args.Append("-c:v libx264 -pix_fmt yuv420p -crf 18 -preset medium ");
                    if (audioPath != null) args.Append("-c:a aac -b:a 192k -shortest ");
                    args.Append($"\"{mp4}\"");

                    int exitCode = -1;
                    string log = "";
                    yield return RunProcess(ffmpeg, args.ToString(), (c, l) => { exitCode = c; log = l; });
                    if (exitCode == 0 && File.Exists(mp4))
                    {
                        result.OutputPath = mp4;
                        result.Message = "Video exportiert: " + mp4;
                        if (!req.KeepFrames) TryDeleteDir(frameDir);
                    }
                    else
                    {
                        result.Message = $"ffmpeg Fehler (Code {exitCode}). Bildsequenz bleibt erhalten. Log: {Truncate(log, 400)}";
                        result.OutputPath = folder;
                        Debug.LogWarning("[PMW] ffmpeg output:\n" + log);
                    }
                }
            }

            Progress = 1f;
            Status = "Fertig";
            IsCapturing = false;
            done?.Invoke(result);
        }

        static void Darken(Texture2D tex, float factor)
        {
            var px = tex.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                px[i].r = (byte)(px[i].r * factor);
                px[i].g = (byte)(px[i].g * factor);
                px[i].b = (byte)(px[i].b * factor);
            }
            tex.SetPixels32(px);
        }

        public static string FindFfmpeg(string overridePath)
        {
            if (!string.IsNullOrEmpty(overridePath) && File.Exists(overridePath)) return overridePath;
            string exe = Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor ? "ffmpeg.exe" : "ffmpeg";
            string local = Path.Combine(Application.streamingAssetsPath, "ffmpeg", exe);
            if (File.Exists(local)) return local;
            // macOS: apps started from the Dock/Hub do not see the shell PATH – check the Homebrew locations.
            if (Application.platform == RuntimePlatform.OSXEditor || Application.platform == RuntimePlatform.OSXPlayer)
                foreach (var p in new[] { "/opt/homebrew/bin/ffmpeg", "/usr/local/bin/ffmpeg" })
                    if (File.Exists(p)) return p;
            var pathVar = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (var dir in pathVar.Split(Path.PathSeparator))
            {
                try
                {
                    var p = Path.Combine(dir.Trim(), exe);
                    if (File.Exists(p)) return p;
                }
                catch (ArgumentException) { }
            }
            return null;
        }

        static IEnumerator RunProcess(string exe, string args, Action<int, string> done)
        {
            var log = new StringBuilder();
            Process p = null;
            try
            {
                p = new Process
                {
                    StartInfo = new ProcessStartInfo(exe, args)
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardError = true,
                        RedirectStandardOutput = true
                    }
                };
                p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (log) log.AppendLine(e.Data); };
                p.OutputDataReceived += (s, e) => { if (e.Data != null) lock (log) log.AppendLine(e.Data); };
                p.Start();
                p.BeginErrorReadLine();
                p.BeginOutputReadLine();
            }
            catch (Exception e)
            {
                done(-1, e.Message);
                yield break;
            }
            while (!p.HasExited) yield return null;
            p.WaitForExit();
            string text;
            lock (log) text = log.ToString();
            done(p.ExitCode, text);
            p.Dispose();
        }

        static void TryDeleteDir(string dir)
        {
            try { Directory.Delete(dir, true); } catch (Exception e) { Debug.LogWarning("[PMW] " + e.Message); }
        }

        static string Truncate(string s, int n) => string.IsNullOrEmpty(s) || s.Length <= n ? s : s.Substring(s.Length - n);
    }
}
