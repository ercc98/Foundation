using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Input.Joystick;

public class JoystickShapingTests
{
    private static void AssertNear(Vector2 expected, Vector2 actual) => Assert.Less(Vector2.Distance(expected, actual), 1e-3f, $"Expected {expected}, got {actual}");

    private static Vector2 Value(Vector2 offset, JoystickAxes axes = JoystickAxes.Both, bool snap = false)
        => JoystickShaping.Value(JoystickShaping.Handle(JoystickShaping.OnAxes(offset, axes), 100f), 0.1f, snap);

    [Test]
    public void Half_Radius_Is_Rescaled_By_The_Dead_Zone() => AssertNear(new Vector2(0.4f / 0.9f, 0f), Value(new Vector2(50f, 0f)));

    [Test]
    public void Inside_The_Dead_Zone_Is_Zero() => Assert.AreEqual(Vector2.zero, Value(new Vector2(9f, 0f)));

    [Test]
    public void Beyond_The_Radius_Is_Clamped_To_One()
    {
        AssertNear(Vector2.up, Value(new Vector2(0f, 500f)));
        Assert.AreEqual(1f, Value(new Vector2(300f, 400f)).magnitude, 1e-3f);
    }

    [Test]
    public void Axes_Drop_The_Other_Axis()
    {
        Assert.AreEqual(0f, Value(new Vector2(60f, 90f), JoystickAxes.Horizontal).y);
        Assert.AreEqual(0f, Value(new Vector2(60f, 90f), JoystickAxes.Vertical).x);
    }

    [TestCase(10f, 0f)]
    [TestCase(30f, 45f)]
    [TestCase(100f, 90f)]
    [TestCase(170f, 180f)]
    [TestCase(-170f, 180f)]
    [TestCase(-130f, -135f)]
    [TestCase(-80f, -90f)]
    [TestCase(-40f, -45f)]
    public void Snaps_To_Eight_Directions_And_Keeps_The_Magnitude(float angle, float snapped)
    {
        Vector2 Direction(float degrees) => new(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

        AssertNear(Direction(snapped) * (0.4f / 0.9f), Value(Direction(angle) * 50f, snap: true));
    }
}
