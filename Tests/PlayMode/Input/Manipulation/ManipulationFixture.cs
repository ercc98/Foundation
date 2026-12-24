using System.Collections;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Input.Manipulation;

/// <summary>A camera looking down +z at the origin, and a fresh gesture hub per test.</summary>
public abstract class ManipulationFixture : GestureFixture
{
    protected Camera Cam;

    public override void Setup()
    {
        base.Setup();

        Cam = Own(new GameObject("Camera_Test")).AddComponent<Camera>();
        Cam.transform.position = new Vector3(0f, 0f, -10f);
        Cam.orthographic       = true;
        Cam.orthographicSize   = 5f;
    }

    public override void TearDown()
    {
        if (GestureHub.Instance != null)
            Object.DestroyImmediate(GestureHub.Instance.gameObject);

        base.TearDown();
    }

    protected TouchTransform Cube(Vector3 position, float size = 1f)
    {
        var cube = Own(GameObject.CreatePrimitive(PrimitiveType.Cube));
        cube.transform.position   = position;
        cube.transform.localScale = Vector3.one * size;

        var touch = cube.AddComponent<TouchTransform>();
        Set(touch, "targetCamera", Cam);
        PinDpi(cube);
        PinHub();
        return touch;
    }

    protected static void PinHub()
    {
        if (GestureHub.Instance != null) PinDpi(GestureHub.Instance.gameObject);
    }

    protected Vector2 ScreenOf(Vector3 world) => Cam.WorldToScreenPoint(world);

    protected static void Set(object target, string field, object value)
    {
        var info = target.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.IsNotNull(info, field);
        info.SetValue(target, value);
    }
}
