using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>A leaning parallelogram that fills its rect, cut from above or below, with an optional tiled texture.</summary>
    [AddComponentMenu("ErccDev/UI/Slant")]
    [RequireComponent(typeof(CanvasRenderer))]
    public class UiSlant : MaskableGraphic
    {
        private static readonly List<Vector2> _outline = new();

        [Tooltip("Degrees; positive: the top goes right.")]
        [SerializeField] private float slant;
        [SerializeField, Range(0f, 1f)] private float reveal = 1f, vanish;

        private Texture _pattern;
        private float   _tile;

        public float Slant  { get => slant;  set { if (slant == value) return;  slant = value;  SetVerticesDirty(); } }
        /// <summary>How much is drawn, from the top down.</summary>
        public float Reveal { get => reveal; set { if (reveal == value) return; reveal = value; SetVerticesDirty(); } }
        /// <summary>How much is gone again, from the top down.</summary>
        public float Vanish { get => vanish; set { if (vanish == value) return; vanish = value; SetVerticesDirty(); } }

        public override Texture mainTexture => _pattern ? _pattern : base.mainTexture;

        /// <summary>A repeating texture, <paramref name="tile"/> units wide and high; null draws plain.</summary>
        public void SetPattern(Texture pattern, float tile)
        {
            _pattern = pattern;
            _tile    = tile;
            SetAllDirty();
        }

        internal void Outline(List<Vector2> outline)
        {
            outline.Clear();
            var rect = GetPixelAdjustedRect();
            float top = rect.yMax - rect.height * Mathf.Clamp01(vanish), bottom = rect.yMax - rect.height * Mathf.Clamp01(reveal);
            if (top - bottom <= .001f || rect.width <= 0f) return;

            float lean = rect.height * Mathf.Tan(slant * Mathf.Deg2Rad);
            float flat = rect.width - Mathf.Abs(lean);
            float low  = rect.xMin + Mathf.Max(0f, -lean);
            float Left(float y) => low + lean * (y - rect.yMin) / rect.height;

            outline.Add(new Vector2(Left(bottom), bottom));
            outline.Add(new Vector2(Left(top), top));
            outline.Add(new Vector2(Left(top) + flat, top));
            outline.Add(new Vector2(Left(bottom) + flat, bottom));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            Outline(_outline);
            float scale = canvas ? canvas.scaleFactor : 1f;
            var size = rectTransform.rect.size;
            var uv = _pattern && _tile > 0f ? new Rect(0f, 0f, size.x / _tile, size.y / _tile) : new Rect(0f, 0f, 1f, 1f);
            UiShapeMesh.Fill(vh, _outline, color, scale > 0f ? 1f / scale : 1f, uv, Vector2.zero);
        }
    }
}
