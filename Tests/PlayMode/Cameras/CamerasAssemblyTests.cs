using NUnit.Framework;
using ErccDev.Foundation.Cameras;

public class CamerasAssemblyTests
{
    [Test] public void Cameras_Live_In_Their_Own_Assembly() => Assert.AreEqual("ErccDev.Foundation.Cameras", typeof(CameraShakerBase).Assembly.GetName().Name);
}
