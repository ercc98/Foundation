using System;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>Lifecycle notifications of a tutorial runner.</summary>
    public interface ITutorialEvents
    {
        /// <summary>The tutorial was accepted and is running; no step has started yet.</summary>
        event Action Started;
        /// <summary>A step is active and its UI is shown.</summary>
        event Action<TutorialStep> StepStarted;
        /// <summary>The step's condition completed: already cleaned up and hidden, and the next step has not started.</summary>
        event Action<TutorialStep> StepCompleted;
        /// <summary>NextStep skipped the step, or SkipTutorial ended the tutorial on it.</summary>
        event Action<TutorialStep> StepSkipped;
        /// <summary>The tutorial ended; raised right before <see cref="ITutorialManager.OnTutorialEnded"/>.</summary>
        event Action<TutorialEndReason> Ended;
    }
}
