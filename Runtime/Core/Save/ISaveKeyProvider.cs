namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// Optional: a ScriptableObject that implements this gives SaveAllSO/LoadAllSO a stable identity.
    /// Needed only when two objects in the list share the same name and type; without it they are
    /// matched by their order among the duplicates.
    /// </summary>
    public interface ISaveKeyProvider
    {
        string SaveKey { get; }
    }
}
