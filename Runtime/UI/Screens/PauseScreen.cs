using UnityEngine;
using UnityEngine.Events;
using ErccDev.Foundation.Core.Pause;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Screens
{
    /// <summary>
    /// The screen of a paused game, as an overlay. It follows the <see cref="IPauseService"/> both ways: opening it
    /// pauses, Resume and Back resume, and a resume from code closes it with whatever is above. Restart and Leave ask
    /// first, and resume before they are raised. Without a popup they are raised at once. Time.timeScale is the game's, and
    /// so is resuming when it removes the screen by navigating elsewhere.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Pause Screen")]
    public class PauseScreen : UiScreen
    {
        public UnityEvent onRestart = new(), onLeave = new();

        [Header("Parts (optional)")]
        [SerializeField] internal UiButton resume;
        [SerializeField] internal UiButton restart, leave;
        [SerializeField] internal UiPopup popup;

        [Header("Questions")]
        public string restartTitle = "Restart?";
        public string restartBody  = "This run will be lost.", restartConfirm = "Restart";
        public string leaveTitle   = "Leave?";
        public string leaveBody    = "This run will be lost.", leaveConfirm = "Leave";
        public string keepPlaying  = "Keep playing";

        private IPauseService _pause;
        private IScreenNavigator _navigator;
        private bool _inStack, _closing, _wired;

        internal override bool Overlay => true;

        public void Bind(IPauseService pause, IScreenNavigator navigator)
        {
            Wire();
            Unbind();
            _pause     = pause;
            _navigator = navigator;
            if (_pause == null) return;

            _pause.Changed += Follow;
            if (_pause.IsPaused) Open();
        }

        /// <summary>For a button of the inspector: resumes the game, which closes the screen.</summary>
        public void Resume()
        {
            if (_pause != null && _pause.IsPaused) _pause.Resume();
            else Close();
        }

        protected internal override bool OnBack()
        {
            if (_closing || _pause == null) return false;
            Resume();
            return true;
        }

        protected internal override void OnShown()
        {
            _inStack = true;
            if (!_closing) _pause?.Pause("Menu");
        }

        internal override void OnRemoved() => _inStack = false;

        protected virtual void OnDestroy() => Unbind();

        // ---------- State ----------

        private void Unbind()
        {
            if (_pause != null) _pause.Changed -= Follow;
            _pause = null;
        }

        private void Follow(bool paused, string reason)
        {
            // Never activated, then destroyed: Unity calls no OnDestroy.
            if (!this) Unbind();
            else if (_pause.IsPaused) Open();   // an earlier listener may have changed it again
            else Close();
        }

        private void Open()
        {
            if (_navigator == null || _navigator.Current == this) return;
            _inStack = true;
            _navigator.Push(this);
        }

        private void Close()
        {
            if (_navigator == null || !_inStack || _closing) return;

            _closing = true;
            try
            {
                _navigator.Push(this);   // drops whatever is above: the popup, settings
                _inStack = false;        // before closing: a pause raised meanwhile opens it again
                if (_navigator.Current != this) return;

                if (_navigator is ScreenNavigator navigator) navigator.Close(this);
                else _navigator.Back();
            }
            finally { _closing = false; }
        }

        // ---------- Questions ----------

        private void Wire()
        {
            if (_wired) return;
            _wired = true;

            if (resume)  resume.onClick.AddListener(Resume);
            if (restart) restart.onClick.AddListener(() => Confirm(restartTitle, restartBody, restartConfirm, onRestart));
            if (leave)   leave.onClick.AddListener(() => Confirm(leaveTitle, leaveBody, leaveConfirm, onLeave));
        }

        private void Confirm(string title, string body, string confirm, UnityEvent confirmed)
        {
            if (!popup || _navigator == null)
            {
                Accept(confirmed);
                return;
            }

            var content = new UiPopupContent
            {
                title = title,                        body      = body,
                left  = confirm,                      right     = keepPlaying,
                leftKind = UiButtonKind.Leave,        rightKind = UiButtonKind.Advance
            };
            popup.Ask(_navigator, content, answer => { if (answer == UiPopupResult.Left) Accept(confirmed); });
        }

        private void Accept(UnityEvent confirmed)
        {
            Resume();
            confirmed.Invoke();
        }
    }
}
