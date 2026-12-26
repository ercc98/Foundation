using System;
using UnityEditor;
using UnityEngine;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Editor
{
    /// <summary>A colour field per token, and what the palette check finds.</summary>
    [CustomEditor(typeof(UiPalette))]
    internal sealed class UiPaletteEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var palette = (UiPalette)target;

            foreach (var issue in UiPaletteCheck.Issues(palette)) EditorGUILayout.HelpBox(issue, MessageType.Warning);

            foreach (UiColorToken token in Enum.GetValues(typeof(UiColorToken)))
            {
                EditorGUI.BeginChangeCheck();
                var color = EditorGUILayout.ColorField(token.ToString(), palette.Get(token));
                if (!EditorGUI.EndChangeCheck()) continue;

                Undo.RecordObject(palette, "Set UI colour");
                palette.Set(token, color);
                EditorUtility.SetDirty(palette);
                Repaint();
            }
        }
    }
}
