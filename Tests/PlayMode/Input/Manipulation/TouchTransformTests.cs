using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using ErccDev.Foundation.Input.Manipulation;
using ErccDev.Foundation.Input.Pan;
using Is = UnityEngine.TestTools.Constraints.Is;

public class TouchTransformTests : ManipulationFixture
{
    [TestCase(true)]
    [TestCase(false)]
    public void Drag_Moves_The_Object_By_The_World_Distance_Of_The_Finger(bool orthographic)
    {
        Cam.orthographic = orthographic;
        var cube = Cube(Vector3.zero);
        var from = ScreenOf(Vector3.zero);

        Drag(from, ScreenOf(new Vector3(2f, 1f, 0f)));

        Assert.Less(Vector3.Distance(new Vector3(2f, 1f, 0f), cube.transform.position), 0.01f, cube.transform.position.ToString());
    }

    [Test]
    public void Grab_And_Release_Are_Reported()
    {
        var cube = Cube(Vector3.zero);
        int grabbed = 0, released = 0;
        cube.onGrabbed.AddListener(() => grabbed++);
        cube.onReleased.AddListener(() => released++);

        BeginTouch(1, ScreenOf(Vector3.zero));
        Assert.IsTrue(cube.IsGrabbed);
        EndTouch(1, ScreenOf(Vector3.zero));

        Assert.IsFalse(cube.IsGrabbed);
        Assert.AreEqual(1, grabbed);
        Assert.AreEqual(1, released);
    }

    [Test]
    public void The_Nearest_Of_Two_Overlapping_Objects_Wins()
    {
        var far  = Cube(new Vector3(0f, 0f, 3f));
        var near = Cube(new Vector3(0f, 0f, 0f));

        Drag(ScreenOf(Vector3.zero), ScreenOf(new Vector3(3f, 0f, 0f)));

        Assert.AreEqual(3f, near.transform.position.x, 0.01f);
        Assert.AreEqual(0f, far.transform.position.x);
    }

    [Test]
    public void At_The_Same_Depth_The_One_Drawn_On_Top_Wins()
    {
        var under = Cube(Vector3.zero);
        var over  = Cube(Vector3.zero);
        over.GetComponent<Renderer>().sortingOrder = 1;

        Drag(ScreenOf(Vector3.zero), ScreenOf(new Vector3(3f, 0f, 0f)));

        Assert.AreEqual(3f, over.transform.position.x, 0.01f);
        Assert.AreEqual(0f, under.transform.position.x);
    }

    [Test]
    public void A_Small_Object_Is_Grabbed_Inside_The_Minimum_Touch_Size()
    {
        var cube = Cube(Vector3.zero, 0.01f);

        BeginTouch(1, ScreenOf(Vector3.zero) + new Vector2(20f, 0f));   // inside 48 px

        Assert.IsTrue(cube.IsGrabbed);
        EndTouch(1, ScreenOf(Vector3.zero));
    }

    [Test]
    public void A_Press_Outside_Grabs_Nothing()
    {
        var cube = Cube(Vector3.zero);

        Drag(ScreenOf(new Vector3(3f, 3f, 0f)), ScreenOf(new Vector3(4f, 3f, 0f)));

        Assert.AreEqual(Vector3.zero, cube.transform.position);
    }

    [UnityTest]
    public IEnumerator Pinch_Scales_And_Clamps()
    {
        var cube = Cube(Vector3.zero);
        var centre = ScreenOf(Vector3.zero);

        BeginTouch(1, centre + new Vector2(-10f, 0f));
        BeginTouch(2, centre + new Vector2(10f, 0f));
        yield return null;
        MoveTouch(1, centre + new Vector2(-20f, 0f));
        MoveTouch(2, centre + new Vector2(20f, 0f));
        yield return null;
        yield return null;

        Assert.AreEqual(2f, cube.transform.localScale.x, 0.01f);

        MoveTouch(1, centre + new Vector2(-100f, 0f));
        MoveTouch(2, centre + new Vector2(100f, 0f));
        yield return null;
        yield return null;

        Assert.AreEqual(3f, cube.transform.localScale.x, 0.01f);   // maxScale

        MoveTouch(1, centre + new Vector2(-1f, 0f));
        MoveTouch(2, centre + new Vector2(1f, 0f));
        yield return null;
        yield return null;

        Assert.AreEqual(0.5f, cube.transform.localScale.x, 0.01f);   // minScale
    }

    [UnityTest]
    public IEnumerator Twist_Rotates_Around_The_Camera_Axis()
    {
        var cube = Cube(Vector3.zero);
        var centre = ScreenOf(Vector3.zero);

        BeginTouch(1, centre + new Vector2(-30f, 0f));
        BeginTouch(2, centre + new Vector2(30f, 0f));
        yield return null;
        MoveTouch(1, centre + new Vector2(0f, -30f));
        MoveTouch(2, centre + new Vector2(0f, 30f));
        yield return null;
        yield return null;

        Assert.Less(Vector3.Distance(Vector3.up, cube.transform.right), 0.01f, cube.transform.right.ToString());
    }

    [UnityTest]
    public IEnumerator The_Midpoint_Moves_The_Object_While_Pinching()
    {
        var cube = Cube(Vector3.zero);
        var centre = ScreenOf(Vector3.zero);
        var shift  = ScreenOf(new Vector3(1f, 0f, 0f)) - centre;

        BeginTouch(1, centre + new Vector2(-20f, 0f));
        BeginTouch(2, centre + new Vector2(20f, 0f));
        yield return null;
        yield return null;
        MoveTouch(1, centre + new Vector2(-20f, 0f) + shift);
        MoveTouch(2, centre + new Vector2(20f, 0f) + shift);
        yield return null;
        yield return null;

        Assert.AreEqual(1f, cube.transform.position.x, 0.01f);
    }

    [Test]
    public void A_System_On_The_Same_Object_Is_Used_Instead_Of_The_Hub()
    {
        var go = Own(GameObject.CreatePrimitive(PrimitiveType.Cube));
        go.AddComponent<PanInputSystem>();
        var touch = go.AddComponent<TouchTransform>();
        Set(touch, "targetCamera", Cam);
        PinDpi(go);
        PinHub();

        Assert.IsTrue(GestureHub.Instance == null || !GestureHub.Instance.HasPan);

        Drag(ScreenOf(Vector3.zero), ScreenOf(new Vector3(2f, 0f, 0f)));

        Assert.AreEqual(2f, go.transform.position.x, 0.01f);
    }

    [Test]
    public void An_Object_Destroyed_While_Grabbed_Does_Not_Throw()
    {
        var cube = Cube(Vector3.zero);
        BeginTouch(1, ScreenOf(Vector3.zero));

        Object.DestroyImmediate(cube.gameObject);

        Assert.DoesNotThrow(() =>
        {
            MoveTouch(1, new Vector2(10f, 10f));
            EndTouch(1, new Vector2(10f, 10f));
        });
    }

    [UnityTest]
    public IEnumerator Ticking_Does_Not_Allocate()
    {
        var cube = Cube(Vector3.zero);
        var centre = ScreenOf(Vector3.zero);
        BeginTouch(1, centre + new Vector2(-10f, 0f));
        BeginTouch(2, centre + new Vector2(10f, 0f));
        yield return null;
        yield return null;
        Assert.IsTrue(cube.IsGrabbed);
        cube.Tick();   // warm up

        Assert.That(cube.Tick, Is.Not.AllocatingGCMemory());
    }
}
