using System;
using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>Follows the provider above a component. Composition, so buttons and screens can use it too.</summary>
    internal sealed class UiThemeLink
    {
        private UiThemeProvider _provider;
        private Action          _apply;

        public UiTheme Theme => _provider ? _provider.Theme : null;

        /// <summary>The theme above a component right now.</summary>
        public static UiTheme ThemeOf(Component component)
        {
            var provider = component.GetComponentInParent<UiThemeProvider>(true);
            return provider ? provider.Theme : null;
        }

        /// <summary>Finds the provider, applies now and again on every change.</summary>
        public void Bind(Component owner, Action apply)
        {
            Unbind();
            _apply    = apply;
            _provider = owner.GetComponentInParent<UiThemeProvider>(true);
            if (_provider) _provider.Changed += apply;
            apply();
        }

        public void Unbind()
        {
            if (_provider) _provider.Changed -= _apply;
            _provider = null;
        }
    }
}
