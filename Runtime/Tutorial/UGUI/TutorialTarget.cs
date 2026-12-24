using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ErccDev.Foundation.Core.Tutorial.UGUI
{
    /// <summary>
    /// Marks a UI element or a world object that a tutorial step points at. With a <c>Button</c> a tap is its onClick;
    /// anything else is tapped by a press that starts and ends inside its screen rect.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("ErccDev/Tutorial/Tutorial Target")]
    public class TutorialTarget : MonoBehaviour
    {
        [SerializeField] string targetId;
        [Tooltip("Camera that sees a world object. Empty = Camera.main.")]
        [SerializeField] Camera worldCamera;

        static readonly List<TutorialTarget> Targets = new();
        static readonly HashSet<string>      Warned  = new();
        static readonly Vector3[]            Corners = new Vector3[4];

        readonly List<Renderer> _renderers = new();   // reused, so looking again allocates nothing

        Button _button;
        Canvas _canvas;
        bool   _pressed;

        public event Action Tapped;

        /// <summary>A target was registered or removed; the argument is its id.</summary>
        public static event Action<string> Changed;

        internal string Id { get => targetId; set => targetId = value; }
        internal Camera WorldCamera { set => worldCamera = value; }

        // ---------- Registry ----------

        /// <summary>The newest active target with the id, or null.</summary>
        public static TutorialTarget Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;

            TutorialTarget found = null;
            for (int i = Targets.Count - 1; i >= 0; i--)
            {
                var target = Targets[i];
                if (!target || target.targetId != id) continue;
                if (!found) { found = target; continue; }
                if (Warned.Add(id)) Debug.LogWarning($"[{nameof(TutorialTarget)}] Several targets use the id '{id}'; the newest one wins.", found);
                break;
            }
            return found;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Targets.Clear();
            Warned.Clear();
            Changed = null;
        }

        // ---------- Lifecycle ----------

        protected virtual void OnEnable()
        {
            _button = GetComponent<Button>();
            if (_button) _button.onClick.AddListener(RaiseTapped);
            FindCanvas();
            _renderers.Clear();
            Targets.Add(this);
            Changed?.Invoke(targetId);
        }

        protected virtual void OnDisable()
        {
            if (_button) _button.onClick.RemoveListener(RaiseTapped);
            _pressed = false;
            if (Targets.Remove(this)) Changed?.Invoke(targetId);
        }

        protected virtual void OnTransformParentChanged()   => FindCanvas();
        protected virtual void OnTransformChildrenChanged() => _renderers.Clear();

        protected virtual void Update() => Poll();

        // ---------- Tap ----------

        /// <summary>Reads the pointer while someone waits for a tap. A Button reports its own clicks.</summary>
        internal void Poll()
        {
            var pointer = Pointer.current;
            if (_button || Tapped == null || pointer == null) { _pressed = false; return; }

            if (pointer.press.wasPressedThisFrame) _pressed = Contains(pointer.position.ReadValue());
            if (!pointer.press.wasReleasedThisFrame || !_pressed) return;

            _pressed = false;
            if (Contains(pointer.position.ReadValue())) RaiseTapped();
        }

        void RaiseTapped() => Tapped?.Invoke();

        bool Contains(Vector2 screenPoint) => TryGetScreenRect(out var rect) && rect.Contains(screenPoint);

        // ---------- Screen rect ----------

        /// <summary>Where the target is on screen, in pixels. False when it is behind the camera or has no size.</summary>
        public bool TryGetScreenRect(out Rect rect)
        {
            rect = default;
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);

            bool projected = _canvas && transform is RectTransform ui ? ProjectUI(ui, ref min, ref max) : ProjectWorld(ref min, ref max);
            if (!projected || max.x - min.x < 0.5f || max.y - min.y < 0.5f) return false;

            rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }

        void FindCanvas() => _canvas = transform is RectTransform ? GetComponentInParent<Canvas>() : null;

        bool ProjectUI(RectTransform ui, ref Vector2 min, ref Vector2 max)
        {
            var canvas = _canvas.rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!camera && canvas.renderMode == RenderMode.WorldSpace) camera = SceneCamera();

            ui.GetWorldCorners(Corners);
            for (int i = 0; i < Corners.Length; i++)
            {
                if (camera && camera.WorldToScreenPoint(Corners[i]).z <= 0f) return false;
                Grow(RectTransformUtility.WorldToScreenPoint(camera, Corners[i]), ref min, ref max);
            }
            return true;
        }

        bool ProjectWorld(ref Vector2 min, ref Vector2 max)
        {
            var camera = SceneCamera();
            if (!camera || !TryGetBounds(out var bounds)) return false;

            for (int i = 0; i < 8; i++)
            {
                var offset = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                var point  = camera.WorldToScreenPoint(bounds.center + Vector3.Scale(bounds.extents, offset));
                if (point.z <= 0f) return false;
                Grow(point, ref min, ref max);
            }
            return true;
        }

        Camera SceneCamera() => worldCamera ? worldCamera : Camera.main;

        bool TryGetBounds(out Bounds bounds)
        {
            bounds = default;
            if (IsStale()) GetComponentsInChildren(true, _renderers);

            bool found = false;
            foreach (var r in _renderers)
            {
                if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (found) bounds.Encapsulate(r.bounds);
                else bounds = r.bounds;
                found = true;
            }
            return found;
        }

        // Nothing found yet, or a model that was swapped deeper than a direct child.
        bool IsStale()
        {
            if (_renderers.Count == 0) return true;
            foreach (var r in _renderers) if (!r) return true;
            return false;
        }

        static void Grow(Vector2 point, ref Vector2 min, ref Vector2 max)
        {
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
    }
}
