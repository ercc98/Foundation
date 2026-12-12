using ErccDev.Foundation.Input.Shared;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ErccDev.Foundation.Input.Twist
{
    [CreateAssetMenu(menuName = "ErccDev/Input/Twist Input Config")]
    public class TwistInputConfig : ScriptableObject
    {
        [Header("Threshold")]
        [Tooltip("Minimum change (degrees) before a Twisted event fires. Smooths out jitter.")]
        [Min(0f)] public float twistThresholdDegrees = 2f;

        [Header("Behaviour")]
        [Tooltip("When more than two fingers touch the screen, keep tracking the first two instead of cancelling the twist.")]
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
