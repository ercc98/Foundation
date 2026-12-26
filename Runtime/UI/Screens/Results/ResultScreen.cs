using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Screens
{
    /// <summary>
    /// The end of a run: title, marks, up to three numbers, the coins earned and an optional reward. Call
    /// <see cref="Show"/>, then open it on the navigator. Marks, counters and the Win cue play once it is shown, and
    /// not again when another screen uncovers it.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Result Screen")]
    public class ResultScreen : UiScreen
    {
        public UnityEvent onReplay = new(), onMenu = new(), onContext = new();

        [Header("Parts (optional)")]
        [SerializeField] internal TMP_Text title;
        [SerializeField] internal UiStars stars;
        [SerializeField] internal ResultStatView[] stats;
        [SerializeField] internal TMP_Text rule, earned;
        [Tooltip("Hidden with the rule text, for a strip behind it; empty hides the text itself.")]
        [SerializeField] internal GameObject ruleRoot;
        [Tooltip("Hidden with the coins text; empty hides the text itself.")]
        [SerializeField] internal GameObject earnedRoot;
        [SerializeField] internal GameObject reward;
        [SerializeField] internal TMP_Text rewardTitle, rewardText;
        [SerializeField] internal Image rewardIcon;
        [Tooltip("The contextual button carries its own label.")]
        [SerializeField] internal UiButton replay, context, menu;

        private ResultData _data;
        private bool _wired, _played;

        /// <summary>Fills the screen. One that is already open plays again at once.</summary>
        public void Show(ResultData data)
        {
            Wire();
            _data = data;
            _played = false;
            Fill();
            if (Visible) Play();
        }

        protected internal override void OnShown()
        {
            Wire();
            if (!_played) Play();
        }

        internal override void OnRemoved() => _played = false;

        private void Fill()
        {
            if (title) title.text = _data.title;

            var theme = UiThemeLink.ThemeOf(this);
            int count = _data.stats?.Length ?? 0;
            for (int i = 0; i < (stats?.Length ?? 0); i++)
                if (i < count) stats[i].Fill(_data.stats[i], theme ? theme.palette : null);
                else stats[i].Hide();

            Line(rule, _data.rule, ruleRoot);
            Line(earned, _data.earned, earnedRoot);

            bool rewarded = !string.IsNullOrEmpty(_data.rewardTitle);
            if (reward) reward.SetActive(rewarded);
            if (rewardTitle) rewardTitle.text = _data.rewardTitle;
            if (rewardText)  rewardText.text  = _data.rewardText;
            if (!rewardIcon) return;
            rewardIcon.sprite = _data.rewardIcon;
            rewardIcon.gameObject.SetActive(_data.rewardIcon);
        }

        private void Play()
        {
            _played = true;
            if (stars) stars.Play(_data.stars);

            bool best = false;
            int count = Math.Min(_data.stats?.Length ?? 0, stats?.Length ?? 0);
            for (int i = 0; i < count; i++)
            {
                stats[i].Count(_data.stats[i]);
                best |= _data.stats[i].isBest;
            }

            if (best) UiFeedback.Play(UiThemeLink.ThemeOf(this), UiCue.Win);
        }

        private static void Line(TMP_Text text, string value, GameObject root)
        {
            bool shown = !string.IsNullOrEmpty(value);
            if (text) text.text = value;
            var target = root ? root : text ? text.gameObject : null;
            if (target) target.SetActive(shown);
        }

        private void Wire()
        {
            if (_wired) return;
            _wired = true;

            if (replay)  replay.onClick.AddListener(() => onReplay.Invoke());
            if (context) context.onClick.AddListener(() => onContext.Invoke());
            if (menu)    menu.onClick.AddListener(() => onMenu.Invoke());
        }
    }
}
