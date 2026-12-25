using System;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>A stack of screens.</summary>
    public interface IScreenNavigator
    {
        UiScreen Current { get; }
        int Depth { get; }
        /// <summary>Raised after the stack changes, with the new top. A popup of your own navigator answers on it.</summary>
        event Action<UiScreen> Changed;

        /// <summary>Opens a screen. One that is already in the stack closes everything above it.</summary>
        void Push(UiScreen screen);
        /// <summary>One level back. False when nothing could close.</summary>
        bool Back();
        /// <summary>Leaves only <paramref name="root"/>.</summary>
        void Reset(UiScreen root);
    }
}
