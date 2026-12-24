using System.IO;
using System.Linq;
using UnityEngine;
using NUnit.Framework;
using ErccDev.Foundation.Core.Bootstrap;

/// <summary>Core stays free of the optional modules; this runs whatever optional packages are installed.</summary>
public class CoreAssemblyTests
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
        CollectionAssert.DoesNotContain(refs, "ErccDev.Foundation.Tutorial");
        CollectionAssert.DoesNotContain(refs, "ErccDev.Foundation.Haptics");
    }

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
        StringAssert.DoesNotContain("ErccDev.Foundation.Tutorial", json);
        StringAssert.DoesNotContain("ErccDev.Foundation.Haptics", json);
    }
}
