using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Events;
using ErccDev.Foundation.Core.Save;
using ErccDev.Foundation.Core.Tutorial;
using ErccDev.Foundation.Core.Services;

public class TutorialRunnerBaseTests
{
    private class FakeCondition : TutorialCondition
    {
        public bool Done;
        public int  CleanupCalls;
        public override void Initialize(IServiceContext context) { }
        public override bool IsCompleted() => Done;
        public override void Cleanup() => CleanupCalls++;
    }

    private class FakeUI : MonoBehaviour, ITutorialStepUI
    {
        public readonly List<string> Log = new();
        public void Show(TutorialStep step) => Log.Add("show:" + step.stepId);
        public void Hide() => Log.Add("hide");
    }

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

    // Test seam: injects the serialized setup and exposes the protected pump / lifecycle.
    private class TestRunner : TutorialRunnerBase
    {
        public void Setup(List<TutorialStep> s, MonoBehaviour uiMb, bool auto = false, string key = null)
        {
            steps = s; uiProvider = uiMb; autoStart = auto; saveKey = key;
            ui = uiMb as ITutorialStepUI;
        }
        public void Setup(GameObject mover, bool gated = false, bool disable = false, float delay = 0f)
        {
            tutorialMover = mover; stepsWaitForNextStep = gated; disableOnEnd = disable; endDisableDelay = delay;
        }
        public void Tick()      => Update();
        public void CallStart() => Start();
        public int  Index       => currentIndex;
    }

    private readonly List<Object> _spawned = new();
    private readonly List<string> _skippedIds = new();
    private ISaveService _originalSave;
    private FakeCondition[] _conds;
    private TutorialStep[]  _steps;
    private FakeUI _ui;

    [SetUp]
    public void SetUp()
    {
        _skippedIds.Clear();                                    // NUnit reuses the fixture instance
        _originalSave = SaveService.Default;
        SaveService.SetDefault(new InMemorySave());

        _ui = Track(new GameObject("ui")).AddComponent<FakeUI>();
        _conds = new[] { Make<FakeCondition>(), Make<FakeCondition>() };
        _steps = new TutorialStep[2];
        for (int i = 0; i < 2; i++)
        {
            _steps[i] = Make<TutorialStep>();
            _steps[i].stepId    = "s" + i;
            _steps[i].condition = _conds[i];
        }

        EventBus.StartListening(FoundationEvents.TutorialStepSkipped, OnSkipped);
    }

    [TearDown]
    public void TearDown()
    {
        EventBus.StopListening(FoundationEvents.TutorialStepSkipped, OnSkipped);
        foreach (var o in _spawned) if (o) Object.DestroyImmediate(o);
        _spawned.Clear();
        if (EventBus.Instance) Object.DestroyImmediate(EventBus.Instance.gameObject);
        SaveService.SetDefault(_originalSave);
    }

    void OnSkipped(Dictionary<string, object> p) => _skippedIds.Add((string)p[FoundationEvents.PayloadId]);

