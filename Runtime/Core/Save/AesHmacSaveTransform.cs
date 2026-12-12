using System;
using System.Security.Cryptography;
using System.Text;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// AES-256-CBC encryption plus an HMAC-SHA256 tag, so an edited or damaged file is detected before it is decrypted.
    /// Output: IV (16) || ciphertext || tag (32). The key ships inside the game: this stops casual editing, it is not real secrecy.
    /// </summary>
    public sealed class AesHmacSaveTransform : ISaveTransform
    {
        internal const byte FlagBit = 2;

        private const int MinKeySize = 16;
        private const int BlockSize  = 16;
        private const int TagSize    = 32;

        private readonly byte[] _encKey;
        private readonly byte[] _macKey;

        /// <param name="masterKey">At least 16 bytes. The encryption and integrity keys are derived from it.</param>
        public AesHmacSaveTransform(byte[] masterKey)
        {
            if (masterKey == null || masterKey.Length < MinKeySize)
                throw new ArgumentException($"The master key needs at least {MinKeySize} bytes.", nameof(masterKey));

            _encKey = Derive(masterKey, "enc");
            _macKey = Derive(masterKey, "mac");
        }

        public byte Flag => FlagBit;

        public byte[] Encode(byte[] data)
        {
            var iv = new byte[BlockSize];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(iv);

            byte[] cipher;
            using (var aes = CreateAes(iv))
            using (var encryptor = aes.CreateEncryptor())
                cipher = encryptor.TransformFinalBlock(data, 0, data.Length);

            int bodySize = BlockSize + cipher.Length;
            var result   = new byte[bodySize + TagSize];
            Buffer.BlockCopy(iv,     0, result, 0,         BlockSize);
            Buffer.BlockCopy(cipher, 0, result, BlockSize, cipher.Length);
            Buffer.BlockCopy(ComputeTag(result, bodySize), 0, result, bodySize, TagSize);
            return result;
        }

        public byte[] Decode(byte[] data)
        {
            if (data == null || data.Length < BlockSize + BlockSize + TagSize)
                throw new CryptographicException("Save file is too short to be a valid encrypted file");

            int bodySize = data.Length - TagSize;
            if (!TagMatches(ComputeTag(data, bodySize), data, bodySize))
                throw new CryptographicException("Save file failed its integrity check");

            var iv = new byte[BlockSize];
            Buffer.BlockCopy(data, 0, iv, 0, BlockSize);

            using var aes       = CreateAes(iv);
            using var decryptor = aes.CreateDecryptor();
            return decryptor.TransformFinalBlock(data, BlockSize, bodySize - BlockSize);
        }

        // ---------- Helpers ----------

        private Aes CreateAes(byte[] iv)
        {
            var aes = Aes.Create();
            aes.KeySize = 256;
            aes.Mode    = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key     = _encKey;
            aes.IV      = iv;
            return aes;
        }

        private static byte[] Derive(byte[] masterKey, string purpose)
        {
            using var hmac = new HMACSHA256(masterKey);
            return hmac.ComputeHash(Encoding.UTF8.GetBytes(purpose));
        }

        private byte[] ComputeTag(byte[] data, int count)
        {
            using var hmac = new HMACSHA256(_macKey);
            return hmac.ComputeHash(data, 0, count);
        }

        /// <summary>Constant-time comparison: the time taken does not tell where the tags differ.</summary>
        private static bool TagMatches(byte[] expected, byte[] data, int offset)
        {
            int difference = 0;
            for (int i = 0; i < TagSize; i++)
                difference |= expected[i] ^ data[offset + i];
            return difference == 0;
        }
    }
}
