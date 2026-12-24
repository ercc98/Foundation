using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using ErccDev.Foundation.UI;
using Is = UnityEngine.TestTools.Constraints.Is;

public class SafeAreaFitterTests
{
    private static void AssertAnchors((Vector2 min, Vector2 max) actual, Vector2 min, Vector2 max)
    {
        Assert.Less(Vector2.Distance(min, actual.min), 0.0001f, "min " + actual.min);
        Assert.Less(Vector2.Distance(max, actual.max), 0.0001f, "max " + actual.max);
    }

    [Test]
    public void A_Notch_And_Home_Indicator_In_Portrait()
        => AssertAnchors(SafeAreaFitter.Anchors(new Rect(0f, 100f, 1000f, 1800f), new Vector2(1000f, 2000f), true, true, true, true),
                         new Vector2(0f, 0.05f), new Vector2(1f, 0.95f));

    [Test]
    public void Side_Cutouts_In_Landscape()
        => AssertAnchors(SafeAreaFitter.Anchors(new Rect(100f, 50f, 1800f, 950f), new Vector2(2000f, 1000f), true, true, true, true),
                         new Vector2(0.05f, 0.05f), new Vector2(0.95f, 1f));

    [Test]
    public void An_Edge_That_Is_Off_Reaches_The_Border()
        => AssertAnchors(SafeAreaFitter.Anchors(new Rect(100f, 100f, 800f, 1800f), new Vector2(1000f, 2000f), false, true, true, false),
                         new Vector2(0f, 0f), new Vector2(0.9f, 0.95f));

    [Test]
    public void A_Zero_Screen_Gives_The_Full_Rect()
        => AssertAnchors(SafeAreaFitter.Anchors(new Rect(0f, 0f, 0f, 0f), Vector2.zero, true, true, true, true),
                         Vector2.zero, Vector2.one);

    [Test]
    public void It_Writes_The_Anchors_Of_The_Current_Safe_Area_Without_Allocating()
    {
        var go = new GameObject("SafeArea", typeof(RectTransform));

        try
        {
            var fitter = go.AddComponent<SafeAreaFitter>();
            var rect   = (RectTransform)go.transform;

            AssertAnchors((rect.anchorMin, rect.anchorMax),
                          new Vector2(Screen.safeArea.xMin / Screen.width, Screen.safeArea.yMin / Screen.height),
                          new Vector2(Screen.safeArea.xMax / Screen.width, Screen.safeArea.yMax / Screen.height));

            Assert.That(fitter.Apply, Is.Not.AllocatingGCMemory());
        }
        finally { Object.DestroyImmediate(go); }
    }
}
