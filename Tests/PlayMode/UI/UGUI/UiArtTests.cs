using System;
using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

public class UiArtTests
{
    private readonly UiTestScene _scene = new();
    private Func<UiTheme> _load;

    [SetUp] public void SetUp() => _load = UiThemeProvider.LoadProjectTheme;

    [TearDown]
    public void TearDown()
    {
        UiThemeProvider.LoadProjectTheme = _load;
        UiThemeProvider.ResetProjectTheme();
        _scene.Clear();
    }

    private UiArtSet Set(UiArtSet fallback = null, params UiArtEntry[] entries)
    {
        var set = _scene.Make<UiArtSet>();
        set.fallback = fallback;
        set.entries.AddRange(entries);
        return set;
    }

    private static UiArtEntry Entry(string key, Sprite sprite = null, GameObject prefab = null, bool tint = false)
        => new() { key = key, sprite = sprite, prefab = prefab, tint = tint };

    private UiTheme ThemeWith(UiArtSet art)
    {
        var theme = _scene.Theme();
        theme.art = art;
        return theme;
    }

    private ThemedArt Art(Transform parent, string key, GameObject placeholder = null)
    {
        var go = _scene.Node("art", parent, typeof(Image));
        ((RectTransform)go.transform).sizeDelta = new Vector2(100f, 100f);
        go.SetActive(false);
        var art = go.AddComponent<ThemedArt>();
        art.Key         = key;
        art.placeholder = placeholder;
        go.SetActive(true);
        return art;
    }

    private Transform Under(UiArtSet set) => _scene.Provider(ThemeWith(set), _scene.Canvas()).transform;

    private static Image Image(Component art) => art.GetComponent<Image>();

    [Test]
    public void Game_Art_Wins_Over_Generic_Art()
    {
        var generic = _scene.Sprite();
        var mine = _scene.Sprite();
        var set = Set(Set(null, Entry("logo", generic)), Entry("logo", mine));

        var art = Art(Under(set), UiArtKeys.Logo);

        Assert.AreSame(mine, Image(art).sprite);
        Assert.IsTrue(Image(art).enabled);
        Assert.IsTrue(Image(art).preserveAspect);
    }

    [Test]
    public void Missing_Key_Uses_The_Fallback_Then_Hides()
    {
        var generic = _scene.Sprite();
        var parent = Under(Set(Set(null, Entry("emblem", generic))));
        var placeholder = _scene.Node("placeholder", parent);

        Assert.AreSame(generic, Image(Art(parent, UiArtKeys.Emblem)).sprite);
        Assert.IsFalse(Image(Art(parent, "nothing")).enabled);

        var art = Art(parent, "nothing", placeholder);
        Assert.IsTrue(placeholder.activeSelf);
        art.Key = UiArtKeys.Emblem;
        Assert.IsFalse(placeholder.activeSelf);
        Assert.IsTrue(Image(art).enabled);
    }

    [Test]
    public void Empty_Game_Entry_Hides_The_Generic_Art()
    {
        var set = Set(Set(null, Entry("hero", _scene.Sprite())), Entry("hero"));
        var parent = Under(set);
        var placeholder = _scene.Node("placeholder", parent);

        var art = Art(parent, UiArtKeys.Hero, placeholder);

        Assert.IsFalse(Image(art).enabled);
        Assert.IsFalse(placeholder.activeSelf);
    }

    [Test]
    public void Fallback_Loop_Does_Not_Hang()
    {
        var set = Set();
        set.fallback = set;

        Assert.IsFalse(set.TryGet("logo", out _));
    }

    [Test]
    public void Custom_Key_Works_Without_Code_Changes()
    {
        var kennel = _scene.Sprite();

        var art = Art(Under(Set(null, Entry(UiArtKeys.Icon("kennel"), kennel))), "icon/kennel");

        Assert.AreSame(kennel, Image(art).sprite);
    }

