using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using ErccDev.Foundation.Audio;

/// <summary>Audio stays isolated: its own assembly, with no dependency on the rest of Foundation.</summary>
public class AudioAssemblyTests
{
    [Serializable] private class Asmdef { public string name; public string[] references; }

    [Test]
    public void Audio_Lives_In_Its_Own_Assembly()
        => Assert.AreEqual("ErccDev.Foundation.Audio", typeof(AudioManagerBase).Assembly.GetName().Name);

    [Test]
    public void Audio_Does_Not_Reference_Foundation()
    {
        var refs = typeof(AudioManagerBase).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
        Assert.IsFalse(refs.Any(r => r.StartsWith("ErccDev.", StringComparison.Ordinal)), string.Join(", ", refs));
    }

    // The referenced-assemblies list only holds what the IL uses, so also check the asmdef itself.
    [Test]
    public void Audio_Asmdef_Has_No_References()
    {
        var found = Directory.GetFiles(Application.dataPath, "ErccDev.Foundation.Audio.asmdef", SearchOption.AllDirectories);
        if (found.Length == 0) Assert.Ignore("Package is not under Assets/ (read-only package cache).");

        var asmdef = JsonUtility.FromJson<Asmdef>(File.ReadAllText(found[0]));
        Assert.AreEqual("ErccDev.Foundation.Audio", asmdef.name);
        Assert.IsEmpty(asmdef.references);
    }
}
