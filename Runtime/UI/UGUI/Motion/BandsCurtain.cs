using System;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// Slanted bands side by side that cover from the top down, one after another, and leave the way they were going.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Bands Curtain")]
    public class BandsCurtain : UiCurtain
    {
        private const float Overlap = .1f, Margin = 4f;

        [SerializeField] internal UiSlant[] bands = Array.Empty<UiSlant>();
        [SerializeField] internal float slant = 14f, stagger = .05f;

        public override void Cover(Vector2 screenPoint, Action covered)
        {
            float time = Motion.cover;
            Animate(time, t => Pose(t, time, false), covered);
        }

        public override void Open(Action opened)
        {
            float time = Motion.open;
            Animate(time, t => Pose(t, time, true), opened);
        }

        internal override void Build()
            => bands = new[]
            {
                Part<UiSlant>("Band1", UiColorToken.Slab), Part<UiSlant>("Band2", UiColorToken.Accent), Part<UiSlant>("Band3", UiColorToken.Slab)
            };

        // The last band ends exactly at the time of the whole.
        private void Pose(float t, float time, bool leaving)
        {
            var area = Area;
            float lean  = area.height * Mathf.Tan(slant * Mathf.Deg2Rad);
            float total = area.width + lean + 2f * Margin;
            float step  = total / Mathf.Max(1, bands.Length);
            float wide  = step * (1f + Overlap) + lean;
            float each  = Mathf.Max(.01f, time - stagger * (bands.Length - 1));

            for (int i = 0; i < bands.Length; i++)
            {
                var band = bands[i];
                if (!band) continue;

                var rect = band.rectTransform;
                rect.anchorMin        = new Vector2(.5f, 0f);
                rect.anchorMax        = new Vector2(.5f, 1f);
                rect.sizeDelta        = new Vector2(wide, 2f);
                rect.anchoredPosition = new Vector2(-(total + lean) / 2f + step * (i - Overlap / 2f) + wide / 2f, 0f);

                float at = t >= 1f ? 1f : UiTween.EaseOut((t * time - stagger * i) / each, Motion.sharpness);
                band.Slant  = slant;
                band.Reveal = leaving ? 1f : at;
                band.Vanish = leaving ? at : 0f;
            }
        }
    }
}
