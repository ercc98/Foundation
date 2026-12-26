using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// Turns a shape and a rect into an outline, and an outline into a mesh. The mesh has its own soft edge, one pixel
    /// wide: an overlay canvas gets no MSAA.
    /// </summary>
    internal static class UiShapeMesh
    {
        private const float SegmentUnits = 6f, MaxMiter = 4f, Tiny = .0001f;
        private const int   MinSegments = 4, MaxSegments = 48;

        private static readonly List<Vector2> _clip = new();

        // ---------- Outline ----------

        /// <summary>The corners, clockwise. With a second shape it blends towards it; shapes that do not match switch halfway.</summary>
        public static void Outline(UiShapeDef from, UiShapeDef to, float blend, Rect rect, List<Vector2> outline)
        {
            outline.Clear();
            if (rect.width <= 0f || rect.height <= 0f) return;

            if (to == null || blend <= 0f) to = from;
            else if (blend >= 1f)          from = to;
            else if (!Match(from, to))     from = to = blend < .5f ? from : to;

            Rect a = Box(from, rect), b = Box(to, rect);
            var box = new Rect(Vector2.Lerp(a.position, b.position, blend), Vector2.Lerp(a.size, b.size, blend));
            if (box.width <= 0f || box.height <= 0f) return;

            switch (from != null ? from.kind : UiShapeKind.Rounded)
            {
                case UiShapeKind.Polygon when Count(from) > 0:
                    for (int i = 0; i < from.points.Length; i++) Add(outline, Vector2.Lerp(from.points[i].In(a), to.points[i].In(b), blend));
                    break;
                case UiShapeKind.Ellipse:
                    Ellipse(box.min + Vector2.Scale(Vector2.Lerp(from.center, to.center, blend), box.size),
                            Vector2.Scale(Vector2.Lerp(from.radius, to.radius, blend), box.size), outline);
                    Crop(outline, box);
                    break;
                default:
                    Rounded(box, Vector4.Lerp(Limit(from, a), Limit(to, b), blend), outline);
                    break;
            }

            if (from != null) Lean(outline, box.center, Mathf.Lerp(from.rotation, to.rotation, blend), Mathf.Lerp(from.skew, to.skew, blend));
        }

        private static bool Match(UiShapeDef a, UiShapeDef b)
            => a != null && b != null && a.kind == b.kind && (a.kind != UiShapeKind.Polygon || Count(a) == Count(b));

        private static int Count(UiShapeDef def) => def.points?.Length ?? 0;

        private static Rect Box(UiShapeDef def, Rect rect)
        {
            if (def == null) return rect;
            Vector2 min = def.min.In(rect), max = def.max.In(rect);
            return min == max ? rect : Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Vector4 Limit(UiShapeDef def, Rect box)
        {
            if (def == null || def.kind != UiShapeKind.Rounded) return Vector4.zero;
            float half = Mathf.Min(box.width, box.height) / 2f;
            var r = def.radii;
            return new Vector4(Mathf.Clamp(r.x, 0f, half), Mathf.Clamp(r.y, 0f, half), Mathf.Clamp(r.z, 0f, half), Mathf.Clamp(r.w, 0f, half));
        }

        private static void Rounded(Rect box, Vector4 r, List<Vector2> outline)
        {
            Arc(new Vector2(box.xMin + r.x, box.yMax - r.x), Vector2.one * r.x, 180f, outline);
            Arc(new Vector2(box.xMax - r.y, box.yMax - r.y), Vector2.one * r.y, 90f, outline);
            Arc(new Vector2(box.xMax - r.z, box.yMin + r.z), Vector2.one * r.z, 0f, outline);
            Arc(new Vector2(box.xMin + r.w, box.yMin + r.w), Vector2.one * r.w, -90f, outline);
        }

        private static void Ellipse(Vector2 center, Vector2 radius, List<Vector2> outline)
        {
            for (float start = 180f; start > -180f; start -= 90f) Arc(center, radius, start, outline);
        }

        // A quarter turn, clockwise.
        private static void Arc(Vector2 center, Vector2 radius, float start, List<Vector2> outline)
        {
            float length = Mathf.Max(radius.x, radius.y) * Mathf.PI / 2f;
            int segments = length > 0f ? Mathf.Clamp(Mathf.CeilToInt(length / SegmentUnits), MinSegments, MaxSegments) : 0;
            for (int i = 0; i <= segments; i++)
            {
                float angle = (start - (segments > 0 ? 90f * i / segments : 0f)) * Mathf.Deg2Rad;
                Add(outline, center + new Vector2(Mathf.Cos(angle) * radius.x, Mathf.Sin(angle) * radius.y));
            }
        }

        private static void Crop(List<Vector2> outline, Rect box)
        {
            for (int side = 0; side < 4; side++)
            {
                _clip.Clear();
                for (int i = 0; i < outline.Count; i++)
                {
                    Vector2 p = outline[i], q = outline[(i + 1) % outline.Count];
                    float dp = Inside(p, box, side), dq = Inside(q, box, side);
                    if (dp >= 0f) Add(_clip, p);
                    if (dp >= 0f != dq >= 0f) Add(_clip, Vector2.Lerp(p, q, dp / (dp - dq)));
                }
                outline.Clear();
                outline.AddRange(_clip);
            }
        }

        private static float Inside(Vector2 p, Rect box, int side) => side switch
        {
            0 => p.x - box.xMin,
            1 => box.xMax - p.x,
            2 => p.y - box.yMin,
            _ => box.yMax - p.y
        };

        private static void Lean(List<Vector2> outline, Vector2 center, float rotation, float skew)
        {
            if (rotation == 0f && skew == 0f) return;

            float cos = Mathf.Cos(rotation * Mathf.Deg2Rad), sin = Mathf.Sin(rotation * Mathf.Deg2Rad), lean = Mathf.Tan(skew * Mathf.Deg2Rad);
            for (int i = 0; i < outline.Count; i++)
            {
                var p = outline[i] - center;
                p = new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos);
                outline[i] = center + new Vector2(p.x + p.y * lean, p.y);
            }
        }

        // Two equal corners have no edge between them, so no normal.
        private static void Add(List<Vector2> outline, Vector2 point)
        {
            if (outline.Count == 0 || (outline[^1] - point).sqrMagnitude > Tiny) outline.Add(point);
        }

        // ---------- Mesh ----------

        /// <summary>A fan, and around it a border <paramref name="pixel"/> wide that fades out. <paramref name="uv"/> is what the bounds show of the texture.</summary>
        public static void Fill(VertexHelper vh, List<Vector2> outline, Color32 color, float pixel, Rect uv, Vector2 art)
        {
            vh.Clear();
            int count = outline.Count;
            if (count > 1 && (outline[0] - outline[count - 1]).sqrMagnitude <= Tiny) count--;
            if (count < 3) return;

            var bounds = Bounds(outline);
            uv = Cover(uv, art, bounds.size);
            var clear = color;
            clear.a = 0;

            for (int i = 0; i < count; i++)
            {
                var p = outline[i];
                var mapped = Map(p, bounds, uv);
                vh.AddVert(p, color, mapped);
                vh.AddVert(p + Outward(outline[(i + count - 1) % count], p, outline[(i + 1) % count]) * pixel, clear, mapped);
            }

            for (int i = 0; i < count; i++)
            {
                int a = i * 2, b = (i + 1) % count * 2;
                if (i > 0 && i < count - 1) vh.AddTriangle(0, a, b);
                vh.AddTriangle(a, a + 1, b + 1);
                vh.AddTriangle(a, b + 1, b);
            }
        }

        // One unit away from both edges of a corner, less where it is very sharp.
        private static Vector2 Outward(Vector2 before, Vector2 at, Vector2 after)
        {
            Vector2 n = Normal(before, at), m = Normal(at, after), sum = n + m;
            float dot = 1f + Vector2.Dot(n, m);
            return dot > Tiny ? Vector2.ClampMagnitude(sum / dot, MaxMiter) : n;
        }

        // Clockwise: outside is on the left.
        private static Vector2 Normal(Vector2 from, Vector2 to)
        {
            var edge = (to - from).normalized;
            return new Vector2(-edge.y, edge.x);
        }

        private static Rect Bounds(List<Vector2> outline)
        {
            Vector2 min = outline[0], max = outline[0];
            foreach (var p in outline)
            {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // The middle of the art: all of its height or all of its width, never stretched.
        private static Rect Cover(Rect uv, Vector2 art, Vector2 size)
        {
            if (art.x <= 0f || art.y <= 0f || size.x <= 0f || size.y <= 0f) return uv;

            float shown = size.x / size.y / (art.x / art.y);
            var part = new Vector2(uv.width * Mathf.Min(1f, shown), uv.height * Mathf.Min(1f, 1f / shown));
            return new Rect(uv.center - part / 2f, part);
        }

        private static Vector2 Map(Vector2 p, Rect from, Rect to)
            => to.min + new Vector2((p.x - from.xMin) / from.width * to.width, (p.y - from.yMin) / from.height * to.height);
    }
}
