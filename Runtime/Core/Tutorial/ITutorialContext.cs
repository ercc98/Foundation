using ErccDev.Foundation.Core.Services;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>Service locator for tutorial conditions (TryGet/Get come from <see cref="IServiceContext"/>).</summary>
    public interface ITutorialContext : IServiceContext
    {
        // Redeclared (hiding the inherited ones) so explicit implementations written against 1.x keep compiling.
        new bool TryGet<T>(out T service) where T : class;
        new T    Get<T>() where T : class;
    }
}
