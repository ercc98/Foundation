using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

public class UiCanvasScalerTests
{
    private readonly UiTestScene _scene = new();

    [TearDown] public void TearDown() => _scene.Clear();

    [TestCase(1080f, 480f, 360f)]
    [TestCase(1236f, 480f, 412f)]
    [TestCase(640f,  320f, 360f)]
    [TestCase(1536f, 320f, 768f / 1.35f)]
    [TestCase(1080f, 0f,   360f)]
    public void Short_Side_Is_Measured_In_Units(float pixels, float dpi, float units)
        => Assert.AreEqual(units, UiCanvasScaler.ShortSideUnits(pixels, dpi), .001f);

    [Test]
    public void Rotating_Keeps_The_Same_Scale()
        => Assert.AreEqual(UiCanvasScaler.Scale(new Vector2(1080f, 2400f), 420f),
                           UiCanvasScaler.Scale(new Vector2(2400f, 1080f), 420f));

    [Test]
    public void It_Scales_The_Canvas()
    {
        var canvas = _scene.Canvas().GetComponent<Canvas>();
        var scaler = canvas.gameObject.AddComponent<UiCanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.enabled = false;
        scaler.enabled = true;

        Assert.AreEqual(UiCanvasScaler.Scale(canvas.renderingDisplaySize, Screen.dpi), canvas.scaleFactor, .001f);
    }
}
