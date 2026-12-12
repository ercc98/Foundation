namespace ErccDev.Foundation.Core.Events
{
    /// <summary>
    /// Names of the EventBus events the package raises, plus the payload keys they use.
    /// Listen with these constants instead of string literals.
    /// </summary>
    public static class FoundationEvents
    {
        // ---------- Events ----------
        public const string AchievementUnlocked      = "achievementUnlocked";        // payload: PayloadId
        public const string CollectionEntryDiscovered = "collectionEntryDiscovered";  // payload: PayloadId
        public const string CollectionCompleted      = "collectionCompleted";        // payload: PayloadCount
        public const string NotificationShown        = "notificationShown";          // payload: PayloadTitle
        public const string TutorialStepSkipped      = "tutorialStepSkipped";        // payload: PayloadId (the step id)

        // ---------- Payload keys ----------
        public const string PayloadId    = "id";
        public const string PayloadCount = "count";
        public const string PayloadTitle = "title";
    }
}
