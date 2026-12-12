namespace ErccDev.Foundation.Core.Save
{
    /// <summary>Turns plain objects into JSON text and back. Deserialize throws when the text is not valid.</summary>
    public interface ISaveSerializer
    {
        string Serialize<T>(T data, bool pretty);
        T      Deserialize<T>(string json);
    }
}
