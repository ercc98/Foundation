using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using ErccDev.Foundation.Input.Gamepad;
using ErccDev.Foundation.Input.Pan;
using ErccDev.Foundation.Input.Pinch;
using ErccDev.Foundation.Input.Swipe;
using ErccDev.Foundation.Input.Tap;
using ErccDev.Foundation.Input.Twist;

/// <summary>A listener may disable the module, or swap its config, from inside any event (a tap that opens a menu).</summary>
public class ListenerDisablesModuleTests : PointerActionsFixture
{
    private static readonly Vector2 P = new(500f, 500f);
    private readonly List<string> _log = new();

    public override void Setup()
    {
        base.Setup();
        _log.Clear();
    }

    private T Config<T>() where T : ScriptableObject => Own(ScriptableObject.CreateInstance<T>());

    private TapInputSystem Tap(bool wait)
    {
        var config = Config<TapInputConfig>();
        config.pointerPress     = PressRef;
        config.pointerPosition  = PositionRef;
        config.waitForDoubleTap = wait;
        var tap = Create<TapInputSystem, TapInputConfig>(config);
        tap.StartTouch       += () => _log.Add("start");
        tap.EndTouch         += () => _log.Add("end");
        tap.Tapped           += _ => _log.Add("tap");
        tap.LongPressStarted += _ => _log.Add("long");
        tap.LongPressEnded   += _ => _log.Add("longEnd");
        return tap;
    }

    private SwipeInputSystem Swipe()
    {
        var config = Config<SwipeInputConfig>();
        config.pointerPress    = PressRef;
        config.pointerPosition = PositionRef;
        return Create<SwipeInputSystem, SwipeInputConfig>(config);
    }

