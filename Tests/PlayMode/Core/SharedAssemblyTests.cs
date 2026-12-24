using System;
using System.Linq;
using NUnit.Framework;
using ErccDev.Foundation.Core.Events;
using ErccDev.Foundation.Core.Services;

/// <summary>Events and Services have their own assembly, keep their namespaces and depend on nothing in Foundation.</summary>
public class SharedAssemblyTests
{
    [TestCase(typeof(EventBus),         "ErccDev.Foundation.Core.Events")]
    [TestCase(typeof(FoundationEvents), "ErccDev.Foundation.Core.Events")]
    [TestCase(typeof(IServiceContext),  "ErccDev.Foundation.Core.Services")]
    [TestCase(typeof(ServiceContext),   "ErccDev.Foundation.Core.Services")]
    [TestCase(typeof(GameContext),      "ErccDev.Foundation.Core.Services")]
    public void The_Type_Is_In_Shared_With_Its_Namespace(Type type, string ns)
    {
        Assert.AreEqual("ErccDev.Foundation.Shared", type.Assembly.GetName().Name);
        Assert.AreEqual(ns, type.Namespace);
    }

    [Test]
    public void Shared_References_No_Foundation_Assembly()
    {
        var refs = typeof(EventBus).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
        Assert.IsFalse(refs.Any(r => r.StartsWith("ErccDev.Foundation", StringComparison.Ordinal)), string.Join(", ", refs));
    }
}
