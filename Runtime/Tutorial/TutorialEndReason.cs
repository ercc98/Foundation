namespace ErccDev.Foundation.Core.Tutorial
{
    /// <summary>How a tutorial ended. Steps skipped one by one still end as <see cref="Completed"/>; only SkipTutorial gives <see cref="Skipped"/>.</summary>
    public enum TutorialEndReason { Completed, Skipped }
}
