using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;
using Object = UnityEngine.Object;

public class UiCurtainTests
{
    private readonly UiTestScene _scene = new();
    private readonly List<Vector2> _outline = new();
    private bool _reduced;

    [SetUp]
    public void SetUp()
    {
        _reduced = UiMotionSettings.Reduced;
        UiMotionSettings.Reduced = true;
    }

    [TearDown]
    public void TearDown()
    {
        UiMotionSettings.Reduced = _reduced;
        _scene.Clear();
    }

    private T Make<T>(float width, float height, UiTheme theme = null) where T : UiCurtain
    {
        var canvas = _scene.Node("canvas", null, typeof(Canvas), typeof(UiThemeProvider));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        ((RectTransform)canvas.transform).sizeDelta = new Vector2(width, height);
        canvas.GetComponent<UiThemeProvider>().Theme = theme ? theme : _scene.Theme();

        var root = (RectTransform)_scene.Node("curtain", canvas.transform).transform;
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.sizeDelta = Vector2.zero;

        var curtain = root.gameObject.AddComponent<T>();
        curtain.Build();
        Canvas.ForceUpdateCanvases();
        return curtain;
    }

    // What a part draws, in the space of the curtain.
    private List<Vector2> OutlineOf(UiCurtain curtain, Graphic part)
    {
        if (part is UiDisc disc) disc.Outline(_outline);
        else ((UiSlant)part).Outline(_outline);

        var points = new List<Vector2>(_outline.Count);
        foreach (var p in _outline) points.Add(curtain.transform.InverseTransformPoint(part.transform.TransformPoint(p)));
        return points;
    }

    private static bool Inside(List<Vector2> polygon, Vector2 p)
    {
        if (polygon.Count < 3) return false;
        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 a = polygon[i], edge = polygon[(i + 1) % polygon.Count] - a, to = p - a;
            if (edge.x * to.y - edge.y * to.x > .01f) return false;   // clockwise: inside is on the right
        }
        return true;
    }

    private void AssertCovered(UiCurtain curtain)
    {
        var rect = ((RectTransform)curtain.transform).rect;
        var shapes = new List<List<Vector2>>();
        foreach (var part in curtain.GetComponentsInChildren<MaskableGraphic>())
            if (part is UiDisc or UiSlant) shapes.Add(OutlineOf(curtain, part));

        for (int x = 0; x <= 20; x++)
        for (int y = 0; y <= 20; y++)
        {
            var p = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, x / 20f), Mathf.Lerp(rect.yMin, rect.yMax, y / 20f));
            Assert.IsTrue(shapes.Exists(shape => Inside(shape, p)), $"{p} is not covered");
        }
    }

    [Test]
    public void Grow_Keeps_Its_Emblem_In_The_Middle()
    {
        var curtain = Make<GrowCurtain>(360f, 800f);

        curtain.Cover(new Vector2(150f, 300f), () => { });

        Assert.AreEqual(Vector2.zero, ((RectTransform)curtain.transform.Find("Emblem")).anchoredPosition);
    }

    private static readonly object[] Sizes = { new[] { 360f, 800f }, new[] { 800f, 360f }, new[] { 569f, 759f } };

    [TestCaseSource(nameof(Sizes))]
    public void Grow_Covers_Every_Corner(float[] size) => Covers<GrowCurtain>(size);

    [TestCaseSource(nameof(Sizes))]
    public void Sweep_Covers_Every_Corner(float[] size) => Covers<SweepCurtain>(size);

    [TestCaseSource(nameof(Sizes))]
    public void Bands_Covers_Every_Corner(float[] size) => Covers<BandsCurtain>(size);

    private void Covers<T>(float[] size) where T : UiCurtain
    {
        var curtain = Make<T>(size[0], size[1]);
        bool covered = false;

        curtain.Cover(Vector2.zero, () => covered = true);

        Assert.IsTrue(covered);
        AssertCovered(curtain);
    }

    [Test]
    public void Emblem_Comes_From_The_Art_Set()
    {
        var theme = _scene.Theme();
        theme.art = _scene.Make<UiArtSet>();
        var sprite = _scene.Sprite();
        theme.art.entries.Add(new UiArtEntry { key = UiArtKeys.Emblem, sprite = sprite, tint = true });

        var curtain = Make<GrowCurtain>(360f, 800f, theme);

        var emblem = curtain.emblem.GetComponent<Image>();
        Assert.AreSame(sprite, emblem.sprite);
        Assert.IsTrue(emblem.enabled);
    }

    [TestCase(false, 1f)]
    [TestCase(true, -1f)]
    public void Sweep_Leaves_By_The_Opposite_Side(bool rightToLeft, float side)
    {
        var curtain = Make<SweepCurtain>(360f, 800f);
        curtain.rightToLeft = rightToLeft;

        curtain.Cover(Vector2.zero, null);
        curtain.Open(null);

        foreach (var part in new[] { curtain.body, curtain.frontEdge, curtain.backEdge })
            foreach (var p in OutlineOf(curtain, part)) Assert.Greater(p.x * side, 180f, part.name);
    }

    [Test]
    public void Sweep_Without_A_Pattern_Has_A_Plain_Edge()
    {
        var theme = _scene.Theme();
        theme.art = _scene.Make<UiArtSet>();
        theme.art.entries.Add(new UiArtEntry { key = UiArtKeys.CurtainPattern });
        var curtain = Make<SweepCurtain>(360f, 800f, theme);

        curtain.Cover(Vector2.zero, null);

        Assert.AreSame(Texture2D.whiteTexture, curtain.frontEdge.mainTexture);
        Assert.AreSame(Texture2D.whiteTexture, curtain.backEdge.mainTexture);
    }

    [Test]
    public void Sweep_Tiles_The_Pattern_On_Its_Edges()
    {
        var theme = _scene.Theme();
        theme.art = _scene.Make<UiArtSet>();
        var sprite = _scene.Sprite();
        theme.art.entries.Add(new UiArtEntry { key = UiArtKeys.CurtainPattern, sprite = sprite, tint = true });
        var curtain = Make<SweepCurtain>(360f, 800f, theme);

        curtain.Cover(Vector2.zero, null);

        Assert.AreSame(sprite.texture, curtain.frontEdge.mainTexture);
        Assert.AreSame(Texture2D.whiteTexture, curtain.body.mainTexture);
    }

    [UnityTest]
    public IEnumerator Bands_Leave_Downwards()
    {
        var theme = _scene.Theme();
        theme.motion = new UiMotion { open = .6f };
        var curtain = Make<BandsCurtain>(360f, 800f, theme);
        curtain.Cover(Vector2.zero, null);

        UiMotionSettings.Reduced = false;
        curtain.Open(null);
        yield return UiTestScene.Wait(.25f);

        var points = OutlineOf(curtain, curtain.bands[0]);
        float top = float.MinValue, bottom = float.MaxValue;
        foreach (var p in points)
        {
            top    = Mathf.Max(top, p.y);
            bottom = Mathf.Min(bottom, p.y);
        }
        Assert.Less(top, 399f);
        Assert.Less(bottom, -399f);
    }

    [Test]
    public void Roll_Away_Ends_Off_Screen()
    {
        var curtain = Make<GrowCurtain>(360f, 800f);
        curtain.exit = GrowExit.RollAway;
        curtain.Cover(Vector2.zero, null);

        curtain.Open(null);

        var points = OutlineOf(curtain, curtain.disc);
        Assert.IsNotEmpty(points);
        foreach (var p in points) Assert.Greater(p.x, 180f);
    }
}
