using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ErccDev.Foundation.UI.Editor;
using ErccDev.Foundation.UI.UGUI;

public class UiPaletteCheckTests
{
    private UiPalette _palette;

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_palette);

    private static UiPalette[] Shipped()
        => AssetDatabase.FindAssets("t:UiPalette")
                        .Select(AssetDatabase.GUIDToAssetPath)
                        .Where(p => p.Contains("/Runtime/UI/UGUI/Themes/"))
                        .Select(AssetDatabase.LoadAssetAtPath<UiPalette>)
                        .ToArray();

    [Test]
    public void Shipped_Palettes_Have_No_Issues()
    {
        Assert.GreaterOrEqual(Shipped().Length, 2);
        foreach (var palette in Shipped())
            CollectionAssert.IsEmpty(UiPaletteCheck.Issues(palette), palette.name);
    }

    private UiPalette Copy() => _palette = Object.Instantiate(Shipped()[0]);

    private static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var color); return color; }

    [Test]
    public void White_On_Yellow_Is_Reported()
    {
        var palette = Copy();
        palette.Set(UiColorToken.Reward, Hex("#ffd56b"));
        palette.Set(UiColorToken.RewardInk, Color.white);

        var issues = UiPaletteCheck.Issues(palette);

        Assert.AreEqual(1, issues.Count);
        StringAssert.Contains("RewardInk", issues[0]);
    }

    [Test]
    public void Blue_Advance_Is_Reported()
    {
        var palette = Copy();
        palette.Set(UiColorToken.Advance, palette.Get(UiColorToken.Secondary));
        palette.Set(UiColorToken.AdvanceInk, palette.Get(UiColorToken.SecondaryInk));

        var issues = UiPaletteCheck.Issues(palette);

        Assert.AreEqual(1, issues.Count);
        StringAssert.Contains("Advance", issues[0]);
    }

    [Test]
    public void The_Check_Does_Not_Change_The_Palette()
    {
        var palette = Copy();
        var before = EditorJsonUtility.ToJson(palette);
        UiPaletteCheck.Issues(palette);
        Assert.AreEqual(before, EditorJsonUtility.ToJson(palette));
    }
}