    private PanInputSystem Pan()
    {
        var config = Config<PanInputConfig>();
        config.pointerPress    = PressRef;
        config.pointerPosition = PositionRef;
        return Create<PanInputSystem, PanInputConfig>(config);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Tap_Disabled_In_EndTouch_Raises_No_Tap_Then_Or_Later(bool wait)
    {
        var tap = Tap(wait);
        tap.EndTouch += () => tap.enabled = false;

        tap.Press(P, 10);
        tap.Release(P, 10.1);
        tap.enabled = true;
        tap.Tick(100);

        CollectionAssert.AreEqual(new[] { "start", "end" }, _log);
    }

    [Test]
    public void Tap_Config_Cleared_In_EndTouch_Does_Not_Throw()
    {
        var tap = Tap(false);
        tap.EndTouch += () => tap.Config = null;

        tap.Press(P, 10);
        tap.Release(P, 10.1);

        CollectionAssert.AreEqual(new[] { "start", "end" }, _log);
    }

    [Test]
    public void Tap_Disabled_By_The_Pending_Tap_Does_Not_Start_A_Long_Press()
    {
        var tap = Tap(true);
        tap.Tapped += _ => tap.enabled = false;

        tap.Press(P, 10);
        tap.Release(P, 10.1);
        tap.Press(P, 10.2);
        tap.Tick(11);

        CollectionAssert.AreEqual(new[] { "start", "end", "start", "tap", "end" }, _log);
        Assert.IsFalse(tap.IsLongPressing);
    }

    [Test]
    public void Tap_Disabled_By_The_Pending_Tap_Does_Not_Start_The_Next_Touch()
    {
        var tap = Tap(true);
        tap.Tapped += _ => tap.enabled = false;

        tap.Press(P, 10);
        tap.Release(P, 10.1);
        tap.Press(P + Vector2.right * 300f, 10.2);

        CollectionAssert.AreEqual(new[] { "start", "end", "tap" }, _log);
        Assert.IsFalse(tap.IsTouching);
    }

    [Test]
    public void Config_Swap_That_Disables_The_Module_Leaves_It_Unbound()
    {
        InputSystem.AddDevice<Touchscreen>();
        var swipe = Swipe();
        swipe.EndTouch += () => swipe.enabled = false;
        var next = Config<SwipeInputConfig>();
        next.pointerPress    = PressRef;
        next.pointerPosition = PositionRef;
        BeginTouch(1, P);

        swipe.Config = next;

        Assert.IsFalse(swipe.enabled);
        Assert.IsFalse(PressRef.action.enabled, "A disabled module must not hold its actions.");
    }

    [Test]
    public void Swipe_Disabled_In_EndTouch_Raises_No_Swipe()
    {
        InputSystem.AddDevice<Touchscreen>();
        var swipe = Swipe();
        swipe.EndTouch   += () => swipe.enabled = false;
        swipe.SwipeRight += () => _log.Add("right");

        BeginTouch(1, P);
        EndTouch(1, P + Vector2.right * 300f);

        CollectionAssert.IsEmpty(_log);
    }

    [Test]
    public void Swipe_Disabled_In_The_Directional_Event_Does_Not_Raise_Swiped()
    {
        InputSystem.AddDevice<Touchscreen>();
        var swipe = Swipe();
        swipe.SwipeRight += () => { _log.Add("right"); swipe.enabled = false; };
        swipe.Swiped     += _ => _log.Add("swiped");

        BeginTouch(1, P);
        EndTouch(1, P + Vector2.right * 300f);

        CollectionAssert.AreEqual(new[] { "right" }, _log);
    }

    [Test]
    public void Pan_Config_Cleared_In_PanEnded_Raises_No_Flick()
    {
        var pan = Pan();
        pan.PanEnded += _ => { _log.Add("end"); pan.Config = null; };
        pan.Flicked  += _ => _log.Add("flick");

        pan.Press(P, 1);
        pan.Release(P + Vector2.right * 400f, 1.1);

        CollectionAssert.AreEqual(new[] { "end" }, _log);
    }

    [UnityTest]
    public IEnumerator Clearing_The_Config_Ends_Pinch_And_Twist()
    {
        InputSystem.AddDevice<Touchscreen>();
        var pinch = Create<PinchInputSystem, PinchInputConfig>(Config<PinchInputConfig>());
        var twist = Create<TwistInputSystem, TwistInputConfig>(Config<TwistInputConfig>());
        pinch.PinchEnded += () => _log.Add("pinch");
        twist.TwistEnded += () => _log.Add("twist");
        BeginTouch(1, new Vector2(100, 100));
        BeginTouch(2, new Vector2(200, 100));
        yield return null;
        Assert.IsTrue(pinch.IsPinching && twist.IsTwisting);

        pinch.Config = null;
        twist.Config = null;
        yield return null;

        CollectionAssert.AreEquivalent(new[] { "pinch", "twist" }, _log);
        Assert.IsFalse(pinch.IsPinching || twist.IsTwisting);
    }

    [Test]
    public void Gamepad_Can_Be_Disabled_Again_While_It_Releases_A_Button()
    {
        var pad = InputSystem.AddDevice<Gamepad>();
        var map = Own(ScriptableObject.CreateInstance<InputActionAsset>()).AddActionMap("Pad");
        var config = Config<GamepadInputConfig>();
        config.buttonSouth = Own(InputActionReference.Create(map.AddAction("South", InputActionType.Button, "<Gamepad>/buttonSouth")));
        config.buttonEast  = Own(InputActionReference.Create(map.AddAction("East",  InputActionType.Button, "<Gamepad>/buttonEast")));
        var gamepad = Create<GamepadInputSystem, GamepadInputConfig>(config);
        gamepad.ButtonReleased += b => { _log.Add(b.ToString()); gamepad.DisableModule(); };
        Press(pad.buttonSouth);
        Press(pad.buttonEast);

        gamepad.enabled = false;

        CollectionAssert.AreEquivalent(new[] { "South", "East" }, _log);
        Assert.IsFalse(config.buttonSouth.action.enabled);
    }
}
