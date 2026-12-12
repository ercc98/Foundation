using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Core.Tutorial;

#pragma warning disable 0618   // TutorialManagerBase / TutorialTriggerStepBase are deprecated; still covered until 2.0

public class TutorialManagerBaseTests
{
    private class FakeCondition : TutorialCondition
    {
        public bool Done;
        public int  CleanupCalls;
        public override void Initialize(ITutorialContext context) { }
        public override bool IsCompleted() => Done;
        public override void Cleanup() => CleanupCalls++;
    }

    private class FakeUI : MonoBehaviour, ITutorialStepUI
    {
        public int Shown, Hidden;
        public void Show(TutorialStep step) => Shown++;
        public void Hide() => Hidden++;
    }

    // Test seam: exposes the serialized setup and the protected pump.
    private class TestTutorialManager : TutorialManagerBase
    {
        public void Setup(List<TutorialStep> s, MonoBehaviour ui, GameObject mover)
        {
            steps = s; uiProvider = ui; tutorialMoverPrefab = mover;
            this.ui = ui as ITutorialStepUI;
        }
        public void Tick() => Update();
        public int Index => currentIndex;
    }

    private readonly List<Object> _spawned = new();
    private TestTutorialManager _mgr;
    private FakeUI _ui;
    private FakeCondition[] _conds;

    [SetUp]
    public void SetUp()
    {
        var go = new GameObject("tutorial");
        _spawned.Add(go);
        _mgr = go.AddComponent<TestTutorialManager>();
        _ui  = new GameObject("ui").AddComponent<FakeUI>();
        _spawned.Add(_ui.gameObject);

        _conds = new[] { Make<FakeCondition>(), Make<FakeCondition>() };
        var steps = new List<TutorialStep>();
        foreach (var c in _conds)
        {
            var step = Make<TutorialStep>();
            step.condition = c;
            steps.Add(step);
        }
        _mgr.Setup(steps, _ui, new GameObject("mover"));
    }

    private T Make<T>() where T : ScriptableObject
    {
        var o = ScriptableObject.CreateInstance<T>();
        _spawned.Add(o);
        return o;
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var o in _spawned) if (o) Object.DestroyImmediate(o);
        _spawned.Clear();
    }

    [Test]
    public void NextStep_Past_The_Last_Step_Does_Not_Throw()
    {
        _mgr.StartTutorial();
        _mgr.NextStep();
        _conds[0].Done = true; _mgr.Tick();
        _mgr.NextStep();
        _conds[1].Done = true; _mgr.Tick();   // last step completes → tutorial ends

        Assert.DoesNotThrow(() => _mgr.NextStep());
        Assert.IsFalse(_mgr.IsRunning);
    }

    [Test]
    public void Missing_Ui_And_Mover_Do_Not_Throw()
    {
        _mgr.Setup(new List<TutorialStep> { MakeStep() }, null, null);

        Assert.DoesNotThrow(() =>
        {
            _mgr.StartTutorial();
            _mgr.NextStep();
            _mgr.SkipTutorial();
        });
    }

    private TutorialStep MakeStep()
    {
        var s = Make<TutorialStep>();
        s.condition = Make<FakeCondition>();
        return s;
    }

    [Test]
    public void NextStep_Cleans_Up_An_Uncompleted_Step_And_Advances()
    {
        _mgr.StartTutorial();
        _mgr.NextStep();                 // step 0 running, not completed

        _mgr.NextStep();                 // skip to step 1

        Assert.AreEqual(1, _conds[0].CleanupCalls, "Uncompleted step must be cleaned up before the next one starts.");
        Assert.AreEqual(1, _mgr.Index);
        Assert.IsTrue(_mgr.IsRunning);
    }

    [Test]
    public void Completed_Step_Is_Cleaned_Up_Exactly_Once()
    {
        _mgr.StartTutorial();
        _mgr.NextStep();
        _conds[0].Done = true; _mgr.Tick();

        _mgr.NextStep();

        Assert.AreEqual(1, _conds[0].CleanupCalls);
    }
}
#pragma warning restore 0618
