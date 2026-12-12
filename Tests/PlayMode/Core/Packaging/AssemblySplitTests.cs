using System.IO;
using System.Linq;
using UnityEngine;
using NUnit.Framework;
using ErccDev.Foundation.Bootstrap;
using ErccDev.Foundation.Cameras;
using ErccDev.Foundation.Core.Bootstrap;
using ErccDev.Foundation.Loader;

/// <summary>The optional modules live in their own assemblies, so core no longer pulls Addressables or Cinemachine.</summary>
public class AssemblySplitTests
{
    private static string[] CoreReferences()
        => typeof(FoundationRoot).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

    [Test] public void Core_Does_Not_Reference_Cinemachine() => CollectionAssert.DoesNotContain(CoreReferences(), "Unity.Cinemachine");
    [Test] public void Core_Does_Not_Reference_Addressables() => CollectionAssert.DoesNotContain(CoreReferences(), "Unity.Addressables");
    [Test] public void Core_Does_Not_Reference_ResourceManager() => CollectionAssert.DoesNotContain(CoreReferences(), "Unity.ResourceManager");
    [Test] public void Core_Does_Not_Reference_Optional_Modules()
    {
        var refs = CoreReferences();
        CollectionAssert.DoesNotContain(refs, "ErccDev.Foundation.Loader");
        CollectionAssert.DoesNotContain(refs, "ErccDev.Foundation.Cameras");
        CollectionAssert.DoesNotContain(refs, "ErccDev.Foundation.Bootstrap");
    }

    [Test] public void Loader_Lives_In_Its_Own_Assembly()    => Assert.AreEqual("ErccDev.Foundation.Loader",    typeof(SceneLoader).Assembly.GetName().Name);
    [Test] public void Cameras_Live_In_Their_Own_Assembly()  => Assert.AreEqual("ErccDev.Foundation.Cameras",   typeof(CameraShakerBase).Assembly.GetName().Name);
    [Test] public void Bootstrap_Lives_In_Its_Own_Assembly() => Assert.AreEqual("ErccDev.Foundation.Bootstrap", typeof(SplashScreenControllerBase).Assembly.GetName().Name);

    // The referenced-assemblies list only holds what the IL uses, so also check the asmdef itself.
    [Test]
    public void Core_Asmdef_Does_Not_List_Optional_Dependencies()
    {
        var found = Directory.GetFiles(Application.dataPath, "ErccDev.Foundation.asmdef", SearchOption.AllDirectories);
        if (found.Length == 0) Assert.Ignore("Package is not under Assets/ (read-only package cache).");

        var json = File.ReadAllText(found[0]);
        StringAssert.DoesNotContain("Unity.Cinemachine", json);
        StringAssert.DoesNotContain("Unity.Addressables", json);
        StringAssert.DoesNotContain("Unity.ResourceManager", json);
    }

    // The Editor menu reaches the loader by this name (it has no hard reference): keep it resolvable.
    [Test]
    public void Loader_Type_Name_Used_By_The_Editor_Menu_Resolves()
        => Assert.IsNotNull(System.Type.GetType("ErccDev.Foundation.Loader.SceneLoader, ErccDev.Foundation.Loader"));
}
