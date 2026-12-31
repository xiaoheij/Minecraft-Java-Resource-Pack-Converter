using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace MCResourcePackConverter
{
    internal sealed class AppUpdateResult
    {
        public bool Available;
        public string Version;
        public string DownloadedPath;
        public string Notes;
        public string Error;
    }

    /// <summary>
    /// Automatic update using a signed update manifest. The manifest can be
    /// placed in an "updates" folder beside the EXE, or at the HTTPS URL in
    /// update-source.txt. Downloaded executables are checked against SHA-256
    /// and the build's pinned Authenticode certificate before being applied.
    /// </summary>
    internal static class AppUpdater
    {
        private const string SignerThumbprint =
            "CDD2A06A52EFD2F6B13BE6FBB8D9A90CB04D274E";
        private const string DefaultManifestUrl =
            "https://github.com/xiaoheij/Minecraft-Java-Resource-Pack-Converter/releases/latest/download/update.json";

        public static Version CurrentVersion
        {
            get
            {
                Version version = Assembly.GetExecutingAssembly().GetName().Version;
                return version ?? new Version(1, 0, 0, 0);
            }
        }

        public static AppUpdateResult CheckAndDownload()
        {
            AppUpdateResult result = new AppUpdateResult();
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string localManifest = Path.Combine(baseDir, "updates", "update.json");
                string manifestText = null;
                string manifestUrl = null;
                string localDir = null;

                if (File.Exists(localManifest))
                {
                    manifestText = File.ReadAllText(localManifest, Encoding.UTF8);
                    localDir = Path.GetDirectoryName(localManifest);
                }
                else
                {
                    manifestUrl = ReadSourceUrl(baseDir);
                    if (String.IsNullOrEmpty(manifestUrl)) return result;
                    if (manifestUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        manifestUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        if (!manifestUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("更新地址必须使用 HTTPS。");
                        manifestText = DownloadText(manifestUrl);
                    }
                    else
                    {
                        string path = Path.IsPathRooted(manifestUrl)
                            ? manifestUrl : Path.Combine(baseDir, manifestUrl);
                        localDir = Path.GetDirectoryName(path);
                        manifestText = File.ReadAllText(path, Encoding.UTF8);
                    }
                }

                var manifest = JsonUtil.ParseObject(manifestText);
                string versionText = JsonUtil.GetString(manifest, "version");
                string url = JsonUtil.GetString(manifest, "url");
                string expectedHash = JsonUtil.GetString(manifest, "sha256");
                result.Notes = JsonUtil.GetString(manifest, "notes");
                Version remote;
                if (!Version.TryParse((versionText ?? "").TrimStart('v', 'V'), out remote))
                    throw new InvalidDataException("更新清单版本号无效。");
                result.Version = remote.ToString();
                if (remote.CompareTo(CurrentVersion) <= 0) return result;

                if (String.IsNullOrEmpty(url))
                    throw new InvalidDataException("更新清单缺少 EXE 地址。");
                if (String.IsNullOrEmpty(expectedHash))
                    throw new InvalidDataException("更新清单缺少 sha256，已拒绝自动更新。");

                string cacheDir = UpdateCacheDirectory();
                string candidate = Path.Combine(cacheDir,
                    "MCResourcePackConverter-" + remote.ToString() + ".exe");

                bool remoteFile = url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                                  url.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
                if (remoteFile)
                {
                    if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("更新 EXE 必须使用 HTTPS。");
                    Uri direct;
                    Uri resolved;
                    if (Uri.TryCreate(url, UriKind.Absolute, out direct))
                        resolved = direct;
                    else
                        resolved = String.IsNullOrEmpty(manifestUrl) ? null : new Uri(new Uri(manifestUrl), url);
                    if (resolved == null || !String.Equals(resolved.Scheme, "https", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("更新 EXE 地址无效。");
                    DownloadFile(resolved.AbsoluteUri, candidate);
                }
                else
                {
                    string source = Path.IsPathRooted(url) ? url : Path.Combine(localDir ?? baseDir, url);
                    if (!File.Exists(source)) throw new FileNotFoundException("找不到更新 EXE。", source);
                    File.Copy(source, candidate, true);
                }

                if (!VerifyHash(candidate, expectedHash))
                {
                    try { File.Delete(candidate); } catch { }
                    throw new InvalidDataException("更新 EXE 的 SHA-256 校验失败。");
                }
                VerifySignature(candidate);
                result.DownloadedPath = candidate;
                result.Available = true;
                return result;
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
                return result;
            }
        }

        public static void ApplyAndRestart(string downloadedPath)
        {
            string target = Assembly.GetExecutingAssembly().Location;
            string appData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "MCResourcePackConverter");
            Directory.CreateDirectory(appData);
            string script = Path.Combine(appData, "apply-update.ps1");

            string ps = "$ErrorActionPreference = 'SilentlyContinue'\r\n" +
                "Wait-Process -Id " + Process.GetCurrentProcess().Id + " -Timeout 20\r\n" +
                "Start-Sleep -Milliseconds 700\r\n" +
                "$old = '" + EscapePs(target) + "'\r\n" +
                "$new = '" + EscapePs(Path.GetFullPath(downloadedPath)) + "'\r\n" +
                "$bak = $old + '.bak'\r\n" +
                "Copy-Item -LiteralPath $old -Destination $bak -Force\r\n" +
                "for ($i = 0; $i -lt 30; $i++) {\r\n" +
                "    Copy-Item -LiteralPath $new -Destination $old -Force\r\n" +
                "    if ($?) { break }\r\n" +
                "    Start-Sleep -Milliseconds 500\r\n" +
                "}\r\n" +
                "Start-Process -FilePath $old\r\n" +
                "Remove-Item -LiteralPath $MyInvocation.MyCommand.Path -Force\r\n";
            File.WriteAllText(script, ps, new UTF8Encoding(true));

            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = "powershell.exe";
            info.Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + script + "\"";
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.WindowStyle = ProcessWindowStyle.Hidden;
            Process.Start(info);
        }

        private static string UpdateCacheDirectory()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string preferred = Path.Combine(appData, "MCResourcePackConverter", "update-cache");
            if (CanWrite(preferred)) return preferred;
            string beside = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "update-cache");
            if (CanWrite(beside)) return beside;
            string temp = Path.Combine(Path.GetTempPath(), "MCResourcePackConverter", "update-cache");
            Directory.CreateDirectory(temp);
            return temp;
        }

        private static bool CanWrite(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                string probe = Path.Combine(dir, ".write-test-" + Guid.NewGuid().ToString("N"));
                using (FileStream stream = new FileStream(probe, FileMode.Create, FileAccess.Write, FileShare.None))
                    stream.WriteByte(0);
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string ReadSourceUrl(string baseDir)
        {
            try
            {
                string path = Path.Combine(baseDir, "update-source.txt");
                if (File.Exists(path))
                {
                    string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i].Trim();
                        if (line.Length == 0 || line.StartsWith("#")) continue;
                        if (line.StartsWith("UPDATE_URL=", StringComparison.OrdinalIgnoreCase))
                            line = line.Substring("UPDATE_URL=".Length).Trim();
                        return line;
                    }
                }
            }
            catch
            {
            }
            return DefaultManifestUrl;
        }

        private static string DownloadText(string url)
        {
            SetTls();
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "MCResourcePackConverter/1.0 (local app)";
            request.Accept = "application/json, text/plain";
            request.Timeout = 15000;
            request.ReadWriteTimeout = 15000;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                string text = reader.ReadToEnd();
                if (text.Length > 1024 * 1024) throw new InvalidDataException("更新清单过大。");
                return text;
            }
        }

        private static void DownloadFile(string url, string path)
        {
            SetTls();
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "MCResourcePackConverter/1.0 (local app)";
            request.Timeout = 30000;
            request.ReadWriteTimeout = 60000;
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream input = response.GetResponseStream())
            using (FileStream output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] buffer = new byte[64 * 1024];
                long total = 0;
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    total += read;
                    if (total > 300L * 1024L * 1024L)
                        throw new InvalidDataException("更新 EXE 超过 300 MB 限制。");
                    output.Write(buffer, 0, read);
                }
            }
        }

        private static bool VerifyHash(string path, string expected)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                byte[] digest = sha.ComputeHash(stream);
                StringBuilder sb = new StringBuilder(digest.Length * 2);
                for (int i = 0; i < digest.Length; i++) sb.Append(digest[i].ToString("x2"));
                return String.Equals(sb.ToString(), expected.Trim(), StringComparison.OrdinalIgnoreCase);
            }
        }

        private static void VerifySignature(string path)
        {
            X509Certificate cert = X509Certificate.CreateFromSignedFile(path);
            string thumbprint = cert.GetCertHashString();
            if (!String.Equals(thumbprint, SignerThumbprint, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("更新 EXE 的签名证书不是本程序的发布证书。");
        }

        private static void SetTls()
        {
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; }
            catch { }
        }

        private static string EscapePs(string value)
        {
            return (value ?? "").Replace("'", "''");
        }
    }
}
