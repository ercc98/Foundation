using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ErccDev.Foundation.Input.Editor;
using ErccDev.Foundation.Input.UGUI;
using ErccDev.Foundation.UI;

/// <summary>The shipped prefabs load complete, and the menu puts them in a scene that can use them.</summary>
public class InputPrefabTests
{
    private static readonly string[] Names = { "VirtualJoystick", "TouchButton", "TouchControls" };

    private HashSet<GameObject> _before;

    [SetUp]    public void SetUp()    => _before = new HashSet<GameObject>(SceneManager.GetActiveScene().GetRootGameObjects());

    [TearDown]
    public void TearDown()
    {
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            if (!_before.Contains(root)) Object.DestroyImmediate(root);
    }

    [TestCaseSource(nameof(Names))]
    public void Prefab_Loads_With_No_Missing_Script(string name)
    {
        var prefab = InputMenu.LoadPrefab(name);
        Assert.IsNotNull(prefab, name);

        foreach (var child in prefab.GetComponentsInChildren<Transform>(true))
            Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject), child.name);

        Assert.IsEmpty(prefab.GetComponentsInChildren<LayoutGroup>(true), "No layout groups.");
    }

    // A canvas drives its own scale only at the root: saved at zero, a prefab placed under another one is invisible.
    [TestCaseSource(nameof(Names))]
    public void Prefab_Root_Has_Unit_Scale(string name)
        => Assert.AreEqual(Vector3.one, InputMenu.LoadPrefab(name).transform.localScale);

    [TestCaseSource(nameof(Names))]
    public void Instantiated_Controls_Have_A_Nonzero_Scale(string name)
    {
        var prefab = InputMenu.LoadPrefab(name);
        var canvas = new GameObject("Canvas", typeof(Canvas));

        var atRoot = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var nested = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
        Canvas.ForceUpdateCanvases();

        // The root Canvas of the scene drives the scale of what has its own, so only the local one of the nested copy counts.
        if (atRoot.GetComponent<Canvas>() != null) Assert.AreNotEqual(Vector3.zero, atRoot.transform.localScale, "at the root");
        Assert.AreNotEqual(Vector3.zero, nested.transform.localScale, "under a canvas");
    }

    [Test]
    public void An_EventSystem_Without_The_Input_System_Module_Is_Reported_Not_Changed()
    {
        var events = new GameObject("Legacy", typeof(EventSystem), typeof(StandaloneInputModule));
        LogAssert.Expect(LogType.Warning, new Regex("InputSystemUIInputModule"));

        InputMenu.CreateTouchButton();

        Assert.IsNotNull(events.GetComponent<StandaloneInputModule>());
        Assert.AreEqual(1, events.GetComponents<BaseInputModule>().Length);
    }

    [Test]
    public void Touch_Controls_Are_Wired()
    {
        var prefab = InputMenu.LoadPrefab("TouchControls");
        var input  = new SerializedObject(prefab.GetComponent<TouchGamepadInput>());

        Assert.IsNotNull(input.FindProperty("move").objectReferenceValue);
        Assert.AreEqual(2, input.FindProperty("buttons").arraySize);
        Assert.IsNotNull(prefab.GetComponentInChildren<SafeAreaFitter>(true));

        var controls = (GameObject)new SerializedObject(prefab.GetComponent<TouchControlsVisibility>()).FindProperty("controls").objectReferenceValue;
        Assert.IsNotNull(controls);
        Assert.AreNotSame(prefab, controls);
    }

    [Test]
    public void Buttons_Are_At_Least_160_Units()
    {
        foreach (var button in InputMenu.LoadPrefab("TouchControls").GetComponentsInChildren<TouchButton>(true))
        {
            var size = ((RectTransform)button.transform).sizeDelta;
            Assert.GreaterOrEqual(Mathf.Min(size.x, size.y), 160f, button.name);
        }
    }

    [Test]
    public void The_Menu_Creates_One_EventSystem_And_Never_A_Second()
    {
        int before = Count<EventSystem>();

        Assert.IsNotNull(InputMenu.CreateTouchControls());
        Assert.IsNotNull(InputMenu.CreateTouchButton());
        Assert.IsNotNull(InputMenu.CreateVirtualJoystick());

        Assert.AreEqual(Mathf.Max(before, 1), Count<EventSystem>());
    }

    [Test]
    public void A_Button_Goes_Under_A_Canvas()
    {
        var button = InputMenu.CreateTouchButton();

        Assert.IsNotNull(button.GetComponentInParent<Canvas>());
        Assert.IsNotNull(PrefabUtility.GetCorrespondingObjectFromSource(button));
    }

    private static int Count<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsSortMode.None).Length;
}
