using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

public class UiShapeTests
{
    private const float Near = .01f;

    private readonly UiTestScene _scene = new();

    [TearDown]
    public void TearDown() => _scene.Clear();

    // ---------- Helpers ----------

    // The pivot is at the bottom left, so the mesh is in the units of the definitions.
    private UiShape Shape(Vector2 size, params UiShapeEntry[] shapes)
    {
        var theme = _scene.Theme();
        theme.style.shapes = shapes;
        var canvas = _scene.Canvas();
        var go = _scene.Node("shape", _scene.Provider(theme, canvas).transform);
        var rect = (RectTransform)go.transform;
        rect.pivot = Vector2.zero;
        rect.sizeDelta = size;
        var shape = go.AddComponent<UiShape>();
        shape.Slot = UiShapeSlot.Button;
        return shape;
    }

    private static UiShapeEntry Entry(UiShapeDef def, UiShapeSlot slot = UiShapeSlot.Button) => new() { slot = slot, shape = def };

    private static UiShapeDef Rounded(float topLeft, float topRight, float bottomRight, float bottomLeft)
        => new() { kind = UiShapeKind.Rounded, radii = new Vector4(topLeft, topRight, bottomRight, bottomLeft) };

    private sealed class Probe
    {
        public readonly List<UIVertex> all = new();
        public IEnumerable<UIVertex> Edge => all.Where(v => v.color.a == 0);
        // Each corner is there once per triangle that uses it.
        public Vector2[] Corners => all.Where(v => v.color.a > 0).Select(v => (Vector2)v.position).Distinct().ToArray();
        public float XMin => Corners.Min(p => p.x);
        public float XMax => Corners.Max(p => p.x);
        public float YMin => Corners.Min(p => p.y);
        public float YMax => Corners.Max(p => p.y);
    }

    private static Probe Mesh(UiShape shape)
    {
        using var helper = new VertexHelper();
        typeof(UiShape).GetMethod("OnPopulateMesh", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null,
                                  new[] { typeof(VertexHelper) }, null).Invoke(shape, new object[] { helper });
        var probe = new Probe();
        helper.GetUIVertexStream(probe.all);
        return probe;
    }

    private static void AssertCorners(Probe mesh, params Vector2[] expected)
    {
        Assert.AreEqual(expected.Length, mesh.Corners.Length, string.Join(" ", mesh.Corners));
        foreach (var corner in expected)
            Assert.IsTrue(mesh.Corners.Any(p => Vector2.Distance(p, corner) < Near), $"no corner at {corner}: {string.Join(" ", mesh.Corners)}");
    }

    // ---------- Outline ----------

    [Test]
    public void Rectangle_Without_A_Style()
    {
        var expected = new[] { new Vector2(0, 0), new Vector2(0, 40), new Vector2(100, 40), new Vector2(100, 0) };

        AssertCorners(Mesh(Shape(new Vector2(100, 40))), expected);

        var alone = _scene.Node("alone", _scene.Canvas());
        ((RectTransform)alone.transform).pivot = Vector2.zero;
        ((RectTransform)alone.transform).sizeDelta = new Vector2(100, 40);
        AssertCorners(Mesh(alone.AddComponent<UiShape>()), expected);
    }

    [Test]
    public void Skew_Moves_The_Top_To_The_Right()
    {
        var mesh = Mesh(Shape(new Vector2(100, 40), Entry(new UiShapeDef { skew = 45f })));
        AssertCorners(mesh, new Vector2(20, 40), new Vector2(120, 40), new Vector2(80, 0), new Vector2(-20, 0));
    }

    [Test]
    public void It_Turns_Counterclockwise_And_Then_Leans()
    {
        AssertCorners(Mesh(Shape(new Vector2(100, 40), Entry(new UiShapeDef { rotation = 90f }))),
                      new Vector2(30, 70), new Vector2(70, 70), new Vector2(70, -30), new Vector2(30, -30));

        // Leaning first would give a wider box: the 100 units of width would have become the height that leans.
        var both = Mesh(Shape(new Vector2(100, 40), Entry(new UiShapeDef { rotation = 90f, skew = 45f })));
        AssertCorners(both, new Vector2(80, 70), new Vector2(120, 70), new Vector2(20, -30), new Vector2(-20, -30));
    }

    [Test]
    public void Points_Mix_Anchor_And_Offset()
    {
        var def = new UiShapeDef
        {
            kind = UiShapeKind.Polygon,
            points = new UiShapePoint[] { new(0f, 1f, 0f, -30f), new(1f, 1f), new(.5f, 0f, 10f, 5f), new(0f, 0f) }
        };
        AssertCorners(Mesh(Shape(new Vector2(200, 100), Entry(def))),
                      new Vector2(0, 70), new Vector2(200, 100), new Vector2(110, 5), new Vector2(0, 0));

        def.min = new UiShapePoint(0f, 0f, -10f, -20f);
        def.max = new UiShapePoint(1f, 1f, 10f, 20f);
        Assert.AreEqual(210f, Mesh(Shape(new Vector2(200, 100), Entry(def))).XMax, Near);
    }

