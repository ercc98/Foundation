namespace ErccDev.Foundation.Core.Services
{
    /// <summary>
    /// One registry for the whole game: a single instance serves Tutorial, Achievements, Collection and Rewards.
    /// </summary>
    public sealed class GameContext : ServiceContext
    {
        public new GameContext Add<T>(T service) where T : class
        {
            base.Add(service);
            return this;
        }
    }
}
