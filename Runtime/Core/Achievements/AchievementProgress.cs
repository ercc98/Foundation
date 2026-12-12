using System;
using System.Collections.Generic;

namespace ErccDev.Foundation.Core.Achievements
{
    /// <summary>
    /// Serializable unlock state, persisted via ISaveService. Kept deliberately small —
    /// only what has been earned (plus the running state of persistent conditions) needs to
    /// survive between sessions.
    /// </summary>
    [Serializable]
    public class AchievementProgress
    {
        public List<string> unlockedIds = new();
        public List<ConditionState> conditionStates = new();   // absent in older saves: stays empty

        [Serializable]
        public class ConditionState
        {
            public string achievementId;
            public string state;
        }
    }
}
