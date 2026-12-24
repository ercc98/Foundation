using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Tutorial;
using ErccDev.Foundation.Core.Tutorial.UGUI;

/// <summary>A TargetTappedCondition completes when its target is tapped: a Button's click, or a press inside its rect.</summary>
public class TargetTappedConditionTests : InputTestFixture
{
    private readonly TutorialScene _scene = new();
    private Mouse _mouse;

    public override void Setup()
    {
        base.Setup();
        _mouse = InputSystem.AddDevice<Mouse>();
    }

    public override void TearDown()
    {
        _scene.Clear();
        base.TearDown();
    }

    private UGUITestRunner Start(TutorialStep step, bool clone = false)
    {
        var runner = _scene.Runner(null, clone, step, _scene.Step("next"));
        runner.StartTutorial();
        return runner;
    }

    private bool Advanced(UGUITestRunner runner, TutorialStep from)
    {
        runner.Tick();
        return runner.CurrentStep != from;
    }

    private void PressAt(TutorialTarget target, Vector2 press, Vector2 release)
    {
        Set(_mouse.position, press);
        Press(_mouse.leftButton);
        target.Poll();
        Set(_mouse.position, release);
        Release(_mouse.leftButton);
        target.Poll();
    }

    private static Vector2 CenterOf(TutorialTarget target)
    {
        Assert.IsTrue(target.TryGetScreenRect(out var rect), "The target should be on screen.");
        return rect.center;
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Button_Click_Completes_The_Step(bool cloneConditions)   // also: Works_With_And_Without_CloneConditions
    {
        var button = _scene.UITarget("play", _scene.Canvas(), new Vector2(200f, 200f));
        var step   = _scene.Step("play");
        var runner = Start(step, cloneConditions);

        Assert.IsFalse(Advanced(runner, step));
        TutorialScene.Click(button);

        Assert.IsTrue(Advanced(runner, step));
    }

    [Test]
    public void The_Id_Of_The_Condition_Wins_Over_The_Step()
    {
        var canvas = _scene.Canvas();
        var mine   = _scene.UITarget("mine", canvas, new Vector2(200f, 200f));
        var other  = _scene.UITarget("other", canvas, new Vector2(400f, 200f));
        var condition = _scene.Make<TargetTappedCondition>();
        condition.targetId = "mine";
        var step   = _scene.Step("other", condition);
        var runner = Start(step);

        TutorialScene.Click(other);
        Assert.IsFalse(Advanced(runner, step));
        TutorialScene.Click(mine);

        Assert.IsTrue(Advanced(runner, step));
    }

    [Test]
    public void Disabled_Button_Does_Not()
    {
        var button = _scene.UITarget("play", _scene.Canvas(), new Vector2(200f, 200f));
        button.GetComponent<Button>().interactable = false;
        var step   = _scene.Step("play");
        var runner = Start(step);

        TutorialScene.Click(button);
        PressAt(button, CenterOf(button), CenterOf(button));

        Assert.IsFalse(Advanced(runner, step));
    }

    [Test]
    public void A_Click_That_Disables_The_Target_First_Still_Counts()
    {
        var go = _scene.Track(new GameObject("play", typeof(RectTransform), typeof(Button)));
        go.transform.SetParent(_scene.Canvas(), false);
        go.GetComponent<Button>().onClick.AddListener(() => go.SetActive(false));   // the game closes its panel before we hear the click
        go.SetActive(false);
        go.AddComponent<TutorialTarget>().Id = "play";
        go.SetActive(true);
        var step   = _scene.Step("play");
        var runner = Start(step);

        TutorialScene.Click(go.transform);

        Assert.IsTrue(Advanced(runner, step));
    }

    [Test]
    public void Press_And_Release_Inside_A_World_Target_Completes()
    {
        var cube   = _scene.WorldTarget("cube", _scene.WorldCamera(), Vector3.zero);
        var step   = _scene.Step("cube");
        var runner = Start(step);

        PressAt(cube, CenterOf(cube), CenterOf(cube));

        Assert.IsTrue(Advanced(runner, step));
    }

    [Test]
    public void Press_Inside_Release_Outside_Does_Not()
    {
        var cube   = _scene.WorldTarget("cube", _scene.WorldCamera(), Vector3.zero);
        var step   = _scene.Step("cube");
        var runner = Start(step);

        PressAt(cube, CenterOf(cube), Vector2.zero);
        PressAt(cube, Vector2.zero, CenterOf(cube));

        Assert.IsFalse(Advanced(runner, step));
    }

    [Test]
    public void Target_Enabled_After_The_Step_Started_Still_Works()
    {
        var step   = _scene.Step("late");
        var runner = Start(step);
        var button = _scene.UITarget("late", _scene.Canvas(), new Vector2(200f, 200f));

        Assert.IsFalse(Advanced(runner, step));
        TutorialScene.Click(button);

        Assert.IsTrue(Advanced(runner, step));
    }

    [Test]
    public void A_Step_Without_Any_Id_Warns()
    {
        var step = _scene.Step("");
        LogAssert.Expect(LogType.Warning, new Regex("no targetId"));

        Start(step);
    }

    [Test]
    public void Newest_Duplicate_Wins()
    {
        var canvas = _scene.Canvas();
        var first  = _scene.UITarget("dup", canvas, new Vector2(100f, 100f));
        var second = _scene.UITarget("dup", canvas, new Vector2(300f, 100f));

        LogAssert.Expect(LogType.Warning, new Regex("'dup'"));
        Assert.AreSame(second, TutorialTarget.Find("dup"));
        Assert.AreSame(second, TutorialTarget.Find("dup"));   // warns only once

        second.gameObject.SetActive(false);
        Assert.AreSame(first, TutorialTarget.Find("dup"));
    }

    [Test]
    public void Changed_Reports_Registered_And_Removed_Targets()
    {
        int changes = 0;
        void Count(string id) { if (id == "a") changes++; }
        TutorialTarget.Changed += Count;

        var target = _scene.UITarget("a", _scene.Canvas(), Vector2.zero);
        target.gameObject.SetActive(false);
        TutorialTarget.Changed -= Count;

        Assert.AreEqual(2, changes);
    }

    [Test]
    public void A_UI_Target_Has_Its_Rect_In_Pixels()
    {
        var target = _scene.UITarget("a", _scene.Canvas(), new Vector2(200f, 300f));
        Canvas.ForceUpdateCanvases();

        Assert.IsTrue(target.TryGetScreenRect(out var rect));
        Assert.AreEqual(new Rect(150f, 270f, 100f, 60f), rect);
    }

    [Test]
    public void A_World_Target_Follows_A_Swapped_Model()
    {
        var target = _scene.WorldTarget("cube", _scene.WorldCamera(), Vector3.zero);
        var model  = GameObject.CreatePrimitive(PrimitiveType.Cube);
        model.transform.SetParent(target.transform, false);
        Object.DestroyImmediate(target.GetComponent<MeshRenderer>());
        Assert.IsTrue(target.TryGetScreenRect(out _));

        Object.DestroyImmediate(model);
        GameObject.CreatePrimitive(PrimitiveType.Cube).transform.SetParent(target.transform, false);

        Assert.IsTrue(target.TryGetScreenRect(out _));
    }

    [Test]
    public void A_World_Target_Without_Renderers_Allocates_Nothing()
    {
        var target = _scene.Track(new GameObject("empty")).AddComponent<TutorialTarget>();
        target.WorldCamera = _scene.WorldCamera();
        target.TryGetScreenRect(out _);

        Assert.That(() => { target.TryGetScreenRect(out _); },
                    Is.Not.AllocatingGCMemory());
    }

    [Test]
    public void Target_Behind_The_Camera_Has_No_Rect()
    {
        var cube = _scene.WorldTarget("cube", _scene.WorldCamera(), new Vector3(0f, 0f, -20f));

        Assert.IsFalse(cube.TryGetScreenRect(out _));
    }

    [Test]
    public void Target_Without_Size_Has_No_Rect()
    {
        var go = _scene.Track(new GameObject("empty"));

        Assert.IsFalse(go.AddComponent<TutorialTarget>().TryGetScreenRect(out _));
    }

    [Test]
    public void Static_Reset_Empties_The_Registry()
    {
        _scene.UITarget("a", _scene.Canvas(), Vector2.zero);

        var reset = typeof(TutorialTarget).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(reset?.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>());
        reset.Invoke(null, null);

        Assert.IsNull(TutorialTarget.Find("a"));
    }
}
