using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

public class ThemedShapeTests
{
    private readonly UiTestScene _scene = new();

    [TearDown]
    public void TearDown() => _scene.Clear();

    private ThemedShape Shape(UiTheme theme, UiShapeRule rule, params System.Type[] components)
    {
        var go = _scene.Node("part", _scene.Provider(theme).transform, components);
        var shape = go.AddComponent<ThemedShape>();
        shape.Rule = rule;
        return shape;
    }

    [UnityTest]
    public IEnumerator The_Style_Gives_Tilts_Lip_And_Border()
    {
        var theme = _scene.Theme();
        theme.style.sheetTilt = 2f;
        theme.style.lip = 6f;
        theme.style.sheetBorder = 5f;

        var tilt = (RectTransform)Shape(theme, UiShapeRule.SheetTilt).transform;
        var face = (RectTransform)Shape(theme, UiShapeRule.Lip).transform;
        var sheet = (RectTransform)Shape(theme, UiShapeRule.SheetBorder).transform;
        yield return null;

        Assert.AreEqual(2f, tilt.localEulerAngles.z, .01f);
        Assert.AreEqual(6f, face.offsetMin.y, .01f);
        Assert.AreEqual(new Vector2(-5f, -5f), sheet.offsetMin);
        Assert.AreEqual(new Vector2(5f, 5f), sheet.offsetMax);
    }

    [UnityTest]
    public IEnumerator The_Title_Overlap_Moves_The_Title_And_Clears_The_Content()
    {
        var theme = _scene.Theme();
        theme.style.titleOverlap = 54f;

        var panel = Shape(theme, UiShapeRule.TitleOverlap, typeof(VerticalLayoutGroup));
        var body = Shape(theme, UiShapeRule.TitleClear, typeof(VerticalLayoutGroup));
        body.minimum = 38f;
        body.Rule = UiShapeRule.TitleClear;
        yield return null;

        Assert.AreEqual(-54f, panel.GetComponent<VerticalLayoutGroup>().spacing);
        Assert.AreEqual(60, body.GetComponent<VerticalLayoutGroup>().padding.top);
    }

    [UnityTest]
    public IEnumerator A_Raised_Only_Part_Is_Hidden_In_A_Flat_Style()
    {
        var theme = _scene.Theme();
        var shine = Shape(theme, UiShapeRule.Raised, typeof(CanvasGroup));
        yield return null;
        Assert.AreEqual(0f, shine.GetComponent<CanvasGroup>().alpha);

        theme.style.lip = 6f;
        shine.GetComponentInParent<UiThemeProvider>().Theme = theme;
        Assert.AreEqual(1f, shine.GetComponent<CanvasGroup>().alpha);
    }

    [UnityTest]
    public IEnumerator The_Switch_Writes_On_The_Free_Side()
    {
        var root = _scene.Node("switch", _scene.Canvas());
        var label = _scene.Node("label", root.transform).AddComponent<TextMeshProUGUI>();
        root.SetActive(false);
        var toggle = root.AddComponent<UiSwitch>();
        toggle.label = label;
        root.SetActive(true);
        yield return null;

        toggle.isOn = true;
        yield return null;
        Assert.AreEqual(HorizontalAlignmentOptions.Left, label.horizontalAlignment);

        toggle.isOn = false;
        yield return null;
        Assert.AreEqual(HorizontalAlignmentOptions.Right, label.horizontalAlignment);
    }

    [UnityTest]
    public IEnumerator The_Switch_Gives_Its_Colours_To_Themed_Parts()
    {
        var theme = _scene.Theme();
        var root  = _scene.Node("switch", _scene.Provider(theme).transform);
        root.SetActive(false);
        var track = _scene.Node("track", root.transform).AddComponent<Image>();
        var label = _scene.Node("label", root.transform).AddComponent<TextMeshProUGUI>();
        var face  = track.gameObject.AddComponent<ThemedGraphic>();
        var ink   = label.gameObject.AddComponent<ThemedText>();
        var toggle = root.AddComponent<UiSwitch>();
        toggle.track = track;
        toggle.label = label;
        root.SetActive(true);
        yield return null;
        Assert.AreEqual((UiColorToken.Disabled, UiColorToken.DisabledInk), (face.Token, ink.Token));

        toggle.isOn = true;
        yield return null;
        Assert.AreEqual((UiColorToken.Active, UiColorToken.ActiveInk), (face.Token, ink.Token));
    }
}
