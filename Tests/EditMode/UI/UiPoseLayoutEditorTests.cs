using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.UI.Editor;
using ErccDev.Foundation.UI.UGUI;

public class UiPoseLayoutEditorTests
{
    private GameObject _root;

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_root);

    [Test]
    public void Capture_Stores_The_Rect_Of_Each_Pose()
    {
        _root = new GameObject("screen", typeof(RectTransform), typeof(UiPoseLayout));
        var piece = (RectTransform)new GameObject("piece", typeof(RectTransform)).transform;
        piece.SetParent(_root.transform, false);
        var layout = _root.GetComponent<UiPoseLayout>();
        layout.entries.Add(new UiPoseEntry { target = piece });
        var entry = layout.entries[0];

        piece.anchoredPosition = new Vector2(1f, 0f);
        UiPoseLayoutEditor.Capture(layout, UiPose.Portrait);
        Assert.IsFalse(entry.hasCompact || entry.hasLandscape);

        piece.anchoredPosition = new Vector2(2f, 0f);
        UiPoseLayoutEditor.Capture(layout, UiPose.Compact);
        piece.anchoredPosition = new Vector2(3f, 0f);
        piece.gameObject.SetActive(false);
        UiPoseLayoutEditor.Capture(layout, UiPose.Landscape);

        Assert.IsTrue(entry.hasCompact && entry.hasLandscape);
        Assert.AreEqual(new[] { 1f, 2f, 3f }, new[] { entry.portrait.position.x, entry.compact.position.x, entry.landscape.position.x });
        Assert.IsTrue(entry.compact.visible);
        Assert.IsFalse(entry.landscape.visible);
    }
}
