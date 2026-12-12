using ErccDev.Foundation.Core.Services;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>Same as GameContext (a ServiceContext with a fluent Add); kept so 1.x code keeps compiling.</summary>
    [System.Obsolete("Use GameContext or ServiceContext instead. Will be removed in 3.0.")]
    public sealed class TutorialContext : ServiceContext
    {
        public new TutorialContext Add<T>(T service) where T : class
        {
            base.Add(service);
            return this;
        }
    }
}
