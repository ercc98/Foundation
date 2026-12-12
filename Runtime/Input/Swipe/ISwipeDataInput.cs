using System;

namespace ErccDev.Foundation.Input.Swipe
{
    /// <summary>One event for every direction, with the positions, duration and speed of the swipe.</summary>
    public interface ISwipeDataInput
    {
        event Action<SwipeData> Swiped;
    }
}
