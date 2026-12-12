using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using ErccDev.Foundation.Core.Input;

/// <summary>
/// Base for tests that drive the pointer modules through real devices: a Press action declared before
/// Position, so its callback runs first for a shared event, both bound to touchscreen and mouse.
/// </summary>
public abstract class PointerActionsFixture : InputTestFixture
{
    private readonly List<Object> _owned = new();

    protected InputActionAsset Actions;
    protected InputActionReference PressRef;
    protected InputActionReference PositionRef;

    public override void Setup()
    {
        base.Setup();

        Actions = Own(ScriptableObject.CreateInstance<InputActionAsset>());
        var map = Actions.AddActionMap("Pointer");

        var press = map.AddAction("Press", InputActionType.Button, "<Touchscreen>/primaryTouch/press");
        press.AddBinding("<Mouse>/leftButton");

        var position = map.AddAction("Position", InputActionType.Value, "<Touchscreen>/primaryTouch/position");
        position.AddBinding("<Mouse>/position");

        PressRef    = Own(InputActionReference.Create(press));
        PositionRef = Own(InputActionReference.Create(position));
    }

    public override void TearDown()
    {
        for (int i = _owned.Count - 1; i >= 0; i--)
            if (_owned[i] != null) Object.DestroyImmediate(_owned[i]);
        _owned.Clear();

        base.TearDown();
    }

    protected T Own<T>(T obj) where T : Object
    {
        _owned.Add(obj);
        return obj;
    }

    protected TSystem Create<TSystem, TConfig>(TConfig config)
        where TSystem : InputModule<TConfig> where TConfig : ScriptableObject
    {
        var system = Own(new GameObject(typeof(TSystem).Name + "_Test")).AddComponent<TSystem>();
        PinDpiScale(system);
        system.Config = config;
        return system;
    }

    // Pixel thresholds must not depend on the screen of the test machine.
    public static void PinDpiScale(object module, float value = 1f)
    {
        for (var t = module.GetType(); t != null; t = t.BaseType)
        {
            var field = t.GetField("<DpiScale>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) continue;

            field.SetValue(module, value);
            return;
        }
    }
}
