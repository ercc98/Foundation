using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ErccDev.Foundation.Core.Save
{
    /// <summary>
    /// Text files on disk: atomic writes that keep the previous file as .bak, and reads that fall back to it.
    /// Files are plain UTF-8 unless the options ask for a schema version or transforms; then they get a small header (envelope).
    /// </summary>
    public sealed class SaveFileStorage
    {
        internal const string TmpSuffix     = ".tmp";
        internal const string BackupSuffix  = ".bak";
        internal const string CorruptSuffix = ".corrupt";

        // Envelope (little-endian): magic (4) | format version (1) | transform flags (1) | schema version (4) | payload
        private const byte EnvelopeVersion = 1;
        private const int  HeaderSize      = 10;

        private const int ReadAttempts     = 3;
        private const int ReadRetryDelayMs = 20;

        private static readonly byte[]   Magic = { (byte)'E', (byte)'D', (byte)'S', (byte)'V' };
        private static readonly Encoding Utf8  = new UTF8Encoding(false);

        private readonly int              _schemaVersion;
        private readonly ISaveMigrator    _migrator;
        private readonly ISaveTransform[] _transforms;   // ascending flag order
        private readonly string           _reservedName;
        private readonly bool             _isSlot;

        private int _writeCount;

        /// <param name="baseDirectory">Folder of every file. Null or empty uses Application.persistentDataPath.</param>
        /// <param name="options">Versioning, compression and encryption. Null writes plain files.</param>
        public SaveFileStorage(string baseDirectory = null, SaveFileOptions options = null) : this(baseDirectory, options, false)
        {
            if (!Directory.Exists(BaseDirectory))
                Directory.CreateDirectory(BaseDirectory);
        }

        /// <summary>
        /// Storage of a slot: its folder appears with the first write, no file name leaves it, and reservedName is not for
        /// the game (null = no such name).
        /// </summary>
        internal SaveFileStorage(string baseDirectory, SaveFileOptions options, string reservedName) : this(baseDirectory, options, true)
            => _reservedName = reservedName;

        private SaveFileStorage(string baseDirectory, SaveFileOptions options, bool isSlot)
        {
            BaseDirectory  = string.IsNullOrWhiteSpace(baseDirectory) ? Application.persistentDataPath : baseDirectory;
            _schemaVersion = options?.SchemaVersion ?? 0;
            _migrator      = options?.Migrator;
            _transforms    = SortedTransforms(options?.Transforms);

            _isSlot = isSlot;
        }

        public string BaseDirectory { get; }

        /// <summary>Files written so far. Any thread.</summary>
        internal int WriteCount => Volatile.Read(ref _writeCount);

        public string PathOf(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                throw new ArgumentException("fileName cannot be null/empty.", nameof(fileName));

            string path = Path.Combine(BaseDirectory, fileName);
            if (_isSlot && !IsInside(path))
                throw new ArgumentException($"'{fileName}' is outside the slot.", nameof(fileName));
            if (_reservedName != null && IsReserved(path))
                throw new ArgumentException($"'{fileName}' is reserved for the slot itself.", nameof(fileName));
            return path;
        }

        // ---------- File API ----------

        /// <summary>Replaces the file in one step, so a crash never leaves half a file. The previous one becomes the .bak.</summary>
        public void Write(string fileName, string text)
        {
            string path = PathOf(fileName);
            byte[] file = Encode(text);   // before the queue: if this throws, a pending write of the file is still written
            SaveWriteQueue.RunNow(path, () => Swap(path, file));
        }

        /// <summary>
        /// Writes in the background: transforms and disk run on a worker, so custom transforms must be thread-safe.
        /// Two pending writes of one file become one, with the newest text. Pause and quit finish what is pending.
        /// The task faults on an error, which is also logged. Call it from the main thread, and never wait for the task with Wait().
        /// </summary>
        public Task WriteAsync(string fileName, string text) => SaveWriteQueue.WriteAsync(this, fileName, text);

        /// <summary>
        /// Reads the file through parse. When decoding or parsing throws, keeps a .corrupt copy and restores the .bak.
        /// False when there is no file, or neither the file nor its backup can be read.
        /// </summary>
        public bool TryRead<T>(string fileName, Func<string, T> parse, out T result)
        {
            if (parse == null) throw new ArgumentNullException(nameof(parse));

            string path       = PathOf(fileName);
            string backup     = path + BackupSuffix;
            bool   canRestore = true;

            result = default;
            if (!Exists(fileName)) return false;   // also finishes a pending write

            if (File.Exists(path))
            {
                if (TryParse(path, fileName, parse, out result, out var error, out bool opened)) return true;

                // Never overwrite a file that has no copy, or one that could not even be opened: its data may be fine.
                bool copied = TryCopy(path, path + CorruptSuffix);
                canRestore  = opened && copied;
                Debug.LogWarning($"[SaveFileStorage] Could not read '{path}'{(copied ? " (copy kept as .corrupt)" : "")}: {error.Message}");
            }

            if (File.Exists(backup))
            {
                if (TryParse(backup, fileName, parse, out result, out var error, out _))
                {
                    bool restored = canRestore && TryCopy(backup, path);
                    Debug.LogWarning($"[SaveFileStorage] '{path}' {(restored ? "restored from .bak" : "loaded from .bak; the file itself was left as it is")}");
                    SaveService.RaiseRecovered(fileName);
                    return true;
                }
                Debug.LogWarning($"[SaveFileStorage] Could not read '{backup}': {error.Message}");
            }

            SaveService.RaiseCorrupt(fileName);
            return false;
        }

        /// <summary>True when there is something to load: the file, or its .bak after an interrupted write.</summary>
        public bool Exists(string fileName)
        {
            string path = PathOf(fileName);
            SaveWriteQueue.Settle(path);
            return File.Exists(path) || File.Exists(path + BackupSuffix);
        }

        /// <summary>
        /// Deletes the file and its .tmp/.bak/.corrupt siblings. True when the main file existed.
        /// Throws when fileName points outside BaseDirectory, so a wrong name never deletes an unrelated file.
        /// </summary>
        public bool Delete(string fileName)
        {
            string path = PathOf(fileName);
            if (!IsInside(path))
                throw new ArgumentException($"'{fileName}' is outside the save folder.", nameof(fileName));

            bool existed = false;
            SaveWriteQueue.RunNow(path, () =>
            {
                existed = File.Exists(path);

                // Siblings first: if this is interrupted, the .bak must not bring a deleted file back.
                DeleteIfExists(path + TmpSuffix);
                DeleteIfExists(path + BackupSuffix);
                DeleteIfExists(path + CorruptSuffix);
                DeleteIfExists(path);
            });
            return existed;
        }

        // ---------- Tools ----------

        /// <summary>Reads a file without changing anything: no .corrupt copy, no restored .bak, no events and no logs.</summary>
        internal static SaveFilePeek Peek(string path, List<ISaveTransform> transforms)
        {
            var peek = new SaveFilePeek();
            try
            {
                byte[] file = null;
                SaveWriteQueue.Locked(() => file = File.ReadAllBytes(path));   // an open file would make a write of the game fail

                peek.HasHeader = HasMagic(file);
                if (peek.HasHeader && file.Length >= HeaderSize)
                {
                    peek.Flags         = file[5];
                    peek.SchemaVersion = SchemaOf(file);
                }
                peek.Text = Decode(file, SortedTransforms(transforms), out _);
            }
            catch (CryptographicException) { peek.Error = "wrong key or damaged file"; }
            catch (Exception e)            { peek.Error = e.Message; }
            return peek;
        }

        internal static bool IsEnvelope(string path)
        {
            var start = new byte[Magic.Length];
            bool read = false;
            try   { SaveWriteQueue.Locked(() => { using var stream = File.OpenRead(path); read = stream.Read(start, 0, start.Length) == start.Length; }); }
            catch { return false; }
            return read && HasMagic(start);
        }

        // ---------- Envelope ----------

        private byte[] Encode(string text)
        {
            byte[] payload = Utf8.GetBytes(text ?? string.Empty);
            if (_schemaVersion == 0 && _transforms.Length == 0) return payload;

            byte flags = 0;
            foreach (var transform in _transforms)
            {
                payload = transform.Encode(payload);
                flags  |= transform.Flag;
            }

            var file = new byte[HeaderSize + payload.Length];
            Buffer.BlockCopy(Magic, 0, file, 0, Magic.Length);
            file[4] = EnvelopeVersion;
            file[5] = flags;
            for (int i = 0; i < 4; i++) file[6 + i] = (byte)(_schemaVersion >> (8 * i));
            Buffer.BlockCopy(payload, 0, file, HeaderSize, payload.Length);
            return file;
        }

        private static int SchemaOf(byte[] file) => file[6] | file[7] << 8 | file[8] << 16 | file[9] << 24;

        private static string Decode(byte[] file, ISaveTransform[] transforms, out int schemaVersion)
        {
            schemaVersion = 0;
            if (!HasMagic(file)) return ReadText(file);

            if (file.Length < HeaderSize)
                throw new InvalidDataException("the file header is incomplete");
            if (file[4] != EnvelopeVersion)
                throw new InvalidDataException($"unknown file format version {file[4]}");

            byte flags    = file[5];
            schemaVersion = SchemaOf(file);

            var payload = new byte[file.Length - HeaderSize];
            Buffer.BlockCopy(file, HeaderSize, payload, 0, payload.Length);

            for (int flag = 128; flag > 0; flag >>= 1)
            {
                if ((flags & flag) == 0) continue;

                var transform = FindTransform(transforms, flag) ?? throw new InvalidDataException(MissingTransform(flag));
                payload = transform.Decode(payload);
            }
            return ReadText(payload);
        }

        private static ISaveTransform FindTransform(ISaveTransform[] transforms, int flag)
        {
            foreach (var transform in transforms)
                if (transform.Flag == flag) return transform;
            return null;
        }

        private static string MissingTransform(int flag) => flag switch
        {
            GzipSaveTransform.FlagBit    => "compressed, but gzip is not configured",
            AesHmacSaveTransform.FlagBit => "encrypted with a key that is not configured",
            _                            => $"written with a transform that is not configured (flag {flag})"
        };

        private string Upgrade(string fileName, int fileVersion, string json)
        {
            if (fileVersion > _schemaVersion)
                Debug.LogWarning($"[SaveFileStorage] file '{fileName}' has schema {fileVersion}, newer than {_schemaVersion}; loading anyway");

            return fileVersion < _schemaVersion && _migrator != null
                ? _migrator.Migrate(fileName, fileVersion, _schemaVersion, json)
                : json;
        }

        // ---------- Helpers ----------

        /// <param name="opened">False when the bytes could not be read at all (locked file, no permission).</param>
        private bool TryParse<T>(string path, string fileName, Func<string, T> parse, out T result, out Exception error, out bool opened)
        {
            opened = false;
            try
            {
                byte[] file = ReadFromDisk(path);
                opened = true;

                string json = Decode(file, _transforms, out int fileVersion);
                result = parse(Upgrade(fileName, fileVersion, json));
                error  = null;
                return true;
            }
            catch (Exception e)
            {
                result = default;
                error  = e;
                return false;
            }
        }

        private static bool HasMagic(byte[] file)
        {
            if (file.Length < Magic.Length) return false;
            for (int i = 0; i < Magic.Length; i++)
                if (file[i] != Magic[i]) return false;
            return true;
        }

        /// <summary>UTF-8, with or without BOM.</summary>
        private static string ReadText(byte[] bytes)
        {
            using var reader = new StreamReader(new MemoryStream(bytes), Utf8, true);
            return reader.ReadToEnd();
        }

        /// <summary>Finishes the pending write of the file, if there is one.</summary>
        internal void Settle(string fileName) => SaveWriteQueue.Settle(PathOf(fileName));

        /// <summary>One queued write, on whatever thread runs it. Nothing here may use the Unity API.</summary>
        internal void WriteText(string path, string text)
        {
            byte[] file = Encode(text);
            SaveWriteQueue.Locked(() => Swap(path, file));
        }

        private void Swap(string path, byte[] file)
        {
            if (_isSlot) Directory.CreateDirectory(BaseDirectory);

            string tmp = path + TmpSuffix;
            WriteToDisk(tmp, file);

            if (File.Exists(path))
                File.Replace(tmp, path, path + BackupSuffix);
            else
                File.Move(tmp, path);
            Interlocked.Increment(ref _writeCount);
        }

        /// <summary>Flushes through the OS cache: after a power loss the swapped file must not be empty.</summary>
        private static void WriteToDisk(string path, byte[] bytes)
        {
            using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }

        /// <summary>Retries for a moment: antivirus and sync tools can lock a file briefly.</summary>
        private static byte[] ReadFromDisk(string path)
        {
            for (int attempt = 1; ; attempt++)
            {
                try { return File.ReadAllBytes(path); }
                catch (IOException) when (attempt < ReadAttempts) { Thread.Sleep(ReadRetryDelayMs); }
            }
        }

        private static bool TryCopy(string from, string to)
        {
            try { SaveWriteQueue.Locked(() => File.Copy(from, to, true)); return true; }
            catch { return false; }   // best effort
        }

        private bool IsReserved(string path)
            => string.Equals(Path.GetRelativePath(BaseDirectory, path), _reservedName, StringComparison.OrdinalIgnoreCase);

        private bool IsInside(string path) => IsInside(BaseDirectory, path);

        internal static bool IsInside(string folder, string path)
        {
            string relative = Path.GetRelativePath(folder, path);   // resolves "..", and is absolute on another drive
            return !Path.IsPathRooted(relative) && relative != "." && relative.Split('/', '\\')[0] != "..";
        }

        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }

        private static ISaveTransform[] SortedTransforms(List<ISaveTransform> transforms)
        {
            if (transforms == null) return Array.Empty<ISaveTransform>();

            var sorted = transforms.FindAll(t => t != null);
            sorted.Sort((a, b) => a.Flag.CompareTo(b.Flag));

            int used = 0;
            foreach (var transform in sorted)
            {
                int flag = transform.Flag;
                if (flag == 0 || (flag & (flag - 1)) != 0 || (used & flag) != 0)
                    throw new ArgumentException($"{transform.GetType().Name}: each transform needs its own single flag bit (got {flag}).", nameof(transforms));
                used |= flag;
            }
            return sorted.ToArray();
        }
    }
}
