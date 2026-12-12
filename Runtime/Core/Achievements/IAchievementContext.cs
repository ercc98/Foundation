using ErccDev.Foundation.Core.Services;

namespace ErccDev.Foundation.Core.Achievements
{
    /// <summary>
    /// Service locator handed to conditions and rewards so they can reach the game's
    /// systems (inventory, currency, stats...) without the Foundation knowing about them.
    /// Mirrors ITutorialContext; TryGet/Get come from <see cref="IServiceContext"/>.
    /// </summary>
    public interface IAchievementContext : IServiceContext
    {
        // Redeclared (hiding the inherited ones) so explicit implementations written against 1.x keep compiling.
        new bool TryGet<T>(out T service) where T : class;
        new T    Get<T>() where T : class;
    }
}
