using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Input.Pan;
using ErccDev.Foundation.Input.Pinch;
using ErccDev.Foundation.Input.Swipe;
using ErccDev.Foundation.Input.Tap;
using ErccDev.Foundation.Input.Twist;

public class GestureEventsTests : GestureFixture
{
    private static readonly Vector2 Here = new(300f, 300f);

    [TestCase(400f, 300f, "right")]
    [TestCase(200f, 300f, "left")]
    [TestCase(300f, 400f, "up")]
    [TestCase(300f, 200f, "down")]
    public void Swipe_Events_Fire_For_Their_Direction(float x, float y, string expected)
    {
        var events = Add<SwipeEvents>();
        var log = new List<string>();
        events.onSwipeLeft.AddListener(()  => log.Add("left"));
        events.onSwipeRight.AddListener(() => log.Add("right"));
        events.onSwipeUp.AddListener(()    => log.Add("up"));
        events.onSwipeDown.AddListener(()  => log.Add("down"));

        Drag(Here, new Vector2(x, y));

        CollectionAssert.AreEqual(new[] { expected }, log);
    }

    [Test]
    public void Tap_Events_Carry_The_Position()
    {
        var events = Add<TapEvents>();
        var taps = new List<Vector2>();
        var doubles = new List<Vector2>();
        events.onTap.AddListener(taps.Add);
        events.onDoubleTap.AddListener(doubles.Add);

        Drag(Here, Here);
        Drag(Here, Here);

        CollectionAssert.AreEqual(new[] { Here, Here }, taps);
        CollectionAssert.AreEqual(new[] { Here }, doubles);
    }

    [UnityTest]
    public IEnumerator Long_Press_Event_Carries_The_Position()
    {
        var events = Add<TapEvents>();
        var config = events.GetComponent<TapInputSystem>().Config;
        config.longPressTime = 0.05f;
        var pressed = new List<Vector2>();
        events.onLongPress.AddListener(pressed.Add);

        BeginTouch(1, Here);
        currentTime += 1;
        yield return null;

        CollectionAssert.AreEqual(new[] { Here }, pressed);
        EndTouch(1, Here);
    }

    [Test]
    public void Pan_Events_Report_Start_Deltas_And_End()
    {
        var events = Add<PanEvents>();
        var log = new List<string>();
        var total = Vector2.zero;
        events.onPanStarted.AddListener(() => log.Add("start"));
        events.onPan.AddListener(delta => total += delta);
        events.onPanEnded.AddListener(_ => log.Add("end"));

        Drag(Here, Here + new Vector2(110f, 0f));

        CollectionAssert.AreEqual(new[] { "start", "end" }, log);
        Assert.AreEqual(new Vector2(100f, 0f), total);   // measured from the 10 px start threshold
    }

    [UnityTest]
    public IEnumerator Pinch_Events_Report_The_Scale()
    {
        var events = Add<PinchEvents>();
        var log = new List<string>();
        events.onPinchStarted.AddListener(() => log.Add("start"));
        events.onPinchScale.AddListener(scale => log.Add("scale " + scale));
        events.onPinchEnded.AddListener(() => log.Add("end"));

        BeginTouch(1, new Vector2(100f, 100f));
        BeginTouch(2, new Vector2(200f, 100f));
        yield return null;
        MoveTouch(2, new Vector2(300f, 100f));
        yield return null;
        EndTouch(2, new Vector2(300f, 100f));
        yield return null;

        CollectionAssert.AreEqual(new[] { "start", "scale 2", "end" }, log);
    }

    [UnityTest]
    public IEnumerator Twist_Event_Carries_The_Degrees()
    {
        var events = Add<TwistEvents>();
        var degrees = new List<float>();
        events.onTwist.AddListener(degrees.Add);

        BeginTouch(1, new Vector2(100f, 100f));
        BeginTouch(2, new Vector2(200f, 100f));
        yield return null;
        MoveTouch(2, new Vector2(100f, 200f));
        yield return null;

        Assert.AreEqual(1, degrees.Count);
        Assert.AreEqual(90f, degrees[0], 0.5f);
    }

    [Test]
    public void Disabling_The_Events_Stops_Them()
    {
        var events = Add<TapEvents>();
        int taps = 0;
        events.onTap.AddListener(_ => taps++);

        events.enabled = false;
        Drag(Here, Here);

        Assert.AreEqual(0, taps);
    }

    [Test]
    public void Adding_Only_The_Events_Adds_The_System()
    {
        Assert.IsNotNull(Add<SwipeEvents>().GetComponent<SwipeInputSystem>());
        Assert.IsNotNull(Add<TapEvents>().GetComponent<TapInputSystem>());
        Assert.IsNotNull(Add<PanEvents>().GetComponent<PanInputSystem>());
        Assert.IsNotNull(Add<PinchEvents>().GetComponent<PinchInputSystem>());
        Assert.IsNotNull(Add<TwistEvents>().GetComponent<TwistInputSystem>());
    }
}
