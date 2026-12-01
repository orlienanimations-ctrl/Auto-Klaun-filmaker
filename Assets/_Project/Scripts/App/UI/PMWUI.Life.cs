using PMW.Actors;
using PMW.Life;
using UnityEngine;

namespace PMW.App
{
    public sealed partial class PMWUI
    {
        bool _needsExpanded = true;

        /// <summary>Name, activity and need bars of the controlled character (top right).</summary>
        void DrawNeedsHud()
        {
            var actor = _app.Player.Character;
            var life = actor != null ? actor.GetComponent<CharacterLife>() : null;
            var settings = _app.Life != null ? _app.Life.Settings : null;
            if (actor == null) return;

            float hour = _app.Environment != null ? _app.Environment.Hour : 12f;
            string time = $"{Mathf.FloorToInt(hour):00}:{Mathf.FloorToInt(hour % 1f * 60f):00}";
            int rows = _needsExpanded && life != null && settings != null ? settings.Needs.Count : 0;
            float top = _app.Recorder.IsRecording ? 80f : 20f;
            var r = Panel(new Rect(W - 300, top, 280, 62 + rows * 24));
            GUI.Label(new Rect(r.x + 12, r.y + 6, 200, 24), actor.Label, Theme.Bold);
            GUI.Label(new Rect(r.xMax - 70, r.y + 6, 60, 24), time, Theme.Small);
            string activity = life != null && !string.IsNullOrEmpty(life.CurrentActivity)
                ? life.CurrentActivity + (string.IsNullOrEmpty(life.CurrentTarget) ? "" : " – " + life.CurrentTarget)
                : actor.CurrentVehicle != null ? "Fährt" : "Frei";
            GUI.Label(new Rect(r.x + 12, r.y + 32, r.width - 24, 22), activity, Theme.Small);
            if (rows == 0) return;
            float y = r.y + 58;
            foreach (var def in settings.Needs)
            {
                if (def == null) continue;
                float v = life.Get(def.Id);
                NeedBar(new Rect(r.x + 12, y, r.width - 24, 18), def, v);
                y += 24;
            }
        }

        static void NeedBar(Rect r, NeedDefinition def, float value)
        {
            GUI.Label(new Rect(r.x, r.y - 2, 90, 20), def.Label, Theme.Small);
            var bar = new Rect(r.x + 92, r.y + 3, r.width - 92, r.height - 6);
            GUI.Box(bar, GUIContent.none, Theme.Row);
            var c = GUI.color;
            GUI.color = value < def.CriticalBelow ? new Color(1f, 0.3f, 0.25f) : def.Color;
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(value / 100f), bar.height), Texture2D.whiteTexture);
            GUI.color = c;
        }

        void DrawInteractionMenu()
        {
            var p = _app.Player;
            int n = p.MenuOptions.Count;
            var r = Panel(new Rect(W / 2 - 220, H / 2 - 40, 440, 60 + n * 46), p.MenuTitle);
            float y = r.y + 46;
            for (int i = 0; i < n; i++)
            {
                var o = p.MenuOptions[i];
                GUI.enabled = o.Enabled;
                string label = $"{i + 1}.  {o.Label}" + (string.IsNullOrEmpty(o.Hint) ? "" : $"   ({o.Hint})");
                if (GUI.Button(new Rect(r.x + 14, y, r.width - 28, 40), label, i == 0 ? Theme.Accent : GUI.skin.button)) p.Choose(i);
                GUI.enabled = true;
                y += 46;
            }
            GUI.Label(new Rect(r.x, r.yMax + 4, r.width, 22), $"Ziffer oder Klick wählt · [{K(PMW.Core.PMWInput.Interact)}] / [{K(PMW.Core.PMWInput.Pause)}] schließt", Theme.Small);
        }

        /// <summary>Director inspector: needs and AI status of a character (editable).</summary>
        void InspectLife(Actor a)
        {
            var life = a != null ? a.GetComponent<CharacterLife>() : null;
            var settings = _app.Life != null ? _app.Life.Settings : null;
            if (life == null || settings == null) return;
            GUILayout.Space(8);
            GUILayout.Label("Bedürfnisse (Schieberegler = Wert setzen)", Theme.Bold);
            foreach (var def in settings.Needs)
            {
                if (def == null) continue;
                GUILayout.BeginHorizontal();
                GUILayout.Label(def.Label, Theme.Small, GUILayout.Width(80));
                float v = life.Get(def.Id);
                float nv = GUILayout.HorizontalSlider(v, 0f, 100f);
                GUILayout.Label(Mathf.RoundToInt(nv).ToString(), Theme.Small, GUILayout.Width(30));
                GUILayout.EndHorizontal();
                if (!Mathf.Approximately(nv, v)) life.Set(def.Id, nv);
            }
            var routine = life.Routine != null ? life.Routine : settings.DefaultRoutine;
            if (routine != null)
                GUILayout.Label("Tagesablauf jetzt: " + routine.LabelAt(_app.Environment != null ? _app.Environment.Hour : 12f), Theme.Small);
        }
    }
}
