using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;
using UnityEngine;

/// <summary>The optional assemblies compile only when their package is installed (versionDefines + defineConstraints).</summary>
public class AssemblyGatingTests
{
    [Serializable] private class VersionDefine { public string name, expression, define; }
    [Serializable] private class Asmdef { public string name; public string[] references, defineConstraints; public VersionDefine[] versionDefines; }

    private static string AssetPathOf(string assemblyName)
    {
        var guid = AssetDatabase.FindAssets(assemblyName + " t:AssemblyDefinitionAsset")
                                .FirstOrDefault(g => AssetDatabase.GUIDToAssetPath(g).EndsWith("/" + assemblyName + ".asmdef"));
        Assert.IsNotNull(guid, assemblyName + ".asmdef not found");
        return AssetDatabase.GUIDToAssetPath(guid);
    }

    // Works both embedded (Assets/...) and installed through UPM (Packages/... resolves into the package cache).
    private static string DiskPath(string assetPath)
    {
        var info = PackageInfo.FindForAssetPath(assetPath);
        return info == null ? assetPath : System.IO.Path.Combine(info.resolvedPath, assetPath.Substring(info.assetPath.Length + 1));
    }

    private static Asmdef Load(string assemblyName)
        => JsonUtility.FromJson<Asmdef>(System.IO.File.ReadAllText(DiskPath(AssetPathOf(assemblyName))));

    [TestCase("ErccDev.Foundation.Cameras",   "com.unity.cinemachine",  "FOUNDATION_CINEMACHINE")]
    [TestCase("ErccDev.Foundation.Loader",    "com.unity.addressables", "FOUNDATION_ADDRESSABLES")]
    [TestCase("ErccDev.Foundation.Bootstrap", "com.unity.addressables", "FOUNDATION_ADDRESSABLES")]
    [TestCase("ErccDev.Foundation.Save.Newtonsoft", "com.unity.nuget.newtonsoft-json", "FOUNDATION_NEWTONSOFT")]
    [TestCase("ErccDev.Foundation.Input.UGUI", "com.unity.ugui", "FOUNDATION_UGUI")]
    [TestCase("ErccDev.Foundation.Input.Editor", "com.unity.ugui", "FOUNDATION_UGUI")]
    [TestCase("ErccDev.Foundation.Tutorial.UGUI", "com.unity.ugui", "FOUNDATION_UGUI")]
    [TestCase("ErccDev.Foundation.Tutorial.Editor", "com.unity.ugui", "FOUNDATION_UGUI")]
    [TestCase("ErccDev.Foundation.UI.UGUI", "com.unity.ugui", "FOUNDATION_UGUI")]
    [TestCase("ErccDev.Foundation.UI.Editor", "com.unity.ugui", "FOUNDATION_UGUI")]
    [TestCase("ErccDev.Foundation.UI.Screens", "com.unity.ugui", "FOUNDATION_UGUI")]
    [TestCase("ErccDev.Foundation.Loader.UGUI", "com.unity.ugui", "FOUNDATION_UGUI")]
    [TestCase("ErccDev.Foundation.Loader.UGUI", "com.unity.addressables", "FOUNDATION_ADDRESSABLES")]
    public void Optional_Assembly_Is_Gated_By_Its_Package(string assembly, string package, string define)
    {
        var asmdef = Load(assembly);
        CollectionAssert.Contains(asmdef.defineConstraints, define);
        Assert.IsTrue(asmdef.versionDefines.Any(v => v.name == package && v.define == define && !string.IsNullOrEmpty(v.expression)));
    }

