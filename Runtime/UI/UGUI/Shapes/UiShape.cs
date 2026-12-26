using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// Draws one shape of the style, slanted, cut or round, as a mesh with a soft edge. Its colour comes from the
    /// <see cref="ThemedGraphic"/> next to it. Without a style, or a shape for the slot, it is a plain rectangle.
    /// </summary>
    [ExecuteAlways]
    [AddComponentMenu("ErccDev/UI/Shape")]
    [RequireComponent(typeof(CanvasRenderer))]
    public class UiShape : MaskableGraphic
    {
        private static readonly List<Vector2> _outline = new();
        private static readonly Rect FullUv = new(0f, 0f, 1f, 1f);

        [SerializeField] private UiShapeSlot slot;
        [Tooltip("The shape it becomes as Morph goes to 1.")]
        [SerializeField] private UiShapeSlot morphTo;
        [SerializeField, Range(0f, 1f)] private float morph;
        [Tooltip("Drawn inside the shape, covering it without distortion. Full Rect sprites only.")]
        [SerializeField] private Sprite art;

        private readonly UiThemeLink _link = new();
        private bool  _landscape;
        private float _scale;

        public UiShapeSlot Slot    { get => slot;    set { if (slot == value) return;    slot = value;    SetVerticesDirty(); } }
        public UiShapeSlot MorphTo { get => morphTo; set { if (morphTo == value) return; morphTo = value; SetVerticesDirty(); } }

        /// <summary>0 is the shape of <see cref="Slot"/>, 1 the one of <see cref="MorphTo"/>.</summary>
        public float Morph
        {
            get => morph;
            set
            {
                value = Mathf.Clamp01(value);
                if (morph == value) return;
                morph = value;
                SetVerticesDirty();
            }
        }

        public Sprite Art { get => art; set { if (art == value) return; art = value; SetAllDirty(); } }

        public override Texture mainTexture => art ? art.texture : base.mainTexture;

        protected override void OnEnable()
        {
            base.OnEnable();
            _link.Bind(this, SetVerticesDirty);
            Canvas.preWillRenderCanvases += FollowCanvas;
        }

        protected override void OnDisable()
        {
            Canvas.preWillRenderCanvases -= FollowCanvas;
            _link.Unbind();
            base.OnDisable();
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            if (isActiveAndEnabled) _link.Bind(this, SetVerticesDirty);
        }

        // Unity does not tell a rect of a fixed size that its canvas turned or changed its scale.
        private void FollowCanvas()
        {
            if (_landscape == Landscape && _scale == Scale) return;
            _landscape = Landscape;
            _scale     = Scale;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            _landscape = Landscape;
            _scale     = Scale;
            UiShapeMesh.Outline(Def(slot), morphTo != UiShapeSlot.None ? Def(morphTo) : null, morph, GetPixelAdjustedRect(), _outline);

            var outer = art ? DataUtility.GetOuterUV(art) : default;
            UiShapeMesh.Fill(vh, _outline, color, _scale > 0f ? 1f / _scale : 1f,
                             art ? Rect.MinMaxRect(outer.x, outer.y, outer.z, outer.w) : FullUv, art ? art.rect.size : Vector2.zero);
        }

        private UiShapeDef Def(UiShapeSlot which)
        {
            var theme = _link.Theme;
            return theme && theme.style && theme.style.TryGetShape(which, Landscape, out var def) ? def : null;
        }

        private float Scale => canvas ? canvas.scaleFactor : 1f;

        // Of the canvas and not of the rect: a button is always wide.
        private bool Landscape
        {
            get
            {
                if (!canvas) return false;
                var size = ((RectTransform)canvas.rootCanvas.transform).rect.size;
                return size.x > size.y;
            }
        }
    }
}
