using UnityEngine;

namespace ErccDev.Foundation.UI
{
    /// <summary>
    /// Keeps this rect inside the screen's safe area (notch, home indicator), also after rotating. It must be a
    /// direct, stretched child of a full-screen Canvas. Writes the anchors only when something changes.
    /// </summary>
    [RequireComponent(typeof(RectTransform)), DisallowMultipleComponent]
    [AddComponentMenu("ErccDev/UI/Safe Area Fitter")]
    public class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField] bool left = true, right = true, top = true, bottom = true;

        Rect    _safeArea;
        Vector2 _screen;
        bool    _applied;

        protected virtual void OnEnable()
        {
            _applied = false;
            Apply();
        }

        protected virtual void Update() => Apply();

        internal void Apply()
        {
            var screen   = new Vector2(Screen.width, Screen.height);
            var safeArea = Screen.safeArea;

            if (screen.x <= 0f || screen.y <= 0f) return;
            if (_applied && safeArea == _safeArea && screen == _screen) return;

            _safeArea = safeArea;
            _screen   = screen;
            _applied  = true;

            var rect = (RectTransform)transform;
            var (min, max) = Anchors(safeArea, screen, left, right, top, bottom);

            rect.anchorMin = min;
            rect.anchorMax = max;
        }

        /// <summary>Normalized anchors for a safe area; an edge that is off reaches the screen border.</summary>
        internal static (Vector2 min, Vector2 max) Anchors(Rect safeArea, Vector2 screen, bool l, bool r, bool t, bool b)
        {
            if (screen.x <= 0f || screen.y <= 0f) return (Vector2.zero, Vector2.one);

            var min = new Vector2(l ? safeArea.xMin / screen.x : 0f, b ? safeArea.yMin / screen.y : 0f);
            var max = new Vector2(r ? safeArea.xMax / screen.x : 1f, t ? safeArea.yMax / screen.y : 1f);

            return (min, max);
        }
    }
}
