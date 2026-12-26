using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using ErccDev.Foundation.UI.UGUI;
using T = ErccDev.Foundation.UI.UGUI.UiColorToken;

namespace ErccDev.Foundation.UI.Editor
{
    /// <summary>Reports text that is hard to read and function colours that changed their meaning. Changes nothing.</summary>
    internal static class UiPaletteCheck
    {
        private const float MinContrast = 4.5f, MaxGreyChroma = .05f;

        // Ink first, then what it is written on.
        private static readonly (T ink, T back)[] Pairs =
        {
            (T.Ink, T.Surface), (T.Ink, T.SurfaceAlt), (T.InkSoft, T.Surface), (T.InkSoft, T.SurfaceAlt),
            (T.SlabInk, T.Slab), (T.SlabInk, T.SlabAlt), (T.SlabSoft, T.Slab), (T.SlabSoft, T.SlabAlt),
            (T.Slab, T.Accent), (T.Slab, T.AccentLight), (T.Slab, T.Backdrop),
            (T.BestInk, T.Best), (T.TabInk, T.Tab), (T.ChipInk, T.Chip), (T.RewardInk, T.Reward), (T.ActiveInk, T.Active),
            (T.AdvanceInk, T.Advance), (T.SecondaryInk, T.Secondary), (T.LeaveInk, T.Leave), (T.DisabledInk, T.Disabled)
        };

        internal static List<string> Issues(UiPalette palette)
        {
            var issues = new List<string>();
            foreach (var (ink, back) in Pairs)
            {
                float contrast = Contrast(palette.Get(ink), palette.Get(back));
                if (contrast < MinContrast)
                    issues.Add($"{ink} on {back}: contrast {contrast.ToString("0.0", CultureInfo.InvariantCulture)}:1, needs 4.5:1.");
            }

            float advance = Oklch(palette.Get(T.Advance)).hue;
            if (advance < 125f || advance > 190f) issues.Add($"Advance should be green (hue 125 to 190), it is {advance:0}.");

            float secondary = Oklch(palette.Get(T.Secondary)).hue;
            if (secondary < 220f || secondary > 285f) issues.Add($"Secondary should be blue (hue 220 to 285), it is {secondary:0}.");

            float leave = Oklch(palette.Get(T.Leave)).hue;
            if (leave >= 40f && leave <= 345f) issues.Add($"Leave should be red (hue below 40 or above 345), it is {leave:0}.");

            float disabled = Oklch(palette.Get(T.Disabled)).chroma;
            if (disabled > MaxGreyChroma) issues.Add($"Disabled should be grey (chroma at most 0.05), it has {disabled.ToString("0.00", CultureInfo.InvariantCulture)}.");

            return issues;
        }

        private static float Contrast(Color a, Color b)
        {
            float first = Luminance(a), second = Luminance(b);
            return (Mathf.Max(first, second) + .05f) / (Mathf.Min(first, second) + .05f);
        }

        private static float Luminance(Color color)
        {
            var linear = color.linear;
            return .2126f * linear.r + .7152f * linear.g + .0722f * linear.b;
        }

        // Björn Ottosson's Oklab, in polar form.
        private static (float chroma, float hue) Oklch(Color color)
        {
            var c = color.linear;
            float l = Cbrt(.4122214708f * c.r + .5363325363f * c.g + .0514459929f * c.b);
            float m = Cbrt(.2119034982f * c.r + .6806995451f * c.g + .1073969566f * c.b);
            float s = Cbrt(.0883024619f * c.r + .2817188376f * c.g + .6299787005f * c.b);

            float a = 1.9779984951f * l - 2.4285922050f * m + .4505937099f * s;
            float b = .0259040371f * l + .7827717662f * m - .8086757660f * s;
            float hue = Mathf.Atan2(b, a) * Mathf.Rad2Deg;
            return (Mathf.Sqrt(a * a + b * b), hue < 0f ? hue + 360f : hue);
        }

        private static float Cbrt(float value) => Mathf.Pow(value, 1f / 3f);
    }
}
