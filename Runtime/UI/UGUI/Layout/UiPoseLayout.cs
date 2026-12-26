using System;
using System.Collections.Generic;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// Moves the pieces of a screen between portrait, compact and landscape. Put it on a full screen rect.
    /// Never list a rect that a layout group drives: move the group's parent.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UiPoseLayout : MonoBehaviour
    {
        private const float CompactBelow = 700f;

        [SerializeField] internal List<UiPoseEntry> entries = new();

        private bool _applied;

        public UiPose Pose { get; private set; }
        public event Action<UiPose> Changed;

        public static UiPose Of(Vector2 units)
            => units.x > units.y ? UiPose.Landscape
             : units.y < CompactBelow ? UiPose.Compact
             : UiPose.Portrait;

        private void OnEnable()                        => Apply();
        private void OnDisable()                       => _applied = false;
        private void OnRectTransformDimensionsChange() { if (isActiveAndEnabled) Apply(); }

        internal void Apply()
        {
            var size = ((RectTransform)transform).rect.size;
            if (size.x <= 0f || size.y <= 0f) return;

            var pose = Of(size);
            if (_applied && pose == Pose) return;

            _applied = true;
            Pose     = pose;
            foreach (var entry in entries)
                if (entry != null && entry.target) Place(entry.target, For(entry, pose));
            Changed?.Invoke(pose);
        }

        private static UiRectPose For(UiPoseEntry entry, UiPose pose) => pose switch
        {
            UiPose.Compact   when entry.hasCompact   => entry.compact,
            UiPose.Landscape when entry.hasLandscape => entry.landscape,
            _                                        => entry.portrait
        };

        private static void Place(RectTransform target, UiRectPose pose)
        {
            target.anchorMin        = pose.anchorMin;
            target.anchorMax        = pose.anchorMax;
            target.pivot            = pose.pivot;
            target.anchoredPosition = pose.position;
            target.sizeDelta        = pose.size;
            target.gameObject.SetActive(pose.visible);
        }
    }
}
