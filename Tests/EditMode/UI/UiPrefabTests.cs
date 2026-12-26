using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.UI.Editor;
using ErccDev.Foundation.UI.UGUI;

public class UiPrefabTests
{
    private const string Root = "/Runtime/UI/UGUI/";

    private static readonly string[] Names =
    {
        "UiCanvas", "Screen", "ButtonLarge", "Button", "ButtonStack", "ButtonIcon", "Panel", "Chip", "Stat", "Stars", "Reward",
        "SettingRow", "ProgressBar", "Popup", "Home", "Settings", "Pause", "Results", "Collection", "CollectionCard", "Toast",
        "Carousel", "Modes", "ModeCard"
    };

    // One prefab for every family.
    private static readonly string[] ForAll = { "GrowCurtain", "RollAwayCurtain", "SweepCurtain", "BandsCurtain" };

    // What a screen may count on, whatever the family.
    private static readonly string[] Shared =
    {
        "UiCanvas", "Screen", "ButtonLarge", "Button", "ButtonIcon", "Chip", "Stat", "Stars", "Reward", "SettingRow", "ProgressBar", "Popup"
    };

    private static readonly string[] CutOnly = { "Page", "Score", "StatColumn" };

    private static readonly string[] Screens =
    {
        "Home", "Settings", "Pause", "Results", "Collection", "CollectionCard", "Toast", "Carousel", "Modes", "ModeCard"
    };

    private readonly List<Object> _spawned = new();

    [TearDown]
    public void TearDown()
    {
        foreach (var o in _spawned) if (o) Object.DestroyImmediate(o);
        _spawned.Clear();
    }

    private static string[] Prefabs()
        => AssetDatabase.FindAssets("t:Prefab")
                        .Select(AssetDatabase.GUIDToAssetPath)
                        .Where(p => p.Contains(Root + "Prefabs/"))
                        .OrderBy(p => p)
                        .ToArray();

    private static string[] Cut() => Prefabs().Where(p => !p.Contains("/Raised/") && !p.Contains("/Shared/")).ToArray();

    private static IEnumerable<string> NamesOf(UiFamily family)
        => Prefabs().Where(p => p.Contains($"/{family}/")).Select(System.IO.Path.GetFileNameWithoutExtension);

    // At the size of the narrow portrait screen of the design.
    private GameObject Instance(string path)
    {
        var canvas = new GameObject("canvas", typeof(RectTransform), typeof(Canvas));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        ((RectTransform)canvas.transform).sizeDelta = new Vector2(360f, 800f);
        _spawned.Add(canvas);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), canvas.transform);
        Canvas.ForceUpdateCanvases();
        return instance;
    }

    [Test]
    public void Every_Prefab_Of_The_Raised_Family_Is_Shipped()
        => CollectionAssert.IsSubsetOf(Names.Select(n => Root + "Prefabs/Raised/" + n + ".prefab"),
                                       Prefabs().Select(p => p.Substring(p.IndexOf(Root))));

    [Test]
    public void The_Shared_Prefabs_Are_Shipped()
        => CollectionAssert.IsSubsetOf(ForAll.Select(n => Root + "Prefabs/Shared/" + n + ".prefab"),
                                       Prefabs().Select(p => p.Substring(p.IndexOf(Root))));

    [Test]
    public void Every_Look_Has_A_Curtain()
    {
        foreach (var look in UiGameSetup.Looks()) Assert.IsNotNull(look.curtain, look.name);
    }

    [Test]
    public void The_Menu_Puts_A_Shared_Prefab_At_The_Root()
    {
        var made = UiMenu.Create("GrowCurtain", null);
        _spawned.Add(made);

        Assert.IsNull(made.transform.parent);
    }

#if FOUNDATION_ADDRESSABLES
    // It lives next to its script: without Addressables neither of them works.
    [Test]
    public void The_Menu_Puts_The_Curtain_Loader_At_The_Root()
    {
        var made = UiMenu.Create("CurtainSceneLoader", null);
        _spawned.Add(made);

        Assert.IsNull(made.transform.parent);
        Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(made));
        StringAssert.Contains("/Runtime/Loader/UGUI/Prefabs/",
                              AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(made)));
    }
