using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

public class UiThemeTests
{
    private readonly UiTestScene _scene = new();

    [TearDown] public void TearDown() => _scene.Clear();

    private ThemedGraphic Themed(Transform parent, UiColorToken token = UiColorToken.Advance, UiSpriteSlot slot = UiSpriteSlot.None)
    {
        var go = _scene.Node("graphic", parent, typeof(Image));
        go.SetActive(false);
        var themed = go.AddComponent<ThemedGraphic>();
        themed.Token = token;
        themed.Slot  = slot;
        go.SetActive(true);
        return themed;
    }

    [Test]
    public void Setting_A_Theme_Recolours_Active_Children()
    {
        var provider = _scene.Provider(_scene.Theme(Color.green));
        var themed   = Themed(provider.transform);
        Assert.AreEqual(Color.green, themed.GetComponent<Image>().color);

        provider.Theme = _scene.Theme(Color.magenta);

        Assert.AreEqual(Color.magenta, themed.GetComponent<Image>().color);
    }

    [Test]
    public void Object_Enabled_Later_Gets_The_Current_Theme()
    {
        var provider = _scene.Provider(_scene.Theme(Color.green));
        var themed   = Themed(provider.transform);
        themed.gameObject.SetActive(false);

        provider.Theme = _scene.Theme(Color.cyan);
        themed.gameObject.SetActive(true);

        Assert.AreEqual(Color.cyan, themed.GetComponent<Image>().color);
    }

    [Test]
    public void Two_Providers_Do_Not_Share_A_Theme()
    {
        var a = _scene.Provider(_scene.Theme(Color.green));
        var b = _scene.Provider(_scene.Theme(Color.red));

        var inA = Themed(a.transform);
        var inB = Themed(b.transform);
        a.Theme = _scene.Theme(Color.blue);

        Assert.AreEqual(Color.blue, inA.GetComponent<Image>().color);
        Assert.AreEqual(Color.red,  inB.GetComponent<Image>().color);
    }

    [Test]
    public void Missing_Provider_Palette_Style_Or_Font_Keeps_The_Graphic_As_Authored()
    {
        var sprite = _scene.Sprite();
        var empty  = _scene.Make<UiTheme>();
        var noSprites = _scene.Theme();
        foreach (var parent in new[] { _scene.Node("no provider").transform, _scene.Provider(empty).transform, _scene.Provider(noSprites).transform })
        {
            var go    = _scene.Node("graphic", parent, typeof(Image));
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color  = Color.yellow;
            var themed = go.AddComponent<ThemedGraphic>();
            themed.Slot = UiSpriteSlot.Button;

            Assert.AreSame(sprite, image.sprite);
            if (parent.GetComponent<UiThemeProvider>() == null || parent.GetComponent<UiThemeProvider>().Theme == empty)
                Assert.AreEqual(Color.yellow, image.color);
        }

        var label = _scene.Node("label", _scene.Provider(empty).transform).AddComponent<TextMeshProUGUI>();
        var font  = label.font;
        label.color = Color.yellow;
        label.gameObject.AddComponent<ThemedText>().Token = UiColorToken.Ink;

        Assert.AreSame(font, label.font);
        Assert.AreEqual(Color.yellow, label.color);
    }

    [Test]
    public void Style_Sprite_Replaces_The_Authored_One()
    {
        var theme = _scene.Theme();
        var sprite = _scene.Sprite();
        theme.style.panel = sprite;

        var themed = Themed(_scene.Provider(theme).transform, slot: UiSpriteSlot.Panel);

        Assert.AreSame(sprite, themed.GetComponent<Image>().sprite);
    }

    [Test]
    public void Palette_Saved_With_Fewer_Tokens_Returns_White_For_New_Ones()
    {
        var palette = _scene.Make<UiPalette>();
        JsonUtility.FromJsonOverwrite("{\"colors\":[{\"r\":1,\"g\":0,\"b\":0,\"a\":1}]}", palette);

        Assert.AreEqual(Color.red,   palette.Get(UiColorToken.Surface));
        Assert.AreEqual(Color.white, palette.Get(UiColorToken.MarkOff));

        palette.Set(UiColorToken.Ink, Color.black);
        Assert.AreEqual(Color.black, palette.Get(UiColorToken.Ink));
        Assert.AreEqual(Color.white, palette.Get(UiColorToken.SurfaceAlt));
        Assert.AreEqual(Color.red,   palette.Get(UiColorToken.Surface));
    }
}
