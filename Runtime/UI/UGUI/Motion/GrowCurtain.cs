using System;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    public enum GrowExit { Shrink, RollAway }

    /// <summary>A circle that grows from the last touch and shrinks to the centre, or rolls away to the right.</summary>
    [AddComponentMenu("ErccDev/UI/Grow Curtain")]
    public class GrowCurtain : UiCurtain
    {
        private const float RollTo = .26f, RollAt = .45f, EmblemSize = 160f;

        [SerializeField] internal UiDisc    disc;
        [SerializeField] internal ThemedArt emblem;
        [SerializeField] internal GrowExit  exit;

        public override void Cover(Vector2 screenPoint, Action covered)
        {
            Canvas.ForceUpdateCanvases();
            var canvas = GetComponentInParent<Canvas>();
            var camera = canvas && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screenPoint, camera, out var from)) from = default;

            Animate(Motion.cover, t =>
            {
                float eased = UiTween.EaseOut(t, Motion.sharpness);
                Pose(from, Reach(from) * eased, eased);
            }, covered);
        }

        public override void Open(Action opened)
        {
            if (exit == GrowExit.Shrink)
            {
                Animate(Motion.open, t =>
                {
                    float left = 1f - UiTween.EaseOut(t, Motion.sharpness);
                    Pose(default, Reach(default) * left, left);
                }, opened);
                return;
            }

            Animate(Motion.open, t =>
            {
                float small = Area.size.magnitude * RollTo;
                if (t < RollAt) Pose(default, Mathf.Lerp(Reach(default), small, UiTween.EaseOut(t / RollAt, Motion.sharpness)), 1f);
                else
                {
                    float u = (t - RollAt) / (1f - RollAt);
                    var away = new Vector2((Area.width / 2f + small + 2f) * u * u, 0f);
                    Pose(away, small, 1f, away);   // the emblem leaves with the disc
                }
            }, opened);
        }

        internal override void Build()
        {
            disc   = Part<UiDisc>("Disc", UiColorToken.Tab);
            emblem = Emblem(UiColorToken.TabInk, EmblemSize);
        }

        // Far enough to cover the farthest corner, also between two of its straight sides.
        private float Reach(Vector2 from)
        {
            var area = Area;
            var far = new Vector2(Mathf.Max(from.x - area.xMin, area.xMax - from.x), Mathf.Max(from.y - area.yMin, area.yMax - from.y));
            return far.magnitude / Mathf.Cos(Mathf.PI / UiDisc.Segments) + 1f;
        }

        private void Pose(Vector2 center, float radius, float emblemScale, Vector2 emblemAt = default)
        {
            if (disc) disc.Set(center, radius);
            if (!emblem) return;
            var rect = (RectTransform)emblem.transform;
            rect.anchoredPosition = emblemAt;
            rect.localScale       = Vector3.one * emblemScale;
        }
    }
}
