using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.Input.UGUI;
using ErccDev.Foundation.Input.UI;

public class EventSystemPointerUIFilterTests
{
    private GameObject _canvas;
    private GameObject _eventSystem;
    private IPointerUIFilter _previous;

    [SetUp]
    public void SetUp() => _previous = PointerUIFilter.Current;

    [TearDown]
    public void TearDown()
    {
        PointerUIFilter.SetDefault(_previous);
        if (_canvas)      Object.DestroyImmediate(_canvas);
        if (_eventSystem) Object.DestroyImmediate(_eventSystem);
    }

    [UnityTest]
    public IEnumerator True_Over_An_Image_And_False_Elsewhere()
    {
        _eventSystem = new GameObject("EventSystem", typeof(EventSystem));
        _canvas = new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster));
        _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        // Covers the left half of the screen.
        var image = (RectTransform)new GameObject("Image", typeof(Image)).transform;
        image.SetParent(_canvas.transform, false);
        image.anchorMin = Vector2.zero;
        image.anchorMax = new Vector2(0.5f, 1f);
        image.offsetMin = image.offsetMax = Vector2.zero;

        yield return null;
        yield return null;

        var filter = new EventSystemPointerUIFilter();
        Assert.IsTrue(filter.IsOverUI(new Vector2(Screen.width * 0.25f, Screen.height * 0.5f)));
        Assert.IsFalse(filter.IsOverUI(new Vector2(Screen.width * 0.75f, Screen.height * 0.5f)));
    }

    [Test]
    public void Without_EventSystem_Is_Never_Over_UI()
    {
        Assume.That(EventSystem.current == null);

        Assert.IsFalse(new EventSystemPointerUIFilter().IsOverUI(Vector2.zero));
    }

    [Test]
    public void Installs_Itself_Only_Over_The_Default()
    {
        PointerUIFilter.SetDefault(null);
        EventSystemPointerUIFilter.InstallIfDefault();
        Assert.IsInstanceOf<EventSystemPointerUIFilter>(PointerUIFilter.Current);

        var custom = new Custom();
        PointerUIFilter.SetDefault(custom);
        EventSystemPointerUIFilter.InstallIfDefault();
        Assert.AreSame(custom, PointerUIFilter.Current);
    }

    private class Custom : IPointerUIFilter { public bool IsOverUI(Vector2 _) => false; }
}
