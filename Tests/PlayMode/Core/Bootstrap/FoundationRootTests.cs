using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Audio;
using ErccDev.Foundation.Core.Bootstrap;
using ErccDev.Foundation.Core.Events;
using ErccDev.Foundation.Core.Notifications;
using ErccDev.Foundation.Core.Save;

public class FoundationRootTests
{
    private class TestAudio : AudioManagerBase { }
    private class MarkerBehaviour : MonoBehaviour { }

    private class FakeSave : MonoBehaviour, ISaveService
    {
        public void SaveSO<T>(T data, string fileName, bool pretty = true) where T : ScriptableObject { }
        public void LoadSO<T>(T data, string fileName) where T : ScriptableObject { }
        public void SaveAllSO(List<ScriptableObject> dataObjects, string fileName, bool pretty = true) { }
        public void LoadAllSO(List<ScriptableObject> dataObjects, string fileName) { }
        public void SaveObject<T>(T data, string fileName, bool pretty = true) { }
        public bool TryLoadObject<T>(string fileName, out T data) { data = default; return false; }
    }

    private readonly List<GameObject> _made = new();

    [TearDown]
    public void TearDown()
    {
        foreach (var go in _made) if (go) Object.DestroyImmediate(go);
        _made.Clear();
        if (EventBus.Instance) Object.DestroyImmediate(EventBus.Instance.gameObject);
        FoundationRoot.AutoCreate = false;
    }

    private GameObject Make(string name, bool active = true)
    {
        var go = new GameObject(name);
        go.SetActive(active);
        _made.Add(go);
        return go;
    }

    private static void Wire(object target, string field, object value)
    {
        var f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.IsNotNull(f, $"Field {field} not found.");
        f.SetValue(target, value);
    }

    /// <summary>Builds a root inactive, lets the test wire slots, then activates it (Awake runs on activation).</summary>
    private FoundationRoot MakeRoot(System.Action<FoundationRoot> wire = null)
    {
        var go   = Make("FoundationRoot", active: false);
        var root = go.AddComponent<FoundationRoot>();
        wire?.Invoke(root);
        go.SetActive(true);
        return root;
    }

    [Test]
    public void Awake_Registers_Instance_And_Creates_EventBus()
    {
        var root = MakeRoot();

        Assert.AreSame(root, FoundationRoot.Instance);
        Assert.IsNotNull(EventBus.Instance, "The EventBus step should create the bus.");
    }

    [Test]
    public void Existing_EventBus_Is_Reused_Not_Duplicated()
    {
        var existing = Make("EventBus").AddComponent<EventBus>();

        MakeRoot();

        Assert.AreSame(existing, EventBus.Instance);
        Assert.AreEqual(1, Object.FindObjectsByType<EventBus>(FindObjectsSortMode.None).Length);
    }

    [Test]
    public void EventBus_Step_Can_Be_Turned_Off()
    {
        MakeRoot(r => Wire(r, "createEventBus", false));

        Assert.IsTrue(EventBus.Instance == null);   // Unity null: a destroyed leftover is not a bus
    }

    [UnityTest]
    public IEnumerator Duplicate_Root_Destroys_Itself()
    {
        var first  = MakeRoot();
        var second = MakeRoot();
        yield return null;   // Destroy is deferred to the end of the frame

        Assert.AreSame(first, FoundationRoot.Instance);
        Assert.IsTrue(second == null, "The second root should destroy itself.");
    }

    [Test]
    public void Assigned_Save_Service_Becomes_Default()
    {
        var save = Make("Save").AddComponent<FakeSave>();
        var before = SaveService.Default;

        try
        {
            MakeRoot(r => Wire(r, "saveService", save));
            Assert.AreSame(save, SaveService.Default);
        }
        finally { SaveService.SetDefault(before); }
    }

