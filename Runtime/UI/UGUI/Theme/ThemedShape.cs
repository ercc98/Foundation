using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>Which measure of the style a <see cref="ThemedShape"/> applies.</summary>
    public enum UiShapeRule
    {
        SheetTilt, TabTilt, CardTilt,
        /// <summary>Raises the bottom of the rect by the lip.</summary>
        Lip,
        /// <summary>Makes the rect, stretched over its parent, that much larger on each side.</summary>
        SheetBorder,
        /// <summary>Lays the title of a panel over its body: negative spacing of the layout group.</summary>
        TitleOverlap,
        /// <summary>Keeps the content of a panel's body below the title.</summary>
        TitleClear,
        /// <summary>Shown only by a style with a lip: shines and cast shadows. Needs a CanvasGroup.</summary>
        Raised
    }

    /// <summary>Applies one measure of the theme's style to a part, so a change of look also moves and turns it.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class ThemedShape : MonoBehaviour
    {
        private const float TitleGap = 6f;

        [SerializeField] private UiShapeRule rule;
        /// <summary>The top padding of a body whose title covers little of it.</summary>
        public float minimum;

        private readonly UiThemeLink _link = new();

        public UiShapeRule Rule { get => rule; set { rule = value; if (isActiveAndEnabled) Apply(); } }

        private void OnEnable()                 => _link.Bind(this, Apply);
        private void OnDisable()                => _link.Unbind();
        private void OnTransformParentChanged() { if (isActiveAndEnabled) _link.Bind(this, Apply); }

        private void Apply()
        {
            var theme = _link.Theme;
            var style = theme ? theme.style : null;
            if (!style) return;   // keep the prefab as authored

            var rect = (RectTransform)transform;
            switch (rule)
            {
                case UiShapeRule.SheetTilt: Turn(rect, style.sheetTilt); break;
                case UiShapeRule.TabTilt:   Turn(rect, style.tabTilt);   break;
                case UiShapeRule.CardTilt:  Turn(rect, style.cardTilt);  break;
                case UiShapeRule.Lip:
                    rect.offsetMin = new Vector2(rect.offsetMin.x, style.lip);
                    break;
                case UiShapeRule.SheetBorder:
                    rect.offsetMin = -Vector2.one * style.sheetBorder;
                    rect.offsetMax =  Vector2.one * style.sheetBorder;
                    break;
                case UiShapeRule.TitleOverlap:
                    if (TryGetComponent<HorizontalOrVerticalLayoutGroup>(out var stack)) stack.spacing = -style.titleOverlap;
                    break;
                case UiShapeRule.TitleClear:
                    Clear(Mathf.RoundToInt(Mathf.Max(minimum, style.titleOverlap + TitleGap)));
                    break;
                case UiShapeRule.Raised:
                    if (TryGetComponent<CanvasGroup>(out var group)) group.alpha = style.lip > 0f ? 1f : 0f;
                    break;
            }
        }

        private static void Turn(RectTransform rect, float degrees) => rect.localRotation = Quaternion.Euler(0f, 0f, degrees);

        // A RectOffset is changed in place, so the group is told.
        private void Clear(int top)
        {
            if (!TryGetComponent<LayoutGroup>(out var group) || group.padding.top == top) return;
            group.padding.top = top;
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
        }
    }
}
