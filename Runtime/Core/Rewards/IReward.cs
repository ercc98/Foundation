using ErccDev.Foundation.Core.Services;

namespace ErccDev.Foundation.Core.Rewards
{
    /// <summary>
    /// Something granted to the player (currency, item, skin...). The Foundation defines
    /// the contract; each game implements what granting actually does via the context.
    /// </summary>
    public interface IReward
    {
        void Grant(IServiceContext context);
    }
}
