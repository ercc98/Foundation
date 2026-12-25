using System;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>Gives the theme to everything below it, usually from the canvas.</summary>
    [ExecuteAlways]
    public class UiThemeProvider : MonoBehaviour
    {
        [SerializeField] private UiTheme theme;

        public event Action Changed;

        public UiTheme Theme
        {
            get => theme;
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
