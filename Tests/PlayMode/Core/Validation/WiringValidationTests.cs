using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Achievements;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.Core.Notifications;
using ErccDev.Foundation.Core.Notifications.Sources;
using ErccDev.Foundation.Core.Tutorial;

#pragma warning disable 0618   // TutorialManagerBase / TutorialTriggerStepBase are deprecated; still covered until 2.0

/// <summary>OnValidate warns when a MonoBehaviour slot holds a component that lacks the expected interface.</summary>
public class WiringValidationTests
{
    private class PlainBehaviour : MonoBehaviour { }
    private class TestView : NotificationViewBase { protected override void Show(NotificationData data) { } }
    private class TestTutorial : TutorialManagerBase { }

    private GameObject _go;

    [TearDown]
    public void TearDown() { if (_go) Object.DestroyImmediate(_go); }

    private T Make<T>() where T : Component
    {
        _go = new GameObject("wiring");
        return _go.AddComponent<T>();
    }

    private static void Wire(object target, string field, Object value)
    {
        for (var t = target.GetType(); t != null; t = t.BaseType)
        {
            var f = t.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
            if (f != null) { f.SetValue(target, value); return; }
        }
        Assert.Fail($"Field {field} not found.");
    }

    private static void Validate(object target)
    {
        var m = target.GetType().GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.IsNotNull(m, "OnValidate should exist.");
        m.Invoke(target, null);
    }

    private void AssertWarnsWhenWrong<T>(string field) where T : MonoBehaviour
    {
        var c = Make<T>();
        var wrong = _go.AddComponent<PlainBehaviour>();
        Wire(c, field, wrong);

        LogAssert.Expect(LogType.Warning, new Regex($"'{field}'.*does not implement"));
        Validate(c);
    }

    [Test] public void CollectionRewardGranter_Warns_On_Wrong_Service()   => AssertWarnsWhenWrong<CollectionRewardGranter>("collectionService");
    [Test] public void CollectionRewardGranter_Warns_On_Wrong_Context()   => AssertWarnsWhenWrong<CollectionRewardGranter>("contextProvider");
    [Test] public void AchievementNotificationSource_Warns()              => AssertWarnsWhenWrong<AchievementNotificationSource>("achievementService");
    [Test] public void CollectionNotificationSource_Warns()               => AssertWarnsWhenWrong<CollectionNotificationSource>("collectionService");
    [Test] public void NotificationViewBase_Warns()                       => AssertWarnsWhenWrong<TestView>("notificationService");
    [Test] public void AchievementManagerBase_Warns()                    => AssertWarnsWhenWrong<AchievementManagerBase>("contextProvider");
    [Test] public void TutorialManagerBase_Warns()                       => AssertWarnsWhenWrong<TestTutorial>("uiProvider");
    [Test] public void TutorialTriggerStepBase_Warns()
    {
        _go = new GameObject("trigger");
        _go.AddComponent<BoxCollider>();
        var c = _go.AddComponent<TutorialTriggerStepBase>();
        Wire(c, "tutorialManagerProvider", _go.AddComponent<PlainBehaviour>());

        LogAssert.Expect(LogType.Warning, new Regex("'tutorialManagerProvider'.*does not implement"));
        Validate(c);
    }

    [Test]
    public void Empty_Slots_And_Correct_Interfaces_Do_Not_Warn()
    {
        var mgr = Make<TestTutorial>();
        Validate(mgr);                                   // empty: fine

        var ach = _go.AddComponent<AchievementManagerBase>();
        Wire(mgr, "uiProvider", ach);                    // an IAchievementService, not an ITutorialStepUI → warns
        LogAssert.Expect(LogType.Warning, new Regex("does not implement"));
        Validate(mgr);

        Wire(mgr, "uiProvider", null);
        Validate(mgr);
        LogAssert.NoUnexpectedReceived();
    }
}
#pragma warning restore 0618
