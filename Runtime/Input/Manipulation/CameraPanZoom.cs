using ErccDev.Foundation.Input.Pan;
using ErccDev.Foundation.Input.Pinch;
using UnityEngine;

namespace ErccDev.Foundation.Input.Manipulation
{
    /// <summary>
    /// One finger pans, two fingers zoom around their midpoint; the plane point stays under the finger. A gesture
    /// that starts on a <see cref="TouchTransform"/> belongs to that object. With Cinemachine set the target to the
    /// virtual camera: only panning works there, because the lens belongs to it.
    /// </summary>
    [AddComponentMenu("ErccDev/Input/Camera Pan Zoom")]
    public class CameraPanZoom : MonoBehaviour
    {
        [Tooltip("What is moved. Empty = this transform; a Cinemachine camera goes here.")]
        [SerializeField] Transform target;
        [SerializeField] bool pan = true, zoom = true;

        [Header("Plane under the fingers")]
        [Tooltip("(0,0,1) for a 2D world, (0,1,0) for a top-down ground.")]
        [SerializeField] Vector3 planeNormal = Vector3.forward;
        [Tooltip("Distance of the plane from the origin, along the normal.")]
        [SerializeField] float planeDistance;

        [Header("Limits")]
        [Tooltip("Orthographic size, or field of view in perspective. Widened to include the starting value.")]
        [SerializeField] float minZoom = 2f, maxZoom = 12f;
        [Tooltip("Keep the target inside these bounds, measured along the plane.")]
        [SerializeField] bool useBounds;
        [SerializeField] Bounds bounds;

        PanInputSystem   _pan;
        PinchInputSystem _pinch;
        Camera           _zoomCamera;

        bool    _ownsPan, _ownsPinch;
        float   _startZoom;
        float?  _initialZoom;   // the limits widen to include it, so a pinch never makes the view jump
        Vector2 _lastPointer, _lastMidpoint;

        Transform Target => target != null ? target : transform;
        Camera    View   => _zoomCamera != null ? _zoomCamera : Camera.main;

        // ---------- Lifecycle ----------

        protected virtual void OnEnable()
        {
            if (!Target.TryGetComponent(out _zoomCamera))
                TryGetComponent(out _zoomCamera);

            if (_zoomCamera != null)
                _initialZoom ??= ZoomValue;

            _pan   = TryGetComponent(out PanInputSystem p)     ? p : GestureHub.Ensure().Pan;
            _pinch = TryGetComponent(out PinchInputSystem q)   ? q : GestureHub.Ensure().Pinch;

            _pan.StartTouch     += OnPress;
            _pan.Panned         += OnPanned;
            _pinch.PinchStarted += OnPinchStarted;
            _pinch.PinchEnded   += OnPinchEnded;
        }

        protected virtual void OnDisable()
        {
            if (_pan != null)
            {
                _pan.StartTouch -= OnPress;
                _pan.Panned     -= OnPanned;
            }

            if (_pinch != null)
            {
                _pinch.PinchStarted -= OnPinchStarted;
                _pinch.PinchEnded   -= OnPinchEnded;
            }

            _ownsPan = _ownsPinch = false;
        }

        void Update() => Tick();

        // ---------- Gestures ----------

        void OnPress()
        {
            _lastPointer = _pan.StartPosition;
            _ownsPan     = TouchTransform.Under(_lastPointer) == null;
        }

        void OnPanned(Vector2 delta)
        {
            Vector2 previous = _lastPointer;
            _lastPointer = _pan.Position;

            if (pan && _ownsPan && !_pinch.IsPinching && TryGetPlanePoint(previous, out var from) && TryGetPlanePoint(_lastPointer, out var to))
                MoveBy(from - to);
        }

        void OnPinchStarted()
        {
            _ownsPinch    = TouchTransform.Under(_pinch.Midpoint) == null;
            _lastMidpoint = _pinch.Midpoint;

            if (_zoomCamera != null)
                _startZoom = ZoomValue;
        }

        void OnPinchEnded() => _ownsPinch = false;

        internal void Tick()
        {
            if (!_ownsPinch || !_pinch.IsPinching) return;

            Vector2 midpoint = _pinch.Midpoint;
            bool    held     = TryGetPlanePoint(_lastMidpoint, out var from);   // before the zoom changes

            Zoom(_pinch.Scale);

            if (pan && held && TryGetPlanePoint(midpoint, out var to))
                MoveBy(from - to);

            _lastMidpoint = midpoint;
        }

        void Zoom(float scale)
        {
            if (!zoom || _zoomCamera == null || scale <= 0f) return;

            float initial = _initialZoom ?? _startZoom;
            float value   = Mathf.Clamp(_startZoom / scale, Mathf.Min(minZoom, initial), Mathf.Max(maxZoom, initial));

            if (_zoomCamera.orthographic) _zoomCamera.orthographicSize = value;
            else                          _zoomCamera.fieldOfView      = value;
        }

        float ZoomValue => _zoomCamera.orthographic ? _zoomCamera.orthographicSize : _zoomCamera.fieldOfView;

        // ---------- Plane ----------

        // False when the ray runs along the plane or away from it.
        bool TryGetPlanePoint(Vector2 screenPosition, out Vector3 point)
        {
            point = default;

            var view = View;
            if (view == null) return false;

            Vector3 normal = planeNormal.normalized;
            var     ray    = view.ScreenPointToRay(screenPosition);

            if (!new Plane(normal, normal * planeDistance).Raycast(ray, out float distance))
                return false;

            point = ray.GetPoint(distance);
            return true;
        }

        void MoveBy(Vector3 delta)
        {
            var     moved    = Target;
            Vector3 position = moved.position + delta;

            if (useBounds)
                position += Vector3.ProjectOnPlane(bounds.ClosestPoint(position) - position, planeNormal.normalized);

            moved.position = position;
        }
    }
}
