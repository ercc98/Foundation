using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>A bar from 0 to 1: a filled Image, or any rect that stretches with its parent.</summary>
    [AddComponentMenu("ErccDev/UI/Progress Bar")]
    public class UiProgressBar : MonoBehaviour
    {
        [SerializeField] internal RectTransform fill;

        public void Set(float value01)
        {
            if (!fill) return;
            float value = Mathf.Clamp01(value01);

            if (fill.TryGetComponent<Image>(out var image) && image.type == Image.Type.Filled) image.fillAmount = value;
            else
            {
                fill.anchorMin = new Vector2(0f, fill.anchorMin.y);
                fill.anchorMax = new Vector2(value, fill.anchorMax.y);
            }
        }
    }
}
