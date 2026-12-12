using System;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>Saved progress of a tutorial: whether it was already seen and, with resumeFromSavedStep, where to continue.</summary>
    [Serializable]
    public class TutorialProgress
    {
        public bool   completed;
        public int    stepIndex;   // next step to run when resuming; 0 = from the start
        public string stepId;      // id of that step, to survive reordering
    }
}
