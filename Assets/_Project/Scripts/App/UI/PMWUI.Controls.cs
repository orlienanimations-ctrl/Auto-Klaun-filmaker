using System.Collections.Generic;
using PMW.Core;
using UnityEngine;

namespace PMW.App
{
    public sealed partial class PMWUI
    {
        Vector2 _controlsScroll;
        InputCategory? _controlsFilter;

        /// <summary>Keybinding menu: every action, every keyboard/mouse binding, rebind with conflict check.</summary>
        void DrawControlsSettings(Rect r)
        {
            // Category filter
            float x = r.x;
            if (GUI.Button(new Rect(x, r.y, 90, 26), "Alle", _controlsFilter == null ? Theme.TabOn : Theme.Tab)) _controlsFilter = null;
            x += 94;
            foreach (InputCategory c in System.Enum.GetValues(typeof(InputCategory)))
            {
                if (GUI.Button(new Rect(x, r.y, 100, 26), c.ToString(), _controlsFilter == c ? Theme.TabOn : Theme.Tab)) _controlsFilter = c;
                x += 104;
            }

            var listRect = new Rect(r.x, r.y + 36, r.width, r.height - 86);
            var actions = new List<PMWAction>();
            foreach (var a in PMWInput.All) if (_controlsFilter == null || a.Category == _controlsFilter) actions.Add(a);
            float rowH = 34f;
            int rows = 0;
            foreach (var a in actions) rows += Mathf.Max(1, PMWInput.KeyboardBindingIndices(a.Action).Count);
            var content = new Rect(0, 0, listRect.width - 20, rows * rowH + 10);
            _controlsScroll = GUI.BeginScrollView(listRect, _controlsScroll, content);
            float y = 0;
            foreach (var a in actions)
            {
                var idx = PMWInput.KeyboardBindingIndices(a.Action);
                bool first = true;
                foreach (int i in idx)
                {
                    GUI.Box(new Rect(0, y, content.width, rowH - 4), GUIContent.none, Theme.Row);
                    if (first)
                    {
                        GUI.Label(new Rect(8, y + 4, 250, 24), a.Label, Theme.Bold);
                        GUI.Label(new Rect(262, y + 6, 80, 22), a.Category.ToString(), Theme.Small);
                    }
                    bool listening = PMWRebinder.Current == PMWRebinder.State.Listening && PMWRebinder.Action == a && PMWRebinder.BindingIndex == i;
                    string label = listening ? "Taste drücken … (Esc = Abbruch)" : PMWInput.BindingLabel(a.Action, i);
                    GUI.enabled = !PMWRebinder.IsBusy || listening;
                    if (GUI.Button(new Rect(350, y + 2, 230, 26), label, listening ? Theme.TabOn : GUI.skin.button)) PMWRebinder.Begin(a, i);
                    if (first && GUI.Button(new Rect(588, y + 2, 110, 26), "Standard")) PMWInput.ResetAction(a);
                    GUI.enabled = true;
                    first = false;
                    y += rowH;
                }
            }
            GUI.EndScrollView();

            float by = r.yMax - 40;
            GUI.enabled = !PMWRebinder.IsBusy;
            if (GUI.Button(new Rect(r.x, by, 150, 32), "Speichern", Theme.Accent)) { PMWInput.SaveSettings(); Notify.Show("Tastenbelegung gespeichert."); }
            if (GUI.Button(new Rect(r.x + 158, by, 200, 32), "Änderungen verwerfen")) PMWInput.LoadSettings();
            if (GUI.Button(new Rect(r.x + 366, by, 220, 32), "Alles auf Standard", Theme.Danger)) PMWInput.ResetAll();
            GUI.enabled = true;

            if (PMWRebinder.Current == PMWRebinder.State.Conflict) DrawConflictDialog();
        }

        void DrawConflictDialog()
        {
            var r = Panel(new Rect(W / 2 - 260, H / 2 - 110, 520, 220), "Tastenkonflikt");
            GUI.Label(new Rect(r.x + 16, r.y + 46, r.width - 32, 80), PMWRebinder.ConflictText(), Theme.Warn);
            float y = r.yMax - 52;
            if (GUI.Button(new Rect(r.x + 16, y, 150, 36), "Tauschen", Theme.Accent)) PMWRebinder.ResolveSwap();
            if (GUI.Button(new Rect(r.x + 176, y, 160, 36), "Beide behalten")) PMWRebinder.ResolveKeepBoth();
            if (GUI.Button(new Rect(r.x + 346, y, 158, 36), "Rückgängig")) PMWRebinder.ResolveUndo();
        }
    }
}
