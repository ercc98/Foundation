using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

public class UiButtonTests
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

    private UiButton Button(Transform parent = null, bool parts = true)
    {
        var go = _scene.Node("button", parent ? parent : _scene.Canvas());
        go.SetActive(false);
        go.AddComponent<UiHitArea>();
        var button = go.AddComponent<UiButton>();
        if (parts)
        {
            button.edge  = _scene.Node("edge", go.transform, typeof(Image)).GetComponent<Image>();
            button.face  = _scene.Node("face", go.transform, typeof(Image)).GetComponent<Image>();
            button.label = _scene.Node("label", button.face.transform).AddComponent<TextMeshProUGUI>();
            button.icon  = _scene.Node("icon", button.face.transform, typeof(Image)).GetComponent<Image>();
        }
        go.SetActive(true);
        return button;
    }

    [Test]
    public void Click_Invokes_OnClick_Once_In_The_Same_Frame()
    {
        var button = Button();
        int clicks = 0;
        button.onClick.AddListener(() => clicks++);

        button.OnPointerDown(Pointer());
        button.OnPointerUp(Pointer());
        button.OnPointerClick(Pointer());

        Assert.AreEqual(1, clicks);
    }

    [Test]
    public void Submit_Behaves_Like_A_Tap()
    {
        var button = Button();
        int clicks = 0;
        button.onClick.AddListener(() => clicks++);

        button.OnSubmit(new BaseEventData(_events));

        Assert.AreEqual(1, clicks);
    }

    [Test]
    public void Locked_Click_Raises_OnLocked_And_Not_OnClick()
    {
        var button = Button();
        int clicks = 0, locked = 0;
        button.onClick.AddListener(() => clicks++);
        button.onLocked.AddListener(() => locked++);
        button.Locked = true;

        button.OnPointerClick(Pointer());
        button.OnSubmit(new BaseEventData(_events));

        Assert.AreEqual(0, clicks);
        Assert.AreEqual(2, locked);
    }

    [Test]
    public void A_Button_That_Is_Not_Interactable_Does_Not_Answer()
    {
        var button = Button();
        int raised = 0;
        button.onClick.AddListener(() => raised++);
        button.onLocked.AddListener(() => raised++);
        button.interactable = false;

        button.OnPointerClick(Pointer());
        button.Locked = true;
        button.OnSubmit(new BaseEventData(_events));

        Assert.AreEqual(0, raised);
    }

    [Test]
    public void Kind_And_Locked_Choose_The_Palette_Colours()
    {
        var theme = _scene.Theme();
        var colours = new Dictionary<UiColorToken, Color>();
        foreach (UiColorToken token in System.Enum.GetValues(typeof(UiColorToken)))
            theme.palette.Set(token, colours[token] = new Color((int)token / 100f, .5f, .5f));
        var button = Button(_scene.Provider(theme, _scene.Canvas()).transform);

        void Expect(UiColorToken face, UiColorToken edge, UiColorToken ink)
        {
            Assert.AreEqual(colours[face], button.face.color);
            Assert.AreEqual(colours[edge], button.edge.color);
            Assert.AreEqual(colours[ink],  button.label.color);
            Assert.AreEqual(colours[ink],  button.icon.color);
        }

        Expect(UiColorToken.Advance, UiColorToken.AdvanceEdge, UiColorToken.AdvanceInk);
        button.Kind = UiButtonKind.Secondary;
        Expect(UiColorToken.Secondary, UiColorToken.SecondaryEdge, UiColorToken.SecondaryInk);
        button.Kind = UiButtonKind.Leave;
        Expect(UiColorToken.Leave, UiColorToken.LeaveEdge, UiColorToken.LeaveInk);
        button.Locked = true;
        Expect(UiColorToken.Disabled, UiColorToken.DisabledEdge, UiColorToken.DisabledInk);
        button.Locked = false;
        button.interactable = false;
        Expect(UiColorToken.Disabled, UiColorToken.DisabledEdge, UiColorToken.DisabledInk);
    }

    [Test]
    public void A_Themed_Part_Keeps_Its_Sprite_Slot_And_Takes_The_Button_Colour()
    {
        var theme = _scene.Theme(Color.green);
        theme.palette.Set(UiColorToken.Leave, Color.red);
        theme.style.button = _scene.Sprite();
        var button = Button(_scene.Provider(theme, _scene.Canvas()).transform);
        button.face.gameObject.AddComponent<ThemedGraphic>().Slot = UiSpriteSlot.Button;

        button.Kind = UiButtonKind.Leave;

        Assert.AreEqual(Color.red, button.face.color);
        Assert.AreSame(theme.style.button, ((Image)button.face).sprite);
    }

    [UnityTest]
    public IEnumerator Disabling_While_Pressed_Restores_Scale_And_Face()
    {
        var theme = _scene.Theme();
        theme.style.lip = 10f;
        var button = Button(_scene.Provider(theme, _scene.Canvas()).transform);
        var face = button.face.rectTransform;
        var rest = face.anchoredPosition;

        button.OnPointerDown(Pointer());
        yield return new WaitForSecondsRealtime(.3f);
        Assert.AreEqual(rest.y - 6.5f, face.anchoredPosition.y, .01f);
        Assert.AreEqual(.96f, face.localScale.x, .001f);

        button.gameObject.SetActive(false);

        Assert.AreEqual(rest, face.anchoredPosition);
        Assert.AreEqual(Vector3.one, face.localScale);
    }

    [UnityTest]
    public IEnumerator Release_Refusal_And_Icon_Motion_End_At_Rest()
    {
        var theme = _scene.Theme();
        theme.style.lip = 10f;
        var button = Button(_scene.Provider(theme, _scene.Canvas()).transform);
        button.iconMotion = UiIconMotion.QuarterTurn;
        var face = button.face.rectTransform;
        var rest = face.anchoredPosition;

        button.OnPointerDown(Pointer());
        yield return new WaitForSecondsRealtime(.2f);
        Assert.AreEqual(270f, button.icon.rectTransform.localEulerAngles.z, .1f);
        button.OnPointerUp(Pointer());
        yield return new WaitForSecondsRealtime(.5f);

        Assert.AreEqual(rest, face.anchoredPosition);
        Assert.AreEqual(Vector3.one, face.localScale);
        Assert.AreEqual(Quaternion.identity, button.icon.rectTransform.localRotation);

        button.Locked = true;
        button.OnPointerClick(Pointer());
        yield return new WaitForSecondsRealtime(.6f);
        Assert.AreEqual(rest, face.anchoredPosition);
    }

    [UnityTest]
    public IEnumerator Works_With_No_Theme_And_No_Parts()
    {
        var button = Button(parts: false);
        int clicks = 0;
        button.onClick.AddListener(() => clicks++);

        button.OnPointerDown(Pointer());
        yield return null;
        button.OnPointerUp(Pointer());
        button.OnPointerClick(Pointer());
        button.Locked = true;
        button.OnPointerClick(Pointer());
        yield return null;

        Assert.AreEqual(1, clicks);
    }

    [UnityTest]
    public IEnumerator Hit_Area_Catches_Touches_And_Draws_No_Vertices()
    {
        var canvas = _scene.Canvas();
        var go = _scene.Node("hit", canvas);
        var area = go.AddComponent<UiHitArea>();
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        yield return null;
        yield return null;

        var hits = new List<RaycastResult>();
        var pointer = new PointerEventData(_events) { position = new Vector2(Screen.width / 2f, Screen.height / 2f) };
        canvas.GetComponent<GraphicRaycaster>().Raycast(pointer, hits);
        Assert.IsTrue(hits.Exists(h => h.gameObject == go));

        using var helper = new VertexHelper();
        typeof(UiHitArea).GetMethod("OnPopulateMesh", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null,
                                    new[] { typeof(VertexHelper) }, null).Invoke(area, new object[] { helper });
        Assert.AreEqual(0, helper.currentVertCount);
    }
}
