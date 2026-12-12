using System;
using UnityEngine;

namespace ErccDev.Foundation.Input.Joystick
{
    /// <summary>On-screen joystick. The value is dead-zoned and clamped to the -1..1 range, like a gamepad stick.</summary>
    public interface IVirtualJoystickInput
    {
        event Action Pressed;
        event Action Released;
        event Action<Vector2> ValueChanged;

        Vector2 Value { get; }   // -1..1
        bool IsPressed { get; }
    }
}
