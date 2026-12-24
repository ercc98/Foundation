using System;
using System.Linq;
using NUnit.Framework;
using ErccDev.Foundation.Core.Tutorial;

/// <summary>Tutorial has its own assembly, keeps its namespace and stays free of the Input assembly.</summary>
public class TutorialAssemblyTests
{
    [Test]
    public void Tutorial_Lives_In_Its_Own_Assembly()
        => Assert.AreEqual("ErccDev.Foundation.Tutorial", typeof(TutorialRunnerBase).Assembly.GetName().Name);

    [Test]
    public void Tutorial_Keeps_Its_Namespace()
        => Assert.AreEqual("ErccDev.Foundation.Core.Tutorial", typeof(TutorialRunnerBase).Namespace);

    [Test]
    public void Tutorial_Does_Not_Reference_The_Core()
    {
        var refs = typeof(TutorialRunnerBase).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
        CollectionAssert.DoesNotContain(refs, "ErccDev.Foundation");
        CollectionAssert.Contains(refs, "ErccDev.Foundation.Shared");
    }

    [Test]
    public void Tutorial_Does_Not_Reference_The_Input_Assemblies()
    {
        var refs = typeof(TutorialRunnerBase).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
        Assert.IsFalse(refs.Any(r => r.StartsWith("ErccDev.Foundation.Input", StringComparison.Ordinal)), string.Join(", ", refs));
    }
}
