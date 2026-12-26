using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ErccDev.Foundation.UI.Editor;
using ErccDev.Foundation.UI.UGUI;

public class UiGameSetupTests
{
    private const string Folder = "Assets/FoundationUiSetupTemp";

    // The setup never replaces a project theme, so these cannot run over one.
    private static void AssumeNoProjectTheme() => Assume.That(!Resources.Load<UiTheme>("UiTheme"), "the project has its own theme");

    [TearDown]
    public void TearDown() => AssetDatabase.DeleteAsset(Folder);

    private static UiTheme[] Looks() => UiGameSetup.Looks().ToArray();

    [Test]
    public void The_Package_Offers_Its_Four_Looks()
        => CollectionAssert.IsSubsetOf(new[] { "Toy", "Flat", "Slash", "Arc" }, Looks().Select(t => t.name));

    // Paths, not assets: a test case is made long before it runs, and its object may be unloaded by then.
    private static string[] LookPaths() => Looks().Select(AssetDatabase.GetAssetPath).ToArray();

    [TestCaseSource(nameof(LookPaths))]
    public void Setup_Creates_A_Complete_Theme(string path)
    {
        AssumeNoProjectTheme();
        var look = AssetDatabase.LoadAssetAtPath<UiTheme>(path);
        var theme = UiGameSetup.Run(Folder, look);

        Assert.AreEqual(Folder + "/Resources/UiTheme.asset", AssetDatabase.GetAssetPath(theme));
        Assert.AreEqual(theme, Resources.Load<UiTheme>("UiTheme"));
        foreach (var part in new Object[] { theme.palette, theme.style, theme.art })
            StringAssert.StartsWith(Folder + "/", AssetDatabase.GetAssetPath(part));
        Assert.AreEqual("GenericArt", theme.art.fallback.name);
        Assert.AreEqual(look.style.family, theme.style.family);
        Assert.AreEqual(look.style.button, theme.style.button);
        Assert.AreEqual(look.style.shapes.Length, theme.style.shapes.Length);
        Assert.AreEqual(look.palette.Get(UiColorToken.Advance), theme.palette.Get(UiColorToken.Advance));
        Assert.AreEqual(look.motion.overshoot, theme.motion.overshoot);
    }

    [Test]
    public void Setup_Twice_Changes_Nothing()
    {
        AssumeNoProjectTheme();
        var looks = Looks();
        var first = UiGameSetup.Run(Folder, looks[0]);
        var before = AssetDatabase.FindAssets("", new[] { Folder }).Length;

        var second = UiGameSetup.Run(Folder + "/Other", looks[1]);

        Assert.AreEqual(first, second);
        Assert.AreEqual(first, Selection.activeObject);
        Assert.AreEqual(before, AssetDatabase.FindAssets("", new[] { Folder }).Length);
    }
}
