using ErccDev.Foundation.Core.Events;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>EventBus notifications shared by the tutorial runners.</summary>
    internal static class TutorialEvents
    {
        public static void StepSkipped(TutorialStep step)
        {
            if (step == null) return;
            EventBus.Trigger(FoundationEvents.TutorialStepSkipped, new() { [FoundationEvents.PayloadId] = step.stepId });
        }
    }
}
