using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// A grid that takes as many columns as fit, up to a limit, and shares the width among them: one list serves
    /// portrait and landscape.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Column Grid")]
    public class UiColumnGrid : GridLayoutGroup
    {
        [SerializeField] internal float minCellWidth = 120f;
        [SerializeField] internal int   maxColumns = 2;

        public override void CalculateLayoutInputHorizontal()
        {
            Fit();
            base.CalculateLayoutInputHorizontal();
            SetLayoutInputForAxis(padding.horizontal + minCellWidth, padding.horizontal + minCellWidth, -1f, 0);   // never wider than given
        }

        public override void SetLayoutHorizontal()
        {
            Fit();
            base.SetLayoutHorizontal();
        }

        public override void SetLayoutVertical()
        {
            Fit();
            base.SetLayoutVertical();
        }

        private void Fit()
        {
            float width = rectTransform.rect.width - padding.horizontal;
            if (width <= 0f) return;

            int columns = Mathf.Clamp(Mathf.FloorToInt((width + spacing.x) / (minCellWidth + spacing.x)), 1, Mathf.Max(1, maxColumns));
            m_Constraint      = Constraint.FixedColumnCount;
            m_ConstraintCount = columns;
            m_CellSize.x      = (width - spacing.x * (columns - 1)) / columns;
        }
    }
}
