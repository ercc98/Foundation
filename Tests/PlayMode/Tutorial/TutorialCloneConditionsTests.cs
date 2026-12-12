using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Tutorial;

/// <summary>cloneConditions: each step runs on its own copy of the condition asset.</summary>
public class TutorialCloneConditionsTests : TutorialFixture
{
    private TutorialTestRunner CreateCloning()
    {
        var r = CreateRunner();
        r.Setup(clone: true);
        return r;
    }

    [Test]
    public void Without_CloneConditions_The_Asset_Is_The_Running_Condition()
    {
        var r = CreateRunner();
        r.StartTutorial();

        Assert.AreSame(Conds[0], r.CurrentCondition);
        Assert.AreEqual(1, Conds[0].InitializeCalls);

        r.SkipTutorial();
        Assert.IsNull(r.CurrentCondition);
        Assert.AreEqual(1, Conds[0].CleanupCalls);
        Assert.IsTrue(Conds[0], "The asset is never destroyed.");
    }

    [Test]
    public void With_CloneConditions_Each_Run_Uses_A_Fresh_Copy_And_The_Asset_Is_Untouched()
    {
        var r = CreateCloning();
        r.StartTutorial();
        var first = r.CurrentCondition;
        Complete(r);
        r.SkipTutorial();

        r.StartTutorial();

        Assert.AreNotSame(Conds[0], first);
        Assert.AreNotSame(first, r.CurrentCondition);
        Assert.IsFalse(((FakeCondition)r.CurrentCondition).Done, "No state left over from the first run.");
        Assert.AreEqual(0, Conds[0].InitializeCalls);
        Assert.AreEqual(0, Conds[0].CleanupCalls);
        Assert.IsFalse(Conds[0].Done);
    }

    [Test]
    public void Two_Runners_Sharing_A_Condition_Asset_Do_Not_Interfere()
    {
        var a = CreateCloning();
        var b = CreateCloning();
        a.StartTutorial();
        b.StartTutorial();

        Complete(a);
        b.Tick();

        Assert.AreSame(Steps[1], a.CurrentStep);
        Assert.AreSame(Steps[0], b.CurrentStep);
    }

    [Test]
    public void With_CloneConditions_A_Step_Without_Condition_Never_Completes()
    {
        Steps[0].condition = null;
        var r = CreateCloning();
        r.StartTutorial();

        r.Tick();

        Assert.IsNull(r.CurrentCondition);
        Assert.AreSame(Steps[0], r.CurrentStep);
    }

    [UnityTest]
    public IEnumerator Clone_Is_Destroyed_On_Advance_Skip_And_Destroy()
    {
        var r = CreateCloning();
        r.StartTutorial();

        var advanced = (FakeCondition)r.CurrentCondition;
        Complete(r);
        var skipped = (FakeCondition)r.CurrentCondition;
        r.SkipTutorial();

        r.StartTutorial();
        var orphan = (FakeCondition)r.CurrentCondition;
        Object.Destroy(r.gameObject);
        yield return null;
        yield return null;

        foreach (var clone in new[] { advanced, skipped, orphan })
        {
            Assert.AreEqual(1, clone.CleanupCalls);
            Assert.IsTrue(clone == null, "The copy must be destroyed.");
        }
    }
}
