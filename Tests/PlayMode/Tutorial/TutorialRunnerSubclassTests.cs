using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Tutorial;

/// <summary>Subclasses written against 2.2 (replaced virtuals) and game code that fails while a step ends.</summary>
public class TutorialRunnerSubclassTests : TutorialFixture
{
    private T CreateSubclass<T>() where T : TutorialTestRunner
    {
        var r = Track(new GameObject("subclass")).AddComponent<T>();
        r.Setup(new List<TutorialStep>(Steps), UI);
        return r;
    }

    // ---------- Replaced virtuals ----------

    private class OwnStartStep : TutorialTestRunner
    {
        protected override void StartStep()
        {
            currentStep = steps[currentIndex];
            currentStep.Initialize(Context);
        }
    }

    private class OwnStartTutorial : TutorialTestRunner
    {
        public override void StartTutorial() { currentIndex = 0; StartStep(); }
    }

    private class Looping : TutorialTestRunner
    {
        protected override void EndTutorial() { currentIndex = 0; StartStep(); }
    }

    private class EndsEarly : TutorialTestRunner
    {
        public void EndNow() => EndTutorial();
    }

    [Test]
    public void A_Subclass_That_Replaces_StartStep_Still_Runs_On_The_Step()
    {
        var r = CreateSubclass<OwnStartStep>();
        r.StartTutorial();

        Conds[0].Done = true;
        r.Tick();

        Assert.AreSame(Steps[1], r.CurrentStep);
        Assert.AreEqual(1, Conds[0].CleanupCalls);
    }

    [Test]
    public void A_Subclass_That_Replaces_StartTutorial_Can_Replay_After_A_Skip()
    {
        var r = CreateSubclass<OwnStartTutorial>();
        r.StartTutorial();
        r.SkipTutorial();

        r.StartTutorial();
        Complete(r);
        Assert.AreSame(Steps[1], r.CurrentStep, "The earlier skip must not end the new run.");

        Complete(r);
        Complete(r);
        Assert.AreEqual(TutorialEndReason.Completed, r.LastEndReason);
    }

    [Test]
    public void A_Subclass_That_Loops_In_EndTutorial_Keeps_Going_After_A_Skip()
    {
        var r = CreateSubclass<Looping>();
        r.StartTutorial();
        r.SkipTutorial();
        Assert.AreSame(Steps[0], r.CurrentStep);

        Complete(r);

        Assert.AreSame(Steps[1], r.CurrentStep);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void EndTutorial_Called_From_A_Step_Event_Ends_Once(bool skip)
    {
        var r = CreateSubclass<EndsEarly>();
        int ended = 0;
        r.OnTutorialEnded += () => ended++;
        r.StepCompleted   += _ => r.EndNow();
        r.StepSkipped     += _ => r.EndNow();
        r.StartTutorial();

        if (skip) r.SkipTutorial();
        else      Complete(r);

        Assert.IsFalse(r.IsRunning);
        Assert.AreEqual(1, ended);
    }

    // ---------- Failing UI or condition ----------

    private class FailingUI : MonoBehaviour, ITutorialStepUI
    {
        public void Show(TutorialStep step) { }
        public void Hide() => throw new InvalidOperationException("hide failed");
    }

    private class FailingCondition : FakeCondition
    {
        public override void Cleanup() => throw new InvalidOperationException("cleanup failed");
    }

    [TestCase(false)]
    [TestCase(true)]
    public void A_UI_Or_Condition_That_Throws_While_A_Step_Ends_Does_Not_Block_The_Tutorial(bool clone)
    {
        Steps[0].condition = Make<FailingCondition>();
        var r = CreateRunner();
        r.Setup(new List<TutorialStep>(Steps), Track(new GameObject("failing")).AddComponent<FailingUI>());
        r.Setup(clone: clone);
        r.StartTutorial();

        LogAssert.Expect(LogType.Exception, new Regex("cleanup failed"));
        LogAssert.Expect(LogType.Exception, new Regex("hide failed"));
        Complete(r);
        Assert.AreSame(Steps[1], r.CurrentStep);

        LogAssert.Expect(LogType.Exception, new Regex("hide failed"));
        r.SkipTutorial();
        Assert.IsFalse(r.IsRunning);
    }
}
