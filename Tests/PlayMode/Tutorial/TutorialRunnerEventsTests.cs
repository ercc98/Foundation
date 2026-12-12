using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Events;
using ErccDev.Foundation.Core.Tutorial;

/// <summary>ITutorialEvents, the end reason and their EventBus mirror.</summary>
public class TutorialRunnerEventsTests : TutorialFixture
{
    // Shares the UI's log, so the order against Show and Hide is visible.
    private TutorialTestRunner CreateLogged(bool gated = false)
    {
        var r = CreateRunner();
        r.Setup(null, gated: gated);
        r.Started         += () => UI.Log.Add("started");
        r.StepStarted     += s  => UI.Log.Add("stepStarted:" + s.stepId);
        r.StepCompleted   += s  => UI.Log.Add("completed:" + s.stepId);
        r.StepSkipped     += s  => UI.Log.Add("skipped:" + s.stepId);
        r.Ended           += e  => UI.Log.Add("ended:" + e);
        r.OnTutorialEnded += () => UI.Log.Add("onTutorialEnded");
        return r;
    }

    // ---------- Order ----------

    [Test]
    public void Started_Fires_Before_The_First_StepStarted()
    {
        var r = CreateLogged();

        r.StartTutorial();

        CollectionAssert.AreEqual(new[] { "started", "show:s0", "stepStarted:s0" }, UI.Log);
    }

    [Test]
    public void Gated_Started_Fires_With_No_Step()
    {
        var r = CreateLogged(gated: true);

        r.StartTutorial();

        CollectionAssert.AreEqual(new[] { "started" }, UI.Log);
        Assert.IsNull(r.CurrentStep);
    }

    [Test]
    public void Completing_A_Step_Raises_StepCompleted_After_Hide_And_Before_The_Next_StepStarted()
    {
        var r = CreateLogged();
        r.StartTutorial();
        UI.Log.Clear();

        Complete(r);

        CollectionAssert.AreEqual(new[] { "hide", "completed:s0", "show:s1", "stepStarted:s1" }, UI.Log);
    }

    [Test]
    public void NextStep_Raises_Csharp_StepSkipped_And_Not_StepCompleted()
    {
        var r = CreateLogged();
        r.StartTutorial();

        r.NextStep();

        CollectionAssert.Contains(UI.Log, "skipped:s0");
        CollectionAssert.DoesNotContain(UI.Log, "completed:s0");
    }

    [Test]
    public void Ended_Fires_Before_OnTutorialEnded()
    {
        var r = CreateLogged();
        r.StartTutorial();
        UI.Log.Clear();

        r.SkipTutorial();

        CollectionAssert.AreEqual(new[] { "skipped:s0", "hide", "ended:Skipped", "onTutorialEnded" }, UI.Log);
    }

    // ---------- End reason ----------

    [Test]
    public void Finishing_Normally_Ends_Completed()
    {
        var r = CreateLogged();
        r.StartTutorial();

        for (int i = 0; i < Steps.Length; i++) Complete(r);

        Assert.AreEqual(TutorialEndReason.Completed, r.LastEndReason);
        CollectionAssert.Contains(UI.Log, "ended:Completed");
    }

    [Test]
    public void SkipTutorial_Ends_Skipped()
    {
        var r = CreateLogged();
        r.StartTutorial();

        r.SkipTutorial();

        Assert.AreEqual(TutorialEndReason.Skipped, r.LastEndReason);
    }

    [Test]
    public void Skipping_Every_Step_With_NextStep_Still_Ends_Completed()
    {
        var r = CreateLogged();
        r.StartTutorial();

        for (int i = 0; i < Steps.Length; i++) r.NextStep();

        Assert.IsFalse(r.IsRunning);
        Assert.AreEqual(TutorialEndReason.Completed, r.LastEndReason);
    }

    [Test]
    public void EndReason_Resets_On_Restart()
    {
        var r = CreateLogged();
        r.StartTutorial();
        r.SkipTutorial();

        r.StartTutorial();
        for (int i = 0; i < Steps.Length; i++) Complete(r);

        Assert.AreEqual(TutorialEndReason.Completed, r.LastEndReason);
    }

