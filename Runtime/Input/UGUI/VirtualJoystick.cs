using System;
using ErccDev.Foundation.Input.Joystick;
using ErccDev.Foundation.Input.Shared;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ErccDev.Foundation.Input.UGUI
{
    /// <summary>
    /// On-screen joystick for a uGUI Canvas, exposed as a C# contract (<see cref="IVirtualJoystickInput"/>). To feed a
    /// virtual gamepad device instead, use the Input System's OnScreenStick. Needs a raycastable Graphic on this
    /// object or a child that covers the touch area.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IVirtualJoystickInput,
        IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Config (ScriptableObject)")]
        [SerializeField] protected VirtualJoystickConfig config;

        [Header("UI")]
        [Tooltip("Touch zone. Empty = this RectTransform.")]
        [SerializeField] protected RectTransform area;
        [Tooltip("Base of the joystick. Floating and Dynamic move it, so it must not contain the area.")]
        [SerializeField] protected RectTransform background;
        [SerializeField] protected RectTransform handle;

        public event Action Pressed;
        public event Action Released;
        public event Action<Vector2> ValueChanged;

        public Vector2 Value     => _value;
        public bool    IsPressed => _isPressed;

        public virtual VirtualJoystickConfig Config
        {
            get => config;
            set
            {
                if (config == value) return;
                Release();
                config = value;
            }
        }

        Vector2 _value;
        bool    _isPressed;
        int     _pointerId;
        Vector2 _center;           // in the area's local space
        Vector3 _backgroundHome;
        Vector3 _handleHome;

        RectTransform Area => area != null ? area : (RectTransform)transform;

        // Moving the background must not move the space the positions are measured in.
        bool CanMoveBackground => background != null && !Area.IsChildOf(background);

        VirtualJoystickConfig _generated;   // the default config, ours to destroy

        protected virtual void Awake()
        {
            if (config == null)
                config = _generated = ScriptableObject.CreateInstance<VirtualJoystickConfig>();
        }

        protected virtual void OnDestroy()
        {
            if (_generated != null)
                Destroy(_generated);
        }

        protected virtual void OnDisable() => Release();

        // ---------- Pointer handlers ----------

        // The joystick has its own dead zone: do not wait for the EventSystem's drag threshold.
        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isPressed || config == null || !isActiveAndEnabled) return;
            if (!RectTransformUtility.RectangleContainsScreenPoint(Area, eventData.position, eventData.pressEventCamera)) return;
            if (!TryGetLocalPoint(eventData, out var point)) return;

            _isPressed = true;
            _pointerId = eventData.pointerId;

            if (background != null) _backgroundHome = background.localPosition;
            if (handle != null)     _handleHome     = handle.localPosition;

            if (config.mode == JoystickMode.Fixed)
            {
                _center = LocalCenterOf(background != null ? background : Area);
            }
            else
            {
                _center = point;
                PlaceBackground();
            }

            Pressed?.Invoke();

            if (_isPressed)   // a listener may have disabled it
                Evaluate(point);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isPressed && eventData.pointerId == _pointerId && TryGetLocalPoint(eventData, out var point))
                Evaluate(point);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_isPressed && eventData.pointerId == _pointerId)
                Release();
        }

        // ---------- Joystick ----------

        void Evaluate(Vector2 point)
        {
            float   radius = LocalRadius();
            Vector2 offset = JoystickShaping.OnAxes(point - _center, config.axes);

            if (config.mode == JoystickMode.Dynamic && offset.magnitude > radius)
            {
                Vector2 reach = offset.normalized * radius;
                _center += offset - reach;
                offset   = reach;
                PlaceBackground();
            }

            Vector2 handleValue = JoystickShaping.Handle(offset, radius);
            Place(handle, _center + handleValue * radius);

            SetValue(JoystickShaping.Value(handleValue, config.deadZone, config.snapToEightDirections));
        }

        void Release()
        {
            if (!_isPressed) return;
            _isPressed = false;

            if (background != null && CanMoveBackground) background.localPosition = _backgroundHome;
            if (handle != null)                          handle.localPosition     = _handleHome;

            SetValue(Vector2.zero);
            Released?.Invoke();
        }

        void SetValue(Vector2 value)
        {
            if (_value == value) return;
            _value = value;
            ValueChanged?.Invoke(value);
        }

        // ---------- Rect helpers ----------

        // Screen pixels to canvas units. A world-space canvas keeps its own units.
        float LocalRadius()
        {
            var   canvas = Area.GetComponentInParent<Canvas>();
            float scale  = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            return Mathf.Max(1f, config.radiusPixels * ScreenDpi.Scale / Mathf.Max(scale, 0.0001f));
        }

        bool TryGetLocalPoint(PointerEventData eventData, out Vector2 point)
            => RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, eventData.position, eventData.pressEventCamera, out point);

        Vector2 LocalCenterOf(RectTransform rect) => Area.InverseTransformPoint(rect.TransformPoint(rect.rect.center));

        void PlaceBackground()
        {
            if (CanMoveBackground)
                Place(background, _center);
        }

        void Place(RectTransform rect, Vector2 localPoint)
        {
            if (rect != null)
                rect.position += Area.TransformPoint(localPoint) - rect.TransformPoint(rect.rect.center);
        }
    }
}
