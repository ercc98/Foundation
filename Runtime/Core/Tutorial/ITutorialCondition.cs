using ErccDev.Foundation.Core.Services;


namespace ErccDev.Foundation.Core.Tutorial
{
    public interface ITutorialCondition
    {
        void Initialize(IServiceContext context);
        bool IsCompleted();
        void Cleanup();
    }
}