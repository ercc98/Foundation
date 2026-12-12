using UnityEngine;
using UnityEngine.InputSystem;

namespace ErccDev.Foundation.Input.Pan
{
    [CreateAssetMenu(menuName = "ErccDev/Input/Pan Input Config")]
    public class PanInputConfig : ScriptableObject
    {
        [Header("Input Actions (New Input System)")]
        public InputActionReference pointerPosition;
        public InputActionReference pointerPress;

        [Header("Pan")]
        [Tooltip("Distance from the press (DPI-scaled pixels) before the pan starts, so taps do not pan.")]
        [Min(0f)] public float startThresholdPixels = 10f;

        [Header("Velocity")]
        [Tooltip("Seconds of movement averaged to get the velocity.")]
        [Min(0.01f)] public float velocityWindow = 0.1f;

        [Tooltip("Release speed (DPI-scaled pixels/second) from which the pan is also a flick.")]
        [Min(0f)] public float flickMinSpeed = 1000f;

        [Header("UI")]
        [Tooltip("Ignore a touch that starts over UI, until it is released. Needs a PointerUIFilter: the uGUI assembly installs one.")]
        public bool ignorePressOverUI = false;
    }
}
