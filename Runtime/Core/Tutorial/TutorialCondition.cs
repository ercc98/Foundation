using UnityEngine;
using ErccDev.Foundation.Core.Services;

namespace ErccDev.Foundation.Core.Tutorial
{
    public abstract class TutorialCondition : ScriptableObject, ITutorialCondition
    {
        public abstract void Initialize(IServiceContext context);
        public abstract bool IsCompleted();
        public abstract void Cleanup();

    }
}