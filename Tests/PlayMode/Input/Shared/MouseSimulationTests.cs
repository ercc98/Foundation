using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using ErccDev.Foundation.Input.Pinch;
using ErccDev.Foundation.Input.Shared;
using ErccDev.Foundation.Input.Twist;
using ErccDev.Foundation.Input.UI;

/// <summary>Modifier + left button drives two mirrored fingers around the point where the button went down.</summary>
public class MouseSimulationTests : PointerActionsFixture
{
    private Mouse _mouse;
    private Keyboard _keyboard;
    private PinchInputSystem _pinch;
    private PinchInputConfig _pinchConfig;
    private TwistInputSystem _twist;

    public override void Setup()
    {
        base.Setup();
        _mouse    = InputSystem.AddDevice<Mouse>();
        _keyboard = InputSystem.AddDevice<Keyboard>();

        _pinchConfig = Own(ScriptableObject.CreateInstance<PinchInputConfig>());
        _pinchConfig.mouseSimulation = MouseSimulationMode.Always;
        _pinch = Create<PinchInputSystem, PinchInputConfig>(_pinchConfig);

        var twistConfig = Own(ScriptableObject.CreateInstance<TwistInputConfig>());
        twistConfig.mouseSimulation = MouseSimulationMode.Always;
        _twist = Create<TwistInputSystem, TwistInputConfig>(twistConfig);
    }

    private IEnumerator MouseAt(float x, float y)
    {
        Move(_mouse.position, new Vector2(x, y));
        yield return null;
    }

    private IEnumerator PressAt(float x, float y)
    {
        Move(_mouse.position, new Vector2(x, y));
        Press(_keyboard.leftAltKey);
        Press(_mouse.leftButton);
        yield return null;
    }

    [Test]
    public void Default_Is_EditorOnly_With_Left_Alt()
    {
        var config = Own(ScriptableObject.CreateInstance<PinchInputConfig>());
        Assert.AreEqual(MouseSimulationMode.EditorOnly, config.mouseSimulation);
        Assert.AreEqual(Key.LeftAlt, config.simulationModifier);
    }

    [UnityTest]
    public IEnumerator Dragging_Away_From_The_Press_Point_Pinches_Out()
    {
        yield return PressAt(400, 400);
        Assert.IsFalse(_pinch.IsPinching, "Both fingers are still on the same point.");

        yield return MouseAt(500, 400);
        Assert.IsTrue(_pinch.IsPinching);
        yield return MouseAt(600, 400);
        Assert.AreEqual(2f, _pinch.Scale, 0.001f);
        Assert.AreEqual(new Vector2(400, 400), _pinch.Midpoint);

        yield return MouseAt(450, 400);
        Assert.Less(_pinch.Scale, 1f);
    }

    [UnityTest]
    public IEnumerator Circling_The_Press_Point_Twists()
    {
        yield return PressAt(400, 400);
        yield return MouseAt(500, 400);
        yield return MouseAt(400, 500);

        Assert.AreEqual(90f, _twist.Angle, 0.05f);
    }

    [UnityTest]
    public IEnumerator Releasing_The_Button_Or_The_Modifier_Ends_It()
    {
        yield return PressAt(400, 400);
        yield return MouseAt(500, 400);

        Release(_keyboard.leftAltKey);
        yield return null;
        Assert.IsFalse(_pinch.IsPinching);

        Press(_keyboard.leftAltKey);
        yield return null;
        Assert.IsTrue(_pinch.IsPinching);

        Release(_mouse.leftButton);
        yield return null;
        Assert.IsFalse(_pinch.IsPinching);
        Assert.IsFalse(_twist.IsTwisting);
    }

    [UnityTest]
    public IEnumerator Mode_Off_Does_Nothing()
    {
        _pinchConfig.mouseSimulation = MouseSimulationMode.Off;

        yield return PressAt(400, 400);
        yield return MouseAt(600, 400);

        Assert.IsFalse(_pinch.IsPinching);
    }

    [UnityTest]
    public IEnumerator Two_Real_Fingers_Replace_The_Mouse_Without_A_Jump()
    {
        InputSystem.AddDevice<Touchscreen>();
        int started = 0, moved = 0;
        _pinch.PinchStarted += () => started++;
        _pinch.PinchedOut   += () => moved++;
        yield return PressAt(400, 400);
        yield return MouseAt(500, 400);

        BeginTouch(1, new Vector2(100, 100));
        BeginTouch(2, new Vector2(900, 100));
        yield return null;

        Assert.AreEqual(2, started);
        Assert.AreEqual(0, moved);
        Assert.AreEqual(800f, _pinch.Distance, 0.001f);
    }

    [UnityTest]
    public IEnumerator Press_Over_UI_Is_Ignored()
    {
        _pinchConfig.ignorePressOverUI = true;
        PointerUIFilter.SetDefault(new EverythingIsUI());

        yield return PressAt(400, 400);
        PointerUIFilter.SetDefault(null);
        yield return MouseAt(600, 400);

        Assert.IsFalse(_pinch.IsPinching);
    }

    private class EverythingIsUI : IPointerUIFilter { public bool IsOverUI(Vector2 _) => true; }
}
