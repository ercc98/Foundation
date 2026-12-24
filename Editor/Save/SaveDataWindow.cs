using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save.Editor
{
    /// <summary>Shows and deletes the save files of this project. It never edits them, and reading one changes nothing on disk.</summary>
    public sealed class SaveDataWindow : EditorWindow
    {
        private const int   TextLimit     = 200 * 1024;   // characters
        private const int   MaxLine       = 1000;         // longer lines are split: IMGUI cannot draw them
        private const float ListWidth     = 280f;
        private const float KeyColumn     = 180f;

        [SerializeField] private string selected;

        private List<SaveDataFile>         _files = new();
        private SaveDataFile               _file;
        private SaveFilePeek               _peek;
        private Dictionary<string, string> _values;
        private readonly List<string>      _lines = new();
        private bool                       _cut;
        private SaveSecuritySettings       _key;
        private GUIStyle                   _fileStyle;
        private Vector2                    _listScroll, _textScroll;

        private static string Root => Application.persistentDataPath;

        // Per project: the asset is remembered by GUID, never its passphrase.
        private static string KeyPref => $"ErccDev.SaveData.Key.{PlayerSettings.productGUID}";

        [MenuItem("ErccDev/Save/Save Data")]
        public static void Open() => GetWindow<SaveDataWindow>();

        private void OnEnable()
        {
            titleContent = new GUIContent("Save Data");
            minSize      = new Vector2(640f, 300f);
            _key         = AssetDatabase.LoadAssetAtPath<SaveSecuritySettings>(AssetDatabase.GUIDToAssetPath(EditorPrefs.GetString(KeyPref)));
            Refresh();
        }

        private void OnFocus() => Refresh();

        private void Refresh()
        {
            _files = SaveDataFiles.List(Root);
            Select(_files.Find(f => f.Path == selected));
        }

        private void Select(SaveDataFile file)
        {
            _file    = file;
            selected = file?.Path;
            _peek    = file is { Exists: true } ? SaveDataFiles.Read(file.Path, _key) : null;
            _values  = SaveDataFiles.StoreValues(_peek?.Text);
            _cut     = false;

            _lines.Clear();
            if (_peek?.Text != null) Split(SaveDataFiles.Pretty(_peek.Text, TextLimit, out _cut));
        }

        private void Split(string text)
        {
            foreach (var line in text.Split('\n'))
                for (int i = 0; i == 0 || i < line.Length; i += MaxLine)
                    _lines.Add(line.Substring(i, Mathf.Min(MaxLine, line.Length - i)));
        }

        // ---------- GUI ----------

        private void OnGUI()
        {
            DrawToolbar();
            if (EditorApplication.isPlaying)
                EditorGUILayout.HelpBox("The game is running and may write these files again after you delete them.", MessageType.Warning);

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawList();
                using (new EditorGUILayout.VerticalScope()) DrawFile();
            }
        }

        private void DrawToolbar()
        {
            using var bar = new EditorGUILayout.HorizontalScope(EditorStyles.toolbar);
            if (GUILayout.Button("Refresh", EditorStyles.toolbarButton)) Refresh();
            if (GUILayout.Button("Reveal in Folder", EditorStyles.toolbarButton)) EditorUtility.RevealInFinder(_file is { Exists: true } ? _file.Path : Root);

            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(_file == null))
                if (GUILayout.Button("Delete File", EditorStyles.toolbarButton)) DeleteFile();
            using (new EditorGUI.DisabledScope(_file is not { IsSlot: true }))
                if (GUILayout.Button("Delete Slot", EditorStyles.toolbarButton)) DeleteSlot();
            using (new EditorGUI.DisabledScope(_files.Count == 0))
                if (GUILayout.Button("Delete All", EditorStyles.toolbarButton)) DeleteAll();
        }

        private void DrawList()
        {
            using var scroll = new EditorGUILayout.ScrollViewScope(_listScroll, GUILayout.Width(ListWidth));
            _listScroll = scroll.scrollPosition;
            if (_files.Count == 0) EditorGUILayout.LabelField("No save files.");

            _fileStyle ??= new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft };

            string folder = null;
            foreach (var file in _files)
            {
                if (file.Folder != folder)
                {
                    folder = file.Folder;
                    EditorGUILayout.LabelField(folder.Length == 0 ? "Root" : file.IsSlot ? $"{folder} (slot)" : folder, EditorStyles.boldLabel);
                }

                string details = file.Exists ? $"{EditorUtility.FormatBytes(file.Size)}, {file.SavedAt:g}" : "missing, only its copies are left";
                if (GUILayout.Toggle(file == _file, new GUIContent($"{file.Name}\n{details}", file.Path), _fileStyle, GUILayout.Height(34f)) && file != _file)
                    Select(file);

                using (new EditorGUI.IndentLevelScope())
                    foreach (var sibling in file.Siblings)
                        EditorGUILayout.LabelField(Path.GetFileName(sibling), EditorStyles.miniLabel);
            }
        }

        private void DrawFile()
        {
            if (_file == null)
            {
                EditorGUILayout.LabelField("Select a file.");
                return;
            }
            if (_peek == null)
            {
                EditorGUILayout.HelpBox("The file is missing, but the game will load its .bak if there is one.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField(_peek.HasHeader
                ? $"Schema version {_peek.SchemaVersion}, gzip: {YesNo(_peek.Compressed)}, encrypted: {YesNo(_peek.Encrypted)}"
                : "Plain file, without a header");
            if (_peek.Encrypted) DrawKey();
            if (_peek.Error != null) EditorGUILayout.HelpBox(_peek.Error, MessageType.Error);

            if (_values != null)
            {
                DrawValues();
                return;
            }
            if (_cut) EditorGUILayout.HelpBox($"Only the first {TextLimit / 1024} KB are shown.", MessageType.Info);
            DrawRows(_lines.Count, (row, i) => EditorGUI.SelectableLabel(row, _lines[i]));
        }

        private void DrawKey()
        {
            var key = (SaveSecuritySettings)EditorGUILayout.ObjectField("Security settings", _key, typeof(SaveSecuritySettings), false);
            if (key == _key) return;

            _key = key;
            EditorPrefs.SetString(KeyPref, AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(key)));
            Select(_file);
        }

        private void DrawValues()
        {
            var keys = new List<string>(_values.Keys);
            DrawRows(keys.Count, (row, i) =>
            {
                string value = _values[keys[i]] ?? "";
                EditorGUI.SelectableLabel(new Rect(row.x, row.y, KeyColumn, row.height), keys[i], EditorStyles.boldLabel);
                EditorGUI.SelectableLabel(new Rect(row.x + KeyColumn, row.y, row.width - KeyColumn, row.height),
                                          value.Length > MaxLine ? value.Substring(0, MaxLine) + "..." : value);
            });
        }

        /// <summary>Draws only the visible rows, so a large file does not slow the window.</summary>
        private void DrawRows(int count, Action<Rect, int> draw)
        {
            float height = EditorGUIUtility.singleLineHeight;
            var   area   = GUILayoutUtility.GetRect(0f, 0f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            var   view   = new Rect(0f, 0f, Mathf.Max(area.width - 16f, 2000f), count * height);

            _textScroll = GUI.BeginScrollView(area, _textScroll, view);
            int first = Mathf.Max(0, (int)(_textScroll.y / height));
            int last  = Mathf.Min(count, first + (int)(area.height / height) + 2);
            for (int i = first; i < last; i++) draw(new Rect(4f, i * height, view.width, height), i);
            GUI.EndScrollView();
        }

        private static string YesNo(bool value) => value ? "yes" : "no";

        // ---------- Delete ----------

        private void DeleteFile()
            => Confirm($"Delete '{Label(_file)}' and its {_file.Siblings.Count} copies (.bak, .tmp, .corrupt)?", () => SaveDataFiles.Delete(Root, _file));

        private void DeleteSlot()
            => Confirm($"Delete the slot '{_file.Folder}' with all its files?", () => SaveDataFiles.DeleteSlot(Root, _file.Folder));

        private void DeleteAll()
        {
            var names = new List<string>();
            foreach (var file in _files)
            {
                string name = file.IsSlot ? file.Folder + " (slot)" : Label(file);
                if (!names.Contains(name)) names.Add(name);
            }
            const int shown = 15;
            string    list  = string.Join("\n", names.GetRange(0, Mathf.Min(shown, names.Count))) + (names.Count > shown ? $"\n... and {names.Count - shown} more" : "");
            Confirm($"Delete all the save data of this project?\n\n{list}", () => SaveDataFiles.DeleteAll(Root));
        }

        private static string Label(SaveDataFile file) => file.Folder.Length == 0 ? file.Name : $"{file.Folder}/{file.Name}";

        private void Confirm(string message, Action delete)
        {
            if (!EditorUtility.DisplayDialog("Save Data", message + "\n\nThis cannot be undone.", "Delete", "Cancel")) return;

            try                 { delete(); }
            catch (Exception e) { Debug.LogException(e); }
            Refresh();
            GUIUtility.ExitGUI();
        }
    }
}
