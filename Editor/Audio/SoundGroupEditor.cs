using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ErccDev.Foundation.Audio.Editor
{
    /// <summary>The default SoundGroup inspector, plus a box with its problems and a preview of each entry.</summary>
    [CustomEditor(typeof(SoundGroup), true), CanEditMultipleObjects]
    internal class SoundGroupEditor : UnityEditor.Editor
    {
        private const string RawClip = "Plays the clip as it is: the volume, pitch and random variation of the entry are not applied.";

        private static readonly GUIContent PlayLabel = new("Play", RawClip);
        private static readonly GUIContent StopLabel = new("Stop");
        private static bool _open = true;

        private readonly Dictionary<int, int> _nextClip = new();   // element -> variation that plays next
        private bool _previewed;

        public override void OnInspectorGUI()
        {
            foreach (SoundGroup group in targets) DrawProblems(group);

            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck()) SoundIdIndex.Invalidate();   // the asset is not saved yet, so there is no import

            if (targets.Length == 1 && ClipPreview.Default.Available) DrawPreview((SoundGroup)target);
        }

        private void OnDisable()
        {
            if (_previewed) ClipPreview.Default.Stop();
        }

        private void DrawProblems(SoundGroup group)
        {
            var problems = SoundGroupValidator.FindProblems(group);
            if (problems.Count == 0) return;
            string title = targets.Length > 1 ? group.name + "\n" : "";
            EditorGUILayout.HelpBox(title + string.Join("\n", problems), MessageType.Error);
        }

        // ---------- Preview ----------
        private void DrawPreview(SoundGroup group)
        {
            if (group.entries == null || group.entries.Length == 0) return;

            EditorGUILayout.Space();
            _open = EditorGUILayout.Foldout(_open, "Preview", true);
            if (!_open) return;

            for (int i = 0; i < group.entries.Length; i++)
            {
                var entry = group.entries[i];
                using var row = new EditorGUILayout.HorizontalScope();
                EditorGUILayout.LabelField(string.IsNullOrEmpty(entry.id) ? $"Element {i}" : entry.id);

                using (new EditorGUI.DisabledScope(!entry.HasClip))
                    if (GUILayout.Button(PlayLabel, EditorStyles.miniButtonLeft, GUILayout.Width(48f))) Play(entry, i);
                if (GUILayout.Button(StopLabel, EditorStyles.miniButtonRight, GUILayout.Width(48f))) ClipPreview.Default.Stop();
            }
        }

        private void Play(SoundEntry entry, int index)
        {
            _nextClip.TryGetValue(index, out int turn);
            _nextClip[index] = turn + 1;
            _previewed       = true;
            ClipPreview.Default.Play(ClipAt(entry, turn));
        }

        /// <summary>The clip and its variations in turn, skipping empty slots.</summary>
        internal static AudioClip ClipAt(SoundEntry entry, int turn)
        {
            var clips = new List<AudioClip>();
            if (entry.clip != null) clips.Add(entry.clip);
            if (entry.variations != null)
                foreach (var v in entry.variations) if (v != null) clips.Add(v);
            return clips.Count == 0 ? null : clips[turn % clips.Count];
        }
    }
}
