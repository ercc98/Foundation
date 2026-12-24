using System.IO;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Core.Save;
using ErccDev.Foundation.Core.Tutorial;

/// <summary>Tutorial progress goes through SaveService, so each save slot keeps its own.</summary>
public class TutorialSaveSlotTests : TutorialFixture
{
    private const string Folder = "tutorial-slot-tests";
    private const string Key    = "tutorial";

    public override void SetUp()
    {
        base.SetUp();
        SaveSlots.Deselect();
        SaveSlots.Configure(folder: Folder);
    }

    public override void TearDown()
    {
        SaveSlots.Deselect();
        SaveSlots.Delete("a");
        SaveSlots.Delete("b");
        SaveSlots.Configure();
        var root = Path.Combine(Application.persistentDataPath, Folder);
        if (Directory.Exists(root)) Directory.Delete(root, true);
        base.TearDown();
    }

    private TutorialTestRunner Start()
    {
        var runner = CreateRunner(Key);
        runner.Setup(clone: false, resume: true);
        runner.StartTutorial();
        return runner;
    }

    [Test]
    public void Each_Slot_Saves_And_Resumes_Its_Own_Progress()
    {
        SaveSlots.Select("a");
        var runner = Start();
        Complete(runner);
        Object.DestroyImmediate(runner.gameObject);

        SaveSlots.Select("b");
        runner = Start();
        Assert.AreEqual("s0", runner.CurrentStep.stepId, "a new slot starts over");
        Object.DestroyImmediate(runner.gameObject);

        SaveSlots.Select("a");
        runner = Start();
        Assert.AreEqual("s1", runner.CurrentStep.stepId, "the first slot resumes");
        Complete(runner);
        Complete(runner);

        Assert.IsTrue(TutorialProgressStore.IsCompleted(Key));
        SaveSlots.Select("b");
        Assert.IsFalse(TutorialProgressStore.IsCompleted(Key));
    }
}
