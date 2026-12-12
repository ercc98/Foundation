using System;
using System.Collections.Generic;

namespace ErccDev.Foundation.Core.Validation
{
    /// <summary>
    /// Finds repeated ids in authored lists (collection entries, achievements); each module projects its own ids into it. Pure logic so the editor
    /// menus, OnValidate and the tests all share it. Null and empty ids are ignored.
    /// </summary>
    public static class IdValidator
    {
        // ---------- Static API ----------
        /// <summary>Each id that appears more than once, listed once, in first-seen order.</summary>
        public static List<string> FindDuplicates(IEnumerable<string> ids)
        {
            var dupes = new List<string>();
            if (ids == null) return dupes;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in ids)
                if (!string.IsNullOrEmpty(id) && !seen.Add(id) && !dupes.Contains(id)) dupes.Add(id);
            return dupes;
        }
    }
}
