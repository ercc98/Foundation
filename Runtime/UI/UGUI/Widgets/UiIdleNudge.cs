using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace ErccDev.Foundation.UI.UGUI
{
    public enum UiNudgeKind { Grow, Slide }

    /// <summary>Moves the dominant button after a while without input. Any touch, click, button or key restarts the wait.</summary>
    [AddComponentMenu("ErccDev/UI/Idle Nudge")]
    public class UiIdleNudge : MonoBehaviour
    {
        private const float Seconds = .62f, GrowBy = .035f, SlideBy = 9f, MaxFrame = .05f;

        public UiNudgeKind kind;
        public float delay = 6f;

        private IDisposable _input;
        private Coroutine _nudge;
        private Vector2 _position;
        private Vector3 _scale;
        private float _idle;
        private bool _moving;

        private void OnEnable()
        {
            _idle  = 0f;
            _input = InputSystem.onAnyButtonPress.Call(_ => Restart());
        }

        private void OnDisable()
        {
            _input?.Dispose();
            _input = null;
            Restart();
        }

        private void Update()
        {
            if (_moving || UiMotionSettings.Reduced) return;

            _idle += Mathf.Min(Time.unscaledDeltaTime, MaxFrame);
            if (_idle < delay) return;

            var rect = (RectTransform)transform;
            _idle     = 0f;
            _position = rect.anchoredPosition;
            _scale    = rect.localScale;
            _moving   = true;
            _nudge = UiTween.Run(this, Seconds, Pose, () => _moving = false);
        }

        // Out and back twice.
        private void Pose(float t01)
        {
            var rect   = (RectTransform)transform;
            float wave = t01 < 1f ? Mathf.Abs(Mathf.Sin(t01 * Mathf.PI * 2f)) : 0f;

            if (kind == UiNudgeKind.Grow) rect.localScale = _scale * (1f + GrowBy * wave);
            else                          rect.anchoredPosition = _position + Vector2.right * (SlideBy * wave);
        }

        private void Restart()
        {
            _idle = 0f;
            if (!_moving) return;

            if (_nudge != null) StopCoroutine(_nudge);
            _nudge  = null;
            _moving = false;
            Pose(1f);
        }
    }
}
