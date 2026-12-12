using ErccDev.Foundation.Core.Achievements;
using ErccDev.Foundation.Core.Tutorial;

namespace ErccDev.Foundation.Core.Services
{
    /// <summary>
    /// One registry for the whole game: usable as tutorial and achievement context, so a single instance
    /// serves Tutorial, Achievements, Collection and Rewards.
    /// </summary>
    public sealed class GameContext : ServiceContext, ITutorialContext, IAchievementContext
    {
        public new GameContext Add<T>(T service) where T : class
        {
            base.Add(service);
            return this;
        }
    }
}
