using NUnit.Framework;
using ErccDev.Foundation.Bootstrap;

public class BootstrapAssemblyTests
{
    [Test] public void Bootstrap_Lives_In_Its_Own_Assembly() => Assert.AreEqual("ErccDev.Foundation.Bootstrap", typeof(SplashScreenControllerBase).Assembly.GetName().Name);
}
