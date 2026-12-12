using System;
using UnityEngine;

namespace ErccDev.Foundation.Input.Tap
{
    /// <summary>A press held in place. Positions are screen pixels.</summary>
    public interface ILongPressInput
    {
        event Action<Vector2> LongPressStarted;
        event Action<Vector2> LongPressEnded;   // on release, or when the module is disabled

        bool  IsLongPressing { get; }
        float HoldProgress   { get; }   // 0..1 toward the long press while held, 0 otherwise
    }
}
