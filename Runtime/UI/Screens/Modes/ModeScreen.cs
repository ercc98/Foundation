using System;
using System.Collections.Generic;
using UnityEngine;
using ErccDev.Foundation.Core.Notifications;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Screens
{
    /// <summary>
    /// One card per mode in a carousel and one main button that follows the card in the middle: play, unlock after a
    /// question, or explain why it is locked. It never touches coins: the game charges and then calls <see cref="Set"/>.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Mode Screen")]
    public class ModeScreen : UiScreen
    {
        [Header("Parts (optional)")]
        [Tooltip("A prefab, or an inactive object outside the carousel.")]
        [SerializeField] internal ModeCard card;
        [SerializeField] internal UiCarousel carousel;
        [SerializeField] internal UiPageDots dots;
        [SerializeField] internal UiButton main;
        [SerializeField] internal UiPopup popup;

        [Header("Texts")]
        public string playText = "Play";
        public string unlockText  = "Unlock", lockedText = "Locked", priceFormat = "{0}";
        public string unlockTitle = "Unlock?";
        public string unlockBody  = "{0} for {1}", unlockConfirm = "Unlock", unlockCancel = "Not now";

        private readonly List<ModeInfo> _modes = new();
        private readonly List<ModeCard> _cards = new();
        private IScreenNavigator _navigator;
        private bool _wired, _asking;

        /// <summary>The id of the mode to play.</summary>
        public event Action<string> Played;
        /// <summary>The id of a mode the player confirmed to unlock.</summary>
        public event Action<string> UnlockRequested;

        private int Index => carousel ? carousel.Index : 0;

        // ---------- Public API ----------

        /// <summary>For the question before unlocking. Without it the navigator of the scene is used.</summary>
        public void Bind(IScreenNavigator navigator) => _navigator = navigator;

        public void Show(IReadOnlyList<ModeInfo> modes, string selectedId = null)
        {
            Wire();
            _modes.Clear();
            if (modes != null) _modes.AddRange(modes);
            if (_modes.Count == 0) Debug.LogWarning($"[UI] {name} has no modes to show.", this);

            Build();
            if (carousel)
            {
                carousel.Refresh();
                carousel.Go(Mathf.Max(0, Find(selectedId)), true);
            }
            if (dots) dots.Bind(carousel);
            Arrange();
        }

        /// <summary>Changes one card and keeps the position.</summary>
        public void Set(ModeInfo mode)
        {
            int at = Find(mode.id);
            if (at < 0)
            {
                Debug.LogWarning($"[UI] {name} has no mode '{mode.id}'.", this);
                return;
            }

            _modes[at] = mode;
            Fill(at);
            Follow();
        }

        protected internal override void OnShown() => Follow();

        protected virtual void OnDestroy()
        {
            if (carousel) carousel.Changed -= Changed;
        }

        // ---------- Cards ----------

        private int Find(string id) => _modes.FindIndex(mode => mode.id == id);

        private void Build()
        {
            if (!card || !carousel) return;
            var content = carousel.GetComponent<UnityEngine.UI.ScrollRect>().content;
            if (!content) return;

            while (_cards.Count > _modes.Count)
            {
                var spare = _cards[_cards.Count - 1];
                _cards.RemoveAt(_cards.Count - 1);
                if (!spare) continue;
                spare.gameObject.SetActive(false);
                Destroy(spare.gameObject);
            }

            while (_cards.Count < _modes.Count)
            {
                var made = Instantiate(card, content);
                made.gameObject.SetActive(true);
                _cards.Add(made);
            }

            for (int i = 0; i < _cards.Count; i++) Fill(i);
        }

        private void Fill(int at)
        {
            if (at >= _cards.Count || !_cards[at]) return;
            var theme = UiThemeLink.ThemeOf(this);
            _cards[at].Fill(_modes[at], theme ? theme.style : null, priceFormat);
        }

        // With no modes only the rest of the screen stays, such as Back.
        private void Arrange()
        {
            bool any = _modes.Count > 0, several = _modes.Count > 1;
            if (carousel) carousel.gameObject.SetActive(any);
            if (carousel && carousel.previous) carousel.previous.gameObject.SetActive(several);
            if (carousel && carousel.next)     carousel.next.gameObject.SetActive(several);
            if (dots) dots.gameObject.SetActive(several);
            if (main) main.gameObject.SetActive(any);
            Follow();
        }

        // ---------- Main button ----------

        private void Wire()
        {
            if (_wired) return;
            _wired = true;

            if (carousel) carousel.Changed += Changed;
            if (!main) return;
            main.onClick.AddListener(Act);
            main.onLocked.AddListener(Explain);
        }

        private void Changed(int index) => Follow();

        private void Follow()
        {
            if (!main || Index >= _modes.Count) return;
            var mode = _modes[Index];

            var (label, icon) = mode.state switch
            {
                ModeState.Open        => (playText, "play"),
                ModeState.Purchasable => (unlockText, "unlock"),
                _                     => (lockedText, "lock")
            };

            main.Kind   = UiButtonKind.Advance;
            main.Locked = mode.state == ModeState.Locked;
            if (main.label) main.label.text = label;
            if (main.icon && main.icon.TryGetComponent<ThemedArt>(out var art)) art.Key = UiArtKeys.Icon(icon);
        }

        private void Act()
        {
            if (Index >= _modes.Count) return;
            var mode = _modes[Index];

            if (mode.state == ModeState.Open) Played?.Invoke(mode.id);
            else if (mode.state == ModeState.Purchasable) Ask(mode);
        }

        private void Explain()
        {
            if (Index < _modes.Count) NotificationService.Notify(_modes[Index].title, _modes[Index].how);
        }

        private void Ask(ModeInfo mode)
        {
            _navigator ??= FindAnyObjectByType<ScreenNavigator>();
            if (!popup || _navigator == null)
            {
                Debug.LogWarning($"[UI] {name} needs a popup and a navigator to unlock.", this);
                return;
            }
            if (_asking) return;
            _asking = true;

            var content = new UiPopupContent
            {
                title = unlockTitle,
                body  = string.Format(unlockBody, mode.title, string.Format(priceFormat, mode.cost)),
                left  = unlockCancel,                  leftKind  = UiButtonKind.Secondary,
                right = unlockConfirm,                 rightKind = UiButtonKind.Advance,
                art   = mode.art
            };

            string id = mode.id;
            popup.Ask(_navigator, content, answer =>
            {
                _asking = false;
                // The game may have opened or locked it while the question was up.
                int at = Find(id);
                if (answer == UiPopupResult.Right && at >= 0 && _modes[at].state == ModeState.Purchasable) UnlockRequested?.Invoke(id);
            });
        }
    }
}
