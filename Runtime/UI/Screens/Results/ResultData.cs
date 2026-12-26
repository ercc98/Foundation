using UnityEngine;

namespace ErccDev.Foundation.UI.Screens
{
    /// <summary>One row of a result: a number with its label and an optional note.</summary>
    public struct ResultStat
    {
        public string label, format, note;   // format: "{0:0}" when empty
        public float value;
        public bool isBest;
    }

    /// <summary>What a results screen shows. Empty parts hide.</summary>
    public struct ResultData
    {
        public string title;
        public int stars;
        public ResultStat[] stats;           // up to three
        public string rule;                  // explains the marks
        public string earned;                // the coins chip, "+85"
        public string rewardTitle, rewardText;
        public Sprite rewardIcon;            // the reward strip hides without a title
    }
}
