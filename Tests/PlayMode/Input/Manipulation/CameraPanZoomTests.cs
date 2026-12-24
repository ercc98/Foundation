using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using ErccDev.Foundation.Input.Manipulation;
using Is = UnityEngine.TestTools.Constraints.Is;

public class CameraPanZoomTests : ManipulationFixture
{
    private CameraPanZoom Rig(bool orthographic = true)
    {
        Cam.orthographic = orthographic;
        var rig = Cam.gameObject.AddComponent<CameraPanZoom>();
        PinHub();
        return rig;
    }

    private Vector3 PlanePoint(Vector2 screen)
    {
        var ray = Cam.ScreenPointToRay(screen);
        new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out float distance);
        return ray.GetPoint(distance);
    }

    private static Vector2 Middle => new(UnityEngine.Screen.width * 0.5f, UnityEngine.Screen.height * 0.5f);

    [TestCase(true)]
    [TestCase(false)]
    public void The_Plane_Point_Stays_Under_The_Finger(bool orthographic)
    {
        Rig(orthographic);
        var from = Middle;
        var to   = Middle + new Vector2(80f, 40f);
        var grabbed = PlanePoint(from);

        Drag(from, to);

        Assert.Less(Vector3.Distance(grabbed, PlanePoint(to)), 0.01f);
        Assert.AreEqual(-10f, Cam.transform.position.z, 0.001f);
    }

    [Test]
    public void A_Pan_That_Starts_On_An_Object_Does_Not_Move_The_Camera()
    {
        var cube = Cube(Vector3.zero);
        Rig();
        var from = ScreenOf(Vector3.zero);

        Drag(from, from + new Vector2(100f, 0f));

        Assert.AreEqual(new Vector3(0f, 0f, -10f), Cam.transform.position);
        Assert.Greater(cube.transform.position.x, 0f);
    }

    [UnityTest]
    public IEnumerator Zoom_Clamps_And_Holds_The_Midpoint([Values(true, false)] bool orthographic)
    {
        var rig = Rig(orthographic);
        Cam.fieldOfView = 60f;
        Set(rig, "minZoom", orthographic ? 4f : 40f);
        Set(rig, "maxZoom", orthographic ? 8f : 90f);
        var centre  = Middle + new Vector2(60f, 30f);
        var grabbed = PlanePoint(centre);

        BeginTouch(1, centre + new Vector2(-10f, 0f));
        BeginTouch(2, centre + new Vector2(10f, 0f));
        yield return null;
        yield return null;
        MoveTouch(1, centre + new Vector2(-100f, 0f));
        MoveTouch(2, centre + new Vector2(100f, 0f));
        yield return null;
        yield return null;

        Assert.AreEqual(orthographic ? 4f : 40f, orthographic ? Cam.orthographicSize : Cam.fieldOfView, 0.001f);
        Assert.Less(Vector3.Distance(grabbed, PlanePoint(centre)), 0.01f);

        MoveTouch(1, centre + new Vector2(-1f, 0f));
        MoveTouch(2, centre + new Vector2(1f, 0f));
        yield return null;
        yield return null;

        Assert.AreEqual(orthographic ? 8f : 90f, orthographic ? Cam.orthographicSize : Cam.fieldOfView, 0.001f);
    }

    [UnityTest]
    public IEnumerator Default_Limits_Do_Not_Snap_A_Perspective_Camera()
    {
        Rig(orthographic: false);   // field of view 60, above the default maximum of 12

        BeginTouch(1, Middle + new Vector2(-50f, 0f));
        BeginTouch(2, Middle + new Vector2(50f, 0f));
        yield return null;
        yield return null;
        MoveTouch(1, Middle + new Vector2(-100f, 0f));
        MoveTouch(2, Middle + new Vector2(100f, 0f));
        yield return null;
        yield return null;

        Assert.AreEqual(30f, Cam.fieldOfView, 0.5f);

        MoveTouch(1, Middle + new Vector2(-50f, 0f));
        MoveTouch(2, Middle + new Vector2(50f, 0f));
        yield return null;
        yield return null;

        Assert.AreEqual(60f, Cam.fieldOfView, 0.5f);   // and it can zoom back out
    }

    [Test]
    public void Bounds_Hold_The_Camera()
    {
        var rig = Rig();
        Set(rig, "useBounds", true);
        Set(rig, "bounds", new Bounds(Vector3.zero, new Vector3(2f, 2f, 0f)));

        Drag(Middle, Middle - new Vector2(UnityEngine.Screen.width * 0.45f, 0f));

        Assert.AreEqual(1f, Cam.transform.position.x, 0.001f);
        Assert.AreEqual(-10f, Cam.transform.position.z, 0.001f);
    }

    [Test]
    public void A_Target_Other_Than_The_Camera_Is_Moved()
    {
        var target = Own(new GameObject("Target")).transform;
        var rig = Rig();
        rig.enabled = false;
        Set(rig, "target", target);
        rig.enabled = true;

        Drag(Middle, Middle + new Vector2(100f, 0f));

        Assert.Less(target.position.x, 0f);
        Assert.AreEqual(0f, Cam.transform.position.x);
    }

    [Test]
    public void Pan_Off_Does_Not_Move()
    {
        var rig = Rig();
        Set(rig, "pan", false);

        Drag(Middle, Middle + new Vector2(100f, 0f));

        Assert.AreEqual(0f, Cam.transform.position.x);
    }

    [UnityTest]
    public IEnumerator Ticking_Does_Not_Allocate()
    {
        var rig = Rig();
        BeginTouch(1, Middle + new Vector2(-10f, 0f));
        BeginTouch(2, Middle + new Vector2(10f, 0f));
        yield return null;
        yield return null;
        rig.Tick();   // warm up

        Assert.That(rig.Tick, Is.Not.AllocatingGCMemory());
    }
}
