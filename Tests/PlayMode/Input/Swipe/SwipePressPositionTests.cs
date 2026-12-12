using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using ErccDev.Foundation.Input.Swipe;

/// <summary>Drives SwipeInputSystem through real devices: press and release read the pointer of their own event.</summary>
public class SwipePressPositionTests : PointerActionsFixture
{
    private SwipeInputSystem _system;
    private SwipeInputConfig _config;
    private int _taps;
    private int _swipes;
    private int _ended;

    public override void Setup()
    {
        base.Setup();

        _config = Own(ScriptableObject.CreateInstance<SwipeInputConfig>());
        _config.pointerPress    = PressRef;
        _config.pointerPosition = PositionRef;

        _system = Create<SwipeInputSystem, SwipeInputConfig>(_config);
        _taps = _swipes = _ended = 0;
        _system.Tap        += () => _taps++;
        _system.SwipeLeft  += () => _swipes++;
        _system.SwipeRight += () => _swipes++;
        _system.SwipeUp    += () => _swipes++;
        _system.SwipeDown  += () => _swipes++;
        _system.EndTouch   += () => _ended++;
    }

    [Test]
    public void First_Tap_Far_From_The_Origin_Is_A_Tap()
    {
        InputSystem.AddDevice<Touchscreen>();

        BeginTouch(1, new Vector2(500, 500));
        EndTouch(1, new Vector2(500, 500));

        Assert.AreEqual(1, _taps);
        Assert.AreEqual(0, _swipes);
    }

    [Test]
    public void Tap_Far_From_The_Previous_Lift_Point_Is_A_Tap()
    {
        InputSystem.AddDevice<Touchscreen>();

        BeginTouch(1, new Vector2(500, 500));
        EndTouch(1, new Vector2(500, 500));
        BeginTouch(2, new Vector2(100, 900));
        Assert.AreEqual(new Vector2(100, 900), _system.StartPosition);
        EndTouch(2, new Vector2(100, 900));

        Assert.AreEqual(2, _taps);
        Assert.AreEqual(0, _swipes);
    }

    [Test]
    public void Release_Position_Comes_From_The_Release_Event()
    {
        InputSystem.AddDevice<Touchscreen>();
        bool right = false;
        _system.SwipeRight += () => right = true;

        BeginTouch(1, new Vector2(100, 500));
        EndTouch(1, new Vector2(400, 500));   // no move in between

        Assert.IsTrue(right);
    }

    [Test]
    public void Mouse_Click_Is_A_Tap()
    {
        var mouse = InputSystem.AddDevice<Mouse>();

        Move(mouse.position, new Vector2(300, 200));
        Press(mouse.leftButton);
        Release(mouse.leftButton);

        Assert.AreEqual(1, _taps);
    }

    [Test]
    public void Disabling_Mid_Touch_Ends_The_Touch_Without_A_Gesture()
    {
        InputSystem.AddDevice<Touchscreen>();
        BeginTouch(1, new Vector2(100, 500));
        MoveTouch(1, new Vector2(400, 500));

        _system.enabled = false;

        Assert.IsFalse(_system.IsTouching);
        Assert.AreEqual(1, _ended);

        EndTouch(1, new Vector2(400, 500));
        Assert.AreEqual(1, _ended, "EndTouch is raised once.");
        Assert.AreEqual(0, _taps + _swipes);
    }
}
