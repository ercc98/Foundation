using UnityEngine;

namespace ErccDev.Foundation.Input.Shared
{
    internal static class ScreenDpi
    {
        /// <summary>Screen density relative to 160 dpi; 1 when unknown.</summary>
        public static float Scale
        {
            get
            {
                var dpi = Screen.dpi;
                return dpi <= 0 ? 1f : dpi / 160f;
            }
        }
    }
}
