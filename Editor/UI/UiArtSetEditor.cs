using System.Linq;
using UnityEditor;
using UnityEngine;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Editor
{
    /// <summary>Every known key with its generic picture and a field for the game's.</summary>
    [CustomEditor(typeof(UiArtSet))]
    internal sealed class UiArtSetEditor : UnityEditor.Editor
    {
        private const float PictureSize = 48f;

        private string _newKey = "";

        public override void OnInspectorGUI()
        {
            var set = (UiArtSet)target;

            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(UiArtSet.fallback)));
            serializedObject.ApplyModifiedProperties();

            foreach (var key in UiArtKeyList.For(set)) Draw(set, key);

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                _newKey = EditorGUILayout.TextField("New key", _newKey);
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(_newKey)))
                {
                    if (!GUILayout.Button("Add", GUILayout.Width(60f))) return;
                    Set(set, new UiArtEntry { key = _newKey });
                    _newKey = "";
                }
            }
        }

        private static void Draw(UiArtSet set, string key)
        {
            bool own = set.entries.Any(e => e.key == key);
            var entry = own ? set.entries.First(e => e.key == key) : new UiArtEntry { key = key };

            using var box = new EditorGUILayout.HorizontalScope(EditorStyles.helpBox);
            var generic = default(UiArtEntry);
            if (set.fallback) set.fallback.TryGet(key, out generic);
            var picture = GUILayoutUtility.GetRect(PictureSize, PictureSize, GUILayout.ExpandWidth(false));
            var preview = generic.prefab ? AssetPreview.GetAssetPreview(generic.prefab)
                        : generic.sprite ? AssetPreview.GetAssetPreview(generic.sprite) : null;
            if (preview) GUI.DrawTexture(picture, preview, ScaleMode.ScaleToFit);

            using (new EditorGUILayout.VerticalScope())
            {
                EditorGUILayout.LabelField(key, own ? EditorStyles.boldLabel : EditorStyles.label);
                EditorGUI.BeginChangeCheck();
                entry.sprite = (Sprite)EditorGUILayout.ObjectField("Sprite", entry.sprite, typeof(Sprite), false,
                                                                   GUILayout.Height(EditorGUIUtility.singleLineHeight));
                entry.prefab = (GameObject)EditorGUILayout.ObjectField("Prefab", entry.prefab, typeof(GameObject), false);
                // Not on its own: an entry without art would hide the generic one.
                using (new EditorGUI.DisabledScope(!own))
                    entry.tint = EditorGUILayout.Toggle("Tint", own ? entry.tint : generic.tint);
                if (EditorGUI.EndChangeCheck())
                {
                    if (!own) entry.tint = generic.tint;
                    Set(set, entry);
                }
            }

            // An entry with no art shows nothing; removing it brings the generic art back.
            using (new EditorGUI.DisabledScope(!own))
                if (GUILayout.Button("×", GUILayout.Width(22f))) Remove(set, key);
        }

        internal static void Set(UiArtSet set, UiArtEntry entry)
        {
            Undo.RecordObject(set, "Set UI art");
            int at = set.entries.FindIndex(e => e.key == entry.key);
            if (at < 0) set.entries.Add(entry);
            else set.entries[at] = entry;
            EditorUtility.SetDirty(set);
        }

        internal static void Remove(UiArtSet set, string key)
        {
            Undo.RecordObject(set, "Remove UI art");
            set.entries.RemoveAll(e => e.key == key);
            EditorUtility.SetDirty(set);
        }
    }
}
