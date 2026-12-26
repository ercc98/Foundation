using System;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// A slanted band that crosses the screen: in by one side, still while it covers everything, out by the other. Its
    /// edges are tiled with the <c>curtain/pattern</c> art, or plain without one.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Sweep Curtain")]
    public class SweepCurtain : UiCurtain
    {
        private const float Seam = 1f, EmblemSize = 160f;

        [SerializeField] internal float slant = 12f, edgeWidth = 72f, tile = 48f;
        [SerializeField] internal bool  rightToLeft;
        [SerializeField] internal ThemedArt emblem;
        [SerializeField] internal UiSlant   body, frontEdge, backEdge;

        private float Side => rightToLeft ? -1f : 1f;

        public override void Cover(Vector2 screenPoint, Action covered)
        {
            ShowPattern();
            Animate(Motion.cover, t => Pose(-Side * (1f - UiTween.EaseOut(t, Motion.sharpness))), covered);
        }

        public override void Open(Action opened) => Animate(Motion.open, t => Pose(Side * UiTween.EaseOut(t, Motion.sharpness)), opened);

        internal override void Build()
        {
            body      = Part<UiSlant>("Body", UiColorToken.Tab);
            frontEdge = Part<UiSlant>("FrontEdge", UiColorToken.TabInk);
            backEdge  = Part<UiSlant>("BackEdge", UiColorToken.TabInk);
            emblem    = Emblem(UiColorToken.TabInk, EmblemSize);
        }

        // An atlas cannot be tiled: a packed sprite leaves the edge plain.
        private void ShowPattern()
        {
            var theme = UiThemeLink.ThemeOf(this);
            Sprite sprite = theme && theme.art && theme.art.TryGet(UiArtKeys.CurtainPattern, out var entry) ? entry.sprite : null;
            var texture = sprite && !sprite.packed ? sprite.texture : null;

            if (frontEdge) frontEdge.SetPattern(texture, tile);
            if (backEdge)  backEdge.SetPattern(texture, tile);
        }

        // 0 covers the screen; -1 and 1 are just outside its left and its right.
        private void Pose(float at)
        {
            var area = Area;
            float lean = area.height * Mathf.Tan(slant * Mathf.Deg2Rad);
            float wide = area.width + 2f * edgeWidth + lean;   // the flat side of the band
            float left = -(wide + lean) / 2f;
            float x    = at * (area.width / 2f - left + edgeWidth + 1f);

            Place(body, x + left, wide);
            Place(frontEdge, x + left + wide - Seam, edgeWidth + Seam);
            Place(backEdge, x + left - edgeWidth, edgeWidth + Seam);

            if (emblem) ((RectTransform)emblem.transform).anchoredPosition = new Vector2(x, 0f);
        }

        private void Place(UiSlant part, float left, float flat)
        {
            if (!part) return;
            float lean = Area.height * Mathf.Tan(slant * Mathf.Deg2Rad);

            var rect = part.rectTransform;
            rect.anchorMin        = new Vector2(.5f, 0f);
            rect.anchorMax        = new Vector2(.5f, 1f);
            rect.sizeDelta        = new Vector2(flat + lean, 0f);
            rect.anchoredPosition = new Vector2(left + (flat + lean) / 2f, 0f);
            part.Slant            = slant;
        }
    }
}
