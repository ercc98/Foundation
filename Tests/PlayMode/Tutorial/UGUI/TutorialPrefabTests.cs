#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Tutorial;
using ErccDev.Foundation.Core.Tutorial.UGUI;

/// <summary>The shipped prefab plays a tutorial from start to end by clicking the targets.</summary>
public class TutorialPrefabTests
{
    private readonly TutorialScene _scene = new();

    [TearDown]
    public void TearDown() => _scene.Clear();

    private static GameObject Prefab()
        => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.FindAssets("Tutorial t:Prefab")
                                                                  .Select(AssetDatabase.GUIDToAssetPath)
                                                                  .First(p => p.EndsWith("/Tutorial/UGUI/Prefabs/Tutorial.prefab")));

    /// <summary>What a finger at the center of the target would hit.</summary>
    private static GameObject TopmostAt(TutorialTarget target)
    {
        Assert.IsTrue(target.TryGetScreenRect(out var rect));
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = rect.center }, hits);
        return hits.Count > 0 ? hits[0].gameObject : null;
    }

    [UnityTest]
    public IEnumerator Two_Steps_Play_To_The_End_By_Clicking_The_Targets()
    {
        if (!EventSystem.current) _scene.Track(new GameObject("events", typeof(EventSystem), typeof(InputSystemUIInputModule)));
        var canvas = _scene.Canvas();
        var first  = _scene.UITarget("first", canvas, new Vector2(150f, 120f));
        var second = _scene.UITarget("second", canvas, new Vector2(300f, 220f));

        var go     = _scene.Track(Object.Instantiate(Prefab()));
        var runner = go.GetComponent<TutorialRunnerBase>();
        typeof(TutorialRunnerBase).GetField("steps", BindingFlags.Instance | BindingFlags.NonPublic)
                                  .SetValue(runner, new List<TutorialStep> { _scene.Step("first"), _scene.Step("second") });
        bool ended = false;
        runner.Ended += _ => ended = true;

        foreach (var target in new[] { first, second })
        {
            yield return null;
            yield return null;
            Assert.AreEqual(target.Id, runner.CurrentStep?.targetId);
            Assert.AreSame(target.gameObject, TopmostAt(target), "the hole lets the tap through");
            TutorialScene.Click(target);
            yield return null;
        }

        Assert.IsTrue(ended);
        Assert.IsNull(runner.CurrentStep);
        Assert.IsFalse(go.GetComponentInChildren<TutorialDimmer>(true).enabled);
    }
}
#endif
