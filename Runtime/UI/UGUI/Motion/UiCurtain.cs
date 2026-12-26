using System;
using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>
    /// What hides a change of scene. <see cref="Cover"/> closes it from a point of the screen and <see cref="Open"/> takes
    /// it away; both call back once. A game with its own shape extends this and puts the prefab in its theme.
    /// </summary>
    public abstract class UiCurtain : MonoBehaviour
    {
        private const int Order = short.MaxValue - 1;   // above every canvas, below what catches the touches

        private Coroutine     _tween;
        private Action<float> _pose;
        private float         _at;

        public abstract void Cover(Vector2 screenPoint, Action covered);
        public abstract void Open(Action opened);

        // ---------- For the shipped curtains ----------

        /// <summary>A curtain with a canvas of its own and the parts it needs.</summary>
        internal static T Create<T>(Transform parent) where T : UiCurtain
        {
            var go = new GameObject(typeof(T).Name, typeof(Canvas), typeof(UiCanvasScaler), typeof(UiThemeProvider));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = Order;

            go.GetComponent<UiCanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;   // Reset only runs in the Editor

            var curtain = go.AddComponent<T>();
            curtain.Build();
            return curtain;
        }

        /// <summary>Makes the children a shipped curtain draws with.</summary>
        internal virtual void Build() { }

        private protected UiMotion Motion => UiMotion.Of(UiThemeLink.ThemeOf(this));
        private protected Rect Area => ((RectTransform)transform).rect;

        private protected void Animate(float seconds, Action<float> pose, Action done)
        {
            Canvas.ForceUpdateCanvases();   // just enabled, or just turned: measure what is on screen
            if (_tween != null) StopCoroutine(_tween);
            _pose  = pose;
            _tween = UiTween.Run(this, seconds, t => pose(_at = t), done);
        }

        // The screen may turn while the scene loads.
        private void OnRectTransformDimensionsChange() => _pose?.Invoke(_at);

        private protected T Part<T>(string name, UiColorToken token) where T : Graphic
        {
            var part = Child<T>(name);
            var rect = part.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            part.gameObject.AddComponent<ThemedGraphic>().Token = token;
            return part;
        }

        private protected ThemedArt Emblem(UiColorToken token, float size)
        {
            var image = Child<Image>("Emblem");
            image.rectTransform.sizeDelta = Vector2.one * size;
            image.gameObject.AddComponent<ThemedGraphic>().Token = token;
            var art = image.gameObject.AddComponent<ThemedArt>();
            art.Key = UiArtKeys.Emblem;
            return art;
        }

        private T Child<T>(string name) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var graphic = go.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }
    }
}
