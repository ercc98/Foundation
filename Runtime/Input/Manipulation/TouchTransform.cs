using System.Collections.Generic;
using ErccDev.Foundation.Input.Pan;
using ErccDev.Foundation.Input.Pinch;
using ErccDev.Foundation.Input.Shared;
using ErccDev.Foundation.Input.Twist;
using UnityEngine;
using UnityEngine.Events;

namespace ErccDev.Foundation.Input.Manipulation
{
    /// <summary>
    /// Drag, pinch and twist this object, with no code, collider or config. A gesture system on the same object is
    /// used when there is one, otherwise a shared hidden one. The hit test is the projected bounds of the renderers
    /// (nearest to the camera wins): override <see cref="Contains"/> for an exact shape.
    /// </summary>
    [AddComponentMenu("ErccDev/Input/Touch Transform")]
    public class TouchTransform : MonoBehaviour
    {
        [SerializeField] bool move = true, scale = true, rotate = true;
        [Tooltip("Limits as multiples of the scale the object had on Awake.")]
        [SerializeField] float minScale = 0.5f, maxScale = 3f;
        [Tooltip("Smallest touch target (DPI-scaled pixels).")]
        [SerializeField] float minTouchSize = 48f;
        [Tooltip("Empty = Camera.main.")]
        [SerializeField] Camera targetCamera;

        public UnityEvent onGrabbed  = new();
        public UnityEvent onReleased = new();

        public bool IsGrabbed { get; private set; }

        static readonly List<TouchTransform> _enabled = new();
        static readonly List<Renderer>       _renderers = new();

        float DpiScale { get; set; } = 1f;

        Camera Camera => targetCamera != null ? targetCamera : Camera.main;

        PanInputSystem   _pan;
        PinchInputSystem _pinch;
        TwistInputSystem _twist;

        Vector3 _baseScale;
        bool    _byPan, _byPinch, _byTwist;
        float   _startFactor;
        Vector2 _lastPointer, _lastMidpoint;
        bool    _followingPinch;   // which midpoint _lastMidpoint came from

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _enabled.Clear();

        // ---------- Lifecycle ----------

        protected virtual void Awake()
        {
            DpiScale   = ScreenDpi.Scale;
            _baseScale = transform.localScale;
        }

        protected virtual void OnEnable()
        {
            _enabled.Add(this);

            _pan   = TryGetComponent(out PanInputSystem pan)     ? pan   : GestureHub.Ensure().Pan;
            _pinch = TryGetComponent(out PinchInputSystem pinch) ? pinch : GestureHub.Ensure().Pinch;
            _twist = TryGetComponent(out TwistInputSystem twist) ? twist : GestureHub.Ensure().Twist;

            _pan.StartTouch     += OnPress;
            _pan.Panned         += OnPanned;
            _pan.EndTouch       += OnLift;
            _pinch.PinchStarted += OnPinchStarted;
            _pinch.PinchEnded   += OnPinchEnded;
            _twist.TwistStarted += OnTwistStarted;
            _twist.Twisted      += OnTwisted;
            _twist.TwistEnded   += OnTwistEnded;
        }

        protected virtual void OnDisable()
        {
            _enabled.Remove(this);

            if (_pan != null)
            {
                _pan.StartTouch -= OnPress;
                _pan.Panned     -= OnPanned;
                _pan.EndTouch   -= OnLift;
            }

            if (_pinch != null)
            {
                _pinch.PinchStarted -= OnPinchStarted;
                _pinch.PinchEnded   -= OnPinchEnded;
            }

            if (_twist != null)
            {
                _twist.TwistStarted -= OnTwistStarted;
                _twist.Twisted      -= OnTwisted;
                _twist.TwistEnded   -= OnTwistEnded;
            }

            _byPan = _byPinch = _byTwist = false;
            Refresh();
        }

        void Update() => Tick();

        // ---------- Hit test ----------

        /// <summary>The enabled object a press at this position belongs to, or null. A stateless query.</summary>
        internal static TouchTransform Under(Vector2 screenPosition)
        {
            TouchTransform best = null;
            float bestDepth = float.MaxValue;

            foreach (var candidate in _enabled)
            {
                if (candidate == null || !candidate.Contains(screenPosition)) continue;

                var cam = candidate.Camera;
                float depth = cam != null ? Vector3.Dot(candidate.transform.position - cam.transform.position, cam.transform.forward) : 0f;

                bool tie = best != null && Mathf.Approximately(depth, bestDepth);

                if (tie ? candidate.DrawnOver(best) : depth < bestDepth)
                {
                    best      = candidate;
                    bestDepth = depth;
                }
            }

            return best;
        }

