using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ErccDev.Foundation.Core.Tutorial;
using ErccDev.Foundation.Core.Tutorial.UGUI;

// Setup shared by the tutorial UI tests.

internal class UGUITestRunner : TutorialRunnerBase
{
    public void Setup(List<TutorialStep> s, MonoBehaviour uiMb = null, bool clone = false)
    {
        steps = s; uiProvider = uiMb; cloneConditions = clone;
        ui = uiMb as ITutorialStepUI;
    }
    public void Tick() => Update();
    public void End()  => EndTutorial();   // as a subclass may, mid-step
}

/// <summary>Builds targets, steps and runners, and destroys them after each test.</summary>
internal class TutorialScene
{
    private readonly List<Object> _spawned = new();

    public T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); _spawned.Add(o); return o; }
    public GameObject Track(GameObject go) { _spawned.Add(go); return go; }

    public void Clear()
    {
        for (int i = _spawned.Count - 1; i >= 0; i--) if (_spawned[i]) Object.DestroyImmediate(_spawned[i]);
        _spawned.Clear();
    }

    /// <summary>A screen space overlay canvas with one unit per pixel.</summary>
    public RectTransform Canvas()
    {
        var go = Track(new GameObject("canvas", typeof(Canvas), typeof(GraphicRaycaster)));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        return (RectTransform)go.transform;
    }

    public TutorialTarget UITarget(string id, Transform parent, Vector2 position, bool button = true)
    {
        var go = Track(new GameObject(id, typeof(RectTransform), typeof(Image)));
        go.SetActive(false);
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(100f, 60f);
        if (button) go.AddComponent<Button>();
        var target = go.AddComponent<TutorialTarget>();
        target.Id = id;
        go.SetActive(true);
        return target;
    }

    public Camera WorldCamera()
    {
        var camera = Track(new GameObject("camera")).AddComponent<Camera>();
        camera.transform.position = new Vector3(0f, 0f, -10f);
        camera.orthographic       = true;
        camera.orthographicSize   = 5f;
        return camera;
    }

    public TutorialTarget WorldTarget(string id, Camera camera, Vector3 position)
    {
        var go = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
        go.SetActive(false);
        go.transform.position = position;
        var target = go.AddComponent<TutorialTarget>();
        target.Id          = id;
        target.WorldCamera = camera;
        go.SetActive(true);
        return target;
    }

    public TutorialStep Step(string targetId, TutorialCondition condition = null)
    {
        var step = Make<TutorialStep>();
        step.stepId          = targetId;
        step.targetId        = targetId;
        step.instructionText = "Tap " + targetId;
        step.condition       = condition ? condition : Make<TargetTappedCondition>();
        return step;
    }

    public UGUITestRunner Runner(MonoBehaviour ui, bool clone, params TutorialStep[] steps)
    {
        var runner = Track(new GameObject("runner")).AddComponent<UGUITestRunner>();
        runner.Setup(new List<TutorialStep>(steps), ui, clone);
        return runner;
    }

    /// <summary>A pointer click as the event system sends it, so a disabled button ignores it.</summary>
    public static void Click(Component target)
        => ExecuteEvents.Execute(target.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
                                 ExecuteEvents.pointerClickHandler);
}
