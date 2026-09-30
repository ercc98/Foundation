using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using ErccDev.Foundation.Input.Touch;

/// <summary>
/// Drives SteeringTouchInputSystem through real Input System devices to check that a press
/// anchors at the pointer's position in the same event, not a stale value from the position action.
/// </summary>
public class SteeringTouchPressPositionTests : InputTestFixture
{
    private GameObject _go;
    private SteeringTouchInputSystem _system;
    private SteeringTouchInputConfig _config;
    private InputActionAsset _actions;

    public override void Setup()
    {
        base.Setup();

        // Press is declared before Position, so its callback runs first for a shared event.
        _actions = ScriptableObject.CreateInstance<InputActionAsset>();
        var map = _actions.AddActionMap("Steering");

        var press = map.AddAction("Press", InputActionType.Button, "<Touchscreen>/primaryTouch/press");
        press.AddBinding("<Mouse>/leftButton");

        var position = map.AddAction("Position", InputActionType.Value, "<Touchscreen>/primaryTouch/position");
        position.AddBinding("<Mouse>/position");

        _config = ScriptableObject.CreateInstance<SteeringTouchInputConfig>();
        _config.pointerPress    = InputActionReference.Create(press);
        _config.pointerPosition = InputActionReference.Create(position);

        _go = new GameObject("SteeringTouchPressPosition_Test");
        _system = _go.AddComponent<SteeringTouchInputSystem>();
        _system.Config = _config;
    }

    public override void TearDown()
    {
        if (_go != null)
            Object.DestroyImmediate(_go);
        if (_config != null)
        {
            Object.DestroyImmediate(_config.pointerPress);
            Object.DestroyImmediate(_config.pointerPosition);
            Object.DestroyImmediate(_config);
        }
        if (_actions != null)
            Object.DestroyImmediate(_actions);

        base.TearDown();
    }

    [Test]
    public void FirstTouch_AnchorsAtTouchPoint_NotOrigin()
    {
        InputSystem.AddDevice<Touchscreen>();

        BeginTouch(1, new Vector2(500, 300));

        Assert.IsTrue(_system.IsTouching);
        Assert.AreEqual(new Vector2(500, 300), _system.StartPosition, "First touch should anchor where the finger landed, not at (0,0).");
    }

    [Test]
    public void SecondTouch_AnchorsAtNewPoint_NotPreviousLift()
    {
        InputSystem.AddDevice<Touchscreen>();

        BeginTouch(1, new Vector2(500, 300));
        EndTouch(1, new Vector2(500, 300));
        BeginTouch(2, new Vector2(120, 700));

        Assert.AreEqual(new Vector2(120, 700), _system.StartPosition, "Second touch should anchor at its own point, not where the previous touch lifted.");
    }

    [Test]
    public void MousePress_AnchorsAtCursor()
    {
        var mouse = InputSystem.AddDevice<Mouse>();

        Move(mouse.position, new Vector2(200, 150));
        Press(mouse.leftButton);

        Assert.IsTrue(_system.IsTouching);
        Assert.AreEqual(new Vector2(200, 150), _system.StartPosition, "Mouse press should anchor at the cursor position.");
    }
}
