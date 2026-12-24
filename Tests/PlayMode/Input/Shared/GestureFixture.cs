using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ErccDev.Foundation.Core.Input;

/// <summary>A touchscreen and components added with nothing assigned, for tests that make real gestures.</summary>
public abstract class GestureFixture : InputTestFixture
{
    private readonly List<Object> _owned = new();

    protected Touchscreen Screen3;

    public override void Setup()
    {
        base.Setup();
        Screen3 = InputSystem.AddDevice<Touchscreen>();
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

    /// <summary>A new object with the component and every system it requires, with a pinned DPI scale.</summary>
    protected T Add<T>() where T : Component
    {
        var component = Own(new GameObject(typeof(T).Name + "_Test")).AddComponent<T>();
        PinDpi(component.gameObject);
        return component;
    }

    protected static void PinDpi(GameObject go)
    {
        foreach (var behaviour in go.GetComponents<MonoBehaviour>())
            PointerActionsFixture.PinDpiScale(behaviour);
    }

    protected void Drag(Vector2 from, Vector2 to, int touchId = 1)
    {
        BeginTouch(touchId, from);
        MoveTouch(touchId, to);
        EndTouch(touchId, to);
    }
}
