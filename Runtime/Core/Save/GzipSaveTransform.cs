using System.IO;
using System.IO.Compression;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>Compresses the save with gzip.</summary>
    public sealed class GzipSaveTransform : ISaveTransform
    {
        internal const byte FlagBit = 1;

        public byte Flag => FlagBit;

        public byte[] Encode(byte[] data)
        {
            using var output = new MemoryStream();
            using (var gzip = new GZipStream(output, CompressionMode.Compress, true))
                gzip.Write(data, 0, data.Length);
            return output.ToArray();
        }

        public byte[] Decode(byte[] data)
        {
            using var input  = new MemoryStream(data);
            using var gzip   = new GZipStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            gzip.CopyTo(output);
            return output.ToArray();
        }
    }
}
