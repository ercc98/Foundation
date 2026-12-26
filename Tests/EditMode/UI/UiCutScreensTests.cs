using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.UI.Editor;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;

public class UiCutScreensTests
{
    private readonly List<Object> _spawned = new();

    [TearDown]
    public void TearDown()
    {
        foreach (var o in _spawned) if (o) Object.DestroyImmediate(o);
        _spawned.Clear();
    }

    // Edit mode runs no layout callbacks: size the canvas, then pose and lay out by hand.
    private GameObject Show(UiFamily family, string name, Vector2 size)
    {
        var canvas = new GameObject("canvas", typeof(RectTransform), typeof(Canvas), typeof(UiThemeProvider));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        ((RectTransform)canvas.transform).sizeDelta = size;
        canvas.GetComponent<UiThemeProvider>().Theme = UiGameSetup.Looks().Single(t => t.style.family == family);
        _spawned.Add(canvas);

        var screen = (GameObject)PrefabUtility.InstantiatePrefab(UiMenu.Load(family, name), canvas.transform);
        Canvas.ForceUpdateCanvases();
        foreach (var layout in screen.GetComponentsInChildren<UiPoseLayout>(true)) layout.Apply();
        Rebuild(screen);
        return screen;
    }

    private static void Rebuild(GameObject screen)
    {
        for (int pass = 0; pass < 2; pass++)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var group in screen.GetComponentsInChildren<LayoutGroup>()) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)group.transform);
        }
    }

    // ---------- Fit ----------

    [Test]
    public void Screens_Fit_Every_Pose(
        [Values(UiFamily.Slash, UiFamily.Arc)] UiFamily family,
        [Values("Home", "Settings", "Pause", "Results", "Collection", "Modes", "Toast")] string name,
        [Values("360x800", "360x640", "800x360", "569x759")] string screen)
    {
        var parts  = screen.Split('x');
        var size   = new Vector2(int.Parse(parts[0]), int.Parse(parts[1]));
        var shown  = Show(family, name, size);
        var safe   = (RectTransform)shown.transform.Find("Safe");
        var pieces = safe.GetComponentsInChildren<Selectable>().Select(s => (name: s.name, rect: In(safe, Box(s))))
                         .Concat(safe.GetComponentsInChildren<TMP_Text>().Where(Stands)
                                     .Select(t => (name: t.transform.parent.name + "/" + t.name, rect: In(safe, t.rectTransform))))
                         .ToArray();

        Assert.IsNotEmpty(pieces, "nothing to measure");

        var area = safe.rect;
        foreach (var (piece, rect) in pieces)
            Assert.That(rect.xMin >= area.xMin - 1f && rect.xMax <= area.xMax + 1f && rect.yMin >= area.yMin - 1f && rect.yMax <= area.yMax + 1f,
                        $"{piece} {rect} leaves the safe area {area}");

        // Only Slash bleeds: its main button on Home runs off the screen on purpose.
        if (family == UiFamily.Arc) Assert_Buttons_Are_Drawn_Inside((RectTransform)shown.transform, safe);

        for (int i = 0; i < pieces.Length; i++)
            for (int j = i + 1; j < pieces.Length; j++)
            {
                Rect a = pieces[i].rect, b = pieces[j].rect;
                bool over = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > 1f && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > 1f;
                Assert.IsFalse(over, $"{pieces[i].name} {a} is over {pieces[j].name} {b}");
            }
    }

    private static void Assert_Buttons_Are_Drawn_Inside(RectTransform screen, RectTransform safe)
    {
        var area = screen.rect;
        foreach (var graphic in safe.GetComponentsInChildren<Selectable>().SelectMany(s => s.GetComponentsInChildren<Graphic>()))
        {
            if (graphic.GetComponentInParent<RectMask2D>()) continue;
            var rect = In(screen, graphic.rectTransform);
            Assert.That(rect.xMin >= area.xMin - 1f && rect.xMax <= area.xMax + 1f, $"{graphic.name} of a button {rect} leaves the screen {area}");
        }
    }

    // A text of its own: a button's words go with the button, and a list scrolls what does not fit.
    private static bool Stands(TMP_Text text) => !text.GetComponentInParent<Selectable>() && !text.GetComponentInParent<RectMask2D>();

    // What a slider draws: its touch band is taller and may reach under the words above it.
    private static RectTransform Box(Selectable selectable)
        => (RectTransform)(selectable is Slider slider ? slider.handleRect.parent : selectable.transform);

    // Where it stands before its own tilt, as a title of the cut looks has.
    private static Rect In(RectTransform space, RectTransform node)
    {
        var rect = node.rect;
        var min  = space.InverseTransformPoint(node.parent.TransformPoint(node.localPosition + (Vector3)rect.min));
        var max  = space.InverseTransformPoint(node.parent.TransformPoint(node.localPosition + (Vector3)rect.max));
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    [Test]
    public void Arc_Page_Dots_Are_Round()
    {
        var dots = UiMenu.Load(UiFamily.Arc, "Modes").GetComponentInChildren<UiPageDots>(true);

        Assert.AreEqual(UiShapeSlot.Track, (dots.dot as UiShape)?.Slot);
    }

    // ---------- Data ----------

    [Test]
    public void Both_Families_Fill_The_Same_Screen_Data()
    {
        var entry = Make<CollectionEntryDefinition>();
        entry.entryId = "scarf";
        entry.title   = "Red scarf";
        entry.description = "Run 500 m";
        var catalog = Make<CollectionCatalog>();
        var so   = new SerializedObject(catalog);
        var list = so.FindProperty("entries");
        list.arraySize = 1;
        list.GetArrayElementAtIndex(0).objectReferenceValue = entry;
        so.ApplyModifiedPropertiesWithoutUndo();

        var data = new ResultData
        {
            title = "New record", stars = 2, rule = "One mark for each record", earned = "+85",
            rewardTitle = "New reward", rewardText = "Waiting",
            stats = new[] { new ResultStat { label = "Distance", value = 512f, format = "{0:0} m", note = "Best 512 m", isBest = true } }
        };
        var modes = new List<ModeInfo>
        {
            new() { id = "run", title = "Classic", text = "Run", state = ModeState.Open },
            new() { id = "night", title = "Night run", text = "Little light", how = "Buy it", state = ModeState.Purchasable, cost = 300 }
        };

        var slash = Filled(UiFamily.Slash, data, modes, catalog);
        var arc   = Filled(UiFamily.Arc, data, modes, catalog);

        CollectionAssert.AreEqual(slash, arc);
        foreach (var expected in new[] { "New record", "+85", "Night run", "300", "Red scarf" })
            CollectionAssert.Contains(slash, expected);
    }

    // Every word the three data screens show.
    private string[] Filled(UiFamily family, ResultData data, List<ModeInfo> modes, CollectionCatalog catalog)
    {
        var size = new Vector2(360f, 800f);
        var results    = Show(family, "Results", size);
        var choice     = Show(family, "Modes", size);
        var collection = Show(family, "Collection", size);

        // Heard only while the data goes in: laying out in edit mode has TextMeshPro warnings of its own.
        var heard = new List<string>();
        Application.LogCallback hear = (message, _, type) => { if (type != LogType.Log) heard.Add(message); };
        Application.logMessageReceived += hear;
        try
        {
            results.GetComponent<ResultScreen>().Show(data);
            choice.GetComponent<ModeScreen>().Show(modes, "run");
            collection.GetComponent<CollectionScreen>().Bind(catalog, null);
        }
        finally { Application.logMessageReceived -= hear; }
        CollectionAssert.IsEmpty(heard, family.ToString());

        return new[] { results, choice, collection }
              .SelectMany(s => s.GetComponentsInChildren<TMP_Text>())
              .Select(t => t.text)
              .OrderBy(t => t, System.StringComparer.Ordinal)
              .ToArray();
    }

    private T Make<T>() where T : ScriptableObject
    {
        var made = ScriptableObject.CreateInstance<T>();
        _spawned.Add(made);
        return made;
    }
}
