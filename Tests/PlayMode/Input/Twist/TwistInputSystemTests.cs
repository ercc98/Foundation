using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using ErccDev.Foundation.Input.Twist;

public class TwistInputSystemTests : PointerActionsFixture
{
    private TwistInputSystem _system;
    private TwistInputConfig _config;
    private readonly List<float> _twists = new();
    private int _started;
    private int _ended;

    public override void Setup()
    {
        base.Setup();

        _config = Own(ScriptableObject.CreateInstance<TwistInputConfig>());
        _system = Create<TwistInputSystem, TwistInputConfig>(_config);
        _twists.Clear();
        _started = _ended = 0;
        _system.TwistStarted += () => _started++;
        _system.TwistEnded   += () => _ended++;
        _system.Twisted      += d => _twists.Add(d);
    }

    // Two fingers 200 px apart around (500, 500).
    private void Rotate(float degrees)
    {
        Vector2 center = new(500f, 500f);
        Vector2 arm    = Quaternion.Euler(0f, 0f, degrees) * Vector2.right * 100f;
        _system.EvaluateTwist(center - arm, center + arm);
    }

    private float Sum() { float sum = 0f; foreach (var t in _twists) sum += t; return sum; }

    [Test]
    public void Rotating_Counter_Clockwise_Adds_Up_Positive_Degrees()
    {
        for (int angle = 0; angle <= 90; angle += 10) Rotate(angle);

        Assert.AreEqual(1, _started);
        Assert.AreEqual(90f, _system.Angle, 0.05f);
        Assert.AreEqual(9, _twists.Count);
        Assert.AreEqual(90f, Sum(), 0.05f);
        Assert.AreEqual(new Vector2(500f, 500f), _system.Midpoint);
    }

    [Test]
    public void Clockwise_Is_Negative()
    {
        Rotate(0f);
        Rotate(-30f);

        Assert.AreEqual(-30f, _system.Angle, 0.05f);
        Assert.AreEqual(-30f, _twists[0], 0.05f);
    }

    [Test]
    public void Below_The_Threshold_Nothing_Fires_But_Small_Steps_Add_Up()
    {
        Rotate(0f);
        Rotate(1.5f);
        CollectionAssert.IsEmpty(_twists);
        Assert.AreEqual(1.5f, _system.DeltaDegrees, 0.05f);

        Rotate(3f);
        Assert.AreEqual(1, _twists.Count);
        Assert.AreEqual(3f, _twists[0], 0.05f);
    }

    [Test]
    public void Angle_Accumulates_Past_180()
    {
        for (int angle = 0; angle <= 400; angle += 40) Rotate(angle);

        Assert.AreEqual(400f, _system.Angle, 0.1f);
    }

    [UnityTest]
    public IEnumerator Real_Touches_Start_Twist_And_Restart_When_The_Pair_Changes()
    {
        InputSystem.AddDevice<Touchscreen>();
        BeginTouch(1, new Vector2(100, 100), time: 1);
        BeginTouch(2, new Vector2(200, 100), time: 2);
        yield return null;
        MoveTouch(2, new Vector2(100, 200), time: 3);
        yield return null;
        Assert.AreEqual(90f, _system.Angle, 0.05f);
        int before = _twists.Count;

        BeginTouch(3, new Vector2(900, 100), time: 4);
        yield return null;
        EndTouch(2, new Vector2(100, 200), time: 5);
        yield return null;
        yield return null;

        Assert.AreEqual(1, _ended);
        Assert.AreEqual(2, _started);
        Assert.AreEqual(0f, _system.Angle, "The new pair starts from zero.");
        Assert.AreEqual(before, _twists.Count, "No twist from the change of fingers.");

        _system.enabled = false;
        Assert.AreEqual(2, _ended);
        Assert.IsFalse(_system.IsTwisting);
    }
}
