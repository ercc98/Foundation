using ErccDev.Foundation.Core.Services;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>Type-keyed registry for tutorial conditions. For one context shared with Achievements use GameContext.</summary>
    public sealed class TutorialContext : ServiceContext, ITutorialContext
    {
        public new TutorialContext Add<T>(T service) where T : class
        {
            base.Add(service);
            return this;
        }
    }
}
