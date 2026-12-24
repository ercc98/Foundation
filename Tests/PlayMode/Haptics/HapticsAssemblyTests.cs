using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Core.Haptics;

/// <summary>Haptics stays isolated: its own assembly, so Input, Cameras and games can use it without core.</summary>
public class HapticsAssemblyTests
{
    [Serializable] private class Asmdef { public string name; public string[] references; }

    [Test]
    public void Haptics_Lives_In_Its_Own_Assembly_With_Its_Old_Namespace()
    {
        Assert.AreEqual("ErccDev.Foundation.Haptics", typeof(HapticsService).Assembly.GetName().Name);
        Assert.AreEqual("ErccDev.Foundation.Core.Haptics", typeof(HapticsService).Namespace);
    }

    [Test]
    public void Haptics_Does_Not_Reference_Foundation()
    {
        var refs = typeof(HapticsService).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
        Assert.IsFalse(refs.Any(r => r.StartsWith("ErccDev.", StringComparison.Ordinal)), string.Join(", ", refs));
    }

    // The referenced-assemblies list only holds what the IL uses, so also check the asmdef itself.
    [Test]
    public void Haptics_Asmdef_Has_No_Foundation_References()
    {
        var found = Directory.GetFiles(Application.dataPath, "ErccDev.Foundation.Haptics.asmdef", SearchOption.AllDirectories);
        if (found.Length == 0) Assert.Ignore("Package is not under Assets/ (read-only package cache).");

        var asmdef = JsonUtility.FromJson<Asmdef>(File.ReadAllText(found[0]));
        Assert.IsEmpty(asmdef.references ?? Array.Empty<string>());
    }
}
