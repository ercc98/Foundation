using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.UI.UGUI;

public class UiTweenTests
{
    private class Host : MonoBehaviour { }

    private readonly UiTestScene _scene = new();
    private bool _reduced;

    [SetUp]
    public void SetUp()
    {
        _reduced = UiMotionSettings.Reduced;
        UiMotionSettings.Reduced = false;
    }

    [TearDown]
    public void TearDown()
    {
        UiMotionSettings.Reduced = _reduced;
        Time.timeScale = 1f;
        _scene.Clear();
    }

    private Host NewHost() => _scene.Node("host").AddComponent<Host>();

    private UiEntrance Piece(UiEntranceKind kind)
    {
        var rect = (RectTransform)_scene.Node("piece", _scene.Canvas(), typeof(Image)).transform;
        rect.sizeDelta        = new Vector2(100f, 50f);
        rect.anchoredPosition = new Vector2(7f, 9f);
        rect.localScale       = new Vector3(1.2f, 1.2f, 1f);
        var entrance = rect.gameObject.AddComponent<UiEntrance>();
        entrance.kind = kind;
        return entrance;
    }

    private static void AssertAuthored(UiEntrance piece)
    {
        var rect = (RectTransform)piece.transform;
        UiTestScene.AssertClose(new Vector2(7f, 9f), rect.anchoredPosition);
        UiTestScene.AssertClose(new Vector3(1.2f, 1.2f, 1f), rect.localScale);
        if (piece.TryGetComponent<CanvasGroup>(out var group)) Assert.AreEqual(1f, group.alpha);
    }

    private static bool Differs(UiEntrance piece)
    {
        var rect = (RectTransform)piece.transform;
        return rect.anchoredPosition != new Vector2(7f, 9f)
            || rect.localScale != new Vector3(1.2f, 1.2f, 1f)
            || (piece.TryGetComponent<CanvasGroup>(out var group) && group.alpha < 1f);
    }

    [UnityTest]
    public IEnumerator Finishes_With_TimeScale_Zero()
    {
        Time.timeScale = 0f;
        float value = -1f;
        bool done = false;

        UiTween.Run(NewHost(), .1f, t => value = t, () => done = true);
        Assert.AreEqual(0f, value);
        yield return UiTestScene.Wait(.4f);

        Assert.IsTrue(done);
        Assert.AreEqual(1f, value);
    }

    [Test]
    public void Reduced_Motion_Jumps_To_The_End_In_The_Same_Frame()
    {
        UiMotionSettings.Reduced = true;
        float value = 0f;
        bool done = false;

        UiTween.Run(NewHost(), 5f, t => value = t, () => done = true);

        Assert.IsTrue(done);
        Assert.AreEqual(1f, value);
    }

    [Test]
    public void Inactive_Host_Still_Completes()
    {
        var host = NewHost();
        host.gameObject.SetActive(false);
        bool done = false;

        UiTween.Run(host, 5f, _ => { }, () => done = true);

        Assert.IsTrue(done);
    }

    [Test]
    public void Reduced_Setting_Is_Saved()
    {
        UiMotionSettings.Reduced = true;
        Assert.AreEqual(1, PlayerPrefs.GetInt("ui_reduced_motion"));
        Assert.IsTrue(UiMotionSettings.Reduced);

        UiMotionSettings.Reduced = false;
        Assert.AreEqual(0, PlayerPrefs.GetInt("ui_reduced_motion"));
    }

    [TestCase(3f, 0f)]
    [TestCase(5f, 1.5f)]
    public void Back_And_EaseOut_Start_At_0_And_End_At_1(float sharpness, float overshoot)
    {
        Assert.AreEqual(0f, UiTween.EaseOut(0f, sharpness), .0001f);
        Assert.AreEqual(1f, UiTween.EaseOut(1f, sharpness), .0001f);
        Assert.AreEqual(0f, UiTween.Back(0f, overshoot), .0001f);
        Assert.AreEqual(1f, UiTween.Back(1f, overshoot), .0001f);
    }

    [UnityTest]
    public IEnumerator Each_Entrance_Ends_At_The_Authored_State()
    {
        var motion = new UiMotion { enter = .1f };
        foreach (UiEntranceKind kind in System.Enum.GetValues(typeof(UiEntranceKind)))
        {
            var piece = Piece(kind);
            piece.Play(motion);
            Assert.IsTrue(Differs(piece), kind + " is hidden from the first frame");

            yield return UiTestScene.Wait(.4f);
            AssertAuthored(piece);
        }
    }

    [UnityTest]
    public IEnumerator Order_And_Step_Delay_The_Start()
    {
        var piece = Piece(UiEntranceKind.Fade);
        piece.order = 2;
        piece.delay = .1f;

        piece.Play(new UiMotion { enter = .05f, step = .3f });
        yield return UiTestScene.Wait(.3f);
        Assert.AreEqual(0f, piece.GetComponent<CanvasGroup>().alpha, "still waiting");

        yield return UiTestScene.Wait(.8f);
        AssertAuthored(piece);
    }

    [UnityTest]
    public IEnumerator A_Zero_Length_Entrance_Waits_And_Then_Snaps()
    {
        var piece = Piece(UiEntranceKind.Fade);
        piece.delay = .4f;

        piece.Play(new UiMotion { enter = 0f });
        yield return UiTestScene.Wait(.2f);
        Assert.AreEqual(0f, piece.GetComponent<CanvasGroup>().alpha);

        yield return UiTestScene.Wait(.5f);
        AssertAuthored(piece);
    }

    [UnityTest]
    public IEnumerator Disabling_During_An_Entrance_Restores_The_Piece()
    {
        var piece = Piece(UiEntranceKind.Slam);
        piece.Play(new UiMotion { enter = 5f });
        yield return null;
        Assert.IsTrue(Differs(piece));

        piece.enabled = false;
        AssertAuthored(piece);

        piece.enabled = true;
        piece.Play(new UiMotion { enter = 5f });
        piece.gameObject.SetActive(false);
        AssertAuthored(piece);
    }
}
