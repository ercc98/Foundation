using ErccDev.Foundation.Core.Haptics;
using ErccDev.Foundation.Input.Swipe;
using ErccDev.Foundation.Input.Tap;
using UnityEngine;

namespace ErccDev.Foundation.Input.Haptics
{
    /// <summary>
    /// Vibrates on taps, long presses and swipes, read from the gesture systems on this object. Add it after them:
    /// it looks for them when it is enabled.
    /// </summary>
    [AddComponentMenu("ErccDev/Input/Gesture Haptics")]
    public class GestureHaptics : MonoBehaviour
    {
        [SerializeField] bool         tap         = true;
        [SerializeField] HapticPreset tapPreset   = HapticPreset.Light;
        [SerializeField] bool         longPress   = true;
        [SerializeField] HapticPreset longPreset  = HapticPreset.Medium;
        [SerializeField] bool         swipe       = true;
        [SerializeField] HapticPreset swipePreset = HapticPreset.Light;

        ITapInput       _tap;
        ILongPressInput _longPress;
        ISwipeDataInput _swipe;

        protected virtual void OnEnable()
        {
            if (TryGetComponent(out _tap))       _tap.Tapped                 += OnTap;
            if (TryGetComponent(out _longPress)) _longPress.LongPressStarted += OnLongPress;
            if (TryGetComponent(out _swipe))     _swipe.Swiped               += OnSwipe;
        }

        protected virtual void OnDisable()
        {
            if (_tap != null)       _tap.Tapped                 -= OnTap;
            if (_longPress != null) _longPress.LongPressStarted -= OnLongPress;
            if (_swipe != null)     _swipe.Swiped               -= OnSwipe;
        }

        void OnTap(Vector2 _)       { if (tap)       HapticsService.Play(tapPreset); }
        void OnLongPress(Vector2 _) { if (longPress) HapticsService.Play(longPreset); }
        void OnSwipe(SwipeData _)   { if (swipe)     HapticsService.Play(swipePreset); }
    }
}