#endif

    [TestCaseSource(nameof(Prefabs))]
    public void Has_No_Missing_Scripts_Or_References(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        foreach (var node in prefab.GetComponentsInChildren<Transform>(true))
        {
            Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject), node.name);
            foreach (var component in node.GetComponents<Component>())
            {
                var property = new SerializedObject(component).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    Assert.IsFalse(property.objectReferenceValue == null && property.objectReferenceInstanceIDValue != 0,
                                   $"{node.name}.{component.GetType().Name}.{property.propertyPath}");
                }
            }
        }
    }

    [TestCaseSource(nameof(Prefabs))]
    public void Buttons_Are_At_Least_48(string path)
    {
        foreach (var selectable in Instance(path).GetComponentsInChildren<Selectable>(true))
        {
            var rect = ((RectTransform)selectable.transform).rect;
            Assert.GreaterOrEqual(rect.width, 47.9f, selectable.name);
            Assert.GreaterOrEqual(rect.height, 47.9f, selectable.name);
        }
    }

    [TestCaseSource(nameof(Prefabs))]
    public void Texts_Are_At_Least_15(string path)
    {
        foreach (var text in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<TMP_Text>(true))
        {
            Assert.GreaterOrEqual(text.fontSize, 15f, text.name);
            if (text.enableAutoSizing) Assert.GreaterOrEqual(text.fontSizeMin, 15f, text.name);
        }
    }

    [TestCaseSource(nameof(Prefabs))]
    public void Only_Interactive_Graphics_Catch_Touches(string path)
    {
        foreach (var graphic in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Graphic>(true))
        {
            if (!graphic.raycastTarget || graphic.name == "Scrim") continue;
            Assert.IsNotNull(graphic.GetComponentInParent<Selectable>(true), graphic.name);
        }
    }

    [Test]
    public void Prefabs_Use_Art_Keys_And_Not_Direct_Sprites()
    {
        foreach (var path in Prefabs())
        {
            foreach (var image in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Image>(true))
            {
                if (!image.sprite || image.GetComponent<ThemedArt>()) continue;
                var shape = AssetDatabase.GetAssetPath(image.sprite);
                StringAssert.Contains("/Sprites/Shapes/", shape, $"{path}: {image.name} points at a picture");
            }
        }
    }

    // Untinted art counts too: a game may give its key a tinted icon.
    [TestCaseSource(nameof(Prefabs))]
    public void Pictures_Are_Coloured_By_A_Token(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var buttonIcons = prefab.GetComponentsInChildren<UiButton>(true)
                                .Select(b => new SerializedObject(b).FindProperty("icon").objectReferenceValue)
                                .ToArray();

        foreach (var art in prefab.GetComponentsInChildren<ThemedArt>(true))
            Assert.IsTrue(art.GetComponent<ThemedGraphic>() || buttonIcons.Contains(art.GetComponent<Image>()),
                          $"{art.transform.parent.name}/{art.name} keeps its authored colour");
    }

    [Test]
    public void Generic_Art_Has_Every_Known_Icon()
    {
        var path = AssetDatabase.FindAssets("GenericArt t:UiArtSet").Select(AssetDatabase.GUIDToAssetPath).Single(p => p.Contains(Root));
        var art = AssetDatabase.LoadAssetAtPath<UiArtSet>(path);

        var keys = new[] { UiArtKeys.Currency, UiArtKeys.StarOn, UiArtKeys.StarOff, UiArtKeys.CurtainPattern }.Concat(new[]
        {
            "play", "pause", "replay", "home", "gear", "leave", "help", "grid", "den", "close", "back", "check", "lock", "unlock",
            "globe", "sound", "music", "shield", "sliders", "vibrate", "prev", "next", "down", "flag"
        }.Select(UiArtKeys.Icon));

        foreach (var key in keys)
        {
            Assert.IsTrue(art.TryGet(key, out var entry), key);
            Assert.IsNotNull(entry.sprite, key);
        }
    }

    // Its parts may have a themed component, which paints too: it must not win over the switch.
    [Test]
    public void A_Switch_Keeps_Its_Colours([Values] UiFamily family, [Values] bool on)
    {
        var theme  = UiGameSetup.Looks().First(t => t.style.family == family);
        var row    = Instance(AssetDatabase.GetAssetPath(UiMenu.Load(family, "SettingRow")));
        var toggle = row.GetComponentInChildren<UiSwitch>();
        var label  = (TMP_Text)new SerializedObject(toggle).FindProperty("label").objectReferenceValue;
        var provider = row.transform.parent.gameObject.AddComponent<UiThemeProvider>();

        var face = theme.palette.Get(on ? UiColorToken.Active : UiColorToken.Disabled);
        var ink  = theme.palette.Get(on ? UiColorToken.ActiveInk : UiColorToken.DisabledInk);

        row.SetActive(false);
        toggle.SetIsOnWithoutNotify(on);
        provider.Theme = theme;
        row.SetActive(true);
        Assert.AreEqual(ink, label.color);
        Assert.AreEqual(face, toggle.track.color);

        provider.Theme = null;
        provider.Theme = theme;
        Assert.AreEqual(ink, label.color, "after a theme change");
        Assert.AreEqual(face, toggle.track.color, "after a theme change");
    }

    [Test]
    public void Panel_Rows_Keep_Their_Height_And_A_Gap([Values] UiFamily family, [Values("Pause", "Results")] string name)
    {
        var screen = Instance(AssetDatabase.GetAssetPath(UiMenu.Load(family, name)));
        var body   = (RectTransform)screen.GetComponentsInChildren<Transform>().First(t => t.name == "Stats").parent;
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)screen.transform);

        float above = float.NaN;
        foreach (RectTransform row in body)
        {
            var element = row.GetComponent<LayoutElement>();
            if (!row.gameObject.activeSelf || element && element.ignoreLayout || row.name == "Backing" || row.name == "Card") continue;

            float top = row.localPosition.y + row.rect.yMax;
            if (!float.IsNaN(above)) Assert.GreaterOrEqual(above - top, 7.9f, $"{row.name} touches the row above");
            above = row.localPosition.y + row.rect.yMin;

            if (row.name == "Stats" || row.name == "Row") Assert.LessOrEqual(row.rect.height, element.preferredHeight + .5f, row.name);
        }
    }

    // ---------- Cut families ----------

    [Test]
    public void Every_Family_Has_The_Shared_Prefabs()
    {
        CollectionAssert.IsSubsetOf(Shared, NamesOf(UiFamily.Raised));
        CollectionAssert.IsSubsetOf(Screens, NamesOf(UiFamily.Raised));
        CollectionAssert.AreEquivalent(Shared.Concat(CutOnly).Concat(Screens), NamesOf(UiFamily.Slash));
        CollectionAssert.AreEquivalent(Shared.Concat(CutOnly).Concat(Screens), NamesOf(UiFamily.Arc));
    }

    [TestCaseSource(nameof(Cut))]
    public void Cut_Prefabs_Use_No_Raised_Sprites(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        foreach (var graphic in prefab.GetComponentsInChildren<ThemedGraphic>(true))
            Assert.AreEqual(UiSpriteSlot.None, graphic.Slot, graphic.name);
        foreach (var image in prefab.GetComponentsInChildren<Image>(true))
            if (image.sprite && !image.GetComponent<ThemedArt>()) Assert.AreEqual("Glow", image.sprite.name, image.name);
        Assert.IsEmpty(prefab.GetComponentsInChildren<ThemedShape>(true));
    }

    [Test]
    public void Arc_Prefabs_Are_Variants_Of_Slash()
    {
        foreach (var name in NamesOf(UiFamily.Arc))
        {
            var arc = UiMenu.Load(UiFamily.Arc, name);
            Assert.AreEqual(PrefabAssetType.Variant, PrefabUtility.GetPrefabAssetType(arc), name);
            Assert.AreEqual(UiMenu.Load(UiFamily.Slash, name), PrefabUtility.GetCorrespondingObjectFromSource(arc), name);
        }
    }

    // Titles and large buttons always show the whole word. A narrower button may cut it, but only after giving all it has.
    [TestCaseSource(nameof(Cut))]
    public void Long_Labels_Shrink_And_Stay_Inside(string path)
    {
        const string Word = "Benutzerkontoeinstellung";   // 24 letters
        var texts = Instance(path).GetComponentsInChildren<TMP_Text>().Where(t => IsButtonLabel(t) || IsTitle(t)).ToArray();
        foreach (var text in texts) text.text = Word;
        Canvas.ForceUpdateCanvases();

        foreach (var text in texts)
        {
            text.ForceMeshUpdate();
            var where = $"{text.transform.parent.name}/{text.name}";
            var info  = text.textInfo;
            Assert.AreEqual(1, info.lineCount, where);

            // Not textBounds: it adds the bold spacing after the last letter, which draws nothing. The line leaves it out.
            float width = info.lineInfo[0].maxAdvance - info.characterInfo[0].origin;
            Assert.LessOrEqual(width, text.rectTransform.rect.width + .01f, where);

            // It gives way in width first (up to 25%) and then in size, so a word may fit at its full size.
            Assert.Less(width, text.preferredWidth, where);
            Assert.That(text.fontSize, Is.InRange(15f, text.fontSizeMax), where);

            bool whole = info.characterCount == Word.Length && char.ToLowerInvariant(info.characterInfo[Word.Length - 1].character) == Word[^1];
            if (IsTitle(text) || path.EndsWith("/ButtonLarge.prefab")) Assert.IsTrue(whole, $"{where} is cut");
            else if (!whole) Assert.AreEqual(15f, text.fontSize, .1f, $"{where} is cut before it is at its smallest");
        }
    }

    private static bool IsButtonLabel(TMP_Text text) => text.name == "Label" && text.GetComponentInParent<UiButton>();

    // Its own object, or the text inside a Title (Title/Text, Title/Motion/Text).
    private static bool IsTitle(TMP_Text text)
        => text.name == "Title" || text.transform.parent.name == "Title" || text.transform.parent.parent.name == "Title";

    [TestCase(UiFamily.Slash)]
    [TestCase(UiFamily.Arc)]
    public void Style_Defines_Every_Shape(UiFamily family)
    {
        var style = UiGameSetup.Looks().Single(t => t.style.family == family).style;
        foreach (UiShapeSlot slot in System.Enum.GetValues(typeof(UiShapeSlot)))
        {
            if (slot == UiShapeSlot.None) continue;
            foreach (bool landscape in new[] { false, true })
            {
                var where = $"{slot}, landscape {landscape}";
                Assert.IsTrue(style.TryGetShape(slot, landscape, out var def), where);
                if (def.kind == UiShapeKind.Polygon) Assert.GreaterOrEqual(def.points.Length, 3, where);
                if (def.kind == UiShapeKind.Ellipse) Assert.Greater(Mathf.Min(def.radius.x, def.radius.y), 0f, where);
            }
        }
    }

    // ---------- Menu ----------

    [Test]
    public void Menu_Creates_The_Prefab_With_Undo()
    {
        var made = UiMenu.Create("Button", null);
        Assert.IsNotNull(made);
        _spawned.Add(made.transform.root.gameObject);
        Assert.IsNotNull(made.GetComponentInParent<Canvas>());

        Undo.PerformUndo();
        Assert.IsTrue(made == null);
    }

    [Test]
    public void Menu_Creates_Inside_The_Open_Prefab()
    {
        const string Folder = "Assets/FoundationUiMenuTemp";
        AssetDatabase.CreateFolder("Assets", "FoundationUiMenuTemp");
        try
        {
            var root = new GameObject("root", typeof(RectTransform));
            PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Root.prefab");
            Object.DestroyImmediate(root);
            var stage = PrefabStageUtility.OpenPrefab(Folder + "/Root.prefab");

            var made = UiMenu.Create("Button", null);

            Assert.AreEqual(stage.scene, made.scene);
            Assert.IsTrue(made.transform.IsChildOf(stage.prefabContentsRoot.transform));
            stage.ClearDirtiness();
        }
        finally
        {
            StageUtility.GoToMainStage();
            AssetDatabase.DeleteAsset(Folder);
        }
    }

    [Test]
    public void Menu_Uses_The_Family_Of_The_Theme()
    {
        var style = ScriptableObject.CreateInstance<UiStyle>();
        var theme = ScriptableObject.CreateInstance<UiTheme>();
        theme.style = style;
        var canvas = new GameObject("canvas", typeof(Canvas), typeof(UiThemeProvider));
        _spawned.AddRange(new Object[] { style, theme, canvas });
        canvas.GetComponent<UiThemeProvider>().Theme = theme;

        Assert.AreEqual(UiFamily.Raised, UiMenu.FamilyFor(canvas));
        style.family = UiFamily.Arc;
        Assert.AreEqual(UiFamily.Arc, UiMenu.FamilyFor(canvas));

        UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Arc"));
        Assert.IsNull(UiMenu.Create("Panel", canvas));   // the cut families have Page instead
        Assert.AreEqual(0, canvas.transform.childCount);
    }
}
