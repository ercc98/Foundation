using System;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Tutorial;

/// <summary>TutorialText resolves a step's textKey through an optional provider and falls back to instructionText.</summary>
public class TutorialTextTests
{
    private class Provider : ITutorialTextProvider
    {
        public string Result = "translated";
        public bool   Throws;
        public string Key, Fallback;

        public string GetText(string key, string fallback)
        {
            Key = key; Fallback = fallback;
            if (Throws) throw new InvalidOperationException("boom");
            return Result;
        }
    }

    private TutorialStep _step;

    [SetUp]
    public void SetUp()
    {
        _step = ScriptableObject.CreateInstance<TutorialStep>();
        _step.instructionText = "Tap here";
        _step.textKey         = "tap";
    }

    [TearDown]
    public void TearDown()
    {
        TutorialText.SetProvider(null);
        UnityEngine.Object.DestroyImmediate(_step);
    }

    [Test]
    public void No_Provider_Gives_The_Instruction_Text() => Assert.AreEqual("Tap here", TutorialText.Get(_step));

    [Test]
    public void A_Provider_Gets_The_Key_And_The_Fallback()
    {
        var provider = new Provider();
        TutorialText.SetProvider(provider);

        Assert.AreEqual("translated", TutorialText.Get(_step));
        Assert.AreEqual("tap", provider.Key);
        Assert.AreEqual("Tap here", provider.Fallback);
    }

    [Test]
    public void A_Step_Without_A_Key_Does_Not_Ask_The_Provider()
    {
        var provider = new Provider();
        TutorialText.SetProvider(provider);
        _step.textKey = "";

        Assert.AreEqual("Tap here", TutorialText.Get(_step));
        Assert.IsNull(provider.Key);
    }

    [TestCase(null)]
    [TestCase("")]
    public void An_Empty_Result_Falls_Back(string result)
    {
        TutorialText.SetProvider(new Provider { Result = result });
        Assert.AreEqual("Tap here", TutorialText.Get(_step));
    }

    [Test]
    public void A_Provider_That_Throws_Is_Logged_And_Falls_Back()
    {
        TutorialText.SetProvider(new Provider { Throws = true });
        LogAssert.Expect(LogType.Exception, new Regex("boom"));

        Assert.AreEqual("Tap here", TutorialText.Get(_step));
    }

    [Test]
    public void A_Null_Step_Gives_An_Empty_Text() => Assert.AreEqual(string.Empty, TutorialText.Get(null));

    [Test]
    public void Refresh_Raises_Changed()
    {
        int raised = 0;
        void Count() => raised++;
        TutorialText.Changed += Count;

        TutorialText.Refresh();
        TutorialText.Changed -= Count;

        Assert.AreEqual(1, raised);
    }

    [Test]
    public void A_Static_Reset_Clears_The_Provider_And_The_Listeners()
    {
        int raised = 0;
        TutorialText.SetProvider(new Provider());
        TutorialText.Changed += () => raised++;

        var reset = typeof(TutorialText).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(reset?.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>());
        reset.Invoke(null, null);
        TutorialText.Refresh();

        Assert.AreEqual("Tap here", TutorialText.Get(_step));
        Assert.AreEqual(0, raised);
    }

    [Test]
    public void A_New_Step_Has_No_Target_Motion_Nor_Key()
    {
        var step = ScriptableObject.CreateInstance<TutorialStep>();

        Assert.IsTrue(string.IsNullOrEmpty(step.targetId));
        Assert.IsTrue(string.IsNullOrEmpty(step.textKey));
        Assert.AreEqual(TutorialHandMotion.None, step.handMotion);
        UnityEngine.Object.DestroyImmediate(step);
    }
}
