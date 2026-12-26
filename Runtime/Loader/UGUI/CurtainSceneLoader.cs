using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.Loader.UGUI
{
    /// <summary>
    /// A <see cref="SceneLoader"/> that hides the change behind a curtain: the one of the theme, or a growing circle.
    /// Additive loads have none.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Curtain Scene Loader")]
    public class CurtainSceneLoader : SceneLoader
    {
        private const float Patience = 3f;   // a curtain that never answers does not hold the game
        private const int   FramesAfterLoad = 2, BlockerOrder = short.MaxValue;

        [Tooltip("Instead of the curtain of the theme.")]
        [SerializeField] internal UiCurtain curtainOverride;

        private UiCurtain  _curtain;
        private GameObject _blocker;
        private Coroutine  _change;
        private bool       _covering, _closed, _holding;

        internal UiCurtain Curtain => _curtain;

        // ---------- Public API ----------

        public override void LoadSceneAsync(string sceneName, bool additive = false)
            => Change(sceneName, additive, () => base.LoadSceneAsync(sceneName, additive));

        public override void LoadSceneAsync(AssetReference sceneAssetReference, bool additive = false)
            => Change(sceneAssetReference?.RuntimeKey, additive, () => base.LoadSceneAsync(sceneAssetReference, additive));

        public override void ReloadActiveSceneAsync()
            => Change(SceneManager.GetActiveScene().name, false, () => base.ReloadActiveSceneAsync());

        protected virtual void OnDisable()
        {
            if (_change != null) StopCoroutine(_change);
            _change   = null;
            _covering = _closed = false;
            Block(false);
            if (_curtain) _curtain.gameObject.SetActive(false);
        }

        // ---------- The change ----------

        private void Change(object scene, bool additive, Action load)
        {
            if (_covering)
            {
                Debug.LogWarning($"[SceneLoader] Load of '{scene}' ignored: another load is in progress.");
                return;
            }

            if (additive || IsLoading || !isActiveAndEnabled || !Prepare())
            {
                load();
                return;
            }

            if (_change != null) StopCoroutine(_change);   // still opening, or about to
            _change = StartCoroutine(Behind(load));
        }

        private IEnumerator Behind(Action load)
        {
            try
            {
                Block(true);
                if (!_closed)
                {
                    _covering = true;
                    bool covered = false;
                    _curtain.gameObject.SetActive(true);
                    _curtain.Cover(LastTouch(), () => covered = true);
                    if (!covered) yield return Until(() => covered, UiMotion.Of(Theme).cover);
                    _covering = false;
                    _closed   = true;
                }

                load();
                while (IsLoading) yield return null;
                // The first frames of a scene are heavy: they stay hidden.
                for (int i = 0; i < FramesAfterLoad; i++) yield return null;
            }
            finally
            {
                _covering = _closed = false;
                Block(false);
                if (_curtain && isActiveAndEnabled) _change = StartCoroutine(Reveal());
            }
        }

        private IEnumerator Reveal()
        {
            // Closed until it starts to open: a request before that does not cover again.
            bool opened = false;
            _curtain.Open(() => opened = true);
            if (!opened) yield return Until(() => opened, UiMotion.Of(Theme).open);
            if (_curtain) _curtain.gameObject.SetActive(false);
        }

        private IEnumerator Until(Func<bool> done, float seconds)
        {
            for (float time = 0f; !done() && _curtain; time += Mathf.Min(Time.unscaledDeltaTime, .05f))
            {
                if (time > seconds + Patience)
                {
                    Debug.LogWarning($"[SceneLoader] The curtain '{_curtain.name}' did not answer; going on.", _curtain);
                    yield break;
                }
                yield return null;
            }
        }

        // ---------- Parts ----------

        private UiTheme Theme => TryGetComponent<UiThemeProvider>(out var provider) ? provider.Theme : UiThemeProvider.Project;

        private bool Prepare()
        {
            if (_curtain) return true;
            try
            {
                var theme  = Theme;
                var prefab = curtainOverride ? curtainOverride : theme ? theme.curtain : null;
                _curtain = prefab ? Instantiate(prefab, transform) : UiCurtain.Create<GrowCurtain>(transform);
                if (TryGetComponent<UiThemeProvider>(out var mine) && _curtain.TryGetComponent<UiThemeProvider>(out var its)) its.Theme = mine.Theme;
                _curtain.gameObject.SetActive(false);
            }
            catch (Exception e) { Debug.LogException(e); }
            return _curtain;
        }

        // Catches every touch while covering and loading, whatever the curtain draws, and holds the keys of the screens.
        private void Block(bool on)
        {
            if (on && !_blocker)
            {
                _blocker = new GameObject("Blocker", typeof(Canvas), typeof(GraphicRaycaster), typeof(UiHitArea));
                _blocker.transform.SetParent(transform, false);
                var canvas = _blocker.GetComponent<Canvas>();
                canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = BlockerOrder;
            }

            if (_blocker) _blocker.SetActive(on);
            if (on != _holding) ScreenNavigator.InputHolds += on ? 1 : -1;
            _holding = on;
            if (on && EventSystem.current && !EventSystem.current.alreadySelecting) EventSystem.current.SetSelectedGameObject(null);
        }

        private static Vector2 LastTouch()
        {
            var point = Pointer.current != null ? Pointer.current.position.ReadValue() : default;
            return point != default ? point : new Vector2(Screen.width, Screen.height) / 2f;
        }
    }
}
