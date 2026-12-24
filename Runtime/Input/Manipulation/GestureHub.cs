using ErccDev.Foundation.Input.Pan;
using ErccDev.Foundation.Input.Pinch;
using ErccDev.Foundation.Input.Twist;
using UnityEngine;

namespace ErccDev.Foundation.Input.Manipulation
{
    /// <summary>
    /// One set of recognizers for every manipulation component that has none of its own: ten draggable objects
    /// cost one pan, pinch and twist system. Hidden, persistent, created on first use, and it ignores presses over UI.
    /// </summary>
    internal sealed class GestureHub : MonoBehaviour
    {
        static GestureHub _instance;

        PanInputSystem   _pan;
        PinchInputSystem _pinch;
        TwistInputSystem _twist;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        internal static GestureHub Instance => _instance;

        internal static GestureHub Ensure()
        {
            if (_instance != null) return _instance;

            var go = new GameObject(nameof(GestureHub)) { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            return _instance = go.AddComponent<GestureHub>();
        }

        internal bool HasPan => _pan != null;

        public PanInputSystem Pan
        {
            get
            {
                if (_pan == null) { _pan = gameObject.AddComponent<PanInputSystem>(); _pan.Config.ignorePressOverUI = true; }
                return _pan;
            }
        }

        public PinchInputSystem Pinch
        {
            get
            {
                if (_pinch == null) { _pinch = gameObject.AddComponent<PinchInputSystem>(); _pinch.Config.ignorePressOverUI = true; }
                return _pinch;
            }
        }

        public TwistInputSystem Twist
        {
            get
            {
                if (_twist == null) { _twist = gameObject.AddComponent<TwistInputSystem>(); _twist.Config.ignorePressOverUI = true; }
                return _twist;
            }
        }
    }
}
