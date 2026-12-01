using PMW.Media;
using UnityEngine;

namespace PMW.App
{
    public sealed partial class PMWUI
    {
        int _resIndex = 1, _fpsIndex = 2;
        bool _png, _encode = true, _keepFrames;
        static readonly Vector2Int[] Resolutions = { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(3840, 2160) };
        static readonly int[] Fps = { 24, 25, 30, 60 };

        void DrawExportDialog()
        {
            var r = Panel(new Rect(W / 2 - 260, 120, 520, 470), "Film exportieren");
            float y = r.y + 54;
            GUI.Label(new Rect(r.x + 16, y, 480, 26), $"Länge: {FormatTime(_app.Production.Sequence.Duration)} · Shots: {_app.Production.Sequence.Shots.Count}");
            y += 36;

            GUI.Label(new Rect(r.x + 16, y, 120, 26), "Auflösung");
            for (int i = 0; i < Resolutions.Length; i++)
                if (GUI.Button(new Rect(r.x + 130 + i * 92, y, 88, 28), Resolutions[i].y + "p", _resIndex == i ? Theme.TabOn : Theme.Tab)) _resIndex = i;
            y += 40;
            GUI.Label(new Rect(r.x + 16, y, 120, 26), "Bilder/s");
            for (int i = 0; i < Fps.Length; i++)
                if (GUI.Button(new Rect(r.x + 130 + i * 92, y, 88, 28), Fps[i].ToString(), _fpsIndex == i ? Theme.TabOn : Theme.Tab)) _fpsIndex = i;
            y += 44;
            _png = GUI.Toggle(new Rect(r.x + 16, y, 480, 26), _png, " Verlustfreie PNG-Bilder (größer, langsamer)"); y += 32;
            _encode = GUI.Toggle(new Rect(r.x + 16, y, 480, 26), _encode, " MP4-Video mit ffmpeg erzeugen"); y += 32;
            _keepFrames = GUI.Toggle(new Rect(r.x + 16, y, 480, 26), _keepFrames, " Einzelbilder behalten"); y += 36;

            string ff = CaptureService.FindFfmpeg(_app.Settings.FfmpegPath);
            GUI.Label(new Rect(r.x + 16, y, 488, 46), ff != null ? "ffmpeg: " + ff : "ffmpeg nicht gefunden → es wird eine Bildsequenz (+ audio.wav) erzeugt. Siehe Anleitung 'Export'.", ff != null ? Theme.Small : Theme.Warn);
            y += 54;

            if (_app.LastExport.HasValue)
            {
                var le = _app.LastExport.Value;
                GUI.Label(new Rect(r.x + 16, y, 488, 46), "Letzter Export: " + le.Message, le.Success ? Theme.Small : Theme.Warn);
                if (le.Success && GUI.Button(new Rect(r.x + 16, r.yMax - 48, 160, 34), "Ordner öffnen"))
                    Application.OpenURL("file://" + System.IO.Path.GetDirectoryName(le.OutputPath));
            }

            if (GUI.Button(new Rect(r.xMax - 300, r.yMax - 48, 140, 34), "Abbrechen")) _exportOpen = false;
            if (GUI.Button(new Rect(r.xMax - 152, r.yMax - 48, 136, 34), "Export starten", Theme.Accent))
            {
                var req = CaptureRequest.Default(_app.Production.Name, _app.Production.Sequence.Duration);
                req.Width = Resolutions[_resIndex].x;
                req.Height = Resolutions[_resIndex].y;
                req.Fps = Fps[_fpsIndex];
                req.Format = _png ? FrameFormat.Png : FrameFormat.Jpg;
                req.EncodeVideo = _encode;
                req.KeepFrames = _keepFrames;
                _exportOpen = false;
                _app.StartExport(req);
            }
        }

        void DrawExportProgress()
        {
            var cap = _app.Capture;
            if (cap.Preview != null)
            {
                float pw = W * 0.6f, ph = pw * cap.Preview.height / cap.Preview.width;
                GUI.DrawTexture(new Rect(W / 2 - pw / 2, 80, pw, ph), cap.Preview, ScaleMode.ScaleToFit, false);
            }
            var r = Panel(new Rect(W / 2 - 300, H - 170, 600, 130), "Export läuft …");
            GUI.Box(new Rect(r.x + 16, r.y + 50, r.width - 32, 22), GUIContent.none, Theme.Row);
            var c = GUI.color;
            GUI.color = Theme.AccentColor;
            GUI.DrawTexture(new Rect(r.x + 16, r.y + 50, (r.width - 32) * cap.Progress, 22), Texture2D.whiteTexture);
            GUI.color = c;
            GUI.Label(new Rect(r.x + 16, r.y + 80, 400, 26), $"{cap.Status}  ({cap.Progress * 100f:0}%)");
            if (GUI.Button(new Rect(r.xMax - 136, r.y + 80, 120, 34), "Abbrechen", Theme.Danger)) cap.Cancel();
        }
    }
}