    [Test]
    public void Assigned_Save_Service_Object_Survives_Scene_Loads()
    {
        var save   = Make("Save").AddComponent<FakeSave>();
        var before = SaveService.Default;

        try
        {
            MakeRoot(r => Wire(r, "saveService", save));
            Assert.AreEqual("DontDestroyOnLoad", save.gameObject.scene.name, "The save object must persist like the root does.");
        }
        finally { SaveService.SetDefault(before); }
    }

    [Test]
    public void Non_Save_Component_In_Save_Slot_Is_Ignored()
    {
        var plain  = Make("Plain").AddComponent<MarkerBehaviour>();
        var before = SaveService.Default;

        MakeRoot(r => Wire(r, "saveService", plain));

        Assert.AreSame(before, SaveService.Default);
    }

    [Test]
    public void Scene_Notification_Manager_Is_Used_In_Place()
    {
        var mgr = Make("Notifications").AddComponent<NotificationManagerBase>();

        MakeRoot(r => Wire(r, "notifications", mgr));

        Assert.AreSame(mgr, NotificationService.Default);
        Assert.AreEqual(1, Object.FindObjectsByType<NotificationManagerBase>(FindObjectsSortMode.None).Length);
    }

    [Test]
    public void Scene_Audio_Manager_Is_Used_In_Place_And_Not_Duplicated()
    {
        var audio = Make("Audio").AddComponent<TestAudio>();

        MakeRoot(r => Wire(r, "audioManager", audio));

        Assert.AreEqual(1, Object.FindObjectsByType<TestAudio>(FindObjectsSortMode.None).Length);
    }

    [Test]
    public void Scene_Loader_Object_Is_Used_In_Place()
    {
        var loader = Make("LoaderObject");

        MakeRoot(r => Wire(r, "loader", loader));

        Assert.IsTrue(loader != null && loader.activeSelf, "A scene loader object must not be replaced or destroyed.");
        Assert.AreEqual(1, GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name == "LoaderObject"));
    }

    [Test]
    public void Empty_Root_Wires_Nothing_Else()
    {
        var before = NotificationService.Default;

        MakeRoot();

        Assert.AreSame(before, NotificationService.Default, "Unassigned slots must not touch the facades.");
        Assert.AreEqual(0, Object.FindObjectsByType<AudioManagerBase>(FindObjectsSortMode.None).Length);
    }

    [Test]
    public void AutoCreate_Is_Off_By_Default()
    {
        Assert.IsFalse(FoundationRoot.AutoCreate);
    }

    // ---------- Prefab assets (Resources/FoundationRootTests) ----------
    [Test]
    public void Prefab_Asset_In_A_Slot_Is_Instantiated_As_Its_Own_Root()
    {
        var prefab = Resources.Load<GameObject>("FoundationRootTests/AdoptProbe");
        Assert.IsNotNull(prefab, "Test prefab missing.");

        MakeRoot(r => Wire(r, "loader", prefab));

        var clone = GameObject.Find("AdoptProbe(Clone)");
        if (clone) _made.Add(clone);   // register before asserting so a failure cannot leak it
        Assert.IsNotNull(clone, "A prefab slot should be instantiated.");
        Assert.IsNull(clone.transform.parent, "It must be a root object so DontDestroyOnLoad works.");
    }

    [Test]
    public void TryAutoCreate_Spawns_The_Root_From_Resources()
    {
        Assert.IsTrue(FoundationRoot.TryAutoCreate("FoundationRootTests/RootProbe"));
        Assert.IsNotNull(FoundationRoot.Instance);
        _made.Add(FoundationRoot.Instance.gameObject);
    }

    [Test]
    public void TryAutoCreate_Does_Nothing_When_A_Root_Exists_Or_Prefab_Is_Missing()
    {
        Assert.IsFalse(FoundationRoot.TryAutoCreate("FoundationRootTests/DoesNotExist"));

        MakeRoot();
        Assert.IsFalse(FoundationRoot.TryAutoCreate("FoundationRootTests/RootProbe"));
    }
}
