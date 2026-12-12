using UnityEngine;

namespace ErccDev.Foundation.Input.Swipe
{
    /// <summary>A resolved swipe. Positions and speed are raw screen pixels (not DPI-scaled).</summary>
    public readonly struct SwipeData
    {
        public Vector2 Start { get; }
        public Vector2 End   { get; }
        public Vector2 Delta => End - Start;

        public float Duration { get; }   // seconds
        public float Speed    => Duration > 0f ? Delta.magnitude / Duration : 0f;   // pixels/second

        public SwipeDirection Direction { get; }

        public SwipeData(Vector2 start, Vector2 end, float duration, SwipeDirection direction)
        {
            Start     = start;
            End       = end;
            Duration  = duration;
            Direction = direction;
        }
    }
}
