using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

public class UiCarouselTests : InputTestFixture
{
    private const float CardWidth = 236f, Step = CardWidth + 6f;

    private readonly UiTestScene _scene = new();
    private readonly List<int> _changes = new();
    private bool _reduced;

    private UiCarousel _carousel;
    private RectTransform _content;
    private Button[] _cards;
    private int _clicks;

    public override void Setup()
    {
        base.Setup();
        _reduced = UiMotionSettings.Reduced;
        UiMotionSettings.Reduced = false;
        _changes.Clear();
        _clicks = 0;
    }

    public override void TearDown()
    {
        Time.timeScale = 1f;
        UiMotionSettings.Reduced = _reduced;
        _scene.Clear();
        base.TearDown();
    }

    private void Build(float width = 360f, int count = 3)
    {
        var canvas = _scene.Canvas();
        var view = (RectTransform)_scene.Node("carousel", canvas).transform;
        view.sizeDelta = new Vector2(width, 300f);
        view.gameObject.AddComponent<UiHitArea>();
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        _content = (RectTransform)_scene.Node("content", view).transform;
        scroll.content = _content;

        _cards = new Button[count];
        for (int i = 0; i < count; i++)
        {
            var card = _scene.Node("card" + i, _content, typeof(UiHitArea), typeof(Button));
            ((RectTransform)card.transform).sizeDelta = new Vector2(CardWidth, 200f);
            _cards[i] = card.GetComponent<Button>();
            _cards[i].onClick.AddListener(() => _clicks++);
        }

        _carousel = view.gameObject.AddComponent<UiCarousel>();
        _carousel.Changed += _changes.Add;
        _carousel.Refresh();
        Canvas.ForceUpdateCanvases();
    }

    // Where a card is, from the middle of the carousel.
    private float FromMiddle(int card)
    {
        var view = (RectTransform)_carousel.transform;
        return view.InverseTransformPoint(_cards[card].transform.position).x - view.rect.center.x;
    }

    private IEnumerator Settle() => UiTestScene.Wait(.5f);

    [Test]
    public void The_Wheel_Does_Not_Leave_A_Card_Off_Centre()
    {
        Build();

        Assert.AreEqual(0f, _carousel.GetComponent<ScrollRect>().scrollSensitivity);
    }

    [UnityTest]
    public IEnumerator First_And_Last_Card_Can_Be_Centred([Values(360f, 800f, 250f)] float width)
    {
        Build(width);
        yield return null;
        Assert.AreEqual(0f, FromMiddle(0), .5f);

        _carousel.Go(2, true);
        yield return null;
        yield return null;

        Assert.AreEqual(0f, FromMiddle(2), .5f);
        Assert.AreEqual(2, _carousel.Index);
    }

    [TestCase(0f, 0, 0)]
    [TestCase(299f, 0, 0)]
    [TestCase(2000f, 0, 1)]
    [TestCase(-2000f, 0, 0)]
    [TestCase(2000f, 1, 2)]
    public void A_Flick_Moves_At_Most_One_Extra_Card(float velocity, int dragged, int expected)
    {
        UiMotionSettings.Reduced = true;
        Build(count: 5);
        _content.anchoredPosition = new Vector2(-(dragged * Step + 20f), 0f);

        _carousel.Release(velocity);

        Assert.AreEqual(expected, _carousel.Index);
        Assert.AreEqual(0f, FromMiddle(expected), .5f);
    }

    [UnityTest]
    public IEnumerator Changed_Is_Raised_Once_Per_Card()
    {
        Build();
        yield return null;

        _carousel.Next();
        yield return Settle();
        _carousel.Next();
        yield return Settle();
        _carousel.Next();
        yield return Settle();

        CollectionAssert.AreEqual(new[] { 1, 2 }, _changes);
    }

    [UnityTest]
    public IEnumerator Next_Twice_In_A_Row_Moves_Two()
    {
        Build();
        yield return null;

        _carousel.Next();
        _carousel.Next();
        yield return Settle();

        Assert.AreEqual(2, _carousel.Index);
    }

    [UnityTest]
    public IEnumerator A_Drag_Is_Not_A_Tap()
    {
        var mouse = InputSystem.AddDevice<Mouse>();
        var events = _scene.Node("events", null, typeof(EventSystem), typeof(InputSystemUIInputModule));
        events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        Build();
        yield return null;

        var start = (Vector2)_cards[0].transform.position;
        Set(mouse.position, start);
        yield return null;
        Press(mouse.leftButton);
        yield return null;
        for (int i = 1; i <= 4; i++)
        {
            Set(mouse.position, start + Vector2.left * (30f * i));
            yield return null;
        }
        Assert.Less(FromMiddle(0), -50f, "the drag moved nothing");
        Release(mouse.leftButton);
        yield return Settle();

        Assert.AreEqual(0, _clicks);
        Assert.AreEqual(1, _carousel.Index);
        Assert.AreEqual(0f, FromMiddle(1), .5f);
    }

