using System.Threading.Tasks;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>Optional background flush of an ISaveStore.</summary>
    public interface IAsyncSaveStore
    {
        /// <summary>Writes the current values on a worker, only when dirty. If the write fails the store is dirty again.</summary>
        Task FlushAsync();
    }
}
