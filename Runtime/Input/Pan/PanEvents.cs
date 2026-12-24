using UnityEngine;
using UnityEngine.Events;

namespace ErccDev.Foundation.Input.Pan
{
    /// <summary>The pan as UnityEvents: deltas while dragging, release velocity at the end (screen pixels).</summary>
    [RequireComponent(typeof(PanInputSystem))]
    [AddComponentMenu("ErccDev/Input/Pan Events")]
    public class PanEvents : MonoBehaviour
    {
        public UnityEvent          onPanStarted = new();
        public UnityEvent<Vector2> onPan        = new();
        public UnityEvent<Vector2> onPanEnded   = new();

        PanInputSystem _system;

        protected virtual void OnEnable()
        {
            _system = GetComponent<PanInputSystem>();
            _system.PanStarted += OnStarted;
            _system.Panned     += OnPanned;
            _system.PanEnded   += OnEnded;
        }

        protected virtual void OnDisable()
        {
            if (_system == null) return;
            _system.PanStarted -= OnStarted;
            _system.Panned     -= OnPanned;
            _system.PanEnded   -= OnEnded;
        }

        void OnStarted()                => onPanStarted?.Invoke();
        void OnPanned(Vector2 delta)    => onPan?.Invoke(delta);
        void OnEnded(Vector2 velocity)  => onPanEnded?.Invoke(velocity);
    }
}
