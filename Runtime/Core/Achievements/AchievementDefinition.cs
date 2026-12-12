using System.Collections.Generic;
using UnityEngine;
using ErccDev.Foundation.Core.Validation;
using ErccDev.Foundation.Core.Services;
using ErccDev.Foundation.Core.Rewards;

namespace ErccDev.Foundation.Core.Achievements
{
    /// <summary>
    /// Authoring asset for a single achievement: display data + the condition that unlocks
    /// it + the rewards it grants. The concrete content lives in each game's SO assets.
    /// </summary>
    [CreateAssetMenu(menuName = "ErccDev/Achievements/Achievement")]
    public class AchievementDefinition : ScriptableObject
    {
        [Header("Meta")]
        public string achievementId;
        public bool   hidden;           // secret until unlocked

        [Header("Display")]
        public string title;
        [TextArea] public string description;
        public Sprite icon;

        [Header("Behavior")]
        public AchievementCondition condition;
        public Reward[]             rewards;

        public void  Initialize(IServiceContext context) => condition?.Initialize(context);
        public bool  IsCompleted() => condition != null && condition.IsCompleted();
        public float Progress01    => condition != null ? Mathf.Clamp01(condition.Progress01) : 0f;
        public void  Cleanup()     => condition?.Cleanup();

        /// <summary>Achievement ids that appear more than once in <paramref name="definitions"/> (null items and empty ids ignored).</summary>
        public static List<string> FindDuplicateIds(IEnumerable<AchievementDefinition> definitions)
        {
            var ids = new List<string>();
            if (definitions != null) foreach (var d in definitions) if (d != null) ids.Add(d.achievementId);
            return IdValidator.FindDuplicates(ids);
        }
    }
}
