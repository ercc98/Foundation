namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>Translates a step's <c>textKey</c>, for example through the Localization package.</summary>
    public interface ITutorialTextProvider
    {
        /// <summary>The text for the key; null or empty uses <paramref name="fallback"/>.</summary>
        string GetText(string key, string fallback);
    }
}