        // Sorting layer, then order in layer: what tells 2D sprites at the same depth apart.
        bool DrawnOver(TouchTransform other)
        {
            var mine   = GetComponentInChildren<Renderer>();
            var theirs = other.GetComponentInChildren<Renderer>();
            if (mine == null || theirs == null) return false;

            int layer = SortingLayer.GetLayerValueFromID(mine.sortingLayerID) - SortingLayer.GetLayerValueFromID(theirs.sortingLayerID);
            return layer != 0 ? layer > 0 : mine.sortingOrder > theirs.sortingOrder;
        }

        protected virtual bool Contains(Vector2 screenPosition)
        {
            var cam = Camera;
            if (cam == null) return false;

            GetComponentsInChildren(_renderers);

            var bounds = new Bounds(transform.position, Vector3.zero);
            if (_renderers.Count > 0) bounds = _renderers[0].bounds;
            for (int i = 1; i < _renderers.Count; i++) bounds.Encapsulate(_renderers[i].bounds);

            Vector2 min = new(float.MaxValue, float.MaxValue);
            Vector2 max = new(float.MinValue, float.MinValue);

            for (int i = 0; i < 8; i++)
            {
                var sign   = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                var corner = cam.WorldToScreenPoint(bounds.center + Vector3.Scale(bounds.extents, sign));
                if (corner.z <= 0f) continue;   // behind the camera

                min = Vector2.Min(min, corner);
                max = Vector2.Max(max, corner);
            }

            if (min.x > max.x) return false;

            float   smallest = minTouchSize * DpiScale * 0.5f;
            Vector2 centre   = (min + max) * 0.5f;
            Vector2 half     = Vector2.Max((max - min) * 0.5f, new Vector2(smallest, smallest));

            return Mathf.Abs(screenPosition.x - centre.x) <= half.x && Mathf.Abs(screenPosition.y - centre.y) <= half.y;
        }

        // ---------- Gestures ----------

        void OnPress()
        {
            _lastPointer = _pan.StartPosition;
            _byPan       = Under(_lastPointer) == this;
            Refresh();
        }

        // Deltas from the last position, not from the pan threshold: the object stays under the finger.
        void OnPanned(Vector2 delta)
        {
            Vector2 previous = _lastPointer;
            _lastPointer = _pan.Position;

            if (_byPan && move && !IsTwoFingered) Drag(previous, _lastPointer);
        }

        void OnLift()
        {
            _byPan = false;
            Refresh();
        }

        bool IsTwoFingered => (_pinch != null && _pinch.IsPinching) || (_twist != null && _twist.IsTwisting);

        void OnPinchStarted()
        {
            _byPinch = Under(_pinch.Midpoint) == this;

            if (_byPinch)
            {
                _startFactor    = Mathf.Approximately(_baseScale.x, 0f) ? 1f : transform.localScale.x / _baseScale.x;
                _lastMidpoint   = _pinch.Midpoint;
                _followingPinch = true;
            }

            Refresh();
        }

        void OnPinchEnded()
        {
            _byPinch = false;
            Refresh();
        }

        void OnTwistStarted()
        {
            _byTwist = Under(_twist.Midpoint) == this;

            if (_byTwist && !_byPinch)
            {
                _lastMidpoint   = _twist.Midpoint;
                _followingPinch = false;
            }

            Refresh();
        }

        void OnTwisted(float degrees)
        {
            var cam = Camera;
            if (_byTwist && rotate && cam != null)
                transform.Rotate(cam.transform.forward, degrees, Space.World);
        }

        void OnTwistEnded()
        {
            _byTwist = false;
            Refresh();
        }

        internal void Tick()
        {
            if (_byPinch && _pinch.IsPinching)
            {
                if (scale)
                    transform.localScale = _baseScale * Mathf.Clamp(_startFactor * _pinch.Scale, minScale, maxScale);

                Follow(_pinch.Midpoint, fromPinch: true);
            }
            else if (_byTwist && _twist.IsTwisting)
            {
                Follow(_twist.Midpoint, fromPinch: false);
            }
        }

        void Follow(Vector2 midpoint, bool fromPinch)
        {
            if (move && _followingPinch == fromPinch)
                Drag(_lastMidpoint, midpoint);

            _lastMidpoint   = midpoint;
            _followingPinch = fromPinch;
        }

        // Moves on the plane through the object that faces the camera.
        void Drag(Vector2 from, Vector2 to)
        {
            var cam = Camera;
            if (cam == null || from == to) return;

            float depth = Vector3.Dot(transform.position - cam.transform.position, cam.transform.forward);

            transform.position += cam.ScreenToWorldPoint(new Vector3(to.x, to.y, depth))
                                - cam.ScreenToWorldPoint(new Vector3(from.x, from.y, depth));
        }

        void Refresh()
        {
            bool grabbed = _byPan || _byPinch || _byTwist;
            if (grabbed == IsGrabbed) return;

            IsGrabbed = grabbed;

            if (grabbed) onGrabbed?.Invoke();
            else         onReleased?.Invoke();
        }
    }
}
