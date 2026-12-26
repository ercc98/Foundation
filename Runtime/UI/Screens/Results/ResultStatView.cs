using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Screens
{
    /// <summary>The parts of one row of a <see cref="ResultScreen"/>, all optional.</summary>
    [Serializable]
    internal class ResultStatView
    {
        public GameObject root;
        public TMP_Text label, note;
        public UiCounter value;
        public Graphic back;          // Best when the row is a best
        public Graphic[] inks;        // BestInk when the row is a best

        private UiTint _back;
        private UiTint[] _inks;

        public void Fill(ResultStat stat, UiPalette palette)
        {
            if (root) root.SetActive(true);
            if (label) label.text = stat.label;
            if (note)
            {
                note.text = stat.note;
                note.gameObject.SetActive(!string.IsNullOrEmpty(stat.note));
            }
            Paint(stat.isBest, palette);
        }

        public void Count(ResultStat stat)
        {
            if (value) value.Play(stat.value, string.IsNullOrEmpty(stat.format) ? "{0:0}" : stat.format);
        }

        public void Hide()
        {
            if (root) root.SetActive(false);
        }

        private void Paint(bool best, UiPalette palette)
        {
            _back ??= new UiTint(back);
            if (_inks == null)
            {
                _inks = new UiTint[inks?.Length ?? 0];
                for (int i = 0; i < _inks.Length; i++) _inks[i] = new UiTint(inks[i]);
            }

            _back.Set(best, UiColorToken.Best, palette);
            foreach (var ink in _inks) ink.Set(best, UiColorToken.BestInk, palette);
        }
    }
}
