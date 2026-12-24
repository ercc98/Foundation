using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.Utilities;
using ErccDev.Foundation.Input.Devices;
using Pad = UnityEngine.InputSystem.Gamepad;

public class ActiveInputDeviceTests : GestureFixture
{
    private readonly List<InputDeviceKind> _changes = new();

    public override void Setup()
    {
        base.Setup();
        ActiveInputDevice.ResetForTests();
        _changes.Clear();
        ActiveInputDevice.Changed += _changes.Add;
    }

    public override void TearDown()
    {
        ActiveInputDevice.ResetForTests();
        base.TearDown();
    }

    [Test]
    public void A_Pad_Button_Switches_To_Gamepad_And_A_Touch_Switches_Back()
    {
        var pad = InputSystem.AddDevice<Pad>();

        Press(pad.buttonSouth);
        Assert.AreEqual(InputDeviceKind.Gamepad, ActiveInputDevice.Current);
        Release(pad.buttonSouth);

        BeginTouch(1, new Vector2(10f, 10f));
        Assert.AreEqual(InputDeviceKind.Touch, ActiveInputDevice.Current);
        EndTouch(1, new Vector2(10f, 10f));

        CollectionAssert.AreEqual(new[] { InputDeviceKind.Gamepad, InputDeviceKind.Touch }, _changes);
    }

    [Test]
    public void A_Second_Finger_Switches_Back_While_The_First_Rests()
    {
        var pad = InputSystem.AddDevice<Pad>();
        BeginTouch(1, new Vector2(10f, 10f));
        Press(pad.buttonSouth);
        Assert.AreEqual(InputDeviceKind.Gamepad, ActiveInputDevice.Current);

        BeginTouch(2, new Vector2(200f, 200f));

        Assert.AreEqual(InputDeviceKind.Touch, ActiveInputDevice.Current);
    }

    [Test]
    public void A_Stick_Or_Trigger_Past_The_Threshold_Switches()
    {
        var pad = InputSystem.AddDevice<Pad>();

        Set(pad.rightTrigger, 0.5f);

        Assert.AreEqual(InputDeviceKind.Gamepad, ActiveInputDevice.Current);
    }

    [Test]
    public void A_Connected_Idle_Pad_Does_Not_Switch()
    {
        InputSystem.AddDevice<Pad>();
        InputSystem.Update();

        Assert.AreEqual(InputDeviceKind.Touch, ActiveInputDevice.Current);
        Assert.IsEmpty(_changes);
    }

    [Test]
    public void Stick_Noise_Does_Not_Switch()
    {
        var pad = InputSystem.AddDevice<Pad>();

        Set(pad.leftStick, new Vector2(0.2f, 0.1f));

        Assert.AreEqual(InputDeviceKind.Touch, ActiveInputDevice.Current);
    }

    [Test]
    public void Removing_The_Last_Pad_Returns_To_Touch()
    {
        var pad = InputSystem.AddDevice<Pad>();
        Press(pad.buttonSouth);

        InputSystem.RemoveDevice(pad);
        InputSystem.Update();

        Assert.AreEqual(InputDeviceKind.Touch, ActiveInputDevice.Current);
    }

    [Test]
    public void An_OnScreen_Device_Is_Ignored()
    {
        var pad = InputSystem.AddDevice<Pad>();
        InputSystem.AddDeviceUsage(pad, "OnScreen");

        Press(pad.buttonSouth);

        Assert.AreEqual(InputDeviceKind.Touch, ActiveInputDevice.Current);
    }

    // The usage name the filter relies on is the Input System's own.
    [Test]
    public void The_Input_System_Tags_Its_Virtual_Devices_OnScreen()
    {
        var go = Own(new GameObject("OnScreen"));
        go.SetActive(false);
        go.AddComponent<OnScreenButton>().controlPath = "<Gamepad>/buttonSouth";
        go.SetActive(true);

        Assert.IsNotNull(Pad.current);
        CollectionAssert.Contains(Pad.current.usages, new InternedString("OnScreen"));
    }
}
