using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Core.Events;
using ErccDev.Foundation.Core.Save;
using ErccDev.Foundation.Core.Services;
using ErccDev.Foundation.Core.Tutorial;

// Fakes and setup shared by the tutorial tests.

internal class FakeCondition : TutorialCondition
{
    public bool Done;
    public int  InitializeCalls;
    public int  CleanupCalls;
    public override void Initialize(IServiceContext context) => InitializeCalls++;
    public override bool IsCompleted() => Done;
    public override void Cleanup() => CleanupCalls++;
}

internal class FakeUI : MonoBehaviour, ITutorialStepUI
{
    public readonly List<string> Log = new();
    public void Show(TutorialStep step) => Log.Add("show:" + step.stepId);
    public void Hide() => Log.Add("hide");
}

internal class InMemorySave : ISaveService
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
internal class TutorialTestRunner : TutorialRunnerBase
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
    public void Setup(bool clone, bool resume = false, string id = null)
    {
        cloneConditions = clone; resumeFromSavedStep = resume; tutorialId = id;
    }
    public void Tick()      => Update();
    public void CallStart() => Start();
    public int  Index       => currentIndex;
}

/// <summary>Three steps (s0, s1, s2) with fake conditions, a fake UI and an in-memory save.</summary>
public abstract class TutorialFixture
{
    private readonly List<Object> _spawned = new();
    private ISaveService _originalSave;

    internal InMemorySave    Save;
    internal FakeCondition[] Conds;
    internal FakeUI          UI;
    protected TutorialStep[] Steps;

    [SetUp]
    public virtual void SetUp()
    {
        _originalSave = SaveService.Default;
        SaveService.SetDefault(Save = new InMemorySave());

        UI    = Track(new GameObject("ui")).AddComponent<FakeUI>();
        Conds = new FakeCondition[3];
        Steps = new TutorialStep[3];
        for (int i = 0; i < Steps.Length; i++)
        {
            Conds[i] = Make<FakeCondition>();
            Steps[i] = Make<TutorialStep>();
            Steps[i].stepId    = "s" + i;
            Steps[i].condition = Conds[i];
        }
    }

    [TearDown]
    public virtual void TearDown()
    {
        foreach (var o in _spawned) if (o) Object.DestroyImmediate(o);
        _spawned.Clear();
        if (EventBus.Instance) Object.DestroyImmediate(EventBus.Instance.gameObject);
        SaveService.SetDefault(_originalSave);
    }

    protected T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); _spawned.Add(o); return o; }
    protected GameObject Track(GameObject go) { _spawned.Add(go); return go; }

    internal TutorialTestRunner CreateRunner(string key = null)
    {
        var r = Track(new GameObject("runner")).AddComponent<TutorialTestRunner>();
        r.Setup(new List<TutorialStep>(Steps), UI, key: key);
        return r;
    }

    /// <summary>Completes the active step, on whatever condition instance it runs.</summary>
    internal static void Complete(TutorialTestRunner r)
    {
        ((FakeCondition)r.CurrentCondition).Done = true;
        r.Tick();
    }
}
