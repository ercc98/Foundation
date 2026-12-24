using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.Core.Tutorial.UGUI
{
    /// <summary>
    /// Dims its rect around a rectangular hole, with four quads and no stencil or shader. As a raycast target it
    /// blocks taps everywhere but in the hole. Without a hole it draws and blocks nothing.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TutorialDimmer : MaskableGraphic, ICanvasRaycastFilter
    {
        Rect? _hole;

        /// <summary>The hole in local space, or null.</summary>
        internal Rect? Hole => _hole;

        /// <summary>Rebuilds the mesh only when the hole appears, goes or moves more than half a pixel.</summary>
        public void SetHole(Rect? local)
        {
            if (Same(_hole, local)) return;
            _hole = local;
            SetVerticesDirty();
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
            => _hole.HasValue
               && RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out var local)
               && !_hole.Value.Contains(local);

        bool Same(Rect? a, Rect? b)
        {
            if (!a.HasValue || !b.HasValue) return a.HasValue == b.HasValue;

            float tolerance = canvas ? 0.5f / canvas.scaleFactor : 0.5f;
            Rect  x = a.Value, y = b.Value;
            return Mathf.Abs(x.xMin - y.xMin) <= tolerance && Mathf.Abs(x.yMin - y.yMin) <= tolerance
                && Mathf.Abs(x.xMax - y.xMax) <= tolerance && Mathf.Abs(x.yMax - y.yMax) <= tolerance;
        }

        // ---------- Mesh ----------

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!(_hole is Rect hole)) return;

            var outer = rectTransform.rect;
            float left   = Mathf.Clamp(hole.xMin, outer.xMin, outer.xMax);
            float right  = Mathf.Clamp(hole.xMax, outer.xMin, outer.xMax);
            float bottom = Mathf.Clamp(hole.yMin, outer.yMin, outer.yMax);
            float top    = Mathf.Clamp(hole.yMax, outer.yMin, outer.yMax);

            AddQuad(vh, outer.xMin, top,        outer.xMax, outer.yMax);
            AddQuad(vh, outer.xMin, outer.yMin, outer.xMax, bottom);
            AddQuad(vh, outer.xMin, bottom,     left,       top);
            AddQuad(vh, right,      bottom,     outer.xMax, top);
        }

        void AddQuad(VertexHelper vh, float xMin, float yMin, float xMax, float yMax)
        {
            if (xMax <= xMin || yMax <= yMin) return;

            int     i    = vh.currentVertCount;
            Color32 tint = color;
            vh.AddVert(new Vector3(xMin, yMin), tint, Vector2.zero);
            vh.AddVert(new Vector3(xMin, yMax), tint, Vector2.zero);
            vh.AddVert(new Vector3(xMax, yMax), tint, Vector2.zero);
            vh.AddVert(new Vector3(xMax, yMin), tint, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i + 2, i + 3, i);
        }
    }
}
