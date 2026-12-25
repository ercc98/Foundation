using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ErccDev.Foundation.UI.UGUI
{
    public enum UiPopupResult { Left, Right, Dismissed }

    /// <summary>What a popup asks. Right is the safe or forward choice; an empty label hides its button.</summary>
    public struct UiPopupContent
    {
        public string title, body, left, right;
        public UiButtonKind leftKind, rightKind;
        public Sprite art;
    }

    /// <summary>A question with two choices, over the current screen. It closes first and answers after.</summary>
    public class UiPopup : UiScreen
    {
        [SerializeField] internal TMP_Text title, body;
        [SerializeField] internal UiButton left, right;
        [SerializeField] internal Image art;

        private IScreenNavigator _navigator;
        private Action<UiPopupResult> _answer;
        private UiPopupResult _result;
        private bool _asking, _wired;
        private int _depth;

        internal override bool Overlay => true;

        /// <summary>
        /// Opens the popup. <paramref name="answer"/> is called exactly once; Back answers Dismissed. A popup destroyed
        /// while open does not answer.
        /// </summary>
        public void Ask(IScreenNavigator navigator, UiPopupContent content, Action<UiPopupResult> answer)
        {
            if (_asking)
            {
                Debug.LogWarning($"[UI] {name} is already asking; the new question is dismissed.");
                answer?.Invoke(UiPopupResult.Dismissed);
                return;
            }

            if (navigator == null) throw new ArgumentNullException(nameof(navigator));

            Wire();
            Fill(content);
            _navigator = navigator;
            _answer    = answer;
            _result    = UiPopupResult.Dismissed;
            _asking    = true;
            navigator.Push(this);

            // A navigator of the game cannot call OnRemoved: its stack is watched instead.
            if (navigator is ScreenNavigator) return;
            _depth = navigator.Depth;
            navigator.Changed += Watch;
        }

        // Off the top and no deeper than it was: closed or replaced, not covered.
        private void Watch(UiScreen current)
        {
            if (current != this && _navigator.Depth <= _depth) OnRemoved();
        }

        internal override void OnRemoved()
        {
            if (!_asking) return;
            _asking = false;
            _navigator.Changed -= Watch;

            var answer = _answer;
            _answer = null;
            answer?.Invoke(_result);
        }

        private void Choose(UiPopupResult result)
        {
            if (!_asking || _navigator.Current != this) return;

            _result = result;
            // Its buttons close it even if a subclass refuses Back.
            if (_navigator is ScreenNavigator navigator) navigator.Close(this);
            else _navigator.Back();

            // Still on top: that navigator refused to close, so nothing was chosen.
            if (_asking && _navigator.Current == this) _result = UiPopupResult.Dismissed;
        }

        private void Wire()
        {
            if (_wired) return;
            _wired = true;

            if (left)  left.onClick.AddListener(() => Choose(UiPopupResult.Left));
            if (right) right.onClick.AddListener(() => Choose(UiPopupResult.Right));
        }

        private void Fill(UiPopupContent content)
        {
            if (title) title.text = content.title;
            if (body)  body.text  = content.body;
            Fill(left, content.left, content.leftKind);
            Fill(right, content.right, content.rightKind);

            if (!art) return;
            art.sprite = content.art;
            art.gameObject.SetActive(content.art);
        }

        private static void Fill(UiButton button, string text, UiButtonKind kind)
        {
            if (!button) return;
            button.gameObject.SetActive(!string.IsNullOrEmpty(text));
            button.Kind = kind;
            if (button.label) button.label.text = text;
        }
    }
}
