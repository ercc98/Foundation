using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.UI.UGUI;

public class UiPoseLayoutTests
{
    private readonly UiTestScene _scene = new();

    [TearDown] public void TearDown() => _scene.Clear();

    private static UiRectPose At(float x, bool visible = true) => new()
    {
        anchorMin = Vector2.zero, anchorMax = Vector2.zero, pivot = Vector2.zero,
        position  = new Vector2(x, 0f), size = new Vector2(10f, 10f), visible = visible
    };

    private UiPoseLayout Layout(Vector2 units, params UiPoseEntry[] entries)
    {
        var go = _scene.Node("screen");
        go.SetActive(false);
        Resize(go, units);
        var layout = go.AddComponent<UiPoseLayout>();
        layout.entries.AddRange(entries);
        go.SetActive(true);
        return layout;
    }

    private static void Resize(Component target, Vector2 units) => Resize(target.gameObject, units);
    private static void Resize(GameObject go, Vector2 units) => ((RectTransform)go.transform).sizeDelta = units;

    private UiPoseEntry Entry(bool compact = false, bool landscape = true) => new()
    {
        target     = (RectTransform)_scene.Node("piece").transform,
        portrait   = At(1f), compact = At(2f), landscape = At(3f),
        hasCompact = compact, hasLandscape = landscape
    };

    [TestCase(360f, 800f, UiPose.Portrait)]
    [TestCase(360f, 699f, UiPose.Compact)]
    [TestCase(360f, 700f, UiPose.Portrait)]
    [TestCase(800f, 360f, UiPose.Landscape)]
    [TestCase(569f, 759f, UiPose.Portrait)]
    public void Size_Chooses_The_Pose(float width, float height, UiPose pose)
    {
        Assert.AreEqual(pose, UiPoseLayout.Of(new Vector2(width, height)));
        Assert.AreEqual(pose, Layout(new Vector2(width, height)).Pose);
    }

    [Test]
    public void Missing_Pose_Uses_Portrait()
    {
        var entry = Entry(compact: false, landscape: false);
        var layout = Layout(new Vector2(360f, 600f), entry);
        Assert.AreEqual(1f, entry.target.anchoredPosition.x);

        Resize(layout, new Vector2(800f, 360f));
        Assert.AreEqual(1f, entry.target.anchoredPosition.x);
    }

    [Test]
    public void Coming_Back_Restores_Portrait()
    {
        var entry = Entry();
        entry.landscape = At(3f, visible: false);
        var layout = Layout(new Vector2(360f, 800f), entry);

        Resize(layout, new Vector2(800f, 360f));
        Assert.IsFalse(entry.target.gameObject.activeSelf);

        Resize(layout, new Vector2(360f, 800f));
        Assert.IsTrue(entry.target.gameObject.activeSelf);
        Assert.AreEqual(1f, entry.target.anchoredPosition.x);
        Assert.AreEqual(new Vector2(10f, 10f), entry.target.sizeDelta);
    }

    [Test]
    public void Changed_Is_Raised_Once_Per_Change()
    {
        var layout = Layout(new Vector2(360f, 800f));
        int raised = 0;
        layout.Changed += _ => raised++;

        Resize(layout, new Vector2(360f, 810f));
        Assert.AreEqual(0, raised);

        Resize(layout, new Vector2(800f, 360f));
        Resize(layout, new Vector2(810f, 360f));
        Assert.AreEqual(1, raised);
    }

    [Test]
    public void A_Null_Target_Is_Skipped()
    {
        var entry = Entry();
        Layout(new Vector2(360f, 800f), new UiPoseEntry(), null, entry);

        Assert.AreEqual(1f, entry.target.anchoredPosition.x);
    }
}
