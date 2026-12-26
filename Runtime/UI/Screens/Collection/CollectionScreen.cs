using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.UI.UGUI;

namespace ErccDev.Foundation.UI.Screens
{
    /// <summary>
    /// One card per entry of a catalog, in its order. Cards are made once and refreshed when an entry is discovered
    /// and when the screen is shown.
    /// </summary>
    [AddComponentMenu("ErccDev/UI/Collection Screen")]
    public class CollectionScreen : UiScreen
    {
        [Header("Parts (optional)")]
        [Tooltip("A prefab, or an inactive object outside the content.")]
        [SerializeField] internal CollectionCard card;
        [SerializeField] internal RectTransform content;
        [SerializeField] internal TMP_Text owned, total;

        [Header("Counts: {0} owned, {1} in the catalog")]
        public string ownedFormat = "{0} of {1}";
        public string totalFormat = "{0}/{1}";

        private readonly List<CollectionCard> _cards = new();
        private readonly List<CollectionEntryDefinition> _entries = new();
        private ICollectionService _service;
        private ICollectionCardProvider _provider;

        /// <summary>A card was tapped.</summary>
        public event Action<CollectionEntryDefinition> Selected;

        /// <summary>Without a provider a card shows the title, description and icon of its entry.</summary>
        public void Bind(CollectionCatalog catalog, ICollectionService service, ICollectionCardProvider provider = null)
        {
            Unbind();
            _service  = service;
            _provider = provider;

            _entries.Clear();
            if (catalog)
                foreach (var entry in catalog.Entries)
                    if (entry) _entries.Add(entry);

            if (_service != null) _service.OnDiscovered += Discovered;
            Build();
            Refresh();
        }

        protected internal override void OnShown() => Refresh();

        protected virtual void OnDestroy() => Unbind();

        // ---------- Cards ----------

        private void Build()
        {
            if (!card || !content) return;

            while (_cards.Count > _entries.Count)
            {
                var spare = _cards[_cards.Count - 1];
                _cards.RemoveAt(_cards.Count - 1);
                if (!spare) continue;
                spare.gameObject.SetActive(false);
                Destroy(spare.gameObject);
            }

            while (_cards.Count < _entries.Count) _cards.Add(Create());
            for (int i = 0; i < _cards.Count; i++) _cards[i].Entry = _entries[i];
        }

        private CollectionCard Create()
        {
            var made = Instantiate(card, content);
            made.gameObject.SetActive(true);
            if (made.button) made.button.onClick.AddListener(() => Selected?.Invoke(made.Entry));
            return made;
        }

        private void Refresh()
        {
            foreach (var shown in _cards)
                if (shown) Fill(shown);
            Count();
        }

        private void Fill(CollectionCard shown)
        {
            var entry = shown.Entry;
            bool has = Has(entry), secret = entry.hidden && !has;
            var info = _provider?.Describe(entry, has) ?? Describe(entry, has, secret);
            var theme = UiThemeLink.ThemeOf(this);
            shown.Fill(info, secret, theme ? theme.palette : null);
        }

        private static CollectionCardInfo Describe(CollectionEntryDefinition entry, bool owned, bool secret) => new()
        {
            title = secret ? "?" : entry.title,
            how   = secret ? null : entry.description,
            icon  = entry.icon,
            owned = owned
        };

        private bool Has(CollectionEntryDefinition entry) => _service != null && _service.IsDiscovered(entry.entryId);

        private void Count()
        {
            int has = 0;
            foreach (var entry in _entries)
                if (Has(entry)) has++;

            if (owned) owned.text = string.Format(ownedFormat, has, _entries.Count);
            if (total) total.text = string.Format(totalFormat, has, _entries.Count);
        }

        // ---------- Service ----------

        private void Unbind()
        {
            if (_service != null) _service.OnDiscovered -= Discovered;
            _service = null;
        }

        private void Discovered(CollectionEntryDefinition entry)
        {
            // Never activated, then destroyed: Unity calls no OnDestroy.
            if (!this)
            {
                Unbind();
                return;
            }

            foreach (var shown in _cards)
                if (shown && shown.Entry == entry) Fill(shown);
            Count();
        }
    }
}
