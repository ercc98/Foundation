using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

public class UiCutButtonTests
{
    private readonly UiTestScene _scene = new();
    private EventSystem _events;
    private bool _reduced;

    [SetUp]
    public void SetUp()
    {
        _reduced = UiMotionSettings.Reduced;
        UiMotionSettings.Reduced = false;
        _events = _scene.Track(new GameObject("events")).AddComponent<EventSystem>();
    }

    [TearDown]
    public void TearDown()
    {
        UiMotionSettings.Reduced = _reduced;
        _scene.Clear();
    }

    private PointerEventData Pointer() => new(_events) { button = PointerEventData.InputButton.Left };

    private UiCutButton Button()
    {
        var go = _scene.Node("button", _scene.Provider(_scene.Theme(), _scene.Canvas()).transform);
        go.SetActive(false);
        go.AddComponent<UiHitArea>();
        var visual = _scene.Node("visual", go.transform).transform;
        ((RectTransform)visual).anchoredPosition = new Vector2(7f, 9f);
        var button = go.AddComponent<UiCutButton>();
        button.strip = _scene.Node("strip", visual).AddComponent<UiShape>();
        button.strip.Slot    = UiShapeSlot.Strip;
        button.strip.MorphTo = UiShapeSlot.StripPressed;
        button.edge = button.strip;
        button.face = _scene.Node("face", visual).AddComponent<UiShape>();
        button.icon = _scene.Node("icon", button.face.transform, typeof(Image)).GetComponent<Image>();
        button.iconMotion = UiIconMotion.SlideRight;
        go.SetActive(true);
        return button;
    }

    private static RectTransform Visual(UiCutButton button) => (RectTransform)button.strip.transform.parent;

    [UnityTest]
    public IEnumerator Press_Aligns_The_Strip()
    {
        var button = Button();
        Assert.AreEqual(0f, button.strip.Morph);

        button.OnPointerDown(Pointer());
        yield return UiTestScene.Wait(.3f);

        Assert.AreEqual(1f, button.strip.Morph);
        UiTestScene.AssertClose(new Vector2(10f, 7f), Visual(button).anchoredPosition);
        UiTestScene.AssertClose(new Vector2(4f, 0f), button.icon.rectTransform.anchoredPosition);
        UiTestScene.AssertClose(Vector3.one, button.face.rectTransform.localScale);

        button.OnPointerUp(Pointer());
        yield return UiTestScene.Wait(.5f);

        Assert.AreEqual(0f, button.strip.Morph);
        UiTestScene.AssertClose(new Vector2(7f, 9f), Visual(button).anchoredPosition);
        Assert.AreEqual(Color.green, button.face.color);
    }

    [UnityTest]
    public IEnumerator Release_Flashes_The_Face()
    {
        var button = Button();
        button.GetComponentInParent<UiThemeProvider>().Theme.motion.release = 3f;

        button.OnPointerDown(Pointer());
        yield return null;
        Assert.AreEqual(Color.green, button.face.color);
        button.OnPointerUp(Pointer());
        yield return null;
        yield return null;
        Assert.AreEqual(.35f, button.face.color.r, .01f);

        // A new colour in the middle of the flash is not lost.
        button.Kind = UiButtonKind.Leave;
        button.GetComponentInParent<UiThemeProvider>().Theme.palette.Set(UiColorToken.Leave, Color.blue);
        button.Kind = UiButtonKind.Leave;
        yield return null;
        button.gameObject.SetActive(false);
        Assert.AreEqual(Color.blue, button.face.color);
    }

    [UnityTest]
    public IEnumerator Disabling_While_Pressed_Restores_The_Strip()
    {
        var button = Button();
        button.OnPointerDown(Pointer());
        yield return UiTestScene.Wait(.3f);

        button.gameObject.SetActive(false);

        Assert.AreEqual(0f, button.strip.Morph);
        UiTestScene.AssertClose(new Vector2(7f, 9f), Visual(button).anchoredPosition);
        UiTestScene.AssertClose(Vector2.zero, button.icon.rectTransform.anchoredPosition);
    }

    [UnityTest]
    public IEnumerator Touch_Area_Does_Not_Move()
    {
        var button = Button();
        var root = (RectTransform)button.transform;
        var rest = (root.anchoredPosition, root.localScale, root.rect);

        button.OnPointerDown(Pointer());
        yield return UiTestScene.Wait(.3f);
        Assert.AreEqual(rest, (root.anchoredPosition, root.localScale, root.rect));

        // Not even with the strip straight under the button.
        button.gameObject.SetActive(false);
        button.strip.transform.SetParent(root, false);
        button.gameObject.SetActive(true);
        button.OnPointerDown(Pointer());
        yield return UiTestScene.Wait(.3f);
        Assert.AreEqual(rest, (root.anchoredPosition, root.localScale, root.rect));
        Assert.AreEqual(1f, button.strip.Morph);
    }

    [UnityTest]
    public IEnumerator Locked_Answers_Like_The_Raised_Button()
    {
        var button = Button();
        int clicks = 0, locked = 0;
        button.onClick.AddListener(() => clicks++);
        button.onLocked.AddListener(() => locked++);
        button.Locked = true;
        var rest = button.face.rectTransform.anchoredPosition;

        button.OnPointerDown(Pointer());
        yield return null;
        button.OnPointerUp(Pointer());
        button.OnPointerClick(Pointer());
        Assert.AreEqual((0, 1), (clicks, locked));

        yield return UiTestScene.Wait(.6f);
        UiTestScene.AssertClose(rest, button.face.rectTransform.anchoredPosition);
        UiTestScene.AssertClose(new Vector2(7f, 9f), Visual(button).anchoredPosition);
        Assert.AreEqual(0f, button.strip.Morph);
    }
}
