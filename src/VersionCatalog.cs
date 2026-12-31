using System;
using System.Collections.Generic;

namespace MCResourcePackConverter
{
    /// <summary>
    /// A Minecraft Java Edition release (or release range) and the resource
    /// pack format it uses.
    /// </summary>
    public sealed class VersionInfo
    {
        public readonly string Display;
        public readonly string ShortName;
        public readonly string FileTag;
        public readonly int Format;
        public readonly int Minor;

        public VersionInfo(string display, string shortName, string fileTag, int format, int minor)
        {
            Display = display;
            ShortName = shortName;
            FileTag = fileTag;
            Format = format;
            Minor = minor;
        }

        public bool UsesMinMax
        {
            get { return Format >= 69; }
        }

        public string FormatLabel
        {
            get
            {
                if (UsesMinMax)
                    return "format " + Format + "." + Minor + "+";
                return "format " + Format;
            }
        }

        public string MetadataLabel
        {
            get
            {
                if (UsesMinMax)
                    return "min/max_format " + Format + "." + Minor;
                return "format " + Format;
            }
        }

        public override string ToString()
        {
            return Display + "   ·   " + FormatLabel;
        }
    }

    /// <summary>
    /// Version table with an embedded baseline. A successful online catalog
    /// fetch can append newer formats; failures always fall back to this table
    /// or to the last cached online catalog.
    /// </summary>
    public static class VersionCatalog
    {
        private static readonly object Sync = new object();

        // Resource pack formats, newest last. Ranges are the official release
        // ranges that share one format. Formats 69+ use min_format/max_format.
        private static readonly VersionInfo[] Embedded = new VersionInfo[]
        {
            new VersionInfo("1.6.1 – 1.8.9",   "1.8.9",    "1.8.9",    1,  0),
            new VersionInfo("1.9 – 1.10.2",    "1.10.2",   "1.10.2",   2,  0),
            new VersionInfo("1.11 – 1.12.2",   "1.12.2",   "1.12.2",   3,  0),
            new VersionInfo("1.13 – 1.14.4",   "1.14.4",   "1.14.4",   4,  0),
            new VersionInfo("1.15 – 1.16.1",   "1.16.1",   "1.16.1",   5,  0),
            new VersionInfo("1.16.2 – 1.16.5", "1.16.5",   "1.16.5",   6,  0),
            new VersionInfo("1.17 – 1.17.1",   "1.17.1",   "1.17.1",   7,  0),
            new VersionInfo("1.18 – 1.18.2",   "1.18.2",   "1.18.2",   8,  0),
            new VersionInfo("1.19 – 1.19.2",   "1.19.2",   "1.19.2",   9,  0),
            new VersionInfo("1.19.3",          "1.19.3",   "1.19.3",   12, 0),
            new VersionInfo("1.19.4",          "1.19.4",   "1.19.4",   13, 0),
            new VersionInfo("1.20 – 1.20.1",   "1.20.1",   "1.20.1",   15, 0),
            new VersionInfo("1.20.2",          "1.20.2",   "1.20.2",   18, 0),
            new VersionInfo("1.20.3 – 1.20.4", "1.20.4",   "1.20.4",   22, 0),
            new VersionInfo("1.20.5 – 1.20.6", "1.20.6",   "1.20.6",   32, 0),
            new VersionInfo("1.21 – 1.21.1",   "1.21.1",   "1.21.1",   34, 0),
            new VersionInfo("1.21.2 – 1.21.3", "1.21.3",   "1.21.3",   42, 0),
            new VersionInfo("1.21.4",          "1.21.4",   "1.21.4",   46, 0),
            new VersionInfo("1.21.5",          "1.21.5",   "1.21.5",   55, 0),
            new VersionInfo("1.21.6",          "1.21.6",   "1.21.6",   63, 0),
            new VersionInfo("1.21.7 – 1.21.8", "1.21.8",   "1.21.8",   64, 0),
            new VersionInfo("1.21.9 – 1.21.10","1.21.10",  "1.21.10",  69, 0),
            new VersionInfo("1.21.11",         "1.21.11",  "1.21.11",  75, 0),
            new VersionInfo("26.1",            "26.1",     "26.1",     84, 0),
            new VersionInfo("26.2",            "26.2",     "26.2",     88, 0),
            new VersionInfo("26.3",            "26.3",     "26.3",     97, 1),
            new VersionInfo("26.4",            "26.4",     "26.4",     104, 0)
        };

