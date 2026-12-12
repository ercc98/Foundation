using UnityEngine;
using UnityEngine.InputSystem;

namespace ErccDev.Foundation.Input.Tap
{
    [CreateAssetMenu(menuName = "ErccDev/Input/Tap Input Config")]
    public class TapInputConfig : ScriptableObject
    {
        [Header("Input Actions (New Input System)")]
        public InputActionReference pointerPosition;
        public InputActionReference pointerPress;

        [Header("Tap (DPI-scaled pixels, time in seconds)")]
        [Min(0f)] public float tapMaxPixels = 20f;
        [Min(0f)] public float tapMaxTime = 0.25f;

        [Header("Double Tap")]
        [Tooltip("Longest wait between the first release and the second press.")]
        [Min(0f)] public float doubleTapMaxDelay = 0.3f;

        [Tooltip("Longest distance between the two taps.")]
        [Min(0f)] public float doubleTapMaxPixels = 40f;

        [Tooltip("Off: Tapped fires on every tap, and the second one also fires DoubleTapped. On: a single Tapped waits until the double tap window expires, and a double tap fires only DoubleTapped.")]
        public bool waitForDoubleTap = false;

        [Header("Long Press")]
        [Min(0f)] public float longPressTime = 0.5f;

        [Tooltip("Moving farther than this before the long press starts cancels it.")]
        [Min(0f)] public float longPressMaxPixels = 15f;

        [Header("UI")]
        [Tooltip("Ignore a touch that starts over UI, until it is released. Needs a PointerUIFilter: the uGUI assembly installs one.")]
        public bool ignorePressOverUI = false;
    }
}
