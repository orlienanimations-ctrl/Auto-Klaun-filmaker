using System;
using System.Collections.Generic;
using System.Linq;
using PMW.Life;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace PMW.EditorTools
{
    /// <summary>
    /// Visual interaction editor: build interactions from building blocks without code.
    /// Left: templates · Middle: the block sequence (drag to reorder, drag blocks in from the palette) ·
    /// Right: settings of the selected block. "Auf Auswahl anwenden" assigns the template to scene objects.
    /// </summary>
    public sealed class InteractionEditorWindow : EditorWindow
    {
        const string DragKey = "PMW.InteractionStepType";

        List<InteractionDefinition> _defs = new List<InteractionDefinition>();
        InteractionDefinition _current;
        SerializedObject _so;
        ReorderableList _list;
        Vector2 _leftScroll, _midScroll, _rightScroll;
        string _filter = "";
        static List<(StepCategory cat, Type type, string name)> s_StepTypes;

        [MenuItem("PMW/Interaktions-Editor", priority = -97)]
        public static void Open() => GetWindow<InteractionEditorWindow>("PMW Interaktionen").minSize = new Vector2(980, 560);

        public static void Open(InteractionDefinition def)
        {
            var w = GetWindow<InteractionEditorWindow>("PMW Interaktionen");
            w.Select(def);
        }

        void OnEnable() => Refresh();
        void OnProjectChange() { Refresh(); Repaint(); }

        void Refresh()
        {
            _defs = InteractionAssets.AllDefinitions();
            if (_current == null && _defs.Count > 0) Select(_defs[0]);
        }

        static List<(StepCategory, Type, string)> StepTypes()
        {
            if (s_StepTypes != null) return s_StepTypes;
            s_StepTypes = new List<(StepCategory, Type, string)>();
            foreach (var t in TypeCache.GetTypesDerivedFrom<InteractionStep>())
            {
                if (t.IsAbstract || t.GetConstructor(Type.EmptyTypes) == null) continue;
                var inst = (InteractionStep)Activator.CreateInstance(t);
                s_StepTypes.Add((inst.Category, t, inst.DisplayName));
            }
            s_StepTypes.Sort((a, b) => a.Item1 != b.Item1 ? a.Item1.CompareTo(b.Item1) : string.CompareOrdinal(a.Item3, b.Item3));
            return s_StepTypes;
        }

        void Select(InteractionDefinition def)
        {
            _current = def;
            _so = def != null ? new SerializedObject(def) : null;
            _list = null;
            if (_so == null) return;
            var steps = _so.FindProperty("Steps");
            _list = new ReorderableList(_so, steps, true, true, false, true)
            {
                drawHeaderCallback = r => EditorGUI.LabelField(r, "Ablauf (ziehen zum Umsortieren, Bausteine von rechts hineinziehen)"),
                elementHeight = 36f,
                drawElementCallback = DrawElement,
                onRemoveCallback = l => { steps.DeleteArrayElementAtIndex(l.index); _so.ApplyModifiedProperties(); },
            };
        }

        void DrawElement(Rect r, int index, bool active, bool focused)
        {
            var el = _list.serializedProperty.GetArrayElementAtIndex(index);
            var step = el.managedReferenceValue as InteractionStep;
            if (step == null) { EditorGUI.LabelField(r, "(leerer Baustein)"); return; }
            var color = CategoryColor(step.Category);
            EditorGUI.DrawRect(new Rect(r.x, r.y + 3, 6, r.height - 6), color);
            var title = $"{index + 1}. {step.DisplayName}";
            EditorGUI.LabelField(new Rect(r.x + 12, r.y + 2, r.width - 12, 16), title, EditorStyles.boldLabel);
            string sum = step.Summary();
            if (step.OnlyIf != null && step.OnlyIf.IsSet) sum = "nur wenn " + step.OnlyIf.Summary() + (string.IsNullOrEmpty(sum) ? "" : " · " + sum);
            if (!string.IsNullOrEmpty(step.Note)) sum = step.Note + (string.IsNullOrEmpty(sum) ? "" : " · " + sum);
            EditorGUI.LabelField(new Rect(r.x + 12, r.y + 18, r.width - 12, 16), $"[{step.Category}] {sum}", EditorStyles.miniLabel);
        }

        static Color CategoryColor(StepCategory c)
        {
            switch (c)
            {
                case StepCategory.Voraussetzung: return new Color(0.85f, 0.35f, 0.3f);
                case StepCategory.Bewegung: return new Color(0.3f, 0.6f, 0.95f);
                case StepCategory.Animation: return new Color(0.6f, 0.45f, 0.95f);
                case StepCategory.Objektaktion: return new Color(0.95f, 0.65f, 0.2f);
                case StepCategory.Eingabe: return new Color(0.2f, 0.75f, 0.7f);
                case StepCategory.Zustand: return new Color(0.95f, 0.85f, 0.25f);
                case StepCategory.Ergebnis: return new Color(0.4f, 0.8f, 0.4f);
                default: return new Color(0.6f, 0.6f, 0.6f);
            }
        }

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                DrawTemplates(GUILayout.Width(240));
                DrawSequence(GUILayout.ExpandWidth(true));
                DrawPaletteAndInspector(GUILayout.Width(340));
            }
        }

        // ---- Left: templates ------------------------------------------------------------------

        void DrawTemplates(GUILayoutOption width)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, width))
            {
                EditorGUILayout.LabelField("Interaktionen (Vorlagen)", EditorStyles.boldLabel);
                _filter = EditorGUILayout.TextField(_filter);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Neu")) CreateNew(null);
                    GUI.enabled = _current != null;
                    if (GUILayout.Button("Duplizieren")) CreateNew(_current);
                    GUI.enabled = true;
                }
                if (_defs.Count == 0 && GUILayout.Button("Mitgelieferte Vorlagen anlegen")) { InteractionAssets.CreateTemplateAssets(); Refresh(); }
                _leftScroll = EditorGUILayout.BeginScrollView(_leftScroll);
                string lastCat = null;
                foreach (var d in _defs)
                {
                    if (d == null) continue;
                    if (!string.IsNullOrEmpty(_filter) && !(d.Label + d.Category + d.Id).ToLowerInvariant().Contains(_filter.ToLowerInvariant())) continue;
                    if (d.Category != lastCat) { EditorGUILayout.LabelField(d.Category, EditorStyles.miniBoldLabel); lastCat = d.Category; }
                    var style = d == _current ? EditorStyles.toolbarButton : EditorStyles.miniButton;
                    if (GUILayout.Toggle(d == _current, d.Label, style) && d != _current) Select(d);
                }
                EditorGUILayout.EndScrollView();
            }
        }

        void CreateNew(InteractionDefinition source)
        {
            PMWEditorUtil.EnsureFolder(PMWPaths.Interactions);
            var d = source != null ? Instantiate(source) : CreateInstance<InteractionDefinition>();
            string id = source != null ? source.Id + "_kopie" : "neue_interaktion";
            d.Id = id;
            if (source == null) { d.MenuLabel = "Neue Interaktion"; d.Steps.Add(new WalkToSlotStep { AlignToSlot = false }); d.Steps.Add(new PlayAnimationStep()); }
            else d.MenuLabel = source.MenuLabel + " (Kopie)";
            string path = AssetDatabase.GenerateUniqueAssetPath($"{PMWPaths.Interactions}/Interaction_{id}.asset");
            AssetDatabase.CreateAsset(d, path);
            var settings = PMWEditorUtil.Settings();
            if (!settings.Interactions.Contains(d)) { settings.Interactions.Add(d); EditorUtility.SetDirty(settings); }
            AssetDatabase.SaveAssets();
            Refresh();
            Select(d);
        }

        // ---- Middle: sequence --------------------------------------------------------------------

        void DrawSequence(GUILayoutOption width)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, width))
            {
                if (_current == null || _so == null) { EditorGUILayout.HelpBox("Links eine Interaktion wählen oder neu anlegen.", MessageType.Info); return; }
                _so.Update();
                EditorGUILayout.LabelField(_current.Label, EditorStyles.largeLabel);
                EditorGUILayout.PropertyField(_so.FindProperty("Id"));
                EditorGUILayout.PropertyField(_so.FindProperty("MenuLabel"), new GUIContent("Text im Menü"));
                EditorGUILayout.PropertyField(_so.FindProperty("Category"), new GUIContent("Gruppe"));
                EditorGUILayout.PropertyField(_so.FindProperty("Description"), new GUIContent("Beschreibung"));
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PropertyField(_so.FindProperty("AllowPlayer"), new GUIContent("Spieler"));
                    EditorGUILayout.PropertyField(_so.FindProperty("AllowNPC"), new GUIContent("NPCs"));
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PropertyField(_so.FindProperty("ShowWhenUnavailable"), new GUIContent("Ausgegraut zeigen"));
                    EditorGUILayout.PropertyField(_so.FindProperty("PlayerCanCancel"), new GUIContent("Abbrechbar"));
                }
                EditorGUILayout.PropertyField(_so.FindProperty("Effects"), new GUIContent("Bedürfnis-Effekte (am Ende)"), true);
                EditorGUILayout.PropertyField(_so.FindProperty("Tags"), new GUIContent("Stichworte (Tagesablauf)"), true);

                _midScroll = EditorGUILayout.BeginScrollView(_midScroll);
                _list.DoLayoutList();
                EditorGUILayout.EndScrollView();
                HandleDropOnSequence(GUILayoutUtility.GetLastRect());
                _so.ApplyModifiedProperties();

                EditorGUILayout.Space(4);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUI.enabled = Selection.gameObjects.Length > 0 && Selection.gameObjects.All(g => !EditorUtility.IsPersistent(g));
                    if (GUILayout.Button($"Auf Auswahl in der Szene anwenden ({Selection.gameObjects.Length})", GUILayout.Height(26)))
                        foreach (var go in Selection.gameObjects) InteractionAssets.ApplyToObject(go, _current);
                    GUI.enabled = true;
                    if (GUILayout.Button("Asset zeigen", GUILayout.Width(100))) EditorGUIUtility.PingObject(_current);
                }
                EditorGUILayout.HelpBox("Tipp: Objekte in der Hierarchy auswählen und „Anwenden“ – Tür-, Kühlschrank- und Stift-&-Zettel-Vorlagen statten das Objekt dabei automatisch aus (Zustände, Drehung, Stift/Zettel).", MessageType.None);
            }
        }

        void HandleDropOnSequence(Rect area)
        {
            var e = Event.current;
            if (!area.Contains(e.mousePosition)) return;
            if (!(DragAndDrop.GetGenericData(DragKey) is Type t)) return;
            if (e.type == EventType.DragUpdated) { DragAndDrop.visualMode = DragAndDropVisualMode.Copy; e.Use(); }
            if (e.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                int insertAt = Mathf.Clamp(_list.index >= 0 ? _list.index + 1 : _list.count, 0, _list.count);
                AddStep(t, insertAt);
                e.Use();
            }
        }

        void AddStep(Type t, int index = -1)
        {
            if (_so == null) return;
            var steps = _so.FindProperty("Steps");
            if (index < 0 || index > steps.arraySize) index = _list != null && _list.index >= 0 ? _list.index + 1 : steps.arraySize;
            steps.InsertArrayElementAtIndex(index);
            steps.GetArrayElementAtIndex(index).managedReferenceValue = Activator.CreateInstance(t);
            _so.ApplyModifiedProperties();
            if (_list != null) _list.index = index;
        }

        // ---- Right: palette + inspector -------------------------------------------------------

        void DrawPaletteAndInspector(GUILayoutOption width)
        {
            using (new EditorGUILayout.VerticalScope(width))
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Height(position.height * 0.45f)))
                {
                    EditorGUILayout.LabelField("Bausteine (klicken = einfügen, oder in den Ablauf ziehen)", EditorStyles.boldLabel);
                    _rightScroll = EditorGUILayout.BeginScrollView(_rightScroll);
                    StepCategory? last = null;
                    foreach (var (cat, type, name) in StepTypes())
                    {
                        if (last != cat) { var c = GUI.color; GUI.color = CategoryColor(cat); EditorGUILayout.LabelField(cat.ToString(), EditorStyles.miniBoldLabel); GUI.color = c; last = cat; }
                        var rect = GUILayoutUtility.GetRect(new GUIContent(name), EditorStyles.miniButton);
                        if (GUI.Button(rect, name, EditorStyles.miniButton)) AddStep(type);
                        var e = Event.current;
                        if (e.type == EventType.MouseDrag && rect.Contains(e.mousePosition))
                        {
                            DragAndDrop.PrepareStartDrag();
                            DragAndDrop.SetGenericData(DragKey, type);
                            DragAndDrop.objectReferences = new UnityEngine.Object[0];
                            DragAndDrop.StartDrag(name);
                            e.Use();
                        }
                    }
                    EditorGUILayout.EndScrollView();
                }

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField("Einstellungen des Bausteins", EditorStyles.boldLabel);
                    if (_list == null || _list.index < 0 || _list.index >= _list.count) { EditorGUILayout.HelpBox("Baustein im Ablauf anklicken.", MessageType.None); return; }
                    _so.Update();
                    var el = _list.serializedProperty.GetArrayElementAtIndex(_list.index);
                    var step = el.managedReferenceValue as InteractionStep;
                    if (step != null) EditorGUILayout.LabelField(step.DisplayName + "  [" + step.Category + "]", EditorStyles.miniBoldLabel);
                    var it = el.Copy();
                    var end = el.GetEndProperty();
                    bool enter = true;
                    while (it.NextVisible(enter) && !SerializedProperty.EqualContents(it, end))
                    {
                        EditorGUILayout.PropertyField(it, true);
                        enter = false;
                    }
                    _so.ApplyModifiedProperties();
                    EditorGUILayout.HelpBox("Variablen: {text}, {auswahl} … aus Eingabe-Bausteinen; {figur} = Name der Figur, {objekt} = Name des Objekts.", MessageType.None);
                }
            }
        }

        void OnSelectionChange() => Repaint();
    }
}
