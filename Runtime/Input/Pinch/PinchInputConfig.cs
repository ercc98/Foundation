using ErccDev.Foundation.Input.Shared;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ErccDev.Foundation.Input.Pinch
{
    [CreateAssetMenu(menuName = "ErccDev/Input/Pinch Input Config")]
    public class PinchInputConfig : ScriptableObject
    {
        [Header("Threshold")]
        [Tooltip("Minimum change in finger distance (in DPI-scaled pixels) before a PinchedIn/PinchedOut event fires. Smooths out jitter.")]
        [Min(0f)] public float pinchThresholdPixels = 5f;

        [Header("Behaviour")]
        [Tooltip("When more than two fingers touch the screen, keep tracking the first two instead of cancelling the pinch.")]
        public bool lockToFirstTwoFingers = true;

        [Header("UI")]
        [Tooltip("Ignore every finger that starts over UI, until it is released. Needs a PointerUIFilter: the uGUI assembly installs one.")]
        public bool ignorePressOverUI = false;

        [Header("Mouse simulation")]
        [Tooltip("Drive the two fingers with the mouse: hold the modifier and the left button, then drag. EditorOnly never runs in a build.")]
        public MouseSimulationMode mouseSimulation = MouseSimulationMode.EditorOnly;
        public Key simulationModifier = Key.LeftAlt;

        internal TwoFingerSettings FingerSettings => new(lockToFirstTwoFingers, ignorePressOverUI, mouseSimulation, simulationModifier);
    }
}
