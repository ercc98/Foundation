using System;
using ErccDev.Foundation.Core.Input;
using ErccDev.Foundation.Input.Shared;
using UnityEngine;
using ETouch = UnityEngine.InputSystem.EnhancedTouch;

namespace ErccDev.Foundation.Input.Twist
{
    /// <summary>
    /// Two-finger twist input, polled each frame like the pinch. Both can run at once on the same fingers.
    /// When a tracked finger lifts and two remain, the twist ends and a new one starts.
    /// </summary>
    public class TwistInputSystem : InputModule<TwistInputConfig>, ITwistInput
    {
        public event Action TwistStarted;
        public event Action TwistEnded;
        public event Action<float> Twisted;

        public bool IsTwisting => _isTwisting;

        public float   Angle        => _angle;
        public float   DeltaDegrees => _deltaDegrees;
        public Vector2 Midpoint     => _midpoint;

        bool    _isTwisting;
        float   _angle;
        float   _reportedAngle;   // _angle when Twisted last fired
        float   _deltaDegrees;
        Vector2 _previousAB;
        Vector2 _midpoint;

        readonly TwoFingerTracker _fingers = new();

        // EnhancedTouchSupport is reference-counted, so paired Enable/Disable plays nice with other modules.
        public override void EnableModule() => ETouch.EnhancedTouchSupport.Enable();

        public override void DisableModule()
        {
            ETouch.EnhancedTouchSupport.Disable();
            _fingers.Reset();

            if (_isTwisting)
                EndTwist();
        }

        protected override TwistInputConfig CreateDefaultConfig() => ScriptableObject.CreateInstance<TwistInputConfig>();

        protected override void ValidateOrWarn()
        {
#if UNITY_EDITOR
            if (config == null)
                Debug.LogWarning($"[{nameof(TwistInputSystem)}] Missing config ScriptableObject.", this);
#endif
        }

        void Update()
        {
            if (config == null)
            {
                if (_isTwisting)
                    EndTwist();
                return;
            }

            bool hasPair = _fingers.TryGetPair(config.FingerSettings, out var fingerA, out var fingerB, out bool pairChanged);

            if (_isTwisting && (!hasPair || pairChanged))
                EndTwist();

            if (hasPair && isActiveAndEnabled)
                EvaluateTwist(fingerA, fingerB);
        }

        // Drives the twist from two screen-space finger positions. Isolated so it can be unit-driven.
        internal void EvaluateTwist(Vector2 fingerA, Vector2 fingerB)
        {
            Vector2 ab = fingerB - fingerA;
            _midpoint = (fingerA + fingerB) * 0.5f;

            if (!_isTwisting)
            {
                BeginTwist(ab);
                return;
            }

            if (ab == Vector2.zero) return;   // no direction: wait until the fingers separate

            _angle       += Vector2.SignedAngle(_previousAB, ab);
            _previousAB   = ab;
            _deltaDegrees = _angle - _reportedAngle;

            if (Mathf.Abs(_deltaDegrees) <= config.twistThresholdDegrees) return;

            _reportedAngle = _angle;
            Twisted?.Invoke(_deltaDegrees);
        }

        void BeginTwist(Vector2 ab)
        {
            _isTwisting    = true;
            _previousAB    = ab;
            _angle         = 0f;
            _reportedAngle = 0f;
            _deltaDegrees  = 0f;

            TwistStarted?.Invoke();
        }

        void EndTwist()
        {
            _isTwisting   = false;
            _deltaDegrees = 0f;

            TwistEnded?.Invoke();
        }
    }
}
