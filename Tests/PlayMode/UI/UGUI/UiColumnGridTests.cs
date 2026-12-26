using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

public class UiColumnGridTests
{
    private readonly UiTestScene _scene = new();

    [TearDown] public void TearDown() => _scene.Clear();

    [TestCase(284f, 137f)]
    [TestCase(519f, 122.25f)]
    [TestCase(100f, 100f)]
    public void Shares_The_Width_Among_The_Columns_That_Fit(float width, float cell)
    {
        var grid = (RectTransform)_scene.Node("grid", _scene.Canvas()).transform;
        grid.sizeDelta = new Vector2(width, 400f);
        var layout = grid.gameObject.AddComponent<UiColumnGrid>();
        layout.spacing = new Vector2(10f, 10f);
        layout.maxColumns = 4;
        var card = (RectTransform)_scene.Node("card", grid).transform;

        LayoutRebuilder.ForceRebuildLayoutImmediate(grid);

        Assert.AreEqual(cell, card.rect.width, .01f);
    }
}
