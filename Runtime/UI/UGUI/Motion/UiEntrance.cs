using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    public enum UiEntranceKind { Fade, Pop, Rise, SlideIn, FromLeft, FromRight, FromTop, Slam }

    /// <summary>
    /// How one piece of a screen comes in; its screen plays it. Put it on a child that no layout group and no other
    /// animation moves.
    /// </summary>
    public class UiEntrance : MonoBehaviour
    {
        private const float PopScale = .86f, SlamScale = 1.7f, RiseBy = 24f, SlideBy = 60f;

        public UiEntranceKind kind;
        public int   order;
        public float delay, duration = 1f;

        private Coroutine   _tween;
        private CanvasGroup _group;
        private Vector2     _position;
        private Vector3     _scale;
        private float       _alpha;
        private bool        _playing;

        internal void Play(UiMotion motion)
        {
            Restore();
            if (!isActiveAndEnabled) return;

            Capture();
            float wait = delay + order * motion.step;
            float time = motion.enter * duration;
            float total = wait + time;

            Apply(0f, motion);
            _playing = true;
            _tween = UiTween.Run(this, total, t => Apply(time > 0f ? Mathf.Clamp01((t * total - wait) / time) : t < 1f ? 0f : 1f, motion), Restore);
        }

        private void OnDisable() => Restore();

        private bool Fades => kind is UiEntranceKind.Fade or UiEntranceKind.Pop or UiEntranceKind.SlideIn or UiEntranceKind.Slam;
        private bool Moves => kind is UiEntranceKind.Rise or UiEntranceKind.SlideIn or UiEntranceKind.FromLeft or UiEntranceKind.FromRight or UiEntranceKind.FromTop;
        private bool Grows => kind is UiEntranceKind.Pop or UiEntranceKind.Slam;

        private void Capture()
        {
            var rect = (RectTransform)transform;
            _position = rect.anchoredPosition;
            _scale    = rect.localScale;
            if (!Fades) return;

            if (!_group && !TryGetComponent(out _group)) _group = gameObject.AddComponent<CanvasGroup>();
            _alpha = _group.alpha;
        }

        private void Apply(float t, UiMotion motion)
        {
            var rect  = (RectTransform)transform;
            float eased = UiTween.EaseOut(t, motion.sharpness);

            if (Fades) _group.alpha = _alpha * eased;
            if (Moves) rect.anchoredPosition = _position + Offset(rect) * (1f - eased);
            if (Grows)
            {
                float from = kind == UiEntranceKind.Pop ? PopScale : SlamScale;
                float grow = kind == UiEntranceKind.Pop && motion.overshoot > 0f ? UiTween.Back(t, motion.overshoot) : eased;
                rect.localScale = _scale * Mathf.LerpUnclamped(from, 1f, grow);
            }
        }

        private Vector2 Offset(RectTransform rect) => kind switch
        {
            UiEntranceKind.Rise      => new Vector2(0f, -RiseBy),
            UiEntranceKind.SlideIn   => new Vector2(-SlideBy, 0f),
            UiEntranceKind.FromLeft  => new Vector2(-rect.rect.width, 0f),
            UiEntranceKind.FromRight => new Vector2(rect.rect.width, 0f),
            UiEntranceKind.FromTop   => new Vector2(0f, rect.rect.height),
            _                        => Vector2.zero
        };

        private void Restore()
        {
            if (!_playing) return;
            _playing = false;
            if (_tween != null) StopCoroutine(_tween);
            _tween = null;

            var rect = (RectTransform)transform;
            if (Moves) rect.anchoredPosition = _position;
            if (Grows) rect.localScale = _scale;
            if (Fades && _group) _group.alpha = _alpha;
        }
    }
}
