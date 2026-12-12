namespace ErccDev.Foundation.Core.Save
{
    /// <summary>One reversible step between the JSON text and the bytes on disk (compression, encryption...).</summary>
    public interface ISaveTransform
    {
        /// <summary>
        /// Envelope flag bit this transform owns (1 = gzip, 2 = AES+HMAC; 4 to 128 are free for your own).
        /// Encode runs in ascending flag order, Decode in reverse.
        /// </summary>
        byte Flag { get; }

        byte[] Encode(byte[] data);

        /// <summary>Throws on bad data; the storage treats that as an unreadable file.</summary>
        byte[] Decode(byte[] data);
    }
}
