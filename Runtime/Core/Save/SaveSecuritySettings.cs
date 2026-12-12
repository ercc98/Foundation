using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// Authoring asset for the file options: encryption, compression and schema version.
    /// The key ships inside the game, so this stops casual save editing and detects tampering; it is not real secrecy.
    /// Keep the asset in your game: never put it, or the passphrase, in this public package.
    /// </summary>
    [CreateAssetMenu(menuName = "ErccDev/Save/Security Settings", fileName = "SaveSecurity")]
    public sealed class SaveSecuritySettings : ScriptableObject
    {
        private const int MinPassphraseLength = 16;

        [Tooltip("The encryption key comes from this text. Changing it after release makes existing saves unreadable.")]
        [SerializeField] private string passphrase;

        [Tooltip("AES-256 with an HMAC integrity check.")]
        [SerializeField] private bool encrypt;

        [Tooltip("Gzip, applied before the encryption.")]
        [SerializeField] private bool compress;

        [Tooltip("Version stored in every file. 0 = no versioning.")]
        [Min(0)]
        [SerializeField] private int schemaVersion;

        /// <summary>Builds the options for a SaveFileStorage. Throws when encrypt is on without a passphrase.</summary>
        public SaveFileOptions ToOptions(ISaveMigrator migrator = null)
        {
            var options = new SaveFileOptions { SchemaVersion = schemaVersion, Migrator = migrator };
            if (compress) options.Transforms.Add(new GzipSaveTransform());
            if (encrypt)  options.Transforms.Add(new AesHmacSaveTransform(MasterKey()));
            return options;
        }

        private byte[] MasterKey()
        {
            if (string.IsNullOrEmpty(passphrase))
                throw new InvalidOperationException($"[SaveSecuritySettings] '{name}': encrypt is on but the passphrase is empty.");

            using var sha = SHA256.Create();
            return sha.ComputeHash(Encoding.UTF8.GetBytes(passphrase));
        }

        private void OnValidate()
        {
            if (encrypt && (passphrase?.Length ?? 0) < MinPassphraseLength)
                Debug.LogWarning($"[SaveSecuritySettings] '{name}': use a passphrase of at least {MinPassphraseLength} characters.", this);
        }
    }
}
