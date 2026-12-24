using System;
using ErccDev.Foundation.Core.Input;
using ErccDev.Foundation.Input.Shared;
using ErccDev.Foundation.Input.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using DefaultInputActions = ErccDev.Foundation.Input.Shared.DefaultInputActions;

namespace ErccDev.Foundation.Input.Pan
{
    /// <summary>
    /// One-finger pan and flick. The pan starts once the pointer leaves the start threshold, and its deltas
    /// are measured from that crossing point. Disabling the module ends the pan with zero velocity.
    /// </summary>
    public class PanInputSystem : InputModule<PanInputConfig>, IPanInput, ITouchInput
    {
        public event Action PanStarted;
        public event Action<Vector2> Panned;
        public event Action<Vector2> PanEnded;
        public event Action<Vector2> Flicked;
        public event Action StartTouch;   // the press, before any pan
        public event Action EndTouch;     // the release, after the pan events

        public bool IsPanning => _isPanning;

        public bool    IsTouching      => _isPressing;
        public Vector2 PointerPosition => _position;
        public Vector2 StartPosition   => _startPosition;

        public Vector2 Position   => _position;
        public Vector2 Delta      => _delta;
        public Vector2 TotalDelta => _totalDelta;
        public Vector2 Velocity   => _velocity;

        Vector2 _startPosition;
        Vector2 _position;
        Vector2 _delta;
        Vector2 _totalDelta;
        Vector2 _velocity;
        bool    _isPressing;
        bool    _isPanning;

        readonly VelocityTracker _samples = new();
        readonly PointerActions  _pointer = new();

        // ---------- Module lifecycle ----------

        public override void EnableModule()
        {
            if (config != null)
                _pointer.Bind(config.pointerPress, config.pointerPosition, OnPressStarted, OnPressCanceled, OnPointerMoved);
        }

        public override void DisableModule()
        {
            _pointer.Unbind();
            EndPress(Vector2.zero);
        }

        protected override PanInputConfig CreateDefaultConfig()
        {
            var defaults = ScriptableObject.CreateInstance<PanInputConfig>();
            defaults.pointerPosition = DefaultInputActions.PointerPosition;
            defaults.pointerPress    = DefaultInputActions.PointerPress;
            return defaults;
        }

        protected override void ValidateOrWarn()
        {
#if UNITY_EDITOR
            if (config == null)
                Debug.LogWarning($"[{nameof(PanInputSystem)}] Missing config ScriptableObject.", this);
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
        void OnPointerMoved(InputAction.CallbackContext ctx)  => Move(ctx.ReadValue<Vector2>(), ctx.time);

        void Update() => Tick(InputState.currentTime);   // same clock as ctx.time

        // ---------- Recognizer (explicit positions and times, so it can be unit-driven) ----------

        internal void Press(Vector2 position, double time)
        {
            if (config == null || _isPressing) return;
            if (config.ignorePressOverUI && PointerUIFilter.IsOverUI(position)) return;

            _isPressing    = true;
            _startPosition = position;
            _position      = position;
            _delta         = Vector2.zero;
            _totalDelta    = Vector2.zero;

            _samples.Clear();
            _samples.Add(position, time);

            StartTouch?.Invoke();
        }

        internal void Move(Vector2 position, double time)
        {
            if (!_isPressing || config == null)
            {
                _position = position;
                return;
            }

            _samples.Add(position, time);

            Vector2 previous = _position;
            _position = position;

            if (!_isPanning)
            {
                Vector2 offset    = position - _startPosition;
                float   threshold = config.startThresholdPixels * DpiScale;

                if (offset == Vector2.zero || offset.magnitude < threshold)
                    return;

                previous   = _startPosition + offset.normalized * threshold;   // where the threshold was crossed
                _isPanning = true;
                PanStarted?.Invoke();

                if (!_isPanning) return;   // a listener disabled the module
            }

            Vector2 delta = position - previous;
            if (delta == Vector2.zero) return;

            _delta       = delta;
            _totalDelta += delta;
            _velocity    = _samples.Evaluate(time, config.velocityWindow);

            Panned?.Invoke(delta);
        }

        internal void Tick(double now)
        {
            if (_isPanning && config != null)
                _velocity = _samples.Evaluate(now, config.velocityWindow);   // decays while the finger rests
        }

        internal void Release(Vector2 position, double time)
        {
            if (!_isPressing || config == null) return;

            Move(position, time);

            if (!_isPressing) return;   // a listener disabled the module

            EndPress(_samples.Evaluate(time, config.velocityWindow));
        }

        // Shared by the real release and by disabling the module mid-pan.
        void EndPress(Vector2 velocity)
        {
            bool wasPressing = _isPressing;
            bool wasPanning  = _isPanning;
            bool isFlick    = velocity != Vector2.zero && velocity.magnitude >= config.flickMinSpeed * DpiScale;

            _isPressing = false;
            _isPanning  = false;
            _delta      = Vector2.zero;
            _velocity   = Vector2.zero;

            if (wasPanning)
            {
                int session = _pointer.Session;
                PanEnded?.Invoke(velocity);

                if (isFlick && session == _pointer.Session)
                    Flicked?.Invoke(velocity);
            }

            if (wasPressing)
                EndTouch?.Invoke();
        }
    }
}
