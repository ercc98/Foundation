using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using ErccDev.Foundation.Input.Gamepad;
using ErccDev.Foundation.Input.Shared;
using ErccDev.Foundation.Input.Swipe;

public class InputActionLeaseTests : PointerActionsFixture
{
    private SwipeInputConfig _config;

    public override void Setup()
    {
        base.Setup();
        InputActionLease.ResetForTests();

        _config = Own(ScriptableObject.CreateInstance<SwipeInputConfig>());
        _config.pointerPress    = PressRef;
        _config.pointerPosition = PositionRef;
    }

    [Test]
    public void Disabling_One_Module_Keeps_The_Shared_Action_Working_For_The_Other()
    {
        InputSystem.AddDevice<Touchscreen>();
        var first  = Create<SwipeInputSystem, SwipeInputConfig>(_config);
        var second = Create<SwipeInputSystem, SwipeInputConfig>(_config);
        int touches = 0;
        second.StartTouch += () => touches++;

        first.enabled = false;

        Assert.IsTrue(PressRef.action.enabled);
        Assert.IsTrue(PositionRef.action.enabled);
        BeginTouch(1, new Vector2(100, 100));
        Assert.AreEqual(1, touches, "The other module still gets the press.");
        Assert.IsFalse(first.IsTouching);
    }

    [Test]
    public void Last_Module_Disables_The_Action()
    {
        var first  = Create<SwipeInputSystem, SwipeInputConfig>(_config);
        var second = Create<SwipeInputSystem, SwipeInputConfig>(_config);

        first.enabled = second.enabled = false;

        Assert.IsFalse(PressRef.action.enabled);
        Assert.IsFalse(PositionRef.action.enabled);
    }

    [Test]
    public void Action_Enabled_By_Somebody_Else_Stays_Enabled()
    {
        PressRef.action.Enable();
        var system = Create<SwipeInputSystem, SwipeInputConfig>(_config);

        system.enabled = false;

        Assert.IsTrue(PressRef.action.enabled);
        Assert.IsFalse(PositionRef.action.enabled, "The module enabled this one, so it disables it.");
    }

    // ---------- Known limits: the game calls Enable/Disable while a module is using the action ----------

    // Enabling an enabled action leaves no trace, so the module can't know the game wants it too.
    [Test]
    public void Action_The_Game_Enables_After_The_Module_Is_Still_Disabled_With_The_Last_Module()
    {
        var first  = Create<SwipeInputSystem, SwipeInputConfig>(_config);
        var second = Create<SwipeInputSystem, SwipeInputConfig>(_config);
        PressRef.action.Enable();

        first.enabled = false;
        Assert.IsTrue(PressRef.action.enabled);

        second.enabled = false;
        Assert.IsFalse(PressRef.action.enabled);
    }

    [Test]
    public void Action_The_Game_Disabled_Is_Enabled_Again_By_The_Next_Module()
    {
        InputSystem.AddDevice<Touchscreen>();
        var first = Create<SwipeInputSystem, SwipeInputConfig>(_config);
        int touches = 0;
        first.StartTouch += () => touches++;

        PressRef.action.Disable();
        BeginTouch(1, new Vector2(100, 100));
        EndTouch(1, new Vector2(100, 100));
        Assert.AreEqual(0, touches, "The game turned the action off.");

        var second = Create<SwipeInputSystem, SwipeInputConfig>(_config);

        Assert.IsTrue(PressRef.action.enabled);
        BeginTouch(2, new Vector2(100, 100));
        Assert.AreEqual(1, touches, "The first module hears the action again.");

        first.enabled = second.enabled = false;
        Assert.IsFalse(PressRef.action.enabled);
    }

    [Test]
    public void Action_The_Game_Disabled_Stays_Disabled_When_The_Modules_Release_It()
    {
        var first  = Create<SwipeInputSystem, SwipeInputConfig>(_config);
        var second = Create<SwipeInputSystem, SwipeInputConfig>(_config);
        PressRef.action.Disable();

        first.enabled = false;
        Assert.IsFalse(PressRef.action.enabled);

        second.enabled = false;
        Assert.IsFalse(PressRef.action.enabled);
    }

    [Test]
    public void Swapping_The_Config_Releases_The_Previous_Actions()
    {
        var system = Create<SwipeInputSystem, SwipeInputConfig>(_config);

        system.Config = Own(ScriptableObject.CreateInstance<SwipeInputConfig>());

        Assert.IsFalse(PressRef.action.enabled);
        Assert.IsFalse(PositionRef.action.enabled);
    }

    [Test]
    public void Null_And_Unknown_Actions_Are_Ignored()
    {
        InputActionLease.Acquire(null);
        InputActionLease.Release(null);

        PressRef.action.Enable();
        InputActionLease.Release(PressRef.action);

        Assert.IsTrue(PressRef.action.enabled);
    }

    [Test]
    public void Gamepad_Shares_Actions_And_Releases_What_It_Held_When_Disabled()
    {
        var pad = InputSystem.AddDevice<Gamepad>();
        var map = Own(ScriptableObject.CreateInstance<InputActionAsset>()).AddActionMap("Pad");
        var config = Own(ScriptableObject.CreateInstance<GamepadInputConfig>());
        config.buttonSouth = Own(InputActionReference.Create(map.AddAction("South", InputActionType.Button, "<Gamepad>/buttonSouth")));
        config.moveAction  = Own(InputActionReference.Create(map.AddAction("Move", InputActionType.Value, "<Gamepad>/leftStick")));

        var first  = Create<GamepadInputSystem, GamepadInputConfig>(config);
        var second = Create<GamepadInputSystem, GamepadInputConfig>(config);
        int released = 0;
        first.ButtonReleased += _ => released++;
        Press(pad.buttonSouth);
        Set(pad.leftStick, Vector2.right);

        first.enabled = false;

        Assert.AreEqual(1, released);
        Assert.IsFalse(first.IsPressed(GamepadButton.South));
        Assert.AreEqual(Vector2.zero, first.Move);
        Assert.IsTrue(second.IsPressed(GamepadButton.South), "The other module keeps its state.");
        Release(pad.buttonSouth);
        Assert.IsFalse(second.IsPressed(GamepadButton.South), "The other module still gets the release.");
    }
}
