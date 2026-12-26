using System;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// Gives the theme to everything below it, usually from the canvas. Left empty it uses the project's theme,
    /// <c>Resources/UiTheme</c>.
    /// </summary>
    [ExecuteAlways]
    public class UiThemeProvider : MonoBehaviour
    {
        [SerializeField] private UiTheme theme;

        public event Action Changed;

        // ---------- Project theme ----------

        private const string ProjectThemeName = "UiTheme";

        internal static Func<UiTheme> LoadProjectTheme = () => Resources.Load<UiTheme>(ProjectThemeName);

        private static UiTheme _project;
        private static bool _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetProjectTheme()
        {
            _project = null;
            _loaded  = false;
        }

        /// <summary>The theme of the project, for what lives outside any canvas.</summary>
        internal static UiTheme Project => ProjectTheme;

        // Cached in play only: in the Editor the asset may appear at any moment.
        private static UiTheme ProjectTheme
        {
            get
            {
                if (!Application.isPlaying) return LoadProjectTheme();
                if (_loaded) return _project;

                _loaded = true;
                return _project = LoadProjectTheme();
            }
        }

        // ---------- Theme of this canvas ----------

        public UiTheme Theme
        {
            get => theme ? theme : ProjectTheme;
            set
            {
                theme = value;
                Changed?.Invoke();
            }
        }

#if UNITY_EDITOR
        // Graphics may not be changed from inside OnValidate.
        private void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this) Changed?.Invoke(); };
#endif
    }
}
