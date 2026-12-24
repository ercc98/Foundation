using UnityEngine;
using UnityEngine.Events;

namespace ErccDev.Foundation.Input.Pinch
{
    /// <summary>The pinch as UnityEvents. The scale is the current finger distance over the starting one.</summary>
    [RequireComponent(typeof(PinchInputSystem))]
    [AddComponentMenu("ErccDev/Input/Pinch Events")]
    public class PinchEvents : MonoBehaviour
    {
        public UnityEvent        onPinchStarted = new();
        public UnityEvent<float> onPinchScale   = new();
        public UnityEvent        onPinchEnded   = new();

        PinchInputSystem _system;

        protected virtual void OnEnable()
        {
            _system = GetComponent<PinchInputSystem>();
            _system.PinchStarted += OnStarted;
            _system.PinchedIn    += OnPinched;
            _system.PinchedOut   += OnPinched;
            _system.PinchEnded   += OnEnded;
        }

        protected virtual void OnDisable()
        {
            if (_system == null) return;
            _system.PinchStarted -= OnStarted;
            _system.PinchedIn    -= OnPinched;
            _system.PinchedOut   -= OnPinched;
            _system.PinchEnded   -= OnEnded;
        }

        void OnStarted() => onPinchStarted?.Invoke();
        void OnPinched() => onPinchScale?.Invoke(_system.Scale);
        void OnEnded()   => onPinchEnded?.Invoke();
    }
}