        private static List<VersionInfo> _all = new List<VersionInfo>(Embedded);

        public static VersionInfo[] All
        {
            get
            {
                lock (Sync) return _all.ToArray();
            }
        }

        public static VersionInfo Latest
        {
            get
            {
                lock (Sync) return _all[_all.Count - 1];
            }
        }

        /// <summary>The newest full release at the time this build was made.</summary>
        public static VersionInfo Stable
        {
            get
            {
                lock (Sync)
                    return _all.Count >= 2 ? _all[_all.Count - 2] : _all[_all.Count - 1];
            }
        }

        public static VersionInfo FindByFormat(int format)
        {
            VersionInfo[] all = All;
            for (int i = all.Length - 1; i >= 0; i--)
            {
                if (all[i].Format == format)
                    return all[i];
            }
            return null;
        }

        public static VersionInfo FindByDisplay(string text)
        {
            if (text == null) return null;
            VersionInfo[] all = All;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].Display == text || all[i].ShortName == text ||
                    all[i].FileTag == text)
                    return all[i];
            }
            return null;
        }

        public static List<VersionInfo> NewestFirst()
        {
            List<VersionInfo> list = new List<VersionInfo>(All);
            list.Reverse();
            return list;
        }

        /// <summary>
        /// Adds remote entries whose format/minor is newer than the current
        /// catalog. Existing curated ranges are preserved. Returns the number
        /// of entries added.
        /// </summary>
        public static int MergeRemote(IEnumerable<VersionInfo> versions)
        {
            if (versions == null) return 0;
            lock (Sync)
            {
                Dictionary<int, VersionInfo> bestByFormat = new Dictionary<int, VersionInfo>();
                foreach (VersionInfo version in versions)
                {
                    if (!IsValid(version)) continue;
                    VersionInfo best;
                    if (!bestByFormat.TryGetValue(version.Format, out best) ||
                        version.Minor > best.Minor)
                        bestByFormat[version.Format] = version;
                }

                int changes = 0;
                for (int i = 0; i < _all.Count; i++)
                {
                    VersionInfo best;
                    if (bestByFormat.TryGetValue(_all[i].Format, out best) &&
                        best.Minor > _all[i].Minor)
                    {
                        _all[i] = best;
                        changes++;
                    }
                }

                int maxFormat = _all[_all.Count - 1].Format;
                List<VersionInfo> additions = new List<VersionInfo>();
                foreach (VersionInfo candidate in bestByFormat.Values)
                {
                    if (candidate.Format <= maxFormat) continue;
                    bool exists = false;
                    for (int i = 0; i < _all.Count; i++)
                    {
                        if (_all[i].Format == candidate.Format) { exists = true; break; }
                    }
                    if (!exists) additions.Add(candidate);
                }
                additions.Sort(delegate(VersionInfo a, VersionInfo b)
                {
                    return Key(a).CompareTo(Key(b));
                });
                _all.AddRange(additions);
                return changes + additions.Count;
            }
        }

        /// <summary>Restores the embedded table (used by tests and diagnostics).</summary>
        public static void Reset()
        {
            lock (Sync) _all = new List<VersionInfo>(Embedded);
        }

        private static long Key(VersionInfo version)
        {
            return (long)version.Format * 1000L + version.Minor;
        }

        private static bool IsValid(VersionInfo version)
        {
            if (version == null) return false;
            if (version.Format < 1 || version.Format > 9999) return false;
            if (version.Minor < 0 || version.Minor > 999) return false;
            if (String.IsNullOrEmpty(version.Display)) return false;
            if (String.IsNullOrEmpty(version.ShortName)) return false;
            return true;
        }
    }
}
