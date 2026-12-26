using System;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    public enum UiShapeKind { Polygon, Rounded, Ellipse }

    /// <summary>A point of a rect, from its bottom left: a fraction of its size plus units.</summary>
    [Serializable]
    public struct UiShapePoint
    {
        public Vector2 anchor, offset;

        public UiShapePoint(float x, float y, float offsetX = 0f, float offsetY = 0f)
        {
            anchor = new Vector2(x, y);
            offset = new Vector2(offsetX, offsetY);
        }

        internal readonly Vector2 In(Rect rect) => rect.min + Vector2.Scale(anchor, rect.size) + offset;
    }

    /// <summary>The outline of a cut shape. Only convex ones: it is drawn as a fan.</summary>
    [Serializable]
    public class UiShapeDef
    {
        public UiShapeKind kind = UiShapeKind.Rounded;
        [Tooltip("The box the shape is drawn in, from its bottom left to its top right corner. Left empty it is the whole rect.")]
        public UiShapePoint min, max = new(1f, 1f);
        [Tooltip("Polygon: the corners inside the box, convex and clockwise. None: the whole box.")]
        public UiShapePoint[] points = Array.Empty<UiShapePoint>();
        [Tooltip("Rounded: top left, top right, bottom right, bottom left, in units. Limited to half the short side.")]
        public Vector4 radii;
        [Tooltip("Ellipse: fractions of the box, which crops it.")]
        public Vector2 center = new(.5f, .5f), radius = new(.5f, .5f);
        [Tooltip("Degrees around the centre of the box: it turns first (positive is counterclockwise) and then leans (positive takes the top to the right).")]
        public float rotation, skew;
    }

    /// <summary>The shape of one slot, with another for a landscape canvas when it needs one.</summary>
    [Serializable]
    public struct UiShapeEntry
    {
        public UiShapeSlot slot;
        public UiShapeDef  shape;
        public bool        hasLandscape;
        public UiShapeDef  landscape;
    }
}
