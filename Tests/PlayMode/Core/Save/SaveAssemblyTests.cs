using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Core.Save;

/// <summary>Save stays isolated: its own assembly, with no dependency on the rest of Foundation.</summary>
public class SaveAssemblyTests
{
    [Serializable] private class Asmdef { public string name; public string[] references; }

    private static string[] SaveReferences()
        => typeof(SaveService).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

    [Test]
    public void Save_Lives_In_Its_Own_Assembly()
        => Assert.AreEqual("ErccDev.Foundation.Save", typeof(SaveService).Assembly.GetName().Name);

    [Test]
    public void Save_Does_Not_Reference_Foundation_Or_The_Input_System()
    {
        var refs = SaveReferences();
        Assert.IsFalse(refs.Any(r => r.StartsWith("ErccDev.", StringComparison.Ordinal)), string.Join(", ", refs));
        CollectionAssert.DoesNotContain(refs, "Unity.InputSystem");
    }

    [Test]
    public void Save_Does_Not_Reference_Newtonsoft()
        => CollectionAssert.DoesNotContain(SaveReferences(), "Newtonsoft.Json");

    // The referenced-assemblies list only holds what the IL uses, so also check the asmdef itself.
    [Test]
    public void Save_Asmdef_Has_No_References()
    {
        var found = Directory.GetFiles(Application.dataPath, "ErccDev.Foundation.Save.asmdef", SearchOption.AllDirectories);
        if (found.Length == 0) Assert.Ignore("Package is not under Assets/ (read-only package cache).");

        var asmdef = JsonUtility.FromJson<Asmdef>(File.ReadAllText(found[0]));
        Assert.AreEqual("ErccDev.Foundation.Save", asmdef.name);
        Assert.IsEmpty(asmdef.references);
    }
}
