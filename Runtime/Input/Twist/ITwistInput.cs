using System;
using UnityEngine;

namespace ErccDev.Foundation.Input.Twist
{
    /// <summary>
    /// Two-finger rotation. Angles are degrees, positive counter-clockwise; applying them to something
    /// (camera, object, dial...) is left to the consumer.
    /// </summary>
    public interface ITwistInput
    {
        event Action TwistStarted;
        event Action TwistEnded;
        event Action<float> Twisted;   // degrees since the last Twisted, or since the start

        bool IsTwisting { get; }

        float   Angle        { get; }   // signed degrees since the start, accumulated (can pass ±180)
        float   DeltaDegrees { get; }   // signed change since the last Twisted, or since the start
        Vector2 Midpoint     { get; }   // screen-space point between the two fingers
    }
}
