using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Events;
using ErccDev.Foundation.Core.Tutorial;
using ErccDev.Foundation.Core.Tutorial.Conditions;

/// <summary>EventBusCondition, TutorialSignal and TimerCondition.</summary>
public class TutorialConditionsTests : TutorialFixture
{
    private const string Event = "doorOpened";

    private EventBusCondition MakeEventCondition(int count = 1, string id = null)
    {
        var c = Make<EventBusCondition>();
        c.eventName = Event; c.count = count; c.payloadId = id;
        return c;
    }

    private static Dictionary<string, object> Id(object id) => new() { [FoundationEvents.PayloadId] = id };

    // ---------- EventBusCondition ----------

    [Test]
    public void EventBusCondition_Counts_Events_And_Filters_By_PayloadId()
    {
        var any  = MakeEventCondition(count: 2);
        var only = MakeEventCondition(count: 1, id: "red");
        any.Initialize(null);
        only.Initialize(null);

        EventBus.Trigger(Event);
        Assert.IsFalse(any.IsCompleted());
        EventBus.Trigger(Event, Id("blue"));
        Assert.IsTrue(any.IsCompleted());
        Assert.IsFalse(only.IsCompleted(), "No payload and another id don't count.");

        EventBus.Trigger(Event, Id("red"));
        Assert.IsTrue(only.IsCompleted());

        any.Cleanup();
        only.Cleanup();
    }

    [Test]
    public void EventBusCondition_Stops_Listening_On_Cleanup()
    {
        var c = MakeEventCondition();
        c.Initialize(null);
        c.Cleanup();

        EventBus.Trigger(Event);

        Assert.IsFalse(c.IsCompleted());
    }

    [Test]
    public void EventBusCondition_Resets_On_Initialize()
    {
        var c = MakeEventCondition(count: 2);
        c.Initialize(null);
        EventBus.Trigger(Event);
        EventBus.Trigger(Event);
        Assert.IsTrue(c.IsCompleted());

        c.Initialize(null);              // even without a Cleanup in between
        Assert.IsFalse(c.IsCompleted());
        EventBus.Trigger(Event);
        Assert.IsFalse(c.IsCompleted(), "One event counts once: it is not subscribed twice.");

        c.Cleanup();
    }

    [Test]
    public void EventBusCondition_Renamed_Mid_Step_Still_Stops_Listening()
    {
        var c = MakeEventCondition();
        c.Initialize(null);
        c.eventName = "other";
        c.Cleanup();

        EventBus.Trigger(Event);

        Assert.IsFalse(c.IsCompleted());
    }

    [Test]
    public void EventBusCondition_Without_Event_Name_Warns_And_Never_Completes()
    {
        var c = Make<EventBusCondition>();
        LogAssert.Expect(LogType.Warning, new Regex("eventName"));

        c.Initialize(null);

        Assert.IsFalse(c.IsCompleted());
        Assert.DoesNotThrow(c.Cleanup);
    }

    // ---------- TutorialSignal ----------

    private TutorialSignal MakeSignal(string eventName, string id)
    {
        var signal = Track(new GameObject("signal")).AddComponent<TutorialSignal>();
        Set("eventName", eventName);
        Set("payloadId", id);
        return signal;

        void Set(string field, string value)
            => typeof(TutorialSignal).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(signal, value);
    }

    [Test]
    public void TutorialSignal_Raise_Completes_A_Matching_EventBusCondition()
    {
        Steps[0].condition = MakeEventCondition(id: "shop");
        var r = CreateRunner();
        r.Setup(clone: true);
        r.StartTutorial();

        MakeSignal(Event, "settings").Raise();
        r.Tick();
        Assert.AreSame(Steps[0], r.CurrentStep);

        MakeSignal(Event, "shop").Raise();
        r.Tick();
        Assert.AreSame(Steps[1], r.CurrentStep);
    }

    [Test]
    public void TutorialSignal_Without_Event_Name_Only_Warns()
    {
        var signal = MakeSignal(null, null);
        LogAssert.Expect(LogType.Warning, new Regex("eventName"));

        Assert.DoesNotThrow(signal.Raise);
    }

    // ---------- TimerCondition ----------

    [UnityTest]
    public IEnumerator TimerCondition_Completes_After_Seconds()
    {
        var c = Make<TimerCondition>();
        c.seconds = 0.1f;
        c.Initialize(null);
        Assert.IsFalse(c.IsCompleted());

        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(c.IsCompleted());

        c.Initialize(null);
        Assert.IsFalse(c.IsCompleted(), "Initialize starts the count again.");
    }

    [UnityTest]
    public IEnumerator TimerCondition_Unscaled_Ignores_TimeScale_Zero()
    {
        var scaled   = Make<TimerCondition>();
        var unscaled = Make<TimerCondition>();
        scaled.seconds = unscaled.seconds = 0.1f;
        unscaled.unscaledTime = true;

        float previous = Time.timeScale;
        Time.timeScale = 0f;
        try
        {
            scaled.Initialize(null);
            unscaled.Initialize(null);
            yield return new WaitForSecondsRealtime(0.3f);

            Assert.IsTrue(unscaled.IsCompleted());
            Assert.IsFalse(scaled.IsCompleted());
        }
        finally { Time.timeScale = previous; }
    }
}
