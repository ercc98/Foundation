using UnityEngine;

namespace ErccDev.Foundation.UI.UGUI
{
    /// <summary>The keys the package's screens ask for. A game adds its own as plain text.</summary>
    public static class UiArtKeys
    {
        public const string Logo = "logo", Emblem = "emblem", Hero = "hero", Currency = "currency", StarOn = "star/on", StarOff = "star/off",
            CurtainPattern = "curtain/pattern";

        public static string Icon(string name) => "icon/" + name;
    }

    /// <summary>Draws a string field with the list of known art keys. The value stays a plain string.</summary>
    public sealed class UiArtKeyAttribute : PropertyAttribute { }
}
