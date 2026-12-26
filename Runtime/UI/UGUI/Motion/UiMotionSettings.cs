using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>The player's motion setting, saved in PlayerPrefs.</summary>
    public static class UiMotionSettings
    {
        private const string ReducedKey = "ui_reduced_motion";

        /// <summary>Animations jump to their end. Off until turned on.</summary>
        public static bool Reduced
        {
            get => PlayerPrefs.GetInt(ReducedKey, 0) != 0;
            set
            {
                if (value == Reduced) return;

                PlayerPrefs.SetInt(ReducedKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
