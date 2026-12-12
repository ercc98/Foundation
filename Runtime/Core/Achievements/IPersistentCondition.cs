namespace ErccDev.Foundation.Core.Achievements
{
    /// <summary>
    /// Optional capability of a condition: its running progress survives between sessions.
    /// The manager stores the string by achievement id and hands it back after Initialize.
    /// </summary>
    public interface IPersistentCondition
    {
        string SaveState();
        void   LoadState(string state);
    }
}
