using PMW.Core;
using PMW.Film;
using UnityEngine;

namespace PMW.App
{
    public sealed partial class PMWUI
    {
        float _pxPerSec = 40f;
        float _tlScroll;
        TakeClip _selClip;
        Shot _selShot;
        AudioCue _selCue;
        object _dragItem;
        float _dragOffset;
        bool _scrubbing;

        const float RowH = 34f;
        const float LabelW = 90f;

        void DrawTimeline(Rect r)
        {
            Panel(r);
            var seq = _app.Production.Sequence;
            var player = _app.Sequence;
            float dur = Mathf.Max(10f, seq.Duration + 5f);

            // Toolbar
            float tx = r.x + 10, ty = r.y + 6;
            GUI.Label(new Rect(tx, ty + 2, 80, 24), "Zoom", Theme.Small);
            _pxPerSec = GUI.HorizontalSlider(new Rect(tx + 44, ty + 8, 140, 20), _pxPerSec, 5f, 200f);
            tx += 200;
            GUI.Label(new Rect(tx, ty + 2, 520, 24), SelectionSummary(), Theme.Small);
            if ((_selClip != null || _selShot != null || _selCue != null) && GUI.Button(new Rect(r.xMax - 120, ty, 108, 26), "Entfernen", Theme.Danger))
                DeleteTimelineSelection();

            var area = new Rect(r.x + LabelW, r.y + 40, r.width - LabelW - 10, r.height - 60);
            float contentW = Mathf.Max(area.width, dur * _pxPerSec);
            _tlScroll = GUI.HorizontalScrollbar(new Rect(area.x, r.yMax - 18, area.width, 16), _tlScroll, area.width, 0f, contentW);

            // Row labels
            string[] labels = { "Zeit", "Takes", "Kameras", "Audio" };
            for (int i = 0; i < labels.Length; i++)
                GUI.Label(new Rect(r.x + 10, area.y + i * RowH + 6, LabelW - 12, 24), labels[i], Theme.Bold);

            GUI.BeginGroup(area);
            float X(float t) => t * _pxPerSec - _tlScroll;
            float T(float x) => (x + _tlScroll) / _pxPerSec;

            // Ruler
            var ruler = new Rect(0, 0, area.width, RowH - 4);
            GUI.Box(ruler, GUIContent.none, Theme.Row);
            float step = _pxPerSec > 80 ? 1f : _pxPerSec > 25 ? 5f : 10f;
            for (float t = 0; t <= dur; t += step)
            {
                float x = X(t);
                if (x < -40 || x > area.width) continue;
                GUI.Label(new Rect(x + 2, 4, 60, 20), FormatTimeShort(t), Theme.Small);
                GUI.DrawTexture(new Rect(x, 0, 1, area.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, 0.08f), 0, 0);
            }

            // Takes row
            float y = RowH;
            for (int i = 0; i < seq.Clips.Count; i++)
            {
                var c = seq.Clips[i];
                var col = c.Muted ? new Color(0.4f, 0.4f, 0.4f) : Color.HSVToRGB((i * 0.13f) % 1f, 0.45f, 0.95f);
                if (DrawBar(new Rect(X(c.Start), y + (i % 2) * 4, Mathf.Max(6, c.Duration * _pxPerSec), RowH - 8), c.Label, col, _selClip == c))
                {
                    SelectTimeline(c);
                    _dragItem = c; _dragOffset = T(Event.current.mousePosition.x) - c.Start;
                }
            }

            // Shots row
            y += RowH;
            foreach (var s in seq.Shots)
            {
                var cam = _app.FilmCameras.Find(s.CameraId);
                string label = (s.TransitionIn == ShotTransition.Fade ? "(Blende) " : "") + (cam != null ? cam.Label : "?") + (s.Dolly ? " (Fahrt)" : "");
                var col = Color.HSVToRGB(Mathf.Abs((s.CameraId ?? "").GetHashCode() % 1000) / 1000f, 0.35f, 1f);
                if (DrawBar(new Rect(X(s.Start), y, Mathf.Max(4, s.Duration * _pxPerSec), RowH - 6), label, col, _selShot == s))
                    SelectTimeline(s);
            }

            // Audio row
            y += RowH;
            for (int i = 0; i < seq.Cues.Count; i++)
            {
                var c = seq.Cues[i];
                var e = _app.Settings.Audio != null ? _app.Settings.Audio.Find(c.ClipId) : null;
                string label = (e != null ? e.Label : c.ClipId) + (string.IsNullOrEmpty(c.SpeakerActorId) ? "" : " (Dialog)");
                if (DrawBar(new Rect(X(c.Start), y + (i % 2) * 4, Mathf.Max(4, c.Duration * _pxPerSec), RowH - 10), label, new Color(0.5f, 0.85f, 0.6f), _selCue == c))
                {
                    SelectTimeline(c);
                    _dragItem = c; _dragOffset = T(Event.current.mousePosition.x) - c.Start;
                }
            }

            // Playhead
            float px = X(player.Time);
            GUI.DrawTexture(new Rect(px - 1, 0, 2, area.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Theme.AccentColor, 0, 0);

            // Mouse: scrub on ruler, drag clips/cues
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && ev.button == 0 && ruler.Contains(ev.mousePosition)) { _scrubbing = true; ev.Use(); }
            if (_scrubbing && (ev.type == EventType.MouseDrag || ev.type == EventType.MouseDown))
            {
                player.Seek(Mathf.Max(0f, T(ev.mousePosition.x)));
                ev.Use();
            }
            if (_dragItem != null && ev.type == EventType.MouseDrag)
            {
                float nt = Mathf.Max(0f, T(ev.mousePosition.x) - _dragOffset);
                if (_dragItem is TakeClip tc) tc.Start = nt;
                else if (_dragItem is AudioCue ac) ac.Start = nt;
                ev.Use();
            }
            if (ev.rawType == EventType.MouseUp)
            {
                if (_dragItem is TakeClip) player.Seek(player.Time);
                _scrubbing = false;
                _dragItem = null;
            }
            if (ev.type == EventType.ScrollWheel && new Rect(0, 0, area.width, area.height).Contains(ev.mousePosition))
            {
                _tlScroll = Mathf.Clamp(_tlScroll + ev.delta.y * 20f, 0f, Mathf.Max(0f, contentW - area.width));
                ev.Use();
            }
            GUI.EndGroup();
        }

