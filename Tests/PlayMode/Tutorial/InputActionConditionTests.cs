using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Tutorial.Conditions;

/// <summary>Drives InputActionCondition through a real Input System device.</summary>
public class InputActionConditionTests : InputTestFixture
{
    private InputActionAsset _actions;
    private InputAction _jump;
    private InputActionCondition _condition;
    private Keyboard _keyboard;

    public override void Setup()
    {
        base.Setup();
        _keyboard = InputSystem.AddDevice<Keyboard>();
        _actions  = ScriptableObject.CreateInstance<InputActionAsset>();
        _jump     = _actions.AddActionMap("Player").AddAction("Jump", InputActionType.Button, "<Keyboard>/space");

        _condition = ScriptableObject.CreateInstance<InputActionCondition>();
        _condition.action = InputActionReference.Create(_jump);
    }

    public override void TearDown()
    {
        _condition.Cleanup();
        if (_condition.action) Object.DestroyImmediate(_condition.action);
        Object.DestroyImmediate(_condition);
        _actions.Disable();
        Object.DestroyImmediate(_actions);
        base.TearDown();
    }

    [Test]
    public void InputActionCondition_Completes_On_Performed_Count()
    {
        _jump.Enable();
        _condition.count = 2;
        _condition.Initialize(null);

        PressAndRelease(_keyboard.spaceKey);
        Assert.IsFalse(_condition.IsCompleted());
        PressAndRelease(_keyboard.spaceKey);
        Assert.IsTrue(_condition.IsCompleted());

        _condition.Initialize(null);
        Assert.IsFalse(_condition.IsCompleted(), "Initialize resets the count.");
    }

    [Test]
    public void InputActionCondition_Restores_The_Enabled_State_On_Cleanup()
    {
        _condition.enableIfDisabled = true;
        _condition.Initialize(null);
        Assert.IsTrue(_jump.enabled);
        _condition.Cleanup();
        Assert.IsFalse(_jump.enabled, "It enabled the action, so it disables it.");

        _jump.Enable();
        _condition.Initialize(null);
        _condition.Cleanup();
        Assert.IsTrue(_jump.enabled, "The game had enabled it, so it stays on.");
    }

    [Test]
    public void InputActionCondition_Leaves_A_Disabled_Action_Alone_When_EnableIfDisabled_Is_Off()
    {
        LogAssert.Expect(LogType.Warning, new Regex("Jump"));

        _condition.Initialize(null);   // off is the default

        Assert.IsFalse(_jump.enabled);
    }

    [Test]
    public void InputActionCondition_By_Default_Keeps_An_Action_Enabled_By_Others_During_The_Step()
    {
        LogAssert.Expect(LogType.Warning, new Regex("Jump"));
        _condition.Initialize(null);
        _jump.Enable();   // an input component starts using it mid-step

        PressAndRelease(_keyboard.spaceKey);
        Assert.IsTrue(_condition.IsCompleted());

        _condition.Cleanup();
        Assert.IsTrue(_jump.enabled);
    }

    [Test]
    public void InputActionCondition_Stops_Counting_After_Cleanup()
    {
        _jump.Enable();
        _condition.Initialize(null);
        _condition.Cleanup();

        PressAndRelease(_keyboard.spaceKey);

        Assert.IsFalse(_condition.IsCompleted());
    }

    [Test]
    public void InputActionCondition_With_Null_Reference_Never_Completes()
    {
        Object.DestroyImmediate(_condition.action);
        _condition.action = null;

        _condition.Initialize(null);
        PressAndRelease(_keyboard.spaceKey);

        Assert.IsFalse(_condition.IsCompleted());
        Assert.DoesNotThrow(_condition.Cleanup);
    }
}
