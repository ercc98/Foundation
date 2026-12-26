using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using ErccDev.Foundation.Core.Tutorial;
using ErccDev.Foundation.Core.Tutorial.UGUI;
using ErccDev.Foundation.Tutorial.Editor;

/// <summary>The shipped prefab is wired, and the menu creates it and marks targets.</summary>
public class TutorialMenuTests
{
    private HashSet<GameObject> _before;

    [SetUp]
    public void SetUp() => _before = new HashSet<GameObject>(SceneManager.GetActiveScene().GetRootGameObjects());

    [TearDown]
    public void TearDown()
    {
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (_before.Contains(root)) continue;

            // The test runner undoes what is left on the undo stack when it ends, which would bring the object back.
            foreach (var component in root.GetComponentsInChildren<Component>(true)) Undo.ClearUndo(component);
            Undo.ClearUndo(root);
            Object.DestroyImmediate(root);
        }
    }

    private static GameObject Prefab()
    {
        var prefab = TutorialMenu.LoadPrefab();
        Assert.IsNotNull(prefab, "Tutorial.prefab not found");
        return prefab;
    }

    [Test]
    public void The_Prefab_Has_No_Missing_Script()
    {
        foreach (var t in Prefab().GetComponentsInChildren<Transform>(true))
            Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), t.name);
    }

    [Test]
    public void The_Runner_Shows_Its_Steps_With_The_Overlay()
    {
        var prefab = Prefab();
        var runner = new SerializedObject(prefab.GetComponent<TutorialRunnerBase>());

        Assert.AreSame(prefab.GetComponent<TutorialOverlay>(), runner.FindProperty("uiProvider").objectReferenceValue);
        Assert.IsTrue(runner.FindProperty("autoStart").boolValue);
        Assert.IsTrue(runner.FindProperty("cloneConditions").boolValue);
        Assert.AreEqual(0, runner.FindProperty("steps").arraySize);
    }

    [Test]
    public void The_Overlay_Has_Every_Part()
    {
        var overlay = new SerializedObject(Prefab().GetComponent<TutorialOverlay>());

        foreach (var field in new[] { "dimmer", "frame", "bubble", "label", "hand", "skipButton", "runner" })
            Assert.IsNotNull(overlay.FindProperty(field).objectReferenceValue, field);
    }

    [Test]
    public void The_Bubble_And_The_Skip_Button_Are_Inside_The_Safe_Area()
    {
        var safe = Prefab().GetComponentsInChildren<MonoBehaviour>(true).Single(c => c.GetType().Name == "SafeAreaFitter");

        Assert.IsNotNull(safe.transform.Find("Bubble"));
        Assert.IsNotNull(safe.transform.Find("Skip"));
        Assert.IsNull(safe.transform.Find("Dimmer"));
    }

    [Test]
    public void The_Instance_Keeps_Its_Scale_Also_Under_Another_Canvas()
    {
        Assert.AreEqual(Vector3.one, Prefab().transform.localScale);

        var parent   = new GameObject("canvas", typeof(Canvas));
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(), parent.transform);

        Assert.AreEqual(Vector3.one, instance.transform.localScale);
    }

    private static int EventSystems()
        => Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

    [Test]
    public void The_Menu_Adds_One_EventSystem_And_Never_A_Second()
    {
        int before = EventSystems();

        Assert.IsNotNull(TutorialMenu.CreateTutorial());
        TutorialMenu.CreateTutorial();

        Assert.AreEqual(Mathf.Max(before, 1), EventSystems());
    }

    [Test]
    public void Mark_As_Target_Sets_The_Name_As_Id_And_Can_Be_Undone()
    {
        var go = new GameObject("PlayButton");
        Undo.IncrementCurrentGroup();

        var target = TutorialMenu.MarkAsTarget(go);
        Assert.AreEqual("PlayButton", new SerializedObject(target).FindProperty("targetId").stringValue);

        Undo.PerformUndo();
        Assert.IsNull(go.GetComponent<TutorialTarget>());
    }

    [Test]
    public void Mark_As_Target_Keeps_An_Existing_Id()
    {
        var go     = new GameObject("a");
        var target = TutorialMenu.MarkAsTarget(go);
        go.name = "b";

        Assert.AreSame(target, TutorialMenu.MarkAsTarget(go));
        Assert.AreEqual("a", new SerializedObject(target).FindProperty("targetId").stringValue);
    }
}
