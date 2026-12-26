using UnityEditor;
using UnityEngine;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Editor
{
    /// <summary>One capture button per pose: arrange the pieces in the scene, then store where they are.</summary>
    [CustomEditor(typeof(UiPoseLayout))]
    internal sealed class UiPoseLayoutEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space();
            using var row = new EditorGUILayout.HorizontalScope();
            foreach (var pose in new[] { UiPose.Portrait, UiPose.Compact, UiPose.Landscape })
                if (GUILayout.Button("Capture " + pose)) Capture((UiPoseLayout)target, pose);
        }

        internal static void Capture(UiPoseLayout layout, UiPose pose)
        {
            Undo.RecordObject(layout, "Capture " + pose);
            foreach (var entry in layout.entries)
            {
                if (entry == null || !entry.target) continue;
                var rect = Read(entry.target);
                switch (pose)
                {
                    case UiPose.Compact:   entry.compact   = rect; entry.hasCompact   = true; break;
                    case UiPose.Landscape: entry.landscape = rect; entry.hasLandscape = true; break;
                    default:               entry.portrait  = rect; break;
                }
            }
            EditorUtility.SetDirty(layout);
            PrefabUtility.RecordPrefabInstancePropertyModifications(layout);
        }

        private static UiRectPose Read(RectTransform target) => new()
        {
            anchorMin = target.anchorMin,
            anchorMax = target.anchorMax,
            pivot     = target.pivot,
            position  = target.anchoredPosition,
            size      = target.sizeDelta,
            visible   = target.gameObject.activeSelf
        };
    }
}
