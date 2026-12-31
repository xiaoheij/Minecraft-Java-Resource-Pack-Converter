using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MCResourcePackConverter
{
    internal sealed class PackSearchItem
    {
        public string ProjectId;
        public string Slug;
        public string Title;
        public string Description;
        public string Author;
        public string Categories;
        public string Versions;
        public string IconUrl;
        public int Downloads;
        public int Follows;
        public int Color;
        public string LatestVersion;

        public string Initials
        {
            get
            {
                string value = Title;
                if (String.IsNullOrEmpty(value)) return "?";
                value = value.Trim();
                if (value.Length == 1) return value.ToUpperInvariant();
                return value.Substring(0, 1).ToUpperInvariant() +
                       value.Substring(1, 1).ToLowerInvariant();
            }
        }

        public string DownloadLabel
        {
            get { return PackBrowserService.FormatDownloads(Downloads); }
        }
    }

    internal sealed class PackSearchPage
    {
        public List<PackSearchItem> Hits = new List<PackSearchItem>();
        public int Total;
    }

    internal sealed class PackVersionItem
    {
        public string VersionId;
        public string VersionNumber;
        public string Name;
        public string Type;
        public DateTime Published;
        public string GameVersions;
        public DownloadedPackFile File;

        public override string ToString()
        {
            string number = String.IsNullOrEmpty(VersionNumber) ? Name : VersionNumber;
            string size = File == null ? "" : "  ·  " + FormatSize(File.Size);
            return number + "  ·  " + GameVersions + size;
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024L * 1024L) return (bytes / 1024.0).ToString("0.0") + " KB";
            return (bytes / 1024.0 / 1024.0).ToString("0.0") + " MB";
        }
    }

    internal sealed class PackProjectDetails
    {
        public string ProjectId;
        public string Slug;
        public string Title;
        public string Description;
        public string Body;
        public string Author;
        public string Categories;
        public string License;
        public string SourceUrl;
        public int Downloads;
        public int Follows;
        public int Color;
    }

    internal static class PackBrowserService
    {
        public const int PageSize = 9;

        public static PackSearchPage Search(string query, string category,
            string sort, string gameVersion, int offset)
        {
            StringBuilder url = new StringBuilder();
            url.Append("https://api.modrinth.com/v2/search?query=");
            url.Append(Uri.EscapeDataString(query ?? ""));
            url.Append("&limit=").Append(PageSize);
            url.Append("&offset=").Append(Math.Max(0, offset));
            url.Append("&index=");
            url.Append(String.IsNullOrEmpty(sort) ? "relevance" : sort);

            StringBuilder facets = new StringBuilder();
            facets.Append("[[\"project_type:resourcepack\"]");
            if (!String.IsNullOrEmpty(category))
                facets.Append(",[\"categories:").Append(category).Append("\"]");
            if (!String.IsNullOrEmpty(gameVersion))
                facets.Append(",[\"versions:").Append(gameVersion).Append("\"]");
            facets.Append(']');
            url.Append("&facets=").Append(Uri.EscapeDataString(facets.ToString()));

            string json = PackDownloader.GetJson(url.ToString());
            Dictionary<string, object> root = JsonUtil.Parse(json) as Dictionary<string, object>;
            if (root == null) throw new FormatException("Modrinth 搜索返回格式异常。");

            PackSearchPage page = new PackSearchPage();
            page.Total = JsonUtil.GetInt(root, "total_hits", 0);
            object[] hits = GetArray(root, "hits");
            if (hits == null) return page;

            for (int i = 0; i < hits.Length; i++)
            {
                Dictionary<string, object> hit = hits[i] as Dictionary<string, object>;
                if (hit == null) continue;
                PackSearchItem item = new PackSearchItem();
                item.ProjectId = JsonUtil.GetString(hit, "project_id");
                item.Slug = JsonUtil.GetString(hit, "slug");
                item.Title = JsonUtil.GetString(hit, "title");
                item.Description = JsonUtil.GetString(hit, "description");
                item.Author = JsonUtil.GetString(hit, "author");
                item.Categories = JoinStrings(GetArray(hit, "categories"), 4);
                item.Versions = JoinStrings(GetArray(hit, "versions"), 3);
                item.IconUrl = JsonUtil.GetString(hit, "icon_url");
                item.Downloads = JsonUtil.GetInt(hit, "downloads", 0);
                item.Follows = JsonUtil.GetInt(hit, "follows", 0);
                item.Color = JsonUtil.GetInt(hit, "color", 0);
                item.LatestVersion = JsonUtil.GetString(hit, "latest_version");
                if (!String.IsNullOrEmpty(item.ProjectId) && !String.IsNullOrEmpty(item.Title))
                    page.Hits.Add(item);
            }
            return page;
        }

        public static PackProjectDetails GetProject(string projectId)
        {
            string json = PackDownloader.GetJson("https://api.modrinth.com/v2/project/" +
                Uri.EscapeDataString(projectId));
            Dictionary<string, object> root = JsonUtil.Parse(json) as Dictionary<string, object>;
            if (root == null) throw new FormatException("Modrinth 项目返回格式异常。");

            PackProjectDetails details = new PackProjectDetails();
            details.ProjectId = JsonUtil.GetString(root, "id");
            details.Slug = JsonUtil.GetString(root, "slug");
            details.Title = JsonUtil.GetString(root, "title");
            details.Description = JsonUtil.GetString(root, "description");
            details.Body = JsonUtil.GetString(root, "body");
            details.Author = "";
            details.Categories = JoinStrings(GetArray(root, "categories"), 6);
            details.License = JsonUtil.GetString(root, "license");
            details.SourceUrl = JsonUtil.GetString(root, "source_url");
            details.Downloads = JsonUtil.GetInt(root, "downloads", 0);
            details.Follows = JsonUtil.GetInt(root, "follows", 0);
            details.Color = JsonUtil.GetInt(root, "color", 0);
            return details;
        }

        public static List<PackVersionItem> GetVersions(string projectId)
        {
            string json = PackDownloader.GetJson("https://api.modrinth.com/v2/project/" +
                Uri.EscapeDataString(projectId) + "/version");
            object parsed = JsonUtil.Parse(json);
            IEnumerable versions = parsed as IEnumerable;
            if (versions == null || parsed is string || parsed is IDictionary)
                throw new FormatException("Modrinth 版本列表格式异常。");

            List<PackVersionItem> result = new List<PackVersionItem>();
            foreach (object raw in versions)
            {
                Dictionary<string, object> version = raw as Dictionary<string, object>;
                if (version == null) continue;
                object[] files = GetArray(version, "files");
                if (files == null) continue;

                Dictionary<string, object> file = null;
                Dictionary<string, object> first = null;
                for (int i = 0; i < files.Length; i++)
                {
                    Dictionary<string, object> candidate = files[i] as Dictionary<string, object>;
                    if (candidate == null) continue;
                    if (first == null) first = candidate;
                    object primary;
                    if (candidate.TryGetValue("primary", out primary) &&
                        primary is bool && (bool)primary)
                    {
                        file = candidate;
                        break;
                    }
                }
                if (file == null) file = first;
                if (file == null) continue;

                string url = JsonUtil.GetString(file, "url");
                if (!IsModrinthCdn(url)) continue;
                string filename = JsonUtil.GetString(file, "filename");
                if (String.IsNullOrEmpty(filename)) continue;

                DownloadedPackFile downloaded = new DownloadedPackFile();
                downloaded.FileName = System.IO.Path.GetFileName(filename);
                downloaded.Url = url;
                downloaded.Size = JsonUtil.GetInt(file, "size", 0);
                object hashesObj;
                Dictionary<string, object> hashes = file.TryGetValue("hashes", out hashesObj)
                    ? hashesObj as Dictionary<string, object> : null;
                if (hashes != null)
                {
                    downloaded.Sha512 = JsonUtil.GetString(hashes, "sha512");
                    downloaded.Sha1 = JsonUtil.GetString(hashes, "sha1");
                }

                PackVersionItem item = new PackVersionItem();
                item.VersionId = JsonUtil.GetString(version, "id");
                item.VersionNumber = JsonUtil.GetString(version, "version_number");
                item.Name = JsonUtil.GetString(version, "name");
                item.Type = JsonUtil.GetString(version, "version_type");
                item.GameVersions = JoinStrings(GetArray(version, "game_versions"), 4);
                item.File = downloaded;
                DateTime time;
                DateTime.TryParse(JsonUtil.GetString(version, "date_published"),
                    CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out time);
                item.Published = time;
                result.Add(item);
            }

            result.Sort(delegate(PackVersionItem a, PackVersionItem b)
            {
                return b.Published.CompareTo(a.Published);
            });
            return result;
        }

        public static string FormatDownloads(int downloads)
        {
            if (downloads >= 1000000)
                return (downloads / 1000000.0).ToString("0.0") + "M";
            if (downloads >= 1000)
                return (downloads / 1000.0).ToString("0.0") + "K";
            return downloads.ToString(CultureInfo.InvariantCulture);
        }

        private static object[] GetArray(Dictionary<string, object> obj, string key)
        {
            object value;
            if (obj == null || !obj.TryGetValue(key, out value)) return null;
            return value as object[];
        }

        private static string JoinStrings(object[] array, int max)
        {
            if (array == null || array.Length == 0) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < array.Length && i < max; i++)
            {
                string value = array[i] as string;
                if (String.IsNullOrEmpty(value)) continue;
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(value);
            }
            return sb.ToString();
        }

        private static bool IsModrinthCdn(string url)
        {
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return false;
            if (!String.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
                return false;
            string host = uri.Host.ToLowerInvariant();
            return host == "cdn.modrinth.com" || host == "cdn-raw.modrinth.com";
        }
    }
}
