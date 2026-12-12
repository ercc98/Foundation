using System;
using UnityEngine;

namespace ErccDev.Foundation.Input.Pan
{
    /// <summary>
    /// One-finger drag with release velocity. Everything is raw screen pixels (not DPI-scaled);
    /// mapping it to the world (camera, map, list...) is left to the consumer.
    /// </summary>
    public interface IPanInput
    {
        event Action PanStarted;
        event Action<Vector2> Panned;     // delta of this step
        event Action<Vector2> PanEnded;   // release velocity (pixels/second), zero when interrupted
        event Action<Vector2> Flicked;    // release velocity, only when fast enough

        bool IsPanning { get; }

        Vector2 Position   { get; }   // last pointer position
        Vector2 Delta      { get; }   // last step
        Vector2 TotalDelta { get; }   // since the pan started
        Vector2 Velocity   { get; }   // pixels/second, zero when not panning
    }
}
