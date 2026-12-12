using UnityEngine;
using UnityEngine.InputSystem;

namespace ErccDev.Foundation.Input.Swipe
{
    [CreateAssetMenu(menuName = "ErccDev/Input/Swipe Input Config")]
    public class SwipeInputConfig : ScriptableObject
    {
        [Header("Input Actions (New Input System)")]
        public InputActionReference pointerPosition; 
        public InputActionReference pointerPress;    

        [Header("Thresholds (screen pixels, time in seconds)")]
        [Min(0f)] public float minSwipePixels = 50f;
        [Min(0f)] public float tapMaxPixels = 20f;
        [Min(0f)] public float tapMaxTime = 0.25f;

        [Header("Swipe limits (0 = off)")]
        [Tooltip("A drag that takes longer than this (seconds) is not a swipe. 0 = no limit.")]
        [Min(0f)] public float maxSwipeTime = 0f;

        [Tooltip("A drag slower than this (DPI-scaled pixels/second) is not a swipe. 0 = off.")]
        [Min(0f)] public float minSwipeSpeed = 0f;

        [Header("UI")]
        [Tooltip("Ignore a touch that starts over UI, until it is released. Needs a PointerUIFilter: the uGUI assembly installs one.")]
        public bool ignorePressOverUI = false;
    }
}