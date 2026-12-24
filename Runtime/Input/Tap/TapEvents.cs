using UnityEngine;
using UnityEngine.Events;

namespace ErccDev.Foundation.Input.Tap
{
    /// <summary>Taps and long presses as UnityEvents, with the screen position in pixels.</summary>
    [RequireComponent(typeof(TapInputSystem))]
    [AddComponentMenu("ErccDev/Input/Tap Events")]
    public class TapEvents : MonoBehaviour
    {
        public UnityEvent<Vector2> onTap       = new();
        public UnityEvent<Vector2> onDoubleTap = new();
        public UnityEvent<Vector2> onLongPress = new();

        TapInputSystem _system;

        protected virtual void OnEnable()
        {
            _system = GetComponent<TapInputSystem>();
            _system.Tapped           += OnTap;
            _system.DoubleTapped     += OnDoubleTap;
            _system.LongPressStarted += OnLongPress;
        }

        protected virtual void OnDisable()
        {
            if (_system == null) return;
            _system.Tapped           -= OnTap;
            _system.DoubleTapped     -= OnDoubleTap;
            _system.LongPressStarted -= OnLongPress;
        }

        void OnTap(Vector2 position)       => onTap?.Invoke(position);
        void OnDoubleTap(Vector2 position) => onDoubleTap?.Invoke(position);
        void OnLongPress(Vector2 position) => onLongPress?.Invoke(position);
    }
}
