using System.Collections.Generic;

namespace ErccDev.Foundation.Audio.Editor
{
    /// <summary>Finds the entries of a group that will never play.</summary>
    internal static class SoundGroupValidator
    {
        /// <summary>One line per duplicate id, entry without an id and entry without a clip. The same id in two groups is fine.</summary>
        public static List<string> FindProblems(SoundGroup group)
        {
            var problems = new List<string>();
            foreach (var id in group.FindDuplicateIds()) problems.Add($"Duplicate id '{id}': only the first entry plays.");

            for (int i = 0; i < (group.entries?.Length ?? 0); i++)
            {
                var entry = group.entries[i];
                if (entry == null) continue;
                bool noId = string.IsNullOrEmpty(entry.id);
                if (noId)           problems.Add($"Element {i} has no id.");
                if (!entry.HasClip) problems.Add(noId ? $"Element {i} has no clip." : $"'{entry.id}' (element {i}) has no clip.");
            }
            return problems;
        }
    }
}