    [UnityTest]
    public IEnumerator A_Hold_Ends_The_Drag_In_Progress([Values] bool fromTheStart)
    {
        var mouse = InputSystem.AddDevice<Mouse>();
        var events = _scene.Node("events", null, typeof(EventSystem), typeof(InputSystemUIInputModule));
        events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        Build();
        yield return null;

        var start = (Vector2)_cards[0].transform.position;
        Set(mouse.position, start);
        yield return null;
        Press(mouse.leftButton);
        yield return null;
        if (!fromTheStart)
        {
            Set(mouse.position, start + Vector2.left * 30f);
            yield return null;
            Set(mouse.position, start + Vector2.left * 60f);
            yield return null;
            Assert.Less(FromMiddle(0), -10f, "the drag moved nothing");
        }

        ScreenNavigator.InputHolds++;
        try
        {
            yield return null;
            for (int i = 2; i <= 8; i++)
            {
                Set(mouse.position, start + Vector2.left * (60f * i));
                yield return null;
            }
            Release(mouse.leftButton);
            yield return Settle();

            Assert.AreEqual(0, _carousel.Index);
            Assert.AreEqual(0f, FromMiddle(0), .5f);
        }
        finally { ScreenNavigator.InputHolds--; }
    }

    [UnityTest]
    public IEnumerator Tapping_A_Side_Card_Centres_It()
    {
        Build();
        yield return null;

        _cards[1].onClick.Invoke();
        yield return Settle();

        Assert.AreEqual(1, _carousel.Index);
    }

    [UnityTest]
    public IEnumerator Keys_Wait_While_The_Input_Is_Held()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        Build();
        yield return null;

        ScreenNavigator.InputHolds++;
        try
        {
            Press(keyboard.rightArrowKey);
            yield return null;
            Release(keyboard.rightArrowKey);
            yield return Settle();

            Assert.AreEqual(0, _carousel.Index);
        }
        finally { ScreenNavigator.InputHolds--; }
    }

    [UnityTest]
    public IEnumerator Keys_Move_One_Card()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        Build();
        yield return null;

        Press(keyboard.rightArrowKey);
        yield return null;
        Release(keyboard.rightArrowKey);
        yield return Settle();

        Assert.AreEqual(1, _carousel.Index);
    }

    [UnityTest]
    public IEnumerator Arrow_Is_Locked_At_The_End()
    {
        Build();
        var previous = _scene.Node("previous").AddComponent<UiButton>();
        var next = _scene.Node("next").AddComponent<UiButton>();
        _carousel.previous = previous;
        _carousel.next = next;
        _carousel.Refresh();
        yield return null;
        Assert.IsTrue(previous.Locked);
        Assert.IsFalse(next.Locked);

        _carousel.Go(2, true);

        Assert.IsFalse(previous.Locked);
        Assert.IsTrue(next.Locked);
    }

    [UnityTest]
    public IEnumerator Reduced_Motion_Snaps_At_Once()
    {
        UiMotionSettings.Reduced = true;
        Build();
        yield return null;

        _carousel.Go(1);

        Assert.AreEqual(1, _carousel.Index);
        Assert.AreEqual(0f, FromMiddle(1), .5f);
    }

    [UnityTest]
    public IEnumerator Rotating_Keeps_The_Current_Card()
    {
        Build();
        _carousel.Go(1, true);
        yield return null;

        ((RectTransform)_carousel.transform).sizeDelta = new Vector2(800f, 300f);
        yield return null;
        yield return null;

        Assert.AreEqual(1, _carousel.Index);
        Assert.AreEqual(0f, FromMiddle(1), .5f);
    }

    [UnityTest]
    public IEnumerator Works_With_TimeScale_Zero()
    {
        Build();
        Time.timeScale = 0f;
        yield return null;

        _carousel.Next();
        yield return Settle();

        Assert.AreEqual(0f, FromMiddle(1), .5f);
    }

    [UnityTest]
    public IEnumerator Dots_Follow_The_Carousel()
    {
        Build();
        var holder = _scene.Node("dots", _carousel.transform.parent);
        var template = _scene.Node("dot", holder.transform, typeof(Image)).GetComponent<Image>();
        template.gameObject.SetActive(false);
        var dots = holder.AddComponent<UiPageDots>();
        dots.dot = template;
        dots.Bind(_carousel);

        _carousel.Go(1, true);
        yield return null;

        var widths = new List<float>();
        foreach (var image in holder.GetComponentsInChildren<Image>()) widths.Add(image.rectTransform.sizeDelta.x);
        CollectionAssert.AreEqual(new[] { 13f, 32f, 13f }, widths);
    }

    [UnityTest]
    public IEnumerator Dots_With_An_Outline_Take_The_Ring_Colour()
    {
        Build();
        var theme = _scene.Theme();
        theme.palette.Set(UiColorToken.DotRing, Color.magenta);
        var holder = _scene.Provider(theme, _carousel.transform.parent).gameObject;
        var template = _scene.Node("dot", holder.transform, typeof(Image), typeof(Outline)).GetComponent<Image>();
        template.gameObject.SetActive(false);
        var dots = holder.AddComponent<UiPageDots>();
        dots.dot = template;
        dots.Bind(_carousel);
        yield return null;

        foreach (var ring in holder.GetComponentsInChildren<Outline>()) Assert.AreEqual(Color.magenta, ring.effectColor);
        Assert.AreEqual(3, holder.GetComponentsInChildren<Outline>().Length);
    }
}
