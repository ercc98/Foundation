using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using ErccDev.Foundation.Input.Tap;
using ErccDev.Foundation.Input.UI;

public class TapInputSystemTests : PointerActionsFixture
{
    private static readonly Vector2 P = new(500f, 500f);

    private TapInputSystem _system;
    private TapInputConfig _config;
    private readonly List<string> _log = new();

    public override void Setup()
    {
        base.Setup();

        _config = Own(ScriptableObject.CreateInstance<TapInputConfig>());
        _config.pointerPress    = PressRef;
        _config.pointerPosition = PositionRef;

        _system = Create<TapInputSystem, TapInputConfig>(_config);
        _log.Clear();
        _system.Tapped           += _ => _log.Add("tap");
        _system.DoubleTapped     += _ => _log.Add("double");
        _system.LongPressStarted += _ => _log.Add("long");
        _system.LongPressEnded   += _ => _log.Add("longEnd");
    }

    private void Tap(double start, Vector2 position)
    {
        _system.Press(position, start);
        _system.Release(position, start + 0.1);
    }

    private void AssertLog(params string[] expected) => CollectionAssert.AreEqual(expected, _log);

    // ---------- Tap ----------

    [Test]
    public void Quick_Press_In_Place_Is_A_Tap_At_Its_Position()
    {
        Vector2 at = default;
        _system.Tapped += p => at = p;

        Tap(10, P);

        AssertLog("tap");
        Assert.AreEqual(P, at);
    }

    [Test]
    public void Slow_Press_Is_Not_A_Tap()
    {
        _system.Press(P, 10);
        _system.Release(P, 10.4);   // over tapMaxTime, under longPressTime

        AssertLog();
    }

    [Test]
    public void Press_That_Moves_Too_Far_Is_Not_A_Tap_Even_If_It_Comes_Back()
    {
        _system.Press(P, 10);
        _system.Move(P + Vector2.right * 100f);
        _system.Release(P, 10.1);

        AssertLog();
    }

    [Test]
    public void Tap_Through_A_Real_Touch()
    {
        InputSystem.AddDevice<Touchscreen>();

        BeginTouch(1, P);
        Assert.IsTrue(_system.IsTouching);
        Assert.AreEqual(P, _system.StartPosition);
        EndTouch(1, P);

        Assert.IsFalse(_system.IsTouching);
        AssertLog("tap");
    }

    [Test]
    public void Touch_That_Starts_Over_UI_Is_Ignored()
    {
        _config.ignorePressOverUI = true;
        PointerUIFilter.SetDefault(new EverythingIsUI());
        try     { Tap(10, P); }
        finally { PointerUIFilter.SetDefault(null); }

        AssertLog();
    }

    private class EverythingIsUI : IPointerUIFilter { public bool IsOverUI(Vector2 _) => true; }

    // ---------- Double tap ----------

    [Test]
    public void Second_Tap_In_Time_And_Place_Also_Fires_DoubleTapped()
    {
        Tap(10, P);
        Tap(10.3, P + Vector2.right * 10f);
        AssertLog("tap", "tap", "double");

        Tap(10.6, P);
        AssertLog("tap", "tap", "double", "tap");   // a third tap starts over
    }

    [Test]
    public void Waiting_For_Double_Tap_Fires_Only_DoubleTapped()
    {
        _config.waitForDoubleTap = true;

        Tap(10, P);
        _system.Tick(10.2);
        AssertLog();
        Tap(10.3, P);
        _system.Tick(20);

        AssertLog("double");
    }

    [Test]
    public void Waiting_For_Double_Tap_Reports_The_Single_Tap_When_The_Window_Expires()
    {
        _config.waitForDoubleTap = true;

        Tap(10, P);
        _system.Tick(10.3);
        AssertLog();
        _system.Tick(10.5);
        _system.Tick(10.6);

        AssertLog("tap");
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Far_Second_Tap_Counts_As_Two_Taps(bool wait)
    {
        _config.waitForDoubleTap = wait;

        Tap(10, P);
        Tap(10.3, P + Vector2.right * 200f);
        _system.Tick(20);

        AssertLog("tap", "tap");
    }

    [Test]
    public void Second_Press_That_Is_Not_A_Tap_Still_Reports_The_First()
    {
        _config.waitForDoubleTap = true;

        Tap(10, P);
        _system.Press(P, 10.3);
        _system.Move(P + Vector2.right * 100f);
        _system.Release(P + Vector2.right * 100f, 10.4);

        AssertLog("tap");
    }

    // ---------- Long press ----------

    [Test]
    public void Long_Press_Starts_Ends_And_Is_Never_A_Tap()
    {
        _config.tapMaxTime = 5f;
        _system.Press(P, 10);
        _system.Tick(10.4);
        AssertLog();
        _system.Tick(10.6);
        _system.Tick(10.7);
        Assert.IsTrue(_system.IsLongPressing);
        AssertLog("long");

        _system.Release(P, 11);

        AssertLog("long", "longEnd");
        Assert.IsFalse(_system.IsLongPressing);
    }

    [Test]
    public void Long_Press_Completed_Between_Frames_Still_Counts()
    {
        _system.Press(P, 10);
        _system.Release(P, 11);

        AssertLog("long", "longEnd");
    }

    [Test]
    public void Moving_Cancels_The_Long_Press()
    {
        _system.Press(P, 10);
        _system.Tick(10.25);
        _system.Move(P + Vector2.right * 16f);
        Assert.AreEqual(0f, _system.HoldProgress);
        _system.Move(P);
        _system.Tick(11);
        _system.Release(P, 11);

        AssertLog();
    }

    [Test]
    public void HoldProgress_Grows_While_Held_And_Resets()
    {
        Assert.AreEqual(0f, _system.HoldProgress);
        _system.Press(P, 10);
        _system.Tick(10.25);
        Assert.AreEqual(0.5f, _system.HoldProgress, 1e-3f);
        _system.Tick(12);
        Assert.AreEqual(1f, _system.HoldProgress);
        _system.Release(P, 12);
        Assert.AreEqual(0f, _system.HoldProgress);
    }

    [Test]
    public void Disabling_Mid_Long_Press_Ends_It_Once()
    {
        int ended = 0;
        _system.EndTouch += () => ended++;
        _system.Press(P, 10);
        _system.Tick(11);

        _system.enabled = false;
        _system.Release(P, 12);

        AssertLog("long", "longEnd");
        Assert.AreEqual(1, ended);
        Assert.IsFalse(_system.IsTouching);
        Assert.IsFalse(_system.IsLongPressing);
    }
}