    [Test]
    public void Radii_Are_Limited_To_Half_The_Height()
    {
        var mesh = Mesh(Shape(new Vector2(200, 60), Entry(Rounded(0f, 999f, 999f, 0f))));

        var center = new Vector2(170f, 30f);
        Assert.IsTrue(mesh.Corners.Where(p => p.x > 170.1f).All(p => Mathf.Abs(Vector2.Distance(p, center) - 30f) < Near));
        Assert.AreEqual(200f, mesh.XMax, Near);
        Assert.IsTrue(mesh.Corners.Any(p => Vector2.Distance(p, new Vector2(0, 60)) < Near), "the left stays square");
        Assert.IsTrue(mesh.Corners.Any(p => Vector2.Distance(p, new Vector2(0, 0)) < Near), "the left stays square");
    }

    [Test]
    public void Ellipse_Stays_Inside_Its_Box()
    {
        var def = new UiShapeDef { kind = UiShapeKind.Ellipse, center = new Vector2(.22f, 0f), radius = new Vector2(1.35f, 1f) };
        var mesh = Mesh(Shape(new Vector2(360, 250), Entry(def)));

        Assert.AreEqual(0f, mesh.XMin, Near);
        Assert.AreEqual(360f, mesh.XMax, Near);
        Assert.AreEqual(0f, mesh.YMin, Near);
        Assert.AreEqual(250f, mesh.YMax, .2f);
        var top = mesh.Corners.OrderByDescending(p => p.y).First();
        Assert.AreEqual(.22f * 360f, top.x, 15f);
        foreach (var p in mesh.Corners.Where(p => p.x > Near && p.x < 360f - Near && p.y > Near))
            Assert.AreEqual(1f, Mathf.Pow((p.x - 79.2f) / 486f, 2f) + Mathf.Pow(p.y / 250f, 2f), .001f);
    }

    [Test]
    public void Zero_Size_Draws_Nothing()
    {
        Assert.AreEqual(0, Mesh(Shape(Vector2.zero)).all.Count);
        Assert.AreEqual(0, Mesh(Shape(new Vector2(100, 0), Entry(Rounded(9f, 9f, 9f, 9f)))).all.Count);
    }

    // ---------- Edge ----------

    [Test]
    public void Edge_Vertices_Are_Transparent_And_One_Pixel_Out()
    {
        var shape = Shape(new Vector2(100, 40));
        shape.canvas.scaleFactor = 2f;
        shape.color = Color.red;
        var mesh = Mesh(shape);

        Assert.IsNotEmpty(mesh.Edge);
        foreach (var vertex in mesh.Edge)
        {
            Assert.AreEqual(255, vertex.color.r, "it fades, it does not turn black");
            var p = (Vector2)vertex.position;
            Assert.AreEqual(.5f, p.x < 50f ? -p.x : p.x - 100f, Near);
            Assert.AreEqual(.5f, p.y < 20f ? -p.y : p.y - 40f, Near);
        }
    }

    [Test]
    public void The_Edge_Is_As_Wide_On_A_Slanted_Side()
    {
        var mesh = Mesh(Shape(new Vector2(100, 40), Entry(new UiShapeDef { skew = 12f })));
        var corners = mesh.Corners;
        Vector2 from = corners.Where(p => p.y < 1f).OrderBy(p => p.x).First(), to = corners.Where(p => p.y > 39f).OrderBy(p => p.x).First();
        var normal = Vector2.Perpendicular((to - from).normalized);

        var left = mesh.Edge.Select(v => (Vector2)v.position).Distinct().OrderBy(p => Vector2.Dot(p - from, normal)).Reverse().Take(2).ToArray();
        foreach (var p in left) Assert.AreEqual(1f, Vector2.Dot(p - from, normal), Near);
    }

    // ---------- Morph ----------

    [Test]
    public void Morph_Ends_On_Each_Shape()
    {
        var strip = new UiShapeDef { min = new UiShapePoint(0f, 0f, -4f, -5f), max = new UiShapePoint(1f, 1f, 5f, 2f), skew = 5f, rotation = 1.4f };
        var shape = Shape(new Vector2(100, 40), Entry(strip), Entry(new UiShapeDef { skew = 12f }, UiShapeSlot.StripPressed),
                          Entry(new UiShapeDef { kind = UiShapeKind.Ellipse }, UiShapeSlot.Mark));

        var rest = Mesh(shape).Corners;
        shape.MorphTo = UiShapeSlot.StripPressed;
        AssertCorners(Mesh(shape), rest);

        shape.Morph = 1f;
        var end = Mesh(shape).Corners;
        shape.Slot = UiShapeSlot.StripPressed;
        AssertCorners(Mesh(shape), end);

        shape.Slot = UiShapeSlot.Button;
        shape.Morph = .5f;
        Assert.Less(Mesh(shape).YMax, rest.Max(p => p.y));
        Assert.Greater(Mesh(shape).YMax, end.Max(p => p.y));
    }

