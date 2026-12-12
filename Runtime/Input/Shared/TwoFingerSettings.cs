using UnityEngine.InputSystem;

namespace ErccDev.Foundation.Input.Shared
{
    /// <summary>What <see cref="TwoFingerTracker"/> needs from the config of the gesture that owns it.</summary>
    internal readonly struct TwoFingerSettings
    {
        public readonly bool                LockToFirstTwoFingers;
        public readonly bool                IgnorePressOverUI;
        public readonly MouseSimulationMode MouseSimulation;
        public readonly Key                 SimulationModifier;

        public TwoFingerSettings(bool lockToFirstTwoFingers, bool ignorePressOverUI,
                                 MouseSimulationMode mouseSimulation, Key simulationModifier)
        {
            LockToFirstTwoFingers = lockToFirstTwoFingers;
            IgnorePressOverUI     = ignorePressOverUI;
            MouseSimulation       = mouseSimulation;
            SimulationModifier    = simulationModifier;
        }
    }
}
