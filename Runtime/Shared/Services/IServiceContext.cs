namespace ErccDev.Foundation.Core.Services
{
    /// <summary>
    /// Minimal service locator handed to conditions and rewards so they can reach the game's
    /// systems (inventory, currency, stats...) without the Foundation knowing about them.
    /// The tutorial and achievement contexts both extend it, so one object can serve every module.
    /// </summary>
    public interface IServiceContext
    {
        bool TryGet<T>(out T service) where T : class;
        T    Get<T>() where T : class;
    }
}
