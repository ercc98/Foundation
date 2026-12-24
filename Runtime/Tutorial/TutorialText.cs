using System;
using UnityEngine;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>The text a step shows: its <c>textKey</c> through an optional provider, else <c>instructionText</c>.</summary>
    public static class TutorialText
    {
        static ITutorialTextProvider _provider;

        /// <summary>Raised when the shown texts are stale, so a visible tutorial UI can read them again.</summary>
        public static event Action Changed;

        // ---------- Static API ----------

        /// <summary>Null restores the default (the step's own text).</summary>
        public static void SetProvider(ITutorialTextProvider provider) => _provider = provider;

        public static string Get(TutorialStep step)
        {
            if (!step) return string.Empty;
            var fallback = step.instructionText;
            if (_provider == null || string.IsNullOrEmpty(step.textKey)) return fallback;

            try
            {
                var text = _provider.GetText(step.textKey, fallback);
                return string.IsNullOrEmpty(text) ? fallback : text;
            }
            catch (Exception e) { Debug.LogException(e); return fallback; }
        }

        /// <summary>Call when the language changes.</summary>
        public static void Refresh() => Changed?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _provider = null;
            Changed   = null;
        }
    }
}
