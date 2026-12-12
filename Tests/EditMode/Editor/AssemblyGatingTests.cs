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
    [Serializable] private class Asmdef { public string name; public string[] defineConstraints; public VersionDefine[] versionDefines; }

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
    }
}
