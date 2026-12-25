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
        "SettingRow", "ProgressBar", "Popup"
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
        Assert.IsNull(UiMenu.Create("Button", canvas));
        Assert.AreEqual(0, canvas.transform.childCount);
    }
}
