using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// The button of the cut looks: a flat face over a strip cut at another angle. Pressing moves the drawing and turns
    /// the strip until both match; letting go flashes the face. Everything else is <see cref="UiButton"/>.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Cut Button")]
    public class UiCutButton : UiButton
    {
        private const float FlashTo = .35f, FlashFor = 1f / 3f;

        private static readonly Vector2 PressBy = new(3f, -2f);

        [Tooltip("Under the face. Its parent holds the whole drawing, and moves with a press.")]
        [SerializeField] internal UiShape strip;

        private bool _moved, _flashing;
        private Vector2 _position;
        private Color _faceColor, _flashColor;

        protected override void ApplyPress(float pressed01)
        {
            Flash(false);
            Pose(pressed01);
            PoseIcon(pressed01);
        }

        protected override void ApplyRelease(float t01)
        {
            Flash(t01 < FlashFor);
            Pose(1f - t01);
            PoseIcon(Mathf.Clamp01(2f * (1f - t01)));
        }

        private void Pose(float pressed01)
        {
            if (!strip) return;
            strip.Morph = pressed01;

            // Never the button itself: its touch area stays where it is.
            if (strip.transform.parent == transform || strip.transform.parent is not RectTransform drawing) return;
            if (!_moved) _position = drawing.anchoredPosition;
            _moved = pressed01 > 0f;
            drawing.anchoredPosition = _position + PressBy * pressed01;
        }

        // Another colour than the flash means someone painted the face since: that one is the good one.
        private void Flash(bool on)
        {
            if (!Face) return;
            if (_flashing && Face.color != _flashColor) _flashing = false;
            if (on == _flashing) return;

            if (on)
            {
                _faceColor  = Face.color;
                _flashColor = Color.Lerp(_faceColor, new Color(1f, 1f, 1f, _faceColor.a), FlashTo);
            }
            _flashing  = on;
            Face.color = on ? _flashColor : _faceColor;
        }
    }
}
