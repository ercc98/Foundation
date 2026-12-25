using System;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>How a screen is arranged.</summary>
    public enum UiPose { Portrait, Compact, Landscape }

    /// <summary>Where a piece sits in one pose.</summary>
    [Serializable]
    public struct UiRectPose
    {
        public Vector2 anchorMin, anchorMax, pivot, position, size;
        public bool    visible;
    }

    /// <summary>A piece and its place in each pose. A pose it does not have uses the portrait one.</summary>
    [Serializable]
    public class UiPoseEntry
    {
        public RectTransform target;
        public UiRectPose    portrait, compact, landscape;
        public bool          hasCompact, hasLandscape;
    }
}