    // ---------- EventBus ----------

    [Test]
    public void EventBus_Mirrors_Started_StepStarted_StepCompleted_And_Ended_With_Payloads()
    {
        var log = new List<string>();
        void Listen(string name) => EventBus.StartListening(name, p => log.Add(name + ":" + p[FoundationEvents.PayloadId]
            + (p.TryGetValue(FoundationEvents.PayloadSkipped, out var skipped) ? ":" + skipped : "")));
        Listen(FoundationEvents.TutorialStarted);
        Listen(FoundationEvents.TutorialStepStarted);
        Listen(FoundationEvents.TutorialStepCompleted);
        Listen(FoundationEvents.TutorialEnded);

        var r = CreateRunner(key: "save_key");
        Assert.AreEqual("save_key", r.TutorialId, "Falls back to the save key.");
        r.StartTutorial();
        for (int i = 0; i < Steps.Length; i++) Complete(r);

        CollectionAssert.AreEqual(new[]
        {
            "tutorialStarted:save_key",
            "tutorialStepStarted:s0", "tutorialStepCompleted:s0",
            "tutorialStepStarted:s1", "tutorialStepCompleted:s1",
            "tutorialStepStarted:s2", "tutorialStepCompleted:s2",
            "tutorialEnded:save_key:False",
        }, log);

        log.Clear();
        var named = CreateRunner();
        named.Setup(clone: false, id: "intro");
        named.StartTutorial();
        named.SkipTutorial();

        CollectionAssert.AreEqual(new[] { "tutorialStarted:intro", "tutorialStepStarted:s0", "tutorialEnded:intro:True" }, log);
    }

    // ---------- Listeners that drive the runner ----------

    [Test]
    public void SkipTutorial_From_A_StepCompleted_Listener_Ends_Without_Starting_The_Next_Step()
    {
        var r = CreateLogged();
        r.StepCompleted += _ => r.SkipTutorial();
        r.StartTutorial();
        UI.Log.Clear();

        Complete(r);

        Assert.IsFalse(r.IsRunning);
        CollectionAssert.AreEqual(new[] { "hide", "completed:s0", "ended:Skipped", "onTutorialEnded" }, UI.Log);
    }

    [Test]
    public void NextStep_From_A_Step_Event_Does_Not_Leave_The_Step_Twice()
    {
        var r = CreateLogged();
        r.StepCompleted += _ => r.NextStep();
        r.StepSkipped   += _ => r.NextStep();
        r.StartTutorial();

        Complete(r);
        Assert.AreSame(Steps[1], r.CurrentStep);

        r.NextStep();
        Assert.AreSame(Steps[2], r.CurrentStep);
    }

    [Test]
    public void SkipTutorial_From_A_Started_Listener_Ends_Before_Any_Step()
    {
        var r = CreateLogged();
        r.Started += r.SkipTutorial;

        r.StartTutorial();

        Assert.IsFalse(r.IsRunning);
        CollectionAssert.AreEqual(new[] { "started", "ended:Skipped", "onTutorialEnded" }, UI.Log);
    }

    [Test]
    public void Gated_NextStep_From_A_Started_Listener_Starts_The_First_Step()
    {
        var r = CreateLogged(gated: true);
        r.Started += r.NextStep;

        r.StartTutorial();

        Assert.AreSame(Steps[0], r.CurrentStep);
        CollectionAssert.AreEqual(new[] { "started", "show:s0", "stepStarted:s0" }, UI.Log);
    }

    [Test]
    public void SkipTutorial_From_StepCompleted_Works_On_A_Non_Skippable_Step()
    {
        Steps[0].skippable = false;
        var r = CreateLogged();
        r.StepCompleted += _ => r.SkipTutorial();
        r.StartTutorial();

        Complete(r);

        Assert.IsFalse(r.IsRunning, "The step is done, so it no longer blocks the skip.");
        Assert.AreEqual(TutorialEndReason.Skipped, r.LastEndReason);
    }

