using UnityEngine;

namespace ErccDev.Foundation.Core.Tutorial.UGUI
{
    /// <summary>Where the overlay's pieces go. Pure, all rects in the same space.</summary>
    internal static class TutorialLayout
    {
        /// <summary>The rect moved inside the bounds; one that is larger sticks to the bounds' lower left corner.</summary>
        public static Rect Clamp(Rect rect, Rect bounds)
        {
            rect.x = Mathf.Max(bounds.xMin, Mathf.Min(rect.x, bounds.xMax - rect.width));
            rect.y = Mathf.Max(bounds.yMin, Mathf.Min(rect.y, bounds.yMax - rect.height));
            return rect;
        }

        /// <summary>Center of the bubble: beside the target on the side with more room, in the upper part without one.</summary>
        public static Vector2 PlaceBubble(Rect? target, Vector2 size, Rect safe, float gap)
        {
            var center = new Vector2(safe.center.x, safe.yMin + safe.height * 0.75f);
            if (target is Rect t)
            {
                bool above = safe.yMax - t.yMax >= t.yMin - safe.yMin;
                center = new Vector2(t.center.x, above ? t.yMax + gap + size.y * 0.5f : t.yMin - gap - size.y * 0.5f);
            }
            return Clamp(new Rect(center - size * 0.5f, size), safe).center;
        }
    }
}
