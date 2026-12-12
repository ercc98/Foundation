using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Tutorial;

/// <summary>resumeFromSavedStep, ResetProgress and TutorialProgressStore.</summary>
public class TutorialResumeTests : TutorialFixture
{
    private const string Key = "tut_resume";

    private TutorialTestRunner CreateResuming(params TutorialStep[] order)
    {
        var r = CreateRunner(Key);
        if (order.Length > 0) r.Setup(new List<TutorialStep>(order), UI, key: Key);
        r.Setup(clone: false, resume: true);
        return r;
    }

    // Leaves s0 done and the save pointing at s1.
    private void PlayFirstStep()
    {
        var r = CreateResuming();
        r.StartTutorial();
        Complete(r);
        Object.DestroyImmediate(r.gameObject);
        Conds[0].Done = false;
    }

    // ---------- Resume ----------

    [Test]
    public void Resume_Off_Starts_From_The_First_Step_Even_With_A_Saved_Index()
    {
        PlayFirstStep();

        var r = CreateRunner(Key);
        r.StartTutorial();

        Assert.AreSame(Steps[0], r.CurrentStep);
    }

    [Test]
    public void Resume_Off_Does_Not_Save_The_Position()
    {
        var r = CreateRunner(Key);
        r.StartTutorial();
        Complete(r);

        Assert.IsEmpty(Save.Store);
    }

    [Test]
    public void Resume_On_Continues_From_The_Step_After_The_Last_Completed()
    {
        PlayFirstStep();

        var r = CreateResuming();
        r.StartTutorial();

        Assert.AreSame(Steps[1], r.CurrentStep);
    }

    [Test]
    public void Resume_On_Continues_After_A_Step_Skipped_With_NextStep()
    {
        var first = CreateResuming();
        first.StartTutorial();
        first.NextStep();
        first.NextStep();

        var r = CreateResuming();
        r.StartTutorial();

        Assert.AreSame(Steps[2], r.CurrentStep);
    }

    [Test]
    public void Gated_Resume_Waits_For_NextStep_And_Starts_At_The_Saved_Step()
    {
        PlayFirstStep();

        var r = CreateResuming();
        r.Setup(null, gated: true);
        r.StartTutorial();
        Assert.IsNull(r.CurrentStep);

        r.NextStep();
        Assert.AreSame(Steps[1], r.CurrentStep);
    }

    [Test]
    public void Resume_Finds_A_Reordered_Step_By_Id()
    {
        PlayFirstStep();

        var r = CreateResuming(Steps[0], Steps[2], Steps[1]);
        r.StartTutorial();

        Assert.AreSame(Steps[1], r.CurrentStep);
        Assert.AreEqual(2, r.Index);
    }

    [Test]
    public void Resume_Without_Step_Ids_Uses_The_Index()
    {
        foreach (var s in Steps) s.stepId = null;
        PlayFirstStep();

        var r = CreateResuming();
        r.StartTutorial();

        Assert.AreSame(Steps[1], r.CurrentStep);
    }

    [Test]
    public void Resume_Falls_Back_To_Zero_When_The_Saved_Step_Is_Gone()
    {
        PlayFirstStep();
        LogAssert.Expect(LogType.Warning, new Regex(Key));

        var r = CreateResuming(Steps[0], Steps[2]);
        r.StartTutorial();

        Assert.AreSame(Steps[0], r.CurrentStep);
    }

    [Test]
    public void Resume_Falls_Back_To_Zero_When_The_Index_Is_Out_Of_Range()
    {
        TutorialProgressStore.Save(Key, new TutorialProgress { stepIndex = 9 });
        LogAssert.Expect(LogType.Warning, new Regex(Key));

        var r = CreateResuming();
        r.StartTutorial();

        Assert.AreSame(Steps[0], r.CurrentStep);
    }

    [Test]
    public void Finishing_A_Resumed_Tutorial_Marks_It_Completed()
    {
        PlayFirstStep();
        var r = CreateResuming();
        r.StartTutorial();
        Complete(r);
        Complete(r);

        Assert.IsFalse(r.IsRunning);
        Assert.IsTrue(TutorialProgressStore.IsCompleted(Key));
    }

    [Test]
    public void Saving_Skips_Unassigned_Slots_So_The_Step_Is_Found_After_A_Reorder()
    {
        var first = CreateResuming(Steps[0], null, Steps[1], Steps[2]);
        first.StartTutorial();
        Complete(first);
        Assert.AreEqual("s1", TutorialProgressStore.Load(Key).stepId);

        var r = CreateResuming(Steps[0], Steps[2], Steps[1]);
        r.StartTutorial();

        Assert.AreSame(Steps[1], r.CurrentStep);
    }

    // ---------- Saved progress ----------

    [Test]
    public void Position_Survives_A_Json_Round_Trip()
    {
        var json = JsonUtility.ToJson(new TutorialProgress { stepIndex = 2, stepId = "s2" });
        var back = JsonUtility.FromJson<TutorialProgress>(json);

        Assert.AreEqual(2, back.stepIndex);
        Assert.AreEqual("s2", back.stepId);
        Assert.IsFalse(back.completed);
    }

    [Test]
    public void Old_Save_With_Only_Completed_Still_Blocks_Restart()
    {
        var old = JsonUtility.FromJson<TutorialProgress>("{\"completed\":true}");   // what 2.2 wrote
        Assert.AreEqual(0, old.stepIndex);
        TutorialProgressStore.Save(Key, old);

        var r = CreateResuming();
        r.StartTutorial();

        Assert.IsFalse(r.IsRunning);
    }

    [Test]
    public void ResetProgress_Lets_A_Completed_Tutorial_Start_Again()
    {
        var r = CreateResuming();
        r.StartTutorial();
        r.SkipTutorial();
        r.StartTutorial();
        Assert.IsFalse(r.IsRunning);

        r.ResetProgress();
        r.StartTutorial();

        Assert.AreSame(Steps[0], r.CurrentStep);
    }

    [Test]
    public void ResetProgress_While_Running_Does_Not_Stop_The_Run()
    {
        var r = CreateResuming();
        r.StartTutorial();
        Complete(r);

        r.ResetProgress();

        Assert.AreSame(Steps[1], r.CurrentStep);
        Assert.AreEqual(0, TutorialProgressStore.Load(Key).stepIndex);
    }

    [Test]
    public void ProgressStore_With_Empty_Key_Loads_Default_And_Saves_Nothing()
    {
        foreach (var key in new[] { null, "" })
        {
            TutorialProgressStore.Save(key, new TutorialProgress { completed = true });
            TutorialProgressStore.Reset(key);

            Assert.IsNotNull(TutorialProgressStore.Load(key));
            Assert.IsFalse(TutorialProgressStore.IsCompleted(key));
        }
        Assert.IsEmpty(Save.Store);
    }
}
