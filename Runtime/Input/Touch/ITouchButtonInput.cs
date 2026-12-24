using System;

namespace ErccDev.Foundation.Input.Touch
{
    /// <summary>One on-screen button.</summary>
    public interface ITouchButtonInput
    {
        event Action Pressed;
        event Action Released;

        bool IsPressed { get; }
    }
}
