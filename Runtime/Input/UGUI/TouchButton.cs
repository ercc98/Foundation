using System;
using ErccDev.Foundation.Input.Touch;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ErccDev.Foundation.Input.UGUI
{
    /// <summary>
    /// An on-screen button that reports press and release, not only clicks, and follows one finger. Needs a
    /// raycastable Graphic. Disabling it releases without a click.
    /// </summary>
    [AddComponentMenu("ErccDev/Input/Touch Button")]
    public class TouchButton : MonoBehaviour, ITouchButtonInput, IPointerDownHandler, IPointerUpHandler
    {
        static readonly Color Dimmed = new(0.7f, 0.7f, 0.7f, 1f);

        public UnityEvent onPressed  = new();
        public UnityEvent onReleased = new();
        public UnityEvent onClicked  = new();   // released inside the button

        [Tooltip("Darkened while pressed. Optional.")]
        [SerializeField] Graphic pressedTint;

        public event Action Pressed;
        public event Action Released;

        public bool IsPressed => _isPressed;

        bool _isPressed;
        int  _pointerId;

        protected virtual void OnDisable() => Release();

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isPressed || !isActiveAndEnabled) return;

            _isPressed = true;
            _pointerId = eventData.pointerId;
            Tint(Dimmed);

            Pressed?.Invoke();
            onPressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isPressed || eventData.pointerId != _pointerId) return;

            bool inside = RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, eventData.position, eventData.pressEventCamera);

            Release();

            if (inside && isActiveAndEnabled)
                onClicked?.Invoke();
        }

        void Release()
        {
            if (!_isPressed) return;

            _isPressed = false;
            Tint(Color.white);

            Released?.Invoke();
            onReleased?.Invoke();
        }

        // The renderer color multiplies the graphic's own, which stays untouched.
        void Tint(Color color)
        {
            if (pressedTint != null)
                pressedTint.canvasRenderer.SetColor(color);
        }
    }
}
