using System;
using ErccDev.Foundation.Core.Input;
using ErccDev.Foundation.Input.Shared;
using ErccDev.Foundation.Input.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using DefaultInputActions = ErccDev.Foundation.Input.Shared.DefaultInputActions;

namespace ErccDev.Foundation.Input.Swipe
{
    public class SwipeInputSystem : InputModule<SwipeInputConfig>, ISwipeInput, ISwipeDataInput, ITouchInput
    {
        public event Action SwipeLeft;
        public event Action SwipeRight;
        public event Action SwipeUp;
        public event Action SwipeDown;
        public event Action Tap;
        public event Action<SwipeData> Swiped;
        public event Action StartTouch;
        public event Action EndTouch;
        public bool IsTouching => _isPressing;
        public Vector2 PointerPosition => ReadPointer();
        public Vector2 StartPosition => _startPos;

        Vector2 _startPos;
        double  _startTime;
        bool    _isPressing;

        readonly PointerActions _pointer = new();

        public override void EnableModule()
        {
            if (config != null)
                _pointer.Bind(config.pointerPress, config.pointerPosition, OnPressStarted, OnPressCanceled);
        }

        public override void DisableModule()
        {
            _pointer.Unbind();

            if (!_isPressing) return;
            _isPressing = false;   // interrupted: the touch ends, but it resolves to nothing

            EndTouch?.Invoke();
        }

        protected override SwipeInputConfig CreateDefaultConfig()
        {
            var defaults = ScriptableObject.CreateInstance<SwipeInputConfig>();
            defaults.pointerPosition = DefaultInputActions.PointerPosition;
            defaults.pointerPress    = DefaultInputActions.PointerPress;
            return defaults;
        }

        protected override void ValidateOrWarn()
        {
#if UNITY_EDITOR
            if (config == null)
                Debug.LogWarning($"[{nameof(SwipeInputSystem)}] Missing config ScriptableObject.", this);
            else
                ConfigWarnings.EmptyFields(this, (nameof(config.pointerPosition), config.pointerPosition),
                                                 (nameof(config.pointerPress),    config.pointerPress));
#endif
        }

        protected override void OnAfterConfigChange()
        {
            if (!isActiveAndEnabled)
                return;

            DisableModule();

            if (isActiveAndEnabled)   // ending the gesture raises events: a listener may have disabled it
                EnableModule();
        }

        void OnPressStarted(InputAction.CallbackContext ctx)
        {
            var position = PointerReader.ReadPressPosition(ctx, config?.pointerPosition);

            if (config != null && config.ignorePressOverUI && PointerUIFilter.IsOverUI(position))
                return;

            _isPressing = true;
            _startTime  = ctx.time;
            _startPos   = position;

            StartTouch?.Invoke();
        }

        void OnPressCanceled(InputAction.CallbackContext ctx)
        {
            if (!_isPressing) return;
            _isPressing = false;

            Vector2 delta   = PointerReader.ReadPressPosition(ctx, config?.pointerPosition) - _startPos;
            double  heldFor = ctx.time - _startTime;

            int session = _pointer.Session;
            EndTouch?.Invoke();

            if (session == _pointer.Session)
                ResolveGesture(delta, heldFor);
        }

        // Pure decision: turns a drag delta + hold time into a tap or directional swipe.
        void ResolveGesture(Vector2 delta, double heldFor)
        {
            if (config == null) return;

            float minSwipe = config.minSwipePixels * DpiScale;
            float tapMax   = config.tapMaxPixels   * DpiScale;

            if (delta.magnitude <= tapMax && heldFor <= config.tapMaxTime)
            {
                Tap?.Invoke();
                return;
            }

            if (delta.magnitude < minSwipe || IsTooSlow(delta, heldFor))
                return;

            var swipe = new SwipeData(_startPos, _startPos + delta, (float)heldFor, DirectionOf(delta));

            int session = _pointer.Session;

            switch (swipe.Direction)
            {
                case SwipeDirection.Left:  SwipeLeft?.Invoke();  break;
                case SwipeDirection.Right: SwipeRight?.Invoke(); break;
                case SwipeDirection.Up:    SwipeUp?.Invoke();    break;
                case SwipeDirection.Down:  SwipeDown?.Invoke();  break;
            }

            if (session == _pointer.Session)
                Swiped?.Invoke(swipe);
        }

        bool IsTooSlow(Vector2 delta, double heldFor)
        {
            if (config.maxSwipeTime > 0f && heldFor > config.maxSwipeTime)
                return true;

            return config.minSwipeSpeed > 0f && delta.magnitude < config.minSwipeSpeed * DpiScale * heldFor;
        }

        static SwipeDirection DirectionOf(Vector2 delta)
        {
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                return delta.x > 0f ? SwipeDirection.Right : SwipeDirection.Left;

            return delta.y > 0f ? SwipeDirection.Up : SwipeDirection.Down;
        }

        Vector2 ReadPointer() => config != null ? PointerReader.Read(config.pointerPosition) : Vector2.zero;
    }
}