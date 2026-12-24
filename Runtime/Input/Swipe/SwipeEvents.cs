using UnityEngine;
using UnityEngine.Events;

namespace ErccDev.Foundation.Input.Swipe
{
    /// <summary>Swipes as UnityEvents, to wire in the Inspector without code.</summary>
    [RequireComponent(typeof(SwipeInputSystem))]
    [AddComponentMenu("ErccDev/Input/Swipe Events")]
    public class SwipeEvents : MonoBehaviour
    {
        public UnityEvent onSwipeLeft  = new();
        public UnityEvent onSwipeRight = new();
        public UnityEvent onSwipeUp    = new();
        public UnityEvent onSwipeDown  = new();

        SwipeInputSystem _system;

        protected virtual void OnEnable()
        {
            _system = GetComponent<SwipeInputSystem>();
            _system.SwipeLeft  += OnLeft;
            _system.SwipeRight += OnRight;
            _system.SwipeUp    += OnUp;
            _system.SwipeDown  += OnDown;
        }

        protected virtual void OnDisable()
        {
            if (_system == null) return;
            _system.SwipeLeft  -= OnLeft;
            _system.SwipeRight -= OnRight;
            _system.SwipeUp    -= OnUp;
            _system.SwipeDown  -= OnDown;
        }

        void OnLeft()  => onSwipeLeft?.Invoke();
        void OnRight() => onSwipeRight?.Invoke();
        void OnUp()    => onSwipeUp?.Invoke();
        void OnDown()  => onSwipeDown?.Invoke();
    }
}
