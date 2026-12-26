using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>A circle as a mesh, sharp at any size, wherever its centre is.</summary>
    [AddComponentMenu("ErccDev/UI/Disc")]
    [RequireComponent(typeof(CanvasRenderer))]
    public class UiDisc : MaskableGraphic
    {
        internal const int Segments = 96;

        private static readonly List<Vector2> _outline = new();

        private Vector2 _center;
        private float   _radius;

        /// <summary>In the space of this rect, around its pivot.</summary>
        public void Set(Vector2 center, float radius)
        {
            _center = center;
            _radius = radius;
            SetVerticesDirty();
        }

        internal void Outline(List<Vector2> outline)
        {
            outline.Clear();
            if (_radius <= 0f) return;

            for (int i = 0; i < Segments; i++)
            {
                float angle = -2f * Mathf.PI * i / Segments;   // clockwise
                outline.Add(_center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _radius);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            Outline(_outline);
            float scale = canvas ? canvas.scaleFactor : 1f;
            UiShapeMesh.Fill(vh, _outline, color, scale > 0f ? 1f / scale : 1f, new Rect(0f, 0f, 1f, 1f), Vector2.zero);
        }
    }
}
