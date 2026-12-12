using System;
using UnityEngine;

namespace ErccDev.Foundation.Input.Tap
{
    /// <summary>Quick presses that barely move. Positions are screen pixels.</summary>
    public interface ITapInput
    {
        event Action<Vector2> Tapped;
        event Action<Vector2> DoubleTapped;
    }
}
