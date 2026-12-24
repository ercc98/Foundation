using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Core.Tutorial.UGUI;

/// <summary>The bubble goes to the side with more room and stays inside the safe area.</summary>
public class TutorialLayoutTests
{
    // A portrait phone with a notch and a home indicator.
    private static readonly Rect    Safe = new(0f, 100f, 1080f, 2100f);
    private static readonly Vector2 Size = new(900f, 260f);

    private static Rect Bubble(Rect? target)
    {
        var center = TutorialLayout.PlaceBubble(target, Size, Safe, 40f);
        return new Rect(center - Size * 0.5f, Size);
    }

    private static void AssertInside(Rect rect)
    {
        Assert.GreaterOrEqual(rect.xMin, Safe.xMin, "left");
        Assert.GreaterOrEqual(rect.yMin, Safe.yMin, "bottom");
        Assert.LessOrEqual(rect.xMax, Safe.xMax, "right");
        Assert.LessOrEqual(rect.yMax, Safe.yMax, "top");
    }

    [TestCase(0f, 0f)]
    [TestCase(980f, 0f)]
    [TestCase(0f, 2340f)]
    [TestCase(980f, 2340f)]
    public void The_Bubble_Stays_Inside_The_Safe_Area_For_Targets_In_The_Corners(float x, float y)
        => AssertInside(Bubble(new Rect(x, y, 100f, 60f)));

    [Test]
    public void A_Low_Target_Gets_The_Bubble_Above()
    {
        var target = new Rect(500f, 300f, 100f, 100f);
        Assert.AreEqual(target.yMax + 40f, Bubble(target).yMin, 0.01f);
    }

    [Test]
    public void A_High_Target_Gets_The_Bubble_Below()
    {
        var target = new Rect(500f, 1900f, 100f, 100f);
        Assert.AreEqual(target.yMin - 40f, Bubble(target).yMax, 0.01f);
    }

    [Test]
    public void Without_A_Target_The_Bubble_Sits_In_The_Upper_Part()
    {
        var bubble = Bubble(null);

        AssertInside(bubble);
        Assert.Greater(bubble.center.y, Safe.center.y);
    }

    [Test]
    public void Clamp_Keeps_A_Rect_That_Is_Too_Large_At_The_Lower_Left()
        => Assert.AreEqual(new Vector2(0f, 100f), TutorialLayout.Clamp(new Rect(50f, 500f, 2000f, 3000f), Safe).min);
}
