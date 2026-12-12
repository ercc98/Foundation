using NUnit.Framework;
using ErccDev.Foundation.Loader;

public class LoaderAssemblyTests
{
    [Test] public void Loader_Lives_In_Its_Own_Assembly() => Assert.AreEqual("ErccDev.Foundation.Loader", typeof(SceneLoader).Assembly.GetName().Name);

    // The Editor menu reaches the loader by this name (it has no hard reference): keep it resolvable.
    [Test]
    public void Loader_Type_Name_Used_By_The_Editor_Menu_Resolves()
        => Assert.IsNotNull(System.Type.GetType("ErccDev.Foundation.Loader.SceneLoader, ErccDev.Foundation.Loader"));
}
