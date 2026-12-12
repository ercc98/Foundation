using ErccDev.Foundation.Core.Events;

namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>EventBus notifications shared by the tutorial runners.</summary>
    internal static class TutorialEvents
    {
        public static void Started(string tutorialId)
            => EventBus.Trigger(FoundationEvents.TutorialStarted, new() { [FoundationEvents.PayloadId] = tutorialId });

        public static void StepStarted(TutorialStep step)   => Trigger(FoundationEvents.TutorialStepStarted, step);
        public static void StepCompleted(TutorialStep step) => Trigger(FoundationEvents.TutorialStepCompleted, step);
        public static void StepSkipped(TutorialStep step)   => Trigger(FoundationEvents.TutorialStepSkipped, step);

        public static void Ended(string tutorialId, bool skipped)
            => EventBus.Trigger(FoundationEvents.TutorialEnded, new() { [FoundationEvents.PayloadId] = tutorialId, [FoundationEvents.PayloadSkipped] = skipped });

        private static void Trigger(string eventName, TutorialStep step)
        {
            if (step == null) return;
            EventBus.Trigger(eventName, new() { [FoundationEvents.PayloadId] = step.stepId });
        }
    }
}