    [Test]
    public void Morph_Between_Different_Kinds_Switches_Halfway()
    {
        var shape = Shape(new Vector2(100, 40), Entry(Rounded(0f, 0f, 0f, 0f)), Entry(new UiShapeDef { kind = UiShapeKind.Ellipse }, UiShapeSlot.Mark));
        shape.MorphTo = UiShapeSlot.Mark;

        shape.Morph = .49f;
        Assert.AreEqual(4, Mesh(shape).Corners.Length);
        shape.Morph = .5f;
        Assert.Greater(Mesh(shape).Corners.Length, 12);
    }

    // ---------- Art ----------

    [Test]
    public void Art_Covers_Without_Distortion()
    {
        var texture = _scene.Track(new Texture2D(200, 100));
        var sprite = _scene.Track(Sprite.Create(texture, new Rect(100, 0, 100, 100), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect));
        var shape = Shape(new Vector2(50, 100));
        shape.Art = sprite;
        var mesh = Mesh(shape);

        // A square sprite in the right half of its texture: all of its height, and the half of its width in the middle.
        Assert.AreSame(texture, shape.mainTexture);
        Assert.AreEqual(.625f, mesh.all.Min(v => v.uv0.x), .001f);
        Assert.AreEqual(.875f, mesh.all.Max(v => v.uv0.x), .001f);
        Assert.AreEqual(0f, mesh.all.Min(v => v.uv0.y), .001f);
        Assert.AreEqual(1f, mesh.all.Max(v => v.uv0.y), .001f);
    }

    // ---------- Style ----------

    [UnityTest]
    public IEnumerator Landscape_Uses_Its_Own_Shape()
    {
        var entry = Entry(new UiShapeDef { skew = 45f });
        entry.hasLandscape = true;
        entry.landscape    = new UiShapeDef();
        var shape = Shape(new Vector2(100, 40), entry);
        var canvas = shape.canvas;
        canvas.renderMode = RenderMode.WorldSpace;

        ((RectTransform)canvas.transform).sizeDelta = new Vector2(360, 800);
        yield return null;
        Assert.AreEqual(120f, Mesh(shape).XMax, Near);

        ((RectTransform)canvas.transform).sizeDelta = new Vector2(800, 360);
        yield return null;
        Assert.AreEqual(100f, Mesh(shape).XMax, Near);
    }

    // The mesh the canvas really shows: the other tests build theirs by hand.
    [UnityTest]
    public IEnumerator It_Redraws_Itself()
    {
        var entry = Entry(new UiShapeDef { skew = 45f });
        entry.hasLandscape = true;
        entry.landscape    = new UiShapeDef();
        var shape  = Shape(new Vector2(100, 40), entry, Entry(Rounded(5, 5, 5, 5), UiShapeSlot.Chip));
        var canvas = shape.canvas;
        canvas.renderMode = RenderMode.WorldSpace;
        ((RectTransform)canvas.transform).sizeDelta = new Vector2(360, 800);
        yield return null;
        yield return null;

        int draws = 0;
        shape.RegisterDirtyVerticesCallback(() => draws++);
        void Redrawn(string why) { Assert.Greater(draws, 0, why); draws = 0; }

        ((RectTransform)canvas.transform).sizeDelta = new Vector2(800, 360);
        yield return null;
        yield return null;
        Redrawn("rotation");

        canvas.scaleFactor = 2f;
        yield return null;
        yield return null;
        Redrawn("scale");

        shape.Slot = UiShapeSlot.Chip;       Redrawn("slot");
        shape.MorphTo = UiShapeSlot.Button;  Redrawn("morph target");
        shape.Morph = .5f;                   Redrawn("morph");
        shape.GetComponentInParent<UiThemeProvider>().Theme = _scene.Theme();
        Redrawn("theme");
    }

    [Test]
    public void A_New_Theme_Changes_The_Shape()
    {
        var shape = Shape(new Vector2(100, 40));
        var theme = _scene.Theme();
        theme.style.shapes = new[] { Entry(new UiShapeDef { skew = 45f }) };

        shape.GetComponentInParent<UiThemeProvider>().Theme = theme;

        Assert.AreEqual(120f, Mesh(shape).XMax, Near);
    }
}