        bool DrawBar(Rect rect, string label, Color color, bool selected)
        {
            var c = GUI.color;
            GUI.color = selected ? Color.Lerp(color, Color.white, 0.5f) : color;
            GUI.Box(rect, GUIContent.none, Theme.Bar);
            GUI.color = c;
            GUI.Label(new Rect(rect.x + 4, rect.y + 4, Mathf.Max(0, rect.width - 6), rect.height - 6), label, Theme.BarLabel);
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && ev.button == 0 && rect.Contains(ev.mousePosition)) { ev.Use(); return true; }
            return false;
        }

        void SelectTimeline(object o)
        {
            _selClip = o as TakeClip;
            _selShot = o as Shot;
            _selCue = o as AudioCue;
            _app.Tools.ClearSelection();
            if (_selShot != null)
            {
                var cam = _app.FilmCameras.Find(_selShot.CameraId);
                _lastCamera = cam;
            }
        }

        string SelectionSummary()
        {
            if (_selClip != null) return $"Take '{_selClip.Label}' · Start {_selClip.Start:0.00}s · Länge {_selClip.Duration:0.00}s (ziehen zum Verschieben)";
            if (_selShot != null) return $"Shot {_selShot.Start:0.00}–{_selShot.End:0.00}s";
            if (_selCue != null) return $"Audio · Start {_selCue.Start:0.00}s";
            return "Klick auf die Zeitleiste = Cursor setzen · Balken anklicken = auswählen";
        }

        void DeleteTimelineSelection()
        {
            var seq = _app.Production.Sequence;
            if (_selClip != null) { seq.Clips.Remove(_selClip); _app.Sequence.Seek(_app.Sequence.Time); }
            if (_selShot != null) { seq.RemoveShot(_selShot); EventBus.Publish(new ShotsChangedEvent { ShotCount = seq.Shots.Count }); }
            if (_selCue != null) seq.Cues.Remove(_selCue);
            _selClip = null; _selShot = null; _selCue = null;
        }

        /// <summary>Shown in the inspector when a timeline item is selected.</summary>
        void InspectTimelineSelection()
        {
            if (_selShot != null)
            {
                var s = _selShot;
                GUILayout.Space(10);
                GUILayout.Label("Shot", Theme.Header);
                GUILayout.Label($"Start {s.Start:0.00}s", Theme.Small);
                s.Start = Mathf.Min(GUILayout.HorizontalSlider(s.Start, 0f, Mathf.Max(1f, _app.Production.Sequence.Duration)), s.End - 0.1f);
                GUILayout.Label($"Ende {s.End:0.00}s", Theme.Small);
                s.End = Mathf.Max(GUILayout.HorizontalSlider(s.End, 0f, Mathf.Max(1f, _app.Production.Sequence.Duration + 10f)), s.Start + 0.1f);
                bool fade = GUILayout.Toggle(s.TransitionIn == ShotTransition.Fade, " Aufblende (aus Schwarz)");
                s.TransitionIn = fade ? ShotTransition.Fade : ShotTransition.Cut;
                s.Dolly = GUILayout.Toggle(s.Dolly, " Kamerafahrt (Fahrt-Ende der Kamera)");
                if (_lastCamera != null && _lastCamera.Id != s.CameraId && GUILayout.Button("Kamera tauschen: " + _lastCamera.Label)) s.CameraId = _lastCamera.Id;
                var cam = _app.FilmCameras.Find(s.CameraId);
                if (cam != null && GUILayout.Button("Kamera bearbeiten")) _app.Tools.Select(cam);
            }
            else if (_selClip != null)
            {
                GUILayout.Space(10);
                GUILayout.Label("Take", Theme.Header);
                _selClip.Muted = GUILayout.Toggle(_selClip.Muted, " Stumm (ignorieren)");
                if (GUILayout.Button("Cursor an Take-Anfang")) _app.Sequence.Seek(_selClip.Start);
            }
            else if (_selCue != null)
            {
                GUILayout.Space(10);
                GUILayout.Label("Audio", Theme.Header);
                GUILayout.Label($"Lautstärke {_selCue.Volume:0.00}", Theme.Small);
                _selCue.Volume = GUILayout.HorizontalSlider(_selCue.Volume, 0f, 1f);
                GUILayout.Label("Sprecher: " + ActorName(_selCue.SpeakerActorId), Theme.Small);
            }
        }

        static string FormatTimeShort(float s)
        {
            int m = (int)(s / 60f);
            return m > 0 ? $"{m}:{(int)(s % 60):00}" : $"{s:0}s";
        }
    }
}
