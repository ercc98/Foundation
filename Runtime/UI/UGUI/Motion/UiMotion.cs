using System;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>How a look moves: times in seconds, sizes in units. Part of a <see cref="UiTheme"/>.</summary>
    [Serializable]
    public class UiMotion
    {
        public float press = .09f, release = .24f, refuse = .32f, enter = .26f, exit = .14f, cover = .28f, open = .32f, overshoot = 1.5f,
                     sharpness = 3f, step = 0f, exitScale = .93f, exitSlide = 0f;

        private static readonly UiMotion Default = new();

        internal static UiMotion Of(UiTheme theme) => theme && theme.motion != null ? theme.motion : Default;
    }
}
