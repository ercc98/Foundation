using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>The optional assemblies compile only when their package is installed (versionDefines + defineConstraints).</summary>
public class AssemblyGatingTests
{
    [Serializable] private class VersionDefine { public string name, expression, define; }
    [Serializable] private class Asmdef { public string name; public string[] defineConstraints; public VersionDefine[] versionDefines; }

    private static Asmdef Load(string assemblyName)
    {
        var guid = AssetDatabase.FindAssets(assemblyName + " t:AssemblyDefinitionAsset")
                                .FirstOrDefault(g => AssetDatabase.GUIDToAssetPath(g).EndsWith("/" + assemblyName + ".asmdef"));
        Assert.IsNotNull(guid, assemblyName + ".asmdef not found");
        return JsonUtility.FromJson<Asmdef>(System.IO.File.ReadAllText(AssetDatabase.GUIDToAssetPath(guid)));
    }

    [TestCase("ErccDev.Foundation.Cameras",   "com.unity.cinemachine",  "FOUNDATION_CINEMACHINE")]
    [TestCase("ErccDev.Foundation.Loader",    "com.unity.addressables", "FOUNDATION_ADDRESSABLES")]
    [TestCase("ErccDev.Foundation.Bootstrap", "com.unity.addressables", "FOUNDATION_ADDRESSABLES")]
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

        var pkg = System.IO.File.ReadAllText(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("package t:TextAsset", new[] { "Assets/Foundation" })
                                    .First(g => AssetDatabase.GUIDToAssetPath(g).EndsWith("/package.json"))));
        StringAssert.DoesNotContain("com.unity.cinemachine", pkg);
        StringAssert.DoesNotContain("com.unity.addressables", pkg);
    }
}