    [Test]
    public void EventBus_Keeps_The_Order_When_A_Csharp_Listener_Drives_The_Runner()
    {
        var log = new List<string>();
        EventBus.StartListening(FoundationEvents.TutorialStarted,     _ => log.Add("started"));
        EventBus.StartListening(FoundationEvents.TutorialStepStarted, p => log.Add("step:" + p[FoundationEvents.PayloadId]));
        EventBus.StartListening(FoundationEvents.TutorialStepSkipped, p => log.Add("skipped:" + p[FoundationEvents.PayloadId]));
        EventBus.StartListening(FoundationEvents.TutorialEnded,       _ => log.Add("ended"));

        var r = CreateRunner();
        r.StepStarted += s => { if (s == Steps[0]) r.NextStep(); else r.SkipTutorial(); };
        bool restarted = false;
        r.Ended += _ => { if (!restarted) { restarted = true; r.StartTutorial(); } };
        r.StartTutorial();

        var run = new[] { "started", "step:s0", "skipped:s0", "step:s1", "skipped:s1", "ended" };
        CollectionAssert.AreEqual(run, log.GetRange(0, run.Length));
        CollectionAssert.AreEqual(run, log.GetRange(run.Length, log.Count - run.Length), "The restarted run comes after the first one ended.");
    }

    [Test]
    public void An_EventBus_Listener_That_Calls_NextStep_Does_Not_Report_The_Old_Step_As_Started()
    {
        var r = CreateLogged();
        EventBus.StartListening(FoundationEvents.TutorialStepStarted, p => { if ((string)p[FoundationEvents.PayloadId] == "s0") r.NextStep(); });

        r.StartTutorial();

        Assert.AreSame(Steps[1], r.CurrentStep);
        CollectionAssert.AreEqual(new[] { "started", "show:s0", "skipped:s0", "hide", "show:s1", "stepStarted:s1" }, UI.Log);
    }

    [Test]
    public void An_EventBus_Listener_That_Skips_The_Tutorial_On_StepStarted_Leaves_Ended_As_The_Last_Event()
    {
        var r = CreateLogged();
        EventBus.StartListening(FoundationEvents.TutorialStepStarted, _ => r.SkipTutorial());

        r.StartTutorial();

        CollectionAssert.AreEqual(new[] { "started", "show:s0", "skipped:s0", "hide", "ended:Skipped", "onTutorialEnded" }, UI.Log);
    }

    [Test]
    public void An_EventBus_Listener_That_Skips_The_Tutorial_On_Started_Does_Not_Report_It_As_Started_Afterwards()
    {
        var r = CreateLogged();
        EventBus.StartListening(FoundationEvents.TutorialStarted, _ => r.SkipTutorial());

        r.StartTutorial();

        Assert.IsFalse(r.IsRunning);
        CollectionAssert.AreEqual(new[] { "ended:Skipped", "onTutorialEnded" }, UI.Log);
    }

    private class SkippingUI : MonoBehaviour, ITutorialStepUI
    {
        public TutorialRunnerBase Runner;
        public void Show(TutorialStep step) { if (step.stepId == "s0") Runner.NextStep(); }
        public void Hide() { }
    }

    [Test]
    public void A_UI_That_Moves_On_Inside_Show_Does_Not_Report_The_Old_Step_As_Started()
    {
        var r  = CreateRunner();
        var ui = Track(new GameObject("skipping")).AddComponent<SkippingUI>();
        ui.Runner = r;
        r.Setup(new List<TutorialStep>(Steps), ui);
        var started = new List<string>();
        r.StepStarted += s => started.Add(s.stepId);

        r.StartTutorial();

        Assert.AreSame(Steps[1], r.CurrentStep);
        CollectionAssert.AreEqual(new[] { "s1" }, started);
    }

    [Test]
    public void A_Failing_Listener_Is_Logged_And_The_Tutorial_Moves_On()
    {
        var r = CreateRunner();
        r.StepCompleted += _ => throw new InvalidOperationException("boom");
        r.StartTutorial();

        LogAssert.Expect(LogType.Exception, new Regex("boom"));
        Complete(r);

        Assert.AreSame(Steps[1], r.CurrentStep);
    }
}
