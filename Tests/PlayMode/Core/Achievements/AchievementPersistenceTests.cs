using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Core.Achievements;
using ErccDev.Foundation.Core.Achievements.Conditions;
using ErccDev.Foundation.Core.Events;
using ErccDev.Foundation.Core.Save;
using ErccDev.Foundation.Core.Services;
using ErccDev.Foundation.Core.Rewards;

public class AchievementPersistenceTests
{
    private const string EventName = "test.persist";
    private const string Id        = "persist1";
    private const string SaveFile  = "achievements_persist_test";

    private class InMemorySave : ISaveService
    {
        public readonly Dictionary<string, object> Store = new();

        public void SaveObject<T>(T data, string fileName, bool pretty = true) => Store[fileName] = data;

        public bool TryLoadObject<T>(string fileName, out T data)
        {
            if (Store.TryGetValue(fileName, out var o) && o is T t) { data = t; return true; }
            data = default;
            return false;
        }

        public void SaveSO<T>(T data, string fileName, bool pretty = true) where T : ScriptableObject { }
        public void LoadSO<T>(T data, string fileName) where T : ScriptableObject { }
        public void SaveAllSO(List<ScriptableObject> dataObjects, string fileName, bool pretty = true) { }
        public void LoadAllSO(List<ScriptableObject> dataObjects, string fileName) { }
    }

    private InMemorySave _save;
    private ISaveService _originalSave;
    private EventCountCondition _condition;
    private AchievementDefinition _def;
    private readonly List<GameObject> _managers = new();

    [SetUp]
    public void SetUp()
    {
        _originalSave = SaveService.Default;
        _save = new InMemorySave();
        SaveService.SetDefault(_save);

        _condition = ScriptableObject.CreateInstance<EventCountCondition>();
        _condition.eventName = EventName;
        _condition.target    = 3;

        _def = ScriptableObject.CreateInstance<AchievementDefinition>();
        _def.achievementId = Id;
        _def.condition     = _condition;
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var go in _managers) if (go) Object.DestroyImmediate(go);
        if (_def)       Object.DestroyImmediate(_def);
        if (_condition) Object.DestroyImmediate(_condition);
        if (EventBus.Instance) Object.DestroyImmediate(EventBus.Instance.gameObject);