    [UnityTest]
    public IEnumerator Prefab_Is_Created_Once_And_Replaced_On_Theme_Change()
    {
        var first = _scene.Node("first");
        var second = _scene.Node("second");
        ((RectTransform)first.transform).sizeDelta = new Vector2(50f, 25f);
        var provider = _scene.Provider(ThemeWith(Set(null, Entry("hero", _scene.Sprite(), first))), _scene.Canvas());
        var art = Art(provider.transform, UiArtKeys.Hero);

        Assert.AreEqual(1, art.transform.childCount);
        var created = art.transform.GetChild(0);
        Assert.IsFalse(Image(art).enabled, "the prefab wins over the sprite");
        Assert.AreEqual(2f, created.localScale.x, .001f);
        Assert.AreEqual(2f, created.localScale.y, .001f);

        art.enabled = false;
        art.enabled = true;
        Assert.AreSame(created, art.transform.GetChild(0));

        provider.Theme = ThemeWith(Set(null, Entry("hero", prefab: second)));
        yield return null;

        Assert.AreEqual(1, art.transform.childCount);
        StringAssert.StartsWith("second", art.transform.GetChild(0).name);
    }

    [Test]
    public void Tint_Off_Keeps_The_Colours()
    {
        var sprite = _scene.Sprite();
        var set = Set(null, Entry("logo", sprite), Entry("icon/play", sprite, tint: true));
        var theme = ThemeWith(set);
        theme.palette.Set(UiColorToken.Ink, Color.red);
        var parent = _scene.Provider(theme, _scene.Canvas()).transform;

        var logo = Art(parent, UiArtKeys.Logo);
        var icon = Art(parent, "icon/play");
        logo.gameObject.AddComponent<ThemedGraphic>().Token = UiColorToken.Ink;
        icon.gameObject.AddComponent<ThemedGraphic>().Token = UiColorToken.Ink;

        Assert.AreEqual(Color.white, Image(logo).color);
        Assert.AreEqual(Color.red,   Image(icon).color);

        logo.Key = "icon/play";
        logo.GetComponent<ThemedGraphic>().Token = UiColorToken.Ink;
        Assert.AreEqual(Color.red, Image(logo).color);
    }

    // A chip authored with a coin and later given an icon: the icon takes the token, not the colour the prefab had.
    [Test]
    public void Art_That_Becomes_Tinted_Takes_Its_Token()
    {
        var sprite = _scene.Sprite();
        var theme = ThemeWith(Set(null, Entry("currency", sprite), Entry("icon/flag", sprite, tint: true)));
        theme.palette.Set(UiColorToken.ChipInk, Color.red);

        var art = Art(_scene.Provider(theme, _scene.Canvas()).transform, UiArtKeys.Currency);
        art.gameObject.AddComponent<ThemedGraphic>().Token = UiColorToken.ChipInk;
        Assert.AreEqual(Color.white, Image(art).color);

        art.Key = "icon/flag";

        Assert.AreEqual(Color.red, Image(art).color);
    }

    [Test]
    public void A_Button_Does_Not_Colour_Art_That_Keeps_Its_Colours()
    {
        var parent = Under(Set(null, Entry("currency", _scene.Sprite())));
        var button = _scene.Node("button", parent).AddComponent<UiButton>();
        var art = Art(button.transform, UiArtKeys.Currency);
        button.icon = Image(art);

        button.Kind = UiButtonKind.Leave;

        Assert.AreEqual(Color.white, Image(art).color);
    }

    [Test]
    public void Logo_Falls_Back_To_The_Product_Name()
    {
        var parent = Under(Set());
        var label = _scene.Node("name", parent).AddComponent<TextMeshProUGUI>();

        Art(parent, UiArtKeys.Logo, label.gameObject);

        Assert.IsTrue(label.gameObject.activeSelf);
        Assert.AreEqual(Application.productName, label.text);
    }

    [Test]
    public void Provider_Without_A_Theme_Uses_The_Project_Theme()
    {
        var project = _scene.Theme();
        int loads = 0;
        UiThemeProvider.LoadProjectTheme = () => { loads++; return project; };
        UiThemeProvider.ResetProjectTheme();

        var a = _scene.Node("a").AddComponent<UiThemeProvider>();
        var b = _scene.Node("b").AddComponent<UiThemeProvider>();

        Assert.AreSame(project, a.Theme);
        Assert.AreSame(project, b.Theme);
        Assert.AreEqual(1, loads);
    }

    [Test]
    public void Provider_With_A_Theme_Ignores_The_Project_Theme()
    {
        var project = _scene.Theme();
        var own = _scene.Theme();
        UiThemeProvider.LoadProjectTheme = () => project;
        UiThemeProvider.ResetProjectTheme();

        Assert.AreSame(own, _scene.Provider(own).Theme);
    }
}
