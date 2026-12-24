using System.Linq;
using NUnit.Framework;
using UnityEditor;

/// <summary>The native iOS source must build for iOS and nothing else.</summary>
public class HapticsPluginTests
{
    [Test]
    public void Ios_Plugin_Is_Compatible_With_Ios_Only()
    {
        var path = AssetDatabase.FindAssets("ErccDevHaptics")
                                .Select(AssetDatabase.GUIDToAssetPath)
                                .FirstOrDefault(p => p.EndsWith("/ErccDevHaptics.mm"));
        Assert.IsNotNull(path, "ErccDevHaptics.mm not found");

        var importer = (PluginImporter)AssetImporter.GetAtPath(path);

        Assert.IsTrue(importer.GetCompatibleWithPlatform(BuildTarget.iOS));
        Assert.IsFalse(importer.GetCompatibleWithAnyPlatform());
        Assert.IsFalse(importer.GetCompatibleWithEditor());
        Assert.IsFalse(importer.GetCompatibleWithPlatform(BuildTarget.Android));
        Assert.IsFalse(importer.GetCompatibleWithPlatform(BuildTarget.tvOS));
        Assert.IsFalse(importer.GetCompatibleWithPlatform(BuildTarget.WebGL));
        Assert.IsFalse(importer.GetCompatibleWithPlatform(BuildTarget.StandaloneOSX));
        Assert.IsFalse(importer.GetCompatibleWithPlatform(BuildTarget.StandaloneWindows64));
    }
}
