using UnityEngine;

namespace ErccDev.Foundation.Input.UI
{
    /// <summary>
    /// Static facade over the <see cref="IPointerUIFilter"/> used by every config with <c>ignorePressOverUI</c>.
    /// The default never reports UI; the optional uGUI assembly installs an EventSystem one. Set your own
    /// (UI Toolkit, custom hit areas...) from AfterAssembliesLoaded or later: SubsystemRegistration resets it.
    /// </summary>
    public static class PointerUIFilter
    {
        static readonly IPointerUIFilter NoOp = new NeverOverUI();
        static IPointerUIFilter _current = NoOp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _current = NoOp;

        public static IPointerUIFilter Current => _current;

        // True while nobody set a filter: the uGUI one installs itself only then.
        internal static bool IsDefaultNoOp => ReferenceEquals(_current, NoOp);

        /// <summary>Swaps the filter. Null restores the default (never over UI).</summary>
        public static void SetDefault(IPointerUIFilter filter) => _current = filter ?? NoOp;

        public static bool IsOverUI(Vector2 screenPosition) => _current.IsOverUI(screenPosition);

        sealed class NeverOverUI : IPointerUIFilter
        {
            public bool IsOverUI(Vector2 screenPosition) => false;
        }
    }
}
