using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using ErccDev.Foundation.Input.Pan;

public class PanInputSystemTests : PointerActionsFixture
{
    private PanInputSystem _system;
    private PanInputConfig _config;
    private readonly List<string> _log = new();
    private Vector2 _sum;
    private Vector2 _endVelocity;

    public override void Setup()
    {
        base.Setup();

        _config = Own(ScriptableObject.CreateInstance<PanInputConfig>());
        _config.pointerPress    = PressRef;
        _config.pointerPosition = PositionRef;

        _system = Create<PanInputSystem, PanInputConfig>(_config);
        _log.Clear();
        _sum = _endVelocity = Vector2.zero;
        _system.PanStarted += () => _log.Add("start");
        _system.Panned     += d => _sum += d;
        _system.PanEnded   += v => { _log.Add("end"); _endVelocity = v; };
        _system.Flicked    += _ => _log.Add("flick");
    }

    private static Vector2 X(float x) => new(x, 0f);

    [Test]
    public void Movement_Below_The_Threshold_Does_Not_Pan()
    {
        _system.Press(X(100), 1);
        _system.Move(X(109), 1.1);
        _system.Release(X(109), 1.2);

        CollectionAssert.IsEmpty(_log);
        Assert.AreEqual(Vector2.zero, _sum);
    }

    [Test]
    public void Deltas_Are_Measured_From_The_Crossing_Point_And_Add_Up_To_TotalDelta()
    {
        _system.Press(X(100), 1);
        _system.Move(X(130), 1.1);
        Assert.IsTrue(_system.IsPanning);
        Assert.AreEqual(20f, _system.Delta.x, 0.01f, "The first 10 pixels are the threshold.");

        _system.Move(X(150), 1.2);
        _system.Move(X(140), 1.3);

        Assert.AreEqual(-10f, _system.Delta.x, 0.01f);
        Assert.AreEqual(30f, _system.TotalDelta.x, 0.01f);
        Assert.AreEqual(_system.TotalDelta.x, _sum.x, 0.01f);
        Assert.AreEqual(X(140), _system.Position);
        CollectionAssert.AreEqual(new[] { "start" }, _log);
    }

    [Test]
    public void Fast_Release_Flicks_In_Its_Direction()
    {
        _system.Press(X(1000), 1);
        _system.Move(X(900), 1.05);
        _system.Release(X(800), 1.1);

        CollectionAssert.AreEqual(new[] { "start", "end", "flick" }, _log);
        Assert.AreEqual(-2000f, _endVelocity.x, 1f);
        Assert.IsFalse(_system.IsPanning);
        Assert.AreEqual(Vector2.zero, _system.Velocity);
    }

    [Test]
    public void Slow_Release_Only_Ends()
    {
        _system.Press(X(0), 1);
        _system.Move(X(50), 1.5);
        _system.Release(X(100), 2);

        CollectionAssert.AreEqual(new[] { "start", "end" }, _log);
        Assert.AreEqual(100f, _endVelocity.x, 1f);
    }

    [Test]
    public void Velocity_Uses_Only_The_Window()
    {
        _system.Press(X(0), 1);
        _system.Move(X(500), 1.1);    // fast
        _system.Move(X(510), 1.2);
        _system.Move(X(520), 1.3);    // 100 px/s
        Assert.AreEqual(100f, _system.Velocity.x, 1f);

        _system.Release(X(520), 1.3);
        CollectionAssert.DoesNotContain(_log, "flick");
    }

    [Test]
    public void Resting_Before_The_Release_Is_Not_A_Flick()
    {
        _system.Press(X(0), 1);
        _system.Move(X(500), 1.1);
        _system.Tick(1.5);
        Assert.AreEqual(Vector2.zero, _system.Velocity);

        _system.Move(X(501), 1.999);   // jitter right before lifting
        _system.Release(X(503), 2);

        CollectionAssert.AreEqual(new[] { "start", "end" }, _log);
        Assert.Less(_endVelocity.x, 100f);
    }

    [Test]
    public void Many_Samples_Wrap_Around_The_Buffer()
    {
        _system.Press(X(0), 1);
        for (int i = 1; i <= 500; i++)
            _system.Move(X(i), 1 + i * 0.01);

        Assert.AreEqual(100f, _system.Velocity.x, 1f);
    }

    [Test]
    public void Disabling_Mid_Pan_Ends_It_Once_With_Zero_Velocity()
    {
        _system.Press(X(0), 1);
        _system.Move(X(500), 1.05);

        _system.enabled = false;
        _system.Release(X(900), 1.1);

        CollectionAssert.AreEqual(new[] { "start", "end" }, _log);
        Assert.AreEqual(Vector2.zero, _endVelocity);
        Assert.IsFalse(_system.IsPanning);
    }

    [Test]
    public void Pans_Through_A_Real_Touch()
    {
        InputSystem.AddDevice<Touchscreen>();

        BeginTouch(1, new Vector2(500, 500), time: 1);
        MoveTouch(1, new Vector2(500, 560), time: 1.02);
        MoveTouch(1, new Vector2(500, 660), time: 1.05);
        Assert.AreEqual(new Vector2(0f, 150f), _system.TotalDelta);
        EndTouch(1, new Vector2(500, 660), time: 1.06);

        CollectionAssert.AreEqual(new[] { "start", "end", "flick" }, _log);
        Assert.Greater(_endVelocity.y, 1000f);
    }
}
