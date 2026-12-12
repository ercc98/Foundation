using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using ErccDev.Foundation.Input.Touch;

public class SteeringTouchDisableTests : PointerActionsFixture
{
    [Test]
    public void Disabling_Mid_Touch_Recenters_And_Ends_The_Touch_Once()
    {
        InputSystem.AddDevice<Touchscreen>();
        var config = Own(ScriptableObject.CreateInstance<SteeringTouchInputConfig>());
        config.pointerPress    = PressRef;
        config.pointerPosition = PositionRef;
        var system = Create<SteeringTouchInputSystem, SteeringTouchInputConfig>(config);
        var log = new List<string>();
        system.ReturnedToCenterX += () => log.Add("centerX");
        system.ReturnedToCenterY += () => log.Add("centerY");
        system.EndTouch          += () => log.Add("end");

        BeginTouch(1, new Vector2(Screen.width, Screen.height * 0.5f));
        Assert.IsTrue(system.IsRightSide);

        system.enabled = false;
        EndTouch(1, new Vector2(Screen.width, Screen.height * 0.5f));

        Assert.IsFalse(system.IsTouching);
        Assert.AreEqual(0f, system.SteeringX);
        CollectionAssert.AreEqual(new[] { "centerX", "end" }, log);
    }
}
