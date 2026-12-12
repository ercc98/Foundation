using System;

namespace ErccDev.Foundation.Core.Achievements
{
    /// <summary>
    /// Optional capability of a condition: raises <see cref="ProgressChanged"/> when it received
    /// an event that may have changed its result. Drives the manager's opt-in autoEvaluate.
    /// </summary>
    public interface IProgressNotifier
    {
        event Action ProgressChanged;
    }
}
