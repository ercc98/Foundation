using System;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>Serializable "tutorial already seen" flag, persisted via SaveService by TutorialRunnerBase.</summary>
    [Serializable]
    public class TutorialProgress
    {
        public bool completed;
    }
}
