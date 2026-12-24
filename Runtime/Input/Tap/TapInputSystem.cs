using System;
using ErccDev.Foundation.Core.Input;
using ErccDev.Foundation.Input.Shared;
using ErccDev.Foundation.Input.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using DefaultInputActions = ErccDev.Foundation.Input.Shared.DefaultInputActions;

namespace ErccDev.Foundation.Input.Tap
{
    /// <summary>
    /// Single pointer taps, double taps and long presses. A long press never also counts as a tap.
    /// Disabling the module ends the touch and the long press, and drops a tap still waiting for its pair.
    /// </summary>
    public class TapInputSystem : InputModule<TapInputConfig>, ITapInput, ILongPressInput, ITouchInput
    {
        public event Action<Vector2> Tapped;
        public event Action<Vector2> DoubleTapped;
        public event Action<Vector2> LongPressStarted;
        public event Action<Vector2> LongPressEnded;
        public event Action StartTouch;
        public event Action EndTouch;

        public bool    IsTouching      => _isPressing;
        public Vector2 PointerPosition => _position;
        public Vector2 StartPosition   => _startPosition;

        public bool  IsLongPressing => _isLongPressing;
        public float HoldProgress   => _holdProgress;

        Vector2 _position;
        Vector2 _startPosition;
        double  _startTime;
        float   _maxDistance;    // farthest the pointer got from the start
        bool    _isPressing;
        bool    _isLongPressing;
        float   _holdProgress;

        Vector2 _lastTapPosition;
        double  _lastTapTime;
        bool    _awaitingSecondTap;
        bool    _tapPending;     // waitForDoubleTap: the first tap was not reported yet
        bool    _isSecondPress;

        readonly PointerActions _pointer = new();

        // ---------- Module lifecycle ----------

        public override void EnableModule()
        {
            if (config != null)
                _pointer.Bind(config.pointerPress, config.pointerPosition, OnPressStarted, OnPressCanceled, OnPointerMoved);
        }

        public override void DisableModule()
        {
            _pointer.Unbind();

            _awaitingSecondTap = false;
            _tapPending        = false;

            if (_isPressing)
                EndPress();
        }

        protected override TapInputConfig CreateDefaultConfig()
        {
            var defaults = ScriptableObject.CreateInstance<TapInputConfig>();
            defaults.pointerPosition = DefaultInputActions.PointerPosition;
            defaults.pointerPress    = DefaultInputActions.PointerPress;
            return defaults;
        }

        protected override void ValidateOrWarn()
        {
#if UNITY_EDITOR
            if (config == null)
                Debug.LogWarning($"[{nameof(TapInputSystem)}] Missing config ScriptableObject.", this);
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

        void OnPressStarted(InputAction.CallbackContext ctx)  => Press(PointerReader.ReadPressPosition(ctx, config?.pointerPosition), ctx.time);
        void OnPressCanceled(InputAction.CallbackContext ctx) => Release(PointerReader.ReadPressPosition(ctx, config?.pointerPosition), ctx.time);
        void OnPointerMoved(InputAction.CallbackContext ctx)  => Move(ctx.ReadValue<Vector2>());

        void Update() => Tick(InputState.currentTime);   // same clock as ctx.time

        // ---------- Recognizer (explicit positions and times, so it can be unit-driven) ----------

        internal void Press(Vector2 position, double time)
        {
            if (config == null || _isPressing) return;
            if (config.ignorePressOverUI && PointerUIFilter.IsOverUI(position)) return;

            _isSecondPress = _awaitingSecondTap
                          && time - _lastTapTime <= config.doubleTapMaxDelay
                          && Vector2.Distance(position, _lastTapPosition) <= config.doubleTapMaxPixels * DpiScale;

            if (!_isSecondPress && !FlushPendingTap())
                return;

            _isPressing    = true;
            _position      = position;
            _startPosition = position;
            _startTime     = time;
            _maxDistance   = 0f;

            StartTouch?.Invoke();
        }

        internal void Move(Vector2 position)
        {
            _position = position;

            if (!_isPressing || config == null) return;

            _maxDistance = Mathf.Max(_maxDistance, Vector2.Distance(position, _startPosition));

            if (!_isLongPressing && !CanLongPress)
                _holdProgress = 0f;
        }

        internal void Tick(double now)
        {
            if (config == null) return;

            if (!_isPressing)
            {
                if (_awaitingSecondTap && now - _lastTapTime > config.doubleTapMaxDelay)
                    FlushPendingTap();
                return;
            }

            if (_isLongPressing || !CanLongPress) return;

            double heldFor = now - _startTime;
            _holdProgress  = config.longPressTime > 0f ? Mathf.Clamp01((float)(heldFor / config.longPressTime)) : 1f;

            if (heldFor < config.longPressTime) return;

            if (!FlushPendingTap())   // the second press turned into a long press
                return;

            _isLongPressing = true;
            LongPressStarted?.Invoke(_position);
        }

        internal void Release(Vector2 position, double time)
        {
            if (!_isPressing || config == null) return;

            int session = _pointer.Session;

            Move(position);
            Tick(time);   // the hold may have completed after the last Update

            if (session != _pointer.Session) return;

            bool isTap = !_isLongPressing
                      && time - _startTime <= config.tapMaxTime
                      && _maxDistance <= config.tapMaxPixels * DpiScale;

            EndPress();

            if (session != _pointer.Session) return;

            if (isTap) ResolveTap(position, time);
            else       FlushPendingTap();
        }

        bool CanLongPress => _maxDistance <= config.longPressMaxPixels * DpiScale;

        // Shared by the real release and by disabling the module mid-touch.
        void EndPress()
        {
            bool wasLongPressing = _isLongPressing;

            _isPressing     = false;
            _isLongPressing = false;
            _holdProgress   = 0f;

            if (wasLongPressing)
                LongPressEnded?.Invoke(_position);

            EndTouch?.Invoke();
        }

        void ResolveTap(Vector2 position, double time)
        {
            if (_isSecondPress && _awaitingSecondTap)
            {
                bool reportSingle  = !_tapPending;   // the first tap was already reported, so this one is too
                _awaitingSecondTap = false;
                _tapPending        = false;

                int session = _pointer.Session;

                if (reportSingle)
                    Tapped?.Invoke(position);

                if (session == _pointer.Session)
                    DoubleTapped?.Invoke(position);
                return;
            }

            _awaitingSecondTap = true;
            _tapPending        = config.waitForDoubleTap;
            _lastTapPosition   = position;
            _lastTapTime       = time;

            if (!_tapPending)
                Tapped?.Invoke(position);
        }

        // False when a listener disabled the module or swapped its config: the caller must stop there.
        bool FlushPendingTap()
        {
            bool report  = _tapPending;
            int  session = _pointer.Session;

            _awaitingSecondTap = false;
            _tapPending        = false;

            if (report)
                Tapped?.Invoke(_lastTapPosition);

            return session == _pointer.Session;
        }
    }
}
