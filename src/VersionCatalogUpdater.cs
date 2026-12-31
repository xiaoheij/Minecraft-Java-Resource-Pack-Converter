using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;

namespace MCResourcePackConverter
{
    public sealed class VersionCatalogUpdateResult
    {
        public int Added;
        public bool FromCache;
        public bool FromNetwork;
        public string Error;

        public bool Changed
        {
            get { return Added > 0; }
        }
    }

    /// <summary>
    /// Fetches the community-maintained Minecraft version/pack-format catalog,
    /// caches the raw JSON, and merges only formats newer than the embedded
    /// table. Network failure is deliberately non-fatal.
    /// </summary>
    public static class VersionCatalogUpdater
    {
        // Misode's mcmeta summary is generated from the official client data.
        public const string RemoteUrl =
            "https://cdn.jsdelivr.net/gh/misode/mcmeta@summary/versions/data.json";

        private static readonly string[] RemoteUrls = new string[]
        {
            RemoteUrl,
            "https://fastly.jsdelivr.net/gh/misode/mcmeta@summary/versions/data.json",
            "https://raw.githubusercontent.com/misode/mcmeta/summary/versions/data.json"
        };

        private const int MaxBytes = 2 * 1024 * 1024;

        public static VersionCatalogUpdateResult Update()
        {
            VersionCatalogUpdateResult cached = ApplyCache();
            VersionCatalogUpdateResult network = UpdateNetwork();
            VersionCatalogUpdateResult result = new VersionCatalogUpdateResult();
            result.Added = cached.Added + network.Added;
            result.FromCache = cached.FromCache;
            result.FromNetwork = network.FromNetwork;
            result.Error = network.Error;
            return result;
        }

        /// <summary>
        /// Applies the last cached payload immediately, without touching the
        /// network. Safe to call on the UI thread.
        /// </summary>
        public static VersionCatalogUpdateResult ApplyCache()
        {
            VersionCatalogUpdateResult result = new VersionCatalogUpdateResult();
            string cache = ReadCache();
            if (!String.IsNullOrEmpty(cache))
            {
                try
                {
                    result.Added = ApplyJson(cache);
                    result.FromCache = true;
                }
                catch
                {
                    result.Error = "版本缓存已损坏，已忽略。";
                }
            }
            return result;
        }

        /// <summary>Fetches and applies the online catalog; never throws.</summary>
        public static VersionCatalogUpdateResult UpdateNetwork()
        {
            VersionCatalogUpdateResult result = new VersionCatalogUpdateResult();
            try
            {
                string json = Download();
                result.Added = ApplyJson(json);
                result.FromNetwork = true;
                SaveCache(json);
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
            }
            return result;
        }

        /// <summary>Parses a catalog payload and merges newer formats.</summary>
        public static int ApplyJson(string json)
        {
            if (String.IsNullOrEmpty(json))
                throw new FormatException("版本表为空。");

            object parsed = JsonUtil.Parse(json);
            IEnumerable entries = parsed as IEnumerable;
            if (entries == null || parsed is string || parsed is IDictionary)
                throw new FormatException("版本表根节点不是数组。");

            Dictionary<long, RemoteRelease> releases = new Dictionary<long, RemoteRelease>();
            int count = 0;
            foreach (object raw in entries)
            {
                if (++count > 5000) break;
                Dictionary<string, object> item = raw as Dictionary<string, object>;
                if (item == null) continue;

                string type = JsonUtil.GetString(item, "type");
                if (!String.Equals(type, "release", StringComparison.OrdinalIgnoreCase))
                    continue;

                string id = JsonUtil.GetString(item, "id");
                if (String.IsNullOrEmpty(id)) continue;

                int format = JsonUtil.GetInt(item, "resource_pack_version", 0);
                int minor = JsonUtil.GetInt(item, "resource_pack_version_minor", 0);
                if (format < 1 || format > 9999 || minor < 0 || minor > 999)
                    continue;

                DateTime time;
                DateTime.TryParse(JsonUtil.GetString(item, "release_time"),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal,
                    out time);

                long key = (long)format * 1000L + minor;
                RemoteRelease release = new RemoteRelease();
                release.Id = id;
                release.Format = format;
                release.Minor = minor;
                release.Time = time;

                RemoteRelease existing;
                if (!releases.TryGetValue(key, out existing) || release.Time > existing.Time)
                    releases[key] = release;
            }

            List<VersionInfo> versions = new List<VersionInfo>(releases.Count);
            foreach (RemoteRelease release in releases.Values)
            {
                string tag = SafeTag(release.Id);
                versions.Add(new VersionInfo(release.Id, release.Id, tag,
                    release.Format, release.Minor));
            }
            versions.Sort(delegate(VersionInfo a, VersionInfo b)
            {
                long ka = (long)a.Format * 1000L + a.Minor;
                long kb = (long)b.Format * 1000L + b.Minor;
                return ka.CompareTo(kb);
            });
            return VersionCatalog.MergeRemote(versions);
        }

        private static string Download()
        {
            try
            {
                // TLS 1.2 is required by the CDN; this is a no-op on systems
                // where the OS already negotiates it.
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            }
            catch
            {
            }

            Exception last = null;
            for (int i = 0; i < RemoteUrls.Length; i++)
            {
                try
                {
                    return Download(RemoteUrls[i]);
                }
                catch (Exception ex)
                {
                    last = ex;
                }
            }
            throw new WebException("版本表连接失败：" + (last == null ? "未知错误" : last.Message), last);
        }

        private static string Download(string url)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "MCResourcePackConverter/1.0";
            request.Accept = "application/json";
            request.Timeout = 6000;
            request.ReadWriteTimeout = 6000;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;

            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                string contentType = response.ContentType;
                if (!String.IsNullOrEmpty(contentType) &&
                    contentType.IndexOf("json", StringComparison.OrdinalIgnoreCase) < 0)
                    throw new InvalidDataException("版本表返回的不是 JSON。");

                StringBuilder sb = new StringBuilder(16384);
                char[] buffer = new char[8192];
                int read;
                while ((read = reader.Read(buffer, 0, buffer.Length)) > 0)
                {
                    sb.Append(buffer, 0, read);
                    if (sb.Length > MaxBytes)
                        throw new InvalidDataException("版本表超过大小限制。");
                }
                return sb.ToString();
            }
        }

        private static string CachePath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "MCResourcePackConverter");
            if (String.IsNullOrEmpty(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)))
                dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cache");
            return Path.Combine(dir, "versions-cache.json");
        }

        private static string ReadCache()
        {
            try
            {
                string path = CachePath();
                if (File.Exists(path))
                {
                    string text = File.ReadAllText(path, Encoding.UTF8);
                    if (text.Length <= MaxBytes) return text;
                }
            }
            catch
            {
            }
            return null;
        }

        private static void SaveCache(string json)
        {
            try
            {
                string path = CachePath();
                string dir = Path.GetDirectoryName(path);
                if (!String.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, json, new UTF8Encoding(false));
            }
            catch
            {
                // Cache is best-effort; the embedded table remains available.
            }
        }

        private static string SafeTag(string id)
        {
            StringBuilder sb = new StringBuilder(id.Length);
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                if (Char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_')
                    sb.Append(c);
                else
                    sb.Append('_');
            }
            return sb.Length == 0 ? "remote" : sb.ToString();
        }

        private sealed class RemoteRelease
        {
            public string Id;
            public int Format;
            public int Minor;
            public DateTime Time;
        }
    }
}
