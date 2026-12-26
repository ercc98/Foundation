using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// A CanvasScaler whose unit is density independent, so a size in a design is the same size in the game.
    /// Phones give at least 360 units across the short side; tablets get slightly larger UI, not much more of it.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Canvas Scaler")]
    public class UiCanvasScaler : CanvasScaler
    {
        private const float MinUnits = 360f, TabletDp = 600f, TabletZoom = 1.35f;

        internal static float ShortSideUnits(float shortPx, float dpi)
        {
            if (dpi <= 0f) return MinUnits;

            float dp = shortPx / (dpi / 160f);
            return dp < TabletDp ? Mathf.Max(MinUnits, dp) : dp / TabletZoom;
        }

        internal static float Scale(Vector2 pixels, float dpi)
        {
            float shortPx = Mathf.Min(pixels.x, pixels.y);
            return shortPx / ShortSideUnits(shortPx, dpi);
        }

        protected override void HandleScaleWithScreenSize()
        {
            var canvas = GetComponent<Canvas>();
            float scale = Scale(canvas.renderingDisplaySize, Screen.dpi);
            if (scale <= 0f) return;

            SetScaleFactor(scale);
            SetReferencePixelsPerUnit(referencePixelsPerUnit);
        }

#if UNITY_EDITOR
        protected override void Reset()
        {
            base.Reset();
            uiScaleMode = ScaleMode.ScaleWithScreenSize;
        }
#endif
    }
}
