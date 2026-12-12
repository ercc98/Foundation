using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using ErccDev.Foundation.Core.Achievements;
using ErccDev.Foundation.Core.Bootstrap;
using ErccDev.Foundation.Core.Collection;
using ErccDev.Foundation.Editor;

/// <summary>Editor menu items: Create Foundation Root and the id validator.</summary>
public class FoundationMenuTests
{
    private const string Dir = "Assets/_FoundationMenuTests";

    [SetUp]
    public void SetUp() { if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets", "_FoundationMenuTests"); }

    [TearDown]
    public void TearDown()
    {
        LogAssert.ignoreFailingMessages = false;   // a failed test must not leak the flag
        foreach (var root in Object.FindObjectsByType<FoundationRoot>(FindObjectsSortMode.None)) Object.DestroyImmediate(root.gameObject);
        if (LoaderType != null) foreach (var l in Object.FindObjectsByType(LoaderType, FindObjectsSortMode.None)) Object.DestroyImmediate(((Component)l).gameObject);
        AssetDatabase.DeleteAsset(Dir);
    }

    // Loader is optional (Addressables), so the test assembly finds it by name like the menu does.
    private static System.Type LoaderType => System.Type.GetType("ErccDev.Foundation.Loader.SceneLoader, ErccDev.Foundation.Loader");

    private static T Slot<T>(Object owner, string field) where T : Object
        => new SerializedObject(owner).FindProperty(field).objectReferenceValue as T;

    // ---------- Create Foundation Root ----------
    [Test]
    public void CreateFoundationRoot_Adds_A_Root_To_The_Scene()
    {
        var root = FoundationMenu.CreateFoundationRoot();

        Assert.IsNotNull(root);
        Assert.AreEqual(1, Object.FindObjectsByType<FoundationRoot>(FindObjectsSortMode.None).Length);
    }

    [Test]
    public void CreateFoundationRoot_Wires_The_Loader_Through_Reflection()
    {
        var root   = FoundationMenu.CreateFoundationRoot();
        var loader = Slot<GameObject>(root, "loader");
        if (LoaderType == null) { Assert.IsNull(loader, "No Loader assembly: the slot stays empty."); return; }

        Assert.IsNotNull(loader, "The loader slot should be assigned when the Loader assembly exists.");
        Assert.IsNotNull(loader.GetComponent(LoaderType));
        Assert.IsNull(loader.transform.parent, "The loader must be its own root (it persists itself).");
    }

    [Test]
    public void CreateFoundationRoot_Reuses_An_Existing_Root()
    {
        var first  = FoundationMenu.CreateFoundationRoot();
        var second = FoundationMenu.CreateFoundationRoot();

        Assert.AreSame(first, second);
        Assert.AreEqual(1, Object.FindObjectsByType<FoundationRoot>(FindObjectsSortMode.None).Length);
    }

    // ---------- Validate ids ----------
    private static void MakeCatalog(string name, params string[] ids)
    {
        var list = new List<CollectionEntryDefinition>();
        foreach (var id in ids)
        {
            var e = ScriptableObject.CreateInstance<CollectionEntryDefinition>();
            e.entryId = id;
            AssetDatabase.CreateAsset(e, $"{Dir}/{name}_{list.Count}.asset");
            list.Add(e);
        }
        var c = ScriptableObject.CreateInstance<CollectionCatalog>();
        typeof(CollectionCatalog).GetField("entries", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(c, list);
        AssetDatabase.CreateAsset(c, $"{Dir}/{name}.asset");
        AssetDatabase.SaveAssets();
    }

    private static void MakeAchievement(string name, string id)
    {
        var a = ScriptableObject.CreateInstance<AchievementDefinition>();
        a.achievementId = id;
        AssetDatabase.CreateAsset(a, $"{Dir}/{name}.asset");
    }

    [Test]
    public void ValidateIds_Reports_A_Duplicate_Catalog_Entry()
    {
        LogAssert.ignoreFailingMessages = true;
        int before = FoundationMenu.ValidateIds();
        MakeCatalog("Dup", "x", "x");
        int after = FoundationMenu.ValidateIds();
        LogAssert.ignoreFailingMessages = false;

        Assert.AreEqual(before + 1, after);
    }

    [Test]
    public void ValidateIds_Reports_Duplicate_Achievement_Ids_Across_Assets()
    {
        LogAssert.ignoreFailingMessages = true;
        int before = FoundationMenu.ValidateIds();
        MakeAchievement("A1", "same");
        MakeAchievement("A2", "same");
        int after = FoundationMenu.ValidateIds();
        LogAssert.ignoreFailingMessages = false;

        Assert.AreEqual(before + 1, after);
    }

    [Test]
    public void ValidateIds_Ignores_Unique_Ids()
    {
        LogAssert.ignoreFailingMessages = true;
        int before = FoundationMenu.ValidateIds();
        MakeCatalog("Ok", "a", "b");
        MakeAchievement("U1", "u1");
        MakeAchievement("U2", "u2");
        int after = FoundationMenu.ValidateIds();
        LogAssert.ignoreFailingMessages = false;

        Assert.AreEqual(before, after);
    }
}