        SaveService.SetDefault(_originalSave);
    }

    AchievementManagerBase CreateManager(bool autoEvaluate)
    {
        var go = new GameObject("AchievementManager_Persist");
        go.SetActive(false);                                    // inject serialized fields before Awake
        var mgr = go.AddComponent<AchievementManagerBase>();
        Set(mgr, "achievements",  new List<AchievementDefinition> { _def });
        Set(mgr, "saveFileName",  SaveFile);
        Set(mgr, "autoEvaluate",  autoEvaluate);
        go.SetActive(true);
        _managers.Add(go);
        return mgr;
    }

    static void Set(object target, string field, object value)
        => typeof(AchievementManagerBase).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(target, value);

    // ---------- EventCountCondition ----------

    [Test]
    public void EventCountCondition_State_Round_Trips_And_Ignores_Garbage()
    {
        _condition.Initialize(null);
        _condition.LoadState("2");
        Assert.AreEqual("2", _condition.SaveState());
        Assert.AreEqual(2f / 3f, _condition.Progress01, 0.001f);

        _condition.LoadState("garbage");
        Assert.AreEqual("2", _condition.SaveState(), "Invalid state must leave the count untouched.");
        _condition.LoadState("-5");
        Assert.AreEqual("-5", _condition.SaveState(), "Negative counts (refunds) round-trip.");
        _condition.Cleanup();
    }

    // ---------- Persistence ----------

    [Test]
    public void Progress_Survives_A_New_Session()
    {
        var first = CreateManager(autoEvaluate: false);
        EventBus.Trigger(EventName);
        EventBus.Trigger(EventName);
        first.Evaluate();                                       // 2 of 3: not unlocked, but saved
        Object.DestroyImmediate(first.gameObject);              // end of session

        var second = CreateManager(autoEvaluate: false);        // Initialize resets, then the saved count is restored
        Assert.AreEqual(2f / 3f, second.GetProgress01(Id), 0.001f);

        EventBus.Trigger(EventName);
        second.Evaluate();
        Assert.IsTrue(second.IsUnlocked(Id), "The third event across two sessions should unlock it.");
    }

    [Test]
    public void Progress_Is_Flushed_On_Destroy_Without_Evaluate()
    {
        var first = CreateManager(autoEvaluate: false);
        EventBus.Trigger(EventName);
        Object.DestroyImmediate(first.gameObject);

        var second = CreateManager(autoEvaluate: false);
        Assert.AreEqual(1f / 3f, second.GetProgress01(Id), 0.001f);
    }

    [Test]
    public void Unlocked_Achievement_Drops_Its_Condition_State()
    {
        var mgr = CreateManager(autoEvaluate: false);
        for (int i = 0; i < 3; i++) EventBus.Trigger(EventName);
        mgr.Evaluate();

        var data = (AchievementProgress)_save.Store[SaveFile];
        CollectionAssert.Contains(data.unlockedIds, Id);
        Assert.IsEmpty(data.conditionStates, "An earned achievement needs no running state.");
    }

    [Test]
    public void Stale_Condition_States_Are_Not_Written_Back()
    {
        _save.Store[SaveFile] = new AchievementProgress
        {
            conditionStates = new List<AchievementProgress.ConditionState>
            {
                new() { achievementId = "removed", state = "9" },
                new() { achievementId = Id,        state = "1" },
            }
        };
        var mgr = CreateManager(autoEvaluate: false);
        EventBus.Trigger(EventName);
        mgr.Evaluate();

        var states = ((AchievementProgress)_save.Store[SaveFile]).conditionStates;
        Assert.AreEqual(1, states.Count);
        Assert.AreEqual(Id, states[0].achievementId);
    }

    [UnityEngine.TestTools.UnityTest]
    public System.Collections.IEnumerator Held_Back_Progress_Is_Flushed_By_Timer()
    {
        var mgr = CreateManager(autoEvaluate: false);
        Set(mgr, "saveInterval", 0.3f);
        EventBus.Trigger(EventName); mgr.Evaluate();            // saves now
        EventBus.Trigger(EventName); mgr.Evaluate();            // held back, timer armed
        Assert.AreEqual("1", ((AchievementProgress)_save.Store[SaveFile]).conditionStates[0].state);

        yield return new WaitForSecondsRealtime(0.6f);

        Assert.AreEqual("2", ((AchievementProgress)_save.Store[SaveFile]).conditionStates[0].state, "The timer must flush without another trigger.");
    }

    [Test]
    public void Older_Save_Without_Condition_States_Loads_Cleanly()
    {
        _save.Store[SaveFile] = new AchievementProgress { conditionStates = null };   // as if the field never existed

        var mgr = CreateManager(autoEvaluate: false);

        Assert.AreEqual(0f, mgr.GetProgress01(Id), 0.001f);
    }

    [Test]
    public void Partial_Progress_Saves_Are_Debounced_But_Flushed_On_Destroy()
    {
        var mgr = CreateManager(autoEvaluate: false);
        EventBus.Trigger(EventName);
        mgr.Evaluate();                                         // first save goes through
        var saved = _save.Store[SaveFile];

        EventBus.Trigger(EventName);
        mgr.Evaluate();                                         // inside saveInterval: held back
        Assert.AreSame(saved, _save.Store[SaveFile], "A second change within saveInterval must not write again.");

        Object.DestroyImmediate(mgr.gameObject);
        Assert.AreEqual("2", ((AchievementProgress)_save.Store[SaveFile]).conditionStates[0].state, "Destroy flushes the pending progress.");
    }

    // ---------- autoEvaluate ----------

    [Test]
    public void AutoEvaluate_Off_Waits_For_Evaluate()
    {
        var mgr = CreateManager(autoEvaluate: false);
        for (int i = 0; i < 3; i++) EventBus.Trigger(EventName);

        Assert.IsFalse(mgr.IsUnlocked(Id), "Default behavior: nothing unlocks until Evaluate() is called.");
    }

    [Test]
    public void AutoEvaluate_On_Unlocks_When_The_Condition_Receives_Events()
    {
        var mgr = CreateManager(autoEvaluate: true);
        for (int i = 0; i < 3; i++) EventBus.Trigger(EventName);

        Assert.IsTrue(mgr.IsUnlocked(Id));
    }

    [Test]
    public void AutoEvaluate_Reevaluates_Progress_Raised_During_An_Evaluate()
    {
        // B counts event "chain"; unlocking A raises "chain" from inside the guarded Evaluate.
        var condB = ScriptableObject.CreateInstance<EventCountCondition>();
        condB.eventName = "test.chain"; condB.target = 1;
        var defB = ScriptableObject.CreateInstance<AchievementDefinition>();
        defB.achievementId = "chainB"; defB.condition = condB;

        var mgr = CreateManager(autoEvaluate: true);
        var list = (List<AchievementDefinition>)typeof(AchievementManagerBase).GetField("achievements", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(mgr);
        list.Add(defB);
        // re-run Awake's wiring for B
        condB.Initialize(null);
        typeof(AchievementManagerBase).GetMethod("SubscribeNotifiers", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(mgr, null);

        _def.rewards = new Reward[] { ScriptableObject.CreateInstance<TriggerChainReward>() };
        for (int i = 0; i < 3; i++) EventBus.Trigger(EventName);   // unlocks A; its reward fires "test.chain"

        Assert.IsTrue(mgr.IsUnlocked("chainB"), "Progress raised mid-Evaluate must not be dropped.");
        Object.DestroyImmediate(defB); Object.DestroyImmediate(condB);
    }

    private class TriggerChainReward : Reward
    {
        public override void Grant(IServiceContext context) => EventBus.Trigger("test.chain");
    }

    [Test]
    public void AutoEvaluate_Stops_Listening_To_A_Condition_Once_It_Unlocks()
    {
        var mgr = CreateManager(autoEvaluate: true);
        var notifiers = (System.Collections.ICollection)typeof(AchievementManagerBase)
            .GetField("_notifiers", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(mgr);
        Assert.AreEqual(1, notifiers.Count);

        for (int i = 0; i < 3; i++) EventBus.Trigger(EventName);

        Assert.AreEqual(0, notifiers.Count, "An unlocked achievement's notifier must be unsubscribed.");
    }
}