    T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); _spawned.Add(o); return o; }
    GameObject Track(GameObject go) { _spawned.Add(go); return go; }

    TestRunner CreateRunner(bool auto = false, string key = null)
    {
        var r = Track(new GameObject("runner")).AddComponent<TestRunner>();
        r.Setup(new List<TutorialStep>(_steps), _ui, auto, key);
        return r;
    }

    // ---------- Flow ----------

    [Test]
    public void StartTutorial_Shows_First_Step_And_Completion_Advances_Automatically()
    {
        var r = CreateRunner();
        r.StartTutorial();
        Assert.IsTrue(r.IsRunning);
        Assert.AreSame(_steps[0], r.CurrentStep);

        _conds[0].Done = true;
        r.Tick();

        Assert.AreSame(_steps[1], r.CurrentStep, "No NextStep call needed: the runner moves on by itself.");
        CollectionAssert.AreEqual(new[] { "show:s0", "hide", "show:s1" }, _ui.Log);
        Assert.AreEqual(1, _conds[0].CleanupCalls);
    }

    [Test]
    public void Finishing_The_Last_Step_Ends_And_Raises_OnTutorialEnded()
    {
        var r = CreateRunner();
        int ended = 0;
        r.OnTutorialEnded += () => ended++;
        r.StartTutorial();

        _conds[0].Done = true; r.Tick();
        _conds[1].Done = true; r.Tick();

        Assert.IsFalse(r.IsRunning);
        Assert.AreEqual(1, ended);
        Assert.IsEmpty(_skippedIds, "Completed steps are not skipped steps.");
    }

    [Test]
    public void AutoStart_Starts_On_Start_And_Is_Off_By_Default()
    {
        var manual = CreateRunner();
        manual.CallStart();
        Assert.IsFalse(manual.IsRunning);

        var auto = CreateRunner(auto: true);
        auto.CallStart();
        Assert.IsTrue(auto.IsRunning);
    }

    [Test]
    public void StartTutorial_Is_Ignored_While_Running_Or_With_No_Steps()
    {
        var r = CreateRunner();
        r.StartTutorial();
        _conds[0].Done = true; r.Tick();
        r.StartTutorial();                       // running: must not restart at step 0
        Assert.AreSame(_steps[1], r.CurrentStep);

        var empty = Track(new GameObject("empty")).AddComponent<TestRunner>();
        empty.Setup(new List<TutorialStep>(), null);
        Assert.DoesNotThrow(empty.StartTutorial);
        Assert.IsFalse(empty.IsRunning);
    }

    [Test]
    public void Null_Step_Slots_Are_Skipped()
    {
        var r = CreateRunner();
        r.Setup(new List<TutorialStep> { null, _steps[0], null }, _ui);

        r.StartTutorial();
        Assert.AreSame(_steps[0], r.CurrentStep);

        _conds[0].Done = true; r.Tick();
        Assert.IsFalse(r.IsRunning, "Trailing null slots end the tutorial instead of throwing.");
    }

    // ---------- Skipping ----------

    [Test]
    public void NextStep_Skips_A_Skippable_Step_And_Raises_The_Event()
    {
        var r = CreateRunner();
        r.StartTutorial();

        r.NextStep();

        Assert.AreSame(_steps[1], r.CurrentStep);
        CollectionAssert.AreEqual(new[] { "s0" }, _skippedIds);
        Assert.AreEqual(1, _conds[0].CleanupCalls);
    }

    [Test]
    public void Non_Skippable_Step_Ignores_NextStep_And_SkipTutorial()
    {
        _steps[0].skippable = false;
        var r = CreateRunner();
        r.StartTutorial();
        Assert.IsFalse(r.CanSkip);

        r.NextStep();
        r.SkipTutorial();

        Assert.AreSame(_steps[0], r.CurrentStep);
        Assert.IsEmpty(_skippedIds);
        Assert.AreEqual(0, _conds[0].CleanupCalls);
    }

    [Test]
    public void SkipTutorial_Ends_Early_And_Reports_The_Current_Step()
    {
        var r = CreateRunner();
        bool ended = false;
        r.OnTutorialEnded += () => ended = true;
        r.StartTutorial();

        r.SkipTutorial();

        Assert.IsFalse(r.IsRunning);
        Assert.IsTrue(ended);
        CollectionAssert.AreEqual(new[] { "s0" }, _skippedIds);
        Assert.AreEqual("hide", _ui.Log[_ui.Log.Count - 1]);
    }

    [Test]
    public void Destroying_A_Running_Runner_Releases_The_Step_Condition()
    {
        var r = CreateRunner();
        r.StartTutorial();

        Object.DestroyImmediate(r.gameObject);

        Assert.AreEqual(1, _conds[0].CleanupCalls);
    }

    // ---------- Persistence ----------

    [Test]
    public void With_A_Save_Key_A_Finished_Tutorial_Does_Not_Start_Again()
    {
        var first = CreateRunner(key: "tut_test");
        first.StartTutorial();
        _conds[0].Done = true; first.Tick();
        _conds[1].Done = true; first.Tick();

        var second = CreateRunner(key: "tut_test");
        second.StartTutorial();

        Assert.IsFalse(second.IsRunning);
    }

    [Test]
    public void A_Skipped_Tutorial_Counts_As_Seen()
    {
        var first = CreateRunner(key: "tut_skip");
        first.StartTutorial();
        first.SkipTutorial();

        var second = CreateRunner(key: "tut_skip");
        second.StartTutorial();

        Assert.IsFalse(second.IsRunning);
    }

    [Test]
    public void Without_A_Save_Key_Nothing_Is_Persisted()
    {
        var first = CreateRunner();
        first.StartTutorial();
        first.SkipTutorial();

        var second = CreateRunner();
        second.StartTutorial();

        Assert.IsTrue(second.IsRunning);
    }

    // ---------- Trigger-gated stepping, mover, disable on end ----------

    [Test]
    public void Gated_StartTutorial_Waits_For_NextStep_And_Each_Completed_Step_Waits_Again()
    {
        var r = CreateRunner();
        r.Setup(null, gated: true);
        r.StartTutorial();
        Assert.IsTrue(r.IsRunning);
        Assert.IsNull(r.CurrentStep, "Nothing starts until a trigger calls NextStep.");

        r.NextStep();
        Assert.AreSame(_steps[0], r.CurrentStep);

        _conds[0].Done = true; r.Tick();
        Assert.IsNull(r.CurrentStep, "A completed step does not start the next one by itself.");
        Assert.IsTrue(r.IsRunning);

        r.NextStep();
        Assert.AreSame(_steps[1], r.CurrentStep);
        _conds[1].Done = true; r.Tick();
        Assert.IsFalse(r.IsRunning, "The last completed step ends the tutorial.");
    }

    [Test]
    public void Gated_SkipTutorial_While_Waiting_Ends_It()
    {
        var r = CreateRunner();
        r.Setup(null, gated: true);
        int ended = 0; r.OnTutorialEnded += () => ended++;
        r.StartTutorial();
        Assert.IsTrue(r.CanSkip, "Waiting between steps can be skipped, so a skip button bound to CanSkip stays enabled.");

        r.SkipTutorial();

        Assert.IsFalse(r.IsRunning);
        Assert.AreEqual(1, ended);
    }

    [Test]
    public void Mover_Is_Active_While_Running_And_Disabled_After_The_End()
    {
        var mover = Track(new GameObject("mover"));
        mover.SetActive(false);
        var r = CreateRunner();
        r.Setup(mover);                    // no delay: disabled right at the end
        r.StartTutorial();
        Assert.IsTrue(mover.activeSelf);

        _conds[0].Done = true; r.Tick();
        _conds[1].Done = true; r.Tick();

        Assert.IsFalse(mover.activeSelf);
    }

    [Test]
    public void DisableOnEnd_Disables_The_Runner_GameObject()
    {
        var r = CreateRunner();
        r.Setup(null, disable: true);
        r.StartTutorial();
        r.SkipTutorial();

        Assert.IsFalse(r.gameObject.activeSelf);
    }

    [Test]
    public void Gated_NextStep_Is_Ignored_While_A_Step_Is_Active_And_While_Idle()
    {
        var r = CreateRunner();
        r.Setup(null, gated: true);
        r.NextStep();
        Assert.IsFalse(r.IsRunning, "Idle: NextStep does nothing.");

        r.StartTutorial();
        r.NextStep();                       // starts s0
        r.NextStep();                       // a trigger re-entering mid-step

        Assert.AreSame(_steps[0], r.CurrentStep, "The active step is not skipped.");
        Assert.IsEmpty(_skippedIds);
    }

    [UnityTest]
    public IEnumerator Mover_Is_Disabled_After_The_Delay()
    {
        var mover = Track(new GameObject("mover"));
        var r = CreateRunner();
        r.Setup(mover, delay: 0.05f);
        r.StartTutorial();
        r.SkipTutorial();
        Assert.IsTrue(mover.activeSelf, "Still on during the delay.");

        yield return new WaitForSeconds(0.2f);

        Assert.IsFalse(mover.activeSelf);
    }

    [UnityTest]
    public IEnumerator Restarting_During_The_Delay_Cancels_The_Pending_Disable()
    {
        var mover = Track(new GameObject("mover"));
        var r = CreateRunner();
        r.Setup(mover, delay: 0.05f);
        r.StartTutorial();
        r.SkipTutorial();
        r.StartTutorial();                  // new run inside the delay

        yield return new WaitForSeconds(0.2f);

        Assert.IsTrue(mover.activeSelf, "The stale disable must not hit the new run.");
        Assert.IsTrue(r.IsRunning);
    }

    [UnityTest]
    public IEnumerator Restarting_From_An_OnTutorialEnded_Listener_Cancels_The_Pending_Disable()
    {
        var mover = Track(new GameObject("mover"));
        var r = CreateRunner();
        r.Setup(mover, delay: 0.05f);
        bool restarted = false;
        r.OnTutorialEnded += () => { if (!restarted) { restarted = true; r.StartTutorial(); } };
        r.StartTutorial();
        r.SkipTutorial();

        yield return new WaitForSeconds(0.2f);

        Assert.IsTrue(r.IsRunning);
        Assert.IsTrue(mover.activeSelf, "The old end must not switch the mover off during the new run.");
    }

    [Test]
    public void Immediate_Disable_Runs_After_The_Listeners_And_Skips_A_Restarted_Run()
    {
        var r = CreateRunner();
        r.Setup(null, disable: true);                       // delay 0
        bool restarted = false;
        r.OnTutorialEnded += () => { if (!restarted) { restarted = true; r.StartTutorial(); } };
        r.StartTutorial();
        r.SkipTutorial();

        Assert.IsTrue(r.IsRunning);
        Assert.IsTrue(r.gameObject.activeSelf, "A listener that restarted the tutorial keeps the runner enabled.");

        r.SkipTutorial();                                   // second end, no restart
        Assert.IsFalse(r.gameObject.activeSelf);
    }

    [Test]
    public void Disabling_The_Runner_During_The_Delay_Turns_The_Mover_Off()
    {
        var mover = Track(new GameObject("mover"));
        var r = CreateRunner();
        r.Setup(mover, delay: 5f);
        r.StartTutorial();
        r.SkipTutorial();

        r.gameObject.SetActive(false);

        Assert.IsFalse(mover.activeSelf);
    }

    [Test]
    public void Defaults_Keep_The_Old_Behavior()
    {
        var r = CreateRunner();
        r.StartTutorial();
        _conds[0].Done = true; r.Tick();
        _conds[1].Done = true; r.Tick();

        Assert.IsTrue(r.gameObject.activeSelf, "No mover, no disableOnEnd: nothing is switched off.");
    }
}
