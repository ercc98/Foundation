using UnityEngine;
using ErccDev.Foundation.Core.Collection;

namespace ErccDev.Foundation.UI.Screens
{
    /// <summary>What one card shows. Empty texts hide.</summary>
    public struct CollectionCardInfo
    {
        public string title, how, state;
        public Sprite icon;
        public bool owned, showProgress;
        public float progress01;
    }

    /// <summary>
    /// For what only the game knows, such as the achievement that earns an entry and its progress. Its texts are shown
    /// as they are: for a hidden entry that is not owned, return nothing that gives it away (the screen darkens the icon).
    /// </summary>
    public interface ICollectionCardProvider
    {
        CollectionCardInfo Describe(CollectionEntryDefinition entry, bool owned);
    }
}
