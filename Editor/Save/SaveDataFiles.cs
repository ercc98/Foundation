using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ErccDev.Foundation.Core.Save.Editor
{
    /// <summary>One save file and its .bak, .tmp and .corrupt copies.</summary>
    internal sealed class SaveDataFile
    {
        public string       Path;
        public string       Folder;     // relative to the root, with '/'; empty for the root itself
        public string       Name;       // relative to Folder
        public bool         IsSlot;     // Folder is a save slot
        public bool         Exists;     // false when only its copies are left
        public long         Size;
        public DateTime     SavedAt;    // local time
        public List<string> Siblings = new();
    }

    /// <summary>Lists, decodes and deletes save files. Everything the Save Data window does, without the GUI.</summary>
    internal static class SaveDataFiles
    {
        private const string UnityFolder = "Unity";   // analytics and services keep their own .json files there
        private const string SlotsFolder = "slots";
        private const string StoreStart  = "{\"entries\":[";

        private static readonly string[] SiblingSuffixes = { SaveFileStorage.BackupSuffix, SaveFileStorage.TmpSuffix, SaveFileStorage.CorruptSuffix };

        // ---------- List ----------

        /// <summary>The .json files and the ones with this package's header, sorted by folder and name.</summary>
        public static List<SaveDataFile> List(string root)
        {
            var files = new Dictionary<string, SaveDataFile>(StringComparer.Ordinal);
            if (!Directory.Exists(root)) return new List<SaveDataFile>();

            foreach (var path in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                if (Relative(root, path).StartsWith(UnityFolder + "/", StringComparison.OrdinalIgnoreCase)) continue;

                string main = MainPath(path);
                if (!main.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && !SaveFileStorage.IsEnvelope(path)) continue;

                if (!files.TryGetValue(main, out var file)) files.Add(main, file = Describe(root, main));
                if (path != main) file.Siblings.Add(path);
            }

            var list = new List<SaveDataFile>(files.Values);
            list.Sort((a, b) => a.Folder != b.Folder ? string.CompareOrdinal(a.Folder, b.Folder) : string.CompareOrdinal(a.Name, b.Name));
            return list;
        }

        private static SaveDataFile Describe(string root, string path)
        {
            string relative = Relative(root, path);
            string slot     = SlotOf(root, relative);
            string folder   = slot ?? (relative.Contains("/") ? relative.Substring(0, relative.LastIndexOf('/')) : "");
            var    info     = new FileInfo(path);

            return new SaveDataFile
            {
                Path    = path,
                Folder  = folder,
                Name    = folder.Length == 0 ? relative : relative.Substring(folder.Length + 1),
                IsSlot  = slot != null,
                Exists  = info.Exists,
                Size    = info.Exists ? info.Length : 0,
                SavedAt = info.Exists ? info.LastWriteTime : default
            };
        }

        /// <summary>"slots/a" for a file inside that slot, or null. SaveSlots.Configure can rename the first folder, so slot.json counts too.</summary>
        private static string SlotOf(string root, string relative)
        {
            var parts = relative.Split('/');
            if (parts.Length < 3 || !SaveSlots.IsValidName(parts[1])) return null;

            string slot = parts[0] + "/" + parts[1];
            string meta = Path.Combine(root, parts[0], parts[1], SaveSlotMeta.FileName);
            return parts[0] == SlotsFolder || File.Exists(meta) || File.Exists(meta + SaveFileStorage.BackupSuffix) ? slot : null;
        }

        private static string MainPath(string path)
        {
            foreach (var suffix in SiblingSuffixes)
                if (path.EndsWith(suffix, StringComparison.Ordinal)) return path.Substring(0, path.Length - suffix.Length);
            return path;
        }

        // ---------- Read ----------

        /// <summary>Decodes a file without changing anything on disk. Gzip needs no key.</summary>
        public static SaveFilePeek Read(string path, SaveSecuritySettings key)
        {
            var    transforms = new List<ISaveTransform> { new GzipSaveTransform() };
            string keyError   = null;
            if (key != null)
            {
                try
                {
                    foreach (var transform in key.ToOptions().Transforms)
                        if (transform is not GzipSaveTransform) transforms.Add(transform);
                }
                catch (InvalidOperationException e) { keyError = e.Message; }   // no passphrase
            }

            var peek = SaveFileStorage.Peek(path, transforms);
            if (peek.Encrypted && keyError != null) peek.Error = keyError;
            return peek;
        }

        /// <summary>Key and value of every entry when the text is a SaveStore file, else null.</summary>
        public static Dictionary<string, string> StoreValues(string text)
        {
            if (text == null || !text.StartsWith(StoreStart, StringComparison.Ordinal)) return null;
            try   { return FileSaveStore.Parse(text); }
            catch { return null; }
        }

        /// <summary>JSON in one line gets line breaks and indentation. The result is cut at limit characters.</summary>
        public static string Pretty(string json, int limit, out bool cut)
        {
            bool isJson    = json.StartsWith("{", StringComparison.Ordinal) || json.StartsWith("[", StringComparison.Ordinal);
            string result = isJson && json.IndexOf('\n') < 0 ? Indent(json, limit) : json;

            cut = result.Length > limit;
            return cut ? result.Substring(0, limit) : result;
        }

        private static string Indent(string json, int limit)
        {
            var  text     = new StringBuilder(Math.Min(json.Length * 2, limit));
            int  depth    = 0;
            bool inString = false;

            for (int i = 0; i < json.Length && text.Length <= limit; i++)
            {
                char c = json[i];
                if (inString)
                {
                    text.Append(c);
                    if (c == '\\' && i + 1 < json.Length) text.Append(json[++i]);
                    else if (c == '"') inString = false;
                    continue;
                }

                switch (c)
                {
                    case '"':
                        inString = true;
                        text.Append(c);
                        break;
                    case '{' or '[':
                        text.Append(c);
                        if (i + 1 < json.Length && json[i + 1] is '}' or ']') text.Append(json[++i]);
                        else NewLine(text, ++depth);
                        break;
                    case '}' or ']':
                        NewLine(text, --depth);
                        text.Append(c);
                        break;
                    case ',':
                        text.Append(c);
                        NewLine(text, depth);
                        break;
                    case ':':
                        text.Append(": ");
                        break;
                    default:
                        text.Append(c);
                        break;
                }
            }
            return text.ToString();
        }

        private static void NewLine(StringBuilder text, int depth) => text.Append('\n').Append(' ', 4 * Math.Max(0, depth));

        // ---------- Delete ----------

        /// <summary>Deletes the file and its copies.</summary>
        public static void Delete(string root, SaveDataFile file) => new SaveFileStorage(root).Delete(file.Path);   // refuses a path outside the root

        /// <summary>Deletes the folder of a slot with everything in it.</summary>
        public static void DeleteSlot(string root, string folder)
        {
            string path = Path.GetFullPath(Path.Combine(root, folder));
            if (!SaveFileStorage.IsInside(root, path))
                throw new ArgumentException($"'{folder}' is not a folder inside the save folder.", nameof(folder));

            SaveSlots.DeleteFolder(path);
        }

        /// <summary>Deletes every listed file and slot. Other files stay.</summary>
        public static void DeleteAll(string root)
        {
            foreach (var file in List(root))
            {
                if (file.IsSlot) DeleteSlot(root, file.Folder);
                else             Delete(root, file);
            }
        }

        private static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace('\\', '/');
    }
}
