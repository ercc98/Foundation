using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using ErccDev.Foundation.Input.Pinch;
using ErccDev.Foundation.Input.Swipe;
using ErccDev.Foundation.Input.Touch;
using ErccDev.Foundation.Input.UI;

/// <summary>Touches that start over "UI" (everything left of x = 300 here) are ignored until release.</summary>
public class PointerUIFilterTests : PointerActionsFixture
{
    private class LeftSideIsUI : IPointerUIFilter
    {
        public bool IsOverUI(Vector2 screenPosition) => screenPosition.x < 300f;
    }

    private IPointerUIFilter _previous;

    public override void Setup()
    {
        base.Setup();
        _previous = PointerUIFilter.Current;
        PointerUIFilter.SetDefault(new LeftSideIsUI());
        InputSystem.AddDevice<Touchscreen>();
    }

    public override void TearDown()
    {
        PointerUIFilter.SetDefault(_previous);
        base.TearDown();
    }

    private SwipeInputSystem Swipe(bool ignoreUI)
    {
        var config = Own(ScriptableObject.CreateInstance<SwipeInputConfig>());
        config.pointerPress      = PressRef;
        config.pointerPosition   = PositionRef;
        config.ignorePressOverUI = ignoreUI;
        return Create<SwipeInputSystem, SwipeInputConfig>(config);
    }

    [Test]
    public void SetDefault_Null_Restores_The_NoOp()
    {
        Assert.IsFalse(PointerUIFilter.IsDefaultNoOp);

        PointerUIFilter.SetDefault(null);

        Assert.IsTrue(PointerUIFilter.IsDefaultNoOp);
        Assert.IsFalse(PointerUIFilter.IsOverUI(Vector2.zero));
    }

    [Test]
    public void Configs_Do_Not_Ignore_UI_By_Default()
    {
        Assert.IsFalse(Own(ScriptableObject.CreateInstance<SwipeInputConfig>()).ignorePressOverUI);
        Assert.IsFalse(Own(ScriptableObject.CreateInstance<SteeringTouchInputConfig>()).ignorePressOverUI);
        Assert.IsFalse(Own(ScriptableObject.CreateInstance<PinchInputConfig>()).ignorePressOverUI);
    }

    [TestCase(true,  100f, 0)]
    [TestCase(true,  400f, 3)]
    [TestCase(false, 100f, 3)]
    public void Swipe_Ignores_The_Whole_Touch_Only_When_It_Starts_Over_UI(bool ignoreUI, float startX, int expected)
    {
        var system = Swipe(ignoreUI);
        int events = 0;
        Action count = () => events++;
        system.StartTouch += count;
        system.EndTouch   += count;
        system.SwipeRight += count;

        BeginTouch(1, new Vector2(startX, 100));
        MoveTouch(1, new Vector2(700, 100));
        EndTouch(1, new Vector2(700, 100));

        Assert.AreEqual(expected, events);
    }

    [Test]
    public void Steering_Ignores_A_Touch_That_Starts_Over_UI()
    {
        var config = Own(ScriptableObject.CreateInstance<SteeringTouchInputConfig>());
        config.pointerPress      = PressRef;
        config.pointerPosition   = PositionRef;
        config.ignorePressOverUI = true;
        var system = Create<SteeringTouchInputSystem, SteeringTouchInputConfig>(config);
        int events = 0;
        system.StartTouch += () => events++;
        system.EndTouch   += () => events++;

        BeginTouch(1, new Vector2(0, 100));
        MoveTouch(1, new Vector2(700, 100));

        Assert.IsFalse(system.IsTouching);
        Assert.AreEqual(0f, system.SteeringX);

        EndTouch(1, new Vector2(700, 100));
        Assert.AreEqual(0, events);

        BeginTouch(2, new Vector2(700, 100));
        Assert.IsTrue(system.IsTouching, "The next touch works again.");
    }

    [UnityTest]
    public IEnumerator Pinch_Does_Not_Count_A_Finger_That_Started_Over_UI()
    {
        var config = Own(ScriptableObject.CreateInstance<PinchInputConfig>());
        config.ignorePressOverUI = true;
        var system = Create<PinchInputSystem, PinchInputConfig>(config);

        BeginTouch(1, new Vector2(100, 100), time: 1);   // over UI
        BeginTouch(2, new Vector2(400, 100), time: 2);
        yield return null;
        MoveTouch(1, new Vector2(600, 100), time: 3);    // leaving the UI does not rescue it
        yield return null;
        Assert.IsFalse(system.IsPinching);

        BeginTouch(3, new Vector2(500, 100), time: 4);
        yield return null;
        Assert.IsTrue(system.IsPinching);
        Assert.AreEqual(100f, system.Distance, 0.001f);
    }
}
