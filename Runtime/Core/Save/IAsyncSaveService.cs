using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// Optional background saving of an ISaveService. The data is serialized during the call, so later changes are not saved;
    /// the rest runs on a worker. Kept apart so custom services keep compiling.
    /// </summary>
    public interface IAsyncSaveService
    {
        Task SaveObjectAsync<T>(T data, string fileName, bool pretty = true);
        Task SaveSOAsync<T>(T data, string fileName, bool pretty = true) where T : ScriptableObject;
        Task SaveAllSOAsync(List<ScriptableObject> dataObjects, string fileName, bool pretty = true);
    }
}
