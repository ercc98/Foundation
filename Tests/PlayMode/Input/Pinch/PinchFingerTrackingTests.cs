using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using ErccDev.Foundation.Input.Pinch;

/// <summary>Drives PinchInputSystem with real touches: the pair is followed by touch id, not by index.</summary>
public class PinchFingerTrackingTests : PointerActionsFixture
{
    private PinchInputSystem _system;
    private PinchInputConfig _config;
    private readonly List<string> _log = new();

    public override void Setup()
    {
        base.Setup();
        InputSystem.AddDevice<Touchscreen>();

        _config = Own(ScriptableObject.CreateInstance<PinchInputConfig>());
        _system = Create<PinchInputSystem, PinchInputConfig>(_config);

        _log.Clear();
        _system.PinchStarted += () => _log.Add("start");
        _system.PinchEnded   += () => _log.Add("end");
        _system.PinchedIn    += () => _log.Add("in");
        _system.PinchedOut   += () => _log.Add("out");
    }

    private IEnumerator ThreeFingers()
    {
        BeginTouch(1, new Vector2(100, 100), time: 1);
        BeginTouch(2, new Vector2(200, 100), time: 2);
        yield return null;
        BeginTouch(3, new Vector2(900, 100), time: 3);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Extra_Finger_Is_Ignored_While_Pinching()
    {
        yield return ThreeFingers();
        MoveTouch(3, new Vector2(500, 600), time: 4);
        yield return null;

        CollectionAssert.AreEqual(new[] { "start" }, _log);
        Assert.AreEqual(100f, _system.Distance, 0.001f);
    }

    [UnityTest]
    public IEnumerator Tracked_Finger_Lifts_Restarts_The_Pinch_Without_A_Jump()
    {
        yield return ThreeFingers();
        EndTouch(1, new Vector2(100, 100), time: 4);
        yield return null;
        yield return null;

        CollectionAssert.AreEqual(new[] { "start", "end", "start" }, _log);
        Assert.AreEqual(700f, _system.StartDistance, 0.001f);
        Assert.AreEqual(1f, _system.Scale, 0.001f);
    }

    [UnityTest]
    public IEnumerator Without_Lock_A_Third_Finger_Cancels_The_Pinch()
    {
        _config.lockToFirstTwoFingers = false;

        yield return ThreeFingers();

        CollectionAssert.AreEqual(new[] { "start", "end" }, _log);
        Assert.IsFalse(_system.IsPinching);
    }

    [UnityTest]
    public IEnumerator Disabling_Mid_Pinch_Ends_It_Once()
    {
        BeginTouch(1, new Vector2(100, 100), time: 1);
        BeginTouch(2, new Vector2(200, 100), time: 2);
        yield return null;

        _system.enabled = false;
        yield return null;

        CollectionAssert.AreEqual(new[] { "start", "end" }, _log);
        Assert.IsFalse(_system.IsPinching);
    }
}