    [Test]
    public void Core_Assembly_Is_Not_Gated_And_Package_Does_Not_Require_The_Optional_Packages()
    {
        Assert.IsEmpty(Load("ErccDev.Foundation").defineConstraints);

        var root = PackageInfo.FindForAssetPath(AssetPathOf("ErccDev.Foundation"))?.resolvedPath
                   ?? System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(AssetPathOf("ErccDev.Foundation")));
        var pkg  = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "package.json"));
        StringAssert.DoesNotContain("com.unity.cinemachine", pkg);
        StringAssert.DoesNotContain("com.unity.addressables", pkg);
        StringAssert.DoesNotContain("com.unity.nuget.newtonsoft-json", pkg);
        StringAssert.DoesNotContain("com.unity.ugui", pkg);
    }

    // ---------- Input is standalone (a future package of its own) ----------

    [Test]
    public void Input_Assembly_Is_Not_Gated_And_References_No_Other_Foundation_Assembly()
    {
        var asmdef = Load("ErccDev.Foundation.Input");
        Assert.IsEmpty(asmdef.defineConstraints);
        CollectionAssert.Contains(asmdef.references, "Unity.InputSystem");
        Assert.IsEmpty(FoundationReferences(asmdef), "Input must stay standalone.");
    }

    [Test]
    public void Core_Assembly_Does_Not_Reference_Input_Nor_The_Input_System()
    {
        var references = Load("ErccDev.Foundation").references;
        CollectionAssert.DoesNotContain(references, "Unity.InputSystem");
        CollectionAssert.DoesNotContain(references, "ErccDev.Foundation.Input");
    }

    [Test]
    public void Input_UGUI_Assembly_References_Only_Input_Among_Foundation_Assemblies()
        => CollectionAssert.AreEqual(new[] { "ErccDev.Foundation.Input" }, FoundationReferences(Load("ErccDev.Foundation.Input.UGUI")));

    [Test]
    public void Tutorial_UGUI_Assembly_References_Only_Tutorial_And_Shared_Among_Foundation_Assemblies()
        => CollectionAssert.AreEquivalent(new[] { "ErccDev.Foundation.Shared", "ErccDev.Foundation.Tutorial" },
                                          FoundationReferences(Load("ErccDev.Foundation.Tutorial.UGUI")));

    [Test]
    public void Save_Editor_Assembly_References_Only_Save_And_Is_Not_Gated()
    {
        var asmdef = Load("ErccDev.Foundation.Save.Editor");
        CollectionAssert.AreEqual(new[] { "ErccDev.Foundation.Save" }, asmdef.references);
        Assert.IsEmpty(asmdef.defineConstraints);
    }

    [TestCase("ErccDev.Foundation.UI")]
    [TestCase("ErccDev.Foundation.Haptics")]
    public void Assembly_References_No_Foundation_Assembly(string assembly)
        => Assert.IsEmpty(FoundationReferences(Load(assembly)));

    [Test]
    public void Input_Haptics_References_Exactly_Input_And_Haptics()
        => CollectionAssert.AreEquivalent(new[] { "ErccDev.Foundation.Input", "ErccDev.Foundation.Haptics" },
                                          Load("ErccDev.Foundation.Input.Haptics").references);

    [Test]
    public void Only_Input_Assemblies_Reference_Input()
    {
        var offenders = AssetDatabase.FindAssets("ErccDev.Foundation t:AssemblyDefinitionAsset")
                                     .Select(g => System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)))
                                     .Where(n => n.StartsWith("ErccDev.Foundation") && !n.StartsWith("ErccDev.Foundation.Input"))
                                     .Where(n => FoundationReferences(Load(n)).Any(r => r.StartsWith("ErccDev.Foundation.Input")));
        CollectionAssert.IsEmpty(offenders);
    }

    [Test]
    public void UI_UGUI_References_Only_Audio_And_Haptics_Among_Foundation_Assemblies()
        => CollectionAssert.AreEquivalent(new[] { "ErccDev.Foundation.Audio", "ErccDev.Foundation.Haptics" },
                                          FoundationReferences(Load("ErccDev.Foundation.UI.UGUI")));

    [Test]
    public void UI_Screens_References_Core_Shared_Audio_Haptics_And_The_Kit_Among_Foundation_Assemblies()
        => CollectionAssert.AreEquivalent(new[] { "ErccDev.Foundation", "ErccDev.Foundation.Shared", "ErccDev.Foundation.Audio",
                                                  "ErccDev.Foundation.Haptics", "ErccDev.Foundation.UI.UGUI" },
                                          FoundationReferences(Load("ErccDev.Foundation.UI.Screens")));

    // UI holds only SafeAreaFitter, which prefabs of any module may use.
    [Test]
    public void No_Assembly_References_UI()
    {
        var offenders = AssetDatabase.FindAssets("ErccDev.Foundation t:AssemblyDefinitionAsset")
                                     .Select(g => System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)))
                                     .Where(n => n.StartsWith("ErccDev.Foundation") && !n.EndsWith(".Tests"))
                                     .Where(n => FoundationReferences(Load(n)).Contains("ErccDev.Foundation.UI"));
        CollectionAssert.IsEmpty(offenders);
    }

    private static string[] FoundationReferences(Asmdef asmdef)
        => (asmdef.references ?? Array.Empty<string>()).Where(r => r.StartsWith("ErccDev.Foundation")).ToArray();
}
