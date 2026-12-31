using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace MCResourcePackConverter
{
    internal sealed class PackCatalogEntry
    {
        public readonly string ProjectId;
        public readonly string Slug;
        public readonly string Name;
        public readonly string Author;
        public readonly string Tag;
        public readonly string Description;
        public readonly Color Accent;

        public PackCatalogEntry(string projectId, string slug, string name, string author,
            string tag, string description, Color accent)
        {
            ProjectId = projectId;
            Slug = slug;
            Name = name;
            Author = author;
            Tag = tag;
            Description = description;
            Accent = accent;
        }

        public string ProjectUrl
        {
            get { return "https://modrinth.com/resourcepack/" + Slug; }
        }
    }

    internal static class PackDownloadCatalog
    {
        internal static readonly PackCatalogEntry[] Packs = new PackCatalogEntry[]
        {
            new PackCatalogEntry("rox3U8B6", "bare-bones", "Bare Bones", "RobotPants",
                "16x · 预告片风格", "把 Minecraft 变成官方预告片里的干净、低饱和风格。",
                Color.FromArgb(104, 201, 125)),
            new PackCatalogEntry("w0TnApzs", "faithful-32x", "Faithful 32x", "Faithful",
                "32x · 原版增强", "保留原版手感，把分辨率提升到 32x。",
                Color.FromArgb(93, 164, 255)),
            new PackCatalogEntry("50dA9Sha", "fresh-animations", "Fresh Animations", "FreshLX",
                "实体动画 · 需 ETF", "让生物动作更接近预告片；通常需要 OptiFine 或 Entity Texture Features。",
                Color.FromArgb(242, 193, 88)),
            new PackCatalogEntry("DCHWs5EF", "bare-bones-x-fresh-animations", "Bare Bones x Fresh Animations", "Team Hibiscus",
                "兼容补丁 · 16x", "让 Bare Bones 与 Fresh Animations 一起使用。",
                Color.FromArgb(190, 143, 255)),
            new PackCatalogEntry("bkFF9W8s", "classic-faithful-32x", "Classic Faithful 32x", "Faithful",
                "32x · 经典风格", "延续 Vattic 经典 Faithful 的 32x 纹理。",
                Color.FromArgb(93, 200, 235)),
            new PackCatalogEntry("6AXoO5ip", "betterleaves", "Better Leaves", "PandaDEV",
                "16x · 树叶优化", "无需模组，让树叶更蓬松、更有层次。",
                Color.FromArgb(110, 210, 120))
        };
    }

    internal sealed class DownloadedPackFile
    {
        public string VersionName;
        public string FileName;
        public string Url;
        public long Size;
        public string Sha512;
        public string Sha1;
    }

    internal static class PackDownloader
    {
        private const long MaxDownloadBytes = 250L * 1024L * 1024L;

        internal static string Download(PackCatalogEntry entry, BackgroundWorker worker)
        {
            Report(worker, 4, "正在获取 " + entry.Name + " 的版本信息…");
            DownloadedPackFile file = ResolveFile(entry, worker);
            return DownloadFile(file, worker);
        }

        internal static string DownloadFile(DownloadedPackFile file, BackgroundWorker worker)
        {
            Report(worker, 12, "准备下载 " + file.FileName);

            string path = UniquePath(DownloadDirectory(), file.FileName);
            try
            {
                DownloadTo(file, path, worker);

                Report(worker, 96, "正在校验文件…");
                VerifyHash(path, file);
                using (ZipArchive zip = ZipFile.OpenRead(path))
                {
                    if (zip.GetEntry("pack.mcmeta") == null)
                        throw new InvalidDataException("下载的文件不是有效材质包：缺少 pack.mcmeta。");
                }

                Report(worker, 100, "下载完成");
                return path;
            }
            catch
            {
                try { if (File.Exists(path)) File.Delete(path); }
                catch { }
                throw;
            }
        }

        private static DownloadedPackFile ResolveFile(PackCatalogEntry entry, BackgroundWorker worker)
        {
            string url = "https://api.modrinth.com/v2/project/" +
                         Uri.EscapeDataString(entry.ProjectId) + "/version";
            string json = GetJson(url);
            object parsed = JsonUtil.Parse(json);
            IEnumerable versions = parsed as IEnumerable;
            if (versions == null || parsed is string || parsed is IDictionary)
                throw new InvalidDataException("Modrinth 版本接口返回格式异常。");

            DownloadedPackFile best = null;
            DateTime bestTime = DateTime.MinValue;
            DownloadedPackFile fallback = null;
            DateTime fallbackTime = DateTime.MinValue;

            foreach (object raw in versions)
            {
                Dictionary<string, object> version = raw as Dictionary<string, object>;
                if (version == null) continue;
                Dictionary<string, object> file = FindPrimaryFile(version);
                if (file == null) continue;

                string fileUrl = JsonUtil.GetString(file, "url");
                if (!IsModrinthCdn(fileUrl)) continue;

                DownloadedPackFile candidate = BuildFile(version, file, fileUrl);
                if (candidate == null) continue;

                DateTime time;
                DateTime.TryParse(JsonUtil.GetString(version, "date_published"),
                    CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out time);

                string type = JsonUtil.GetString(version, "version_type");
                bool release = String.Equals(type, "release", StringComparison.OrdinalIgnoreCase);
                if (release)
                {
                    if (best == null || time > bestTime)
                    {
                        best = candidate;
                        bestTime = time;
                    }
                }
                else if (fallback == null || time > fallbackTime)
                {
                    fallback = candidate;
                    fallbackTime = time;
                }
            }

            if (best == null) best = fallback;
            if (best == null)
                throw new InvalidDataException("没有找到可下载的 " + entry.Name + " 版本。");
            return best;
        }

        private static Dictionary<string, object> FindPrimaryFile(Dictionary<string, object> version)
        {
            object[] files = version.ContainsKey("files") ? version["files"] as object[] : null;
            if (files == null) return null;
            Dictionary<string, object> first = null;
            for (int i = 0; i < files.Length; i++)
            {
                Dictionary<string, object> file = files[i] as Dictionary<string, object>;
                if (file == null) continue;
                if (first == null) first = file;
                object primary;
                if (file.TryGetValue("primary", out primary) && primary is bool && (bool)primary)
                    return file;
            }
            return first;
        }

        private static DownloadedPackFile BuildFile(Dictionary<string, object> version,
            Dictionary<string, object> file, string url)
        {
            string filename = JsonUtil.GetString(file, "filename");
            if (String.IsNullOrEmpty(filename)) return null;
            filename = Path.GetFileName(filename);
            if (String.IsNullOrEmpty(filename)) return null;

            DownloadedPackFile result = new DownloadedPackFile();
            result.VersionName = JsonUtil.GetString(version, "version_number");
            result.FileName = filename;
            result.Url = url;
            result.Size = JsonUtil.GetInt(file, "size", 0);

            object hashesObj;
            Dictionary<string, object> hashes = file.TryGetValue("hashes", out hashesObj)
                ? hashesObj as Dictionary<string, object> : null;
            if (hashes != null)
            {
                result.Sha512 = JsonUtil.GetString(hashes, "sha512");
                result.Sha1 = JsonUtil.GetString(hashes, "sha1");
            }
            return result;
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

        internal static string GetJson(string url)
        {
            SetTls();
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "MCResourcePackConverter/1.0 (local app)";
            request.Accept = "application/json";
            request.Timeout = 15000;
            request.ReadWriteTimeout = 15000;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;

            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                string contentType = response.ContentType;
                if (!String.IsNullOrEmpty(contentType) &&
                    contentType.IndexOf("json", StringComparison.OrdinalIgnoreCase) < 0)
                    throw new InvalidDataException("Modrinth 返回的不是 JSON。");
                StringBuilder sb = new StringBuilder(8192);
                char[] buffer = new char[8192];
                int read;
                while ((read = reader.Read(buffer, 0, buffer.Length)) > 0)
                {
                    sb.Append(buffer, 0, read);
                    if (sb.Length > 4 * 1024 * 1024)
                        throw new InvalidDataException("Modrinth 版本列表过大。");
                }
                return sb.ToString();
            }
        }

        private static void DownloadTo(DownloadedPackFile file, string path, BackgroundWorker worker)
        {
            SetTls();
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(file.Url);
            request.UserAgent = "MCResourcePackConverter/1.0 (local app)";
            request.Timeout = 30000;
            request.ReadWriteTimeout = 60000;

            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream input = response.GetResponseStream())
            using (FileStream output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                long total = response.ContentLength > 0 ? response.ContentLength : file.Size;
                if (total > MaxDownloadBytes)
                    throw new InvalidDataException("资源包超过 250 MB 限制。");

                byte[] buffer = new byte[64 * 1024];
                long received = 0;
                int read;
                int lastPercent = -1;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (worker != null && worker.CancellationPending)
                        throw new OperationCanceledException();
                    output.Write(buffer, 0, read);
                    received += read;
                    if (total > 0)
                    {
                        int percent = Math.Min(94, 12 + (int)Math.Round(82.0 * received / total));
                        if (percent != lastPercent)
                        {
                            lastPercent = percent;
                            Report(worker, percent,
                                "正在下载 " + file.FileName + "  " + FormatSize(received) + " / " + FormatSize(total));
                        }
                    }
                }
            }
        }

        private static void VerifyHash(string path, DownloadedPackFile file)
        {
            string expected = file.Sha512;
            string algorithm = "SHA512";
            if (String.IsNullOrEmpty(expected))
            {
                expected = file.Sha1;
                algorithm = "SHA1";
            }
            if (String.IsNullOrEmpty(expected)) return;

            string actual;
            using (HashAlgorithm hash = algorithm == "SHA512" ? (HashAlgorithm)SHA512.Create() : (HashAlgorithm)SHA1.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                byte[] digest = hash.ComputeHash(stream);
                StringBuilder sb = new StringBuilder(digest.Length * 2);
                for (int i = 0; i < digest.Length; i++) sb.Append(digest[i].ToString("x2"));
                actual = sb.ToString();
            }
            if (!String.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
            {
                try { File.Delete(path); } catch { }
                throw new InvalidDataException("资源包校验失败，文件可能不完整。");
            }
        }

        private static string DownloadDirectory()
        {
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string preferred = String.IsNullOrEmpty(profile)
                ? Path.Combine(Path.GetTempPath(), "MCResourcePackConverter")
                : Path.Combine(profile, "Downloads", "MCResourcePackConverter");
            if (CanWrite(preferred)) return preferred;

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string fallback = String.IsNullOrEmpty(appData)
                ? Path.Combine(Path.GetTempPath(), "MCResourcePackConverter")
                : Path.Combine(appData, "MCResourcePackConverter", "downloads");
            if (CanWrite(fallback)) return fallback;

            string beside = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "downloads");
            if (CanWrite(beside)) return beside;

            string temp = Path.Combine(Path.GetTempPath(), "MCResourcePackConverter");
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

        private static string UniquePath(string dir, string filename)
        {
            string safe = filename;
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < invalid.Length; i++) safe = safe.Replace(invalid[i], '_');
            if (String.IsNullOrEmpty(safe)) safe = "resourcepack.zip";

            string path = Path.Combine(dir, safe);
            if (!File.Exists(path)) return path;
            string stem = Path.GetFileNameWithoutExtension(safe);
            string ext = Path.GetExtension(safe);
            for (int i = 2; i < 1000; i++)
            {
                path = Path.Combine(dir, stem + " (" + i + ")" + ext);
                if (!File.Exists(path)) return path;
            }
            throw new IOException("无法生成不重复的下载文件名。");
        }

        private static void SetTls()
        {
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; }
            catch { }
        }

        private static void Report(BackgroundWorker worker, int percent, string message)
        {
            if (worker != null) worker.ReportProgress(percent, message);
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024L * 1024L) return (bytes / 1024.0).ToString("0.0") + " KB";
            return (bytes / 1024.0 / 1024.0).ToString("0.0") + " MB";
        }
    }

    internal sealed class PackDownloadDialog : Form
    {
        private readonly List<FlatButton> _buttons = new List<FlatButton>();
        private readonly CustomProgressBar _progress;
        private readonly Label _status;
        private readonly FlatButton _cancel;
        private BackgroundWorker _worker;
        private PackCatalogEntry _activeEntry;
        private FlatButton _activeButton;
        private bool _closeAfterCancel;

        public string DownloadedPath { get; private set; }

        public PackDownloadDialog()
        {
            Text = "资源包下载";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Panel;
            DoubleBuffered = true;
            ClientSize = new Size(780, 620);
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            Padding = new Padding(1);

            FlatButton close = new FlatButton();
            close.Text = "关闭";
            close.Ghost = true;
            close.Font = UiFonts.SmallStrong;
            close.SetBounds(692, 18, 64, 30);
            close.Click += delegate { Close(); };
            Controls.Add(close);

            for (int i = 0; i < PackDownloadCatalog.Packs.Length; i++)
            {
                PackCatalogEntry entry = PackDownloadCatalog.Packs[i];
                FlatButton button = new FlatButton();
                button.Text = "下载";
                button.Primary = true;
                button.Font = UiFonts.SmallStrong;
                button.Tag = entry;
                button.SetBounds(648, 96 + i * 74 + 18, 86, 30);
                button.Click += delegate(object sender, EventArgs e)
                {
                    StartDownload((PackCatalogEntry)((FlatButton)sender).Tag, (FlatButton)sender);
                };
                Controls.Add(button);
                _buttons.Add(button);
            }

            _status = new Label();
            _status.Text = "选择资源包开始下载。";
            _status.Font = UiFonts.Small;
            _status.ForeColor = Theme.Muted;
            _status.BackColor = Color.Transparent;
            _status.SetBounds(24, 548, 600, 28);
            Controls.Add(_status);

            _progress = new CustomProgressBar();
            _progress.SetBounds(24, 584, 600, 6);
            Controls.Add(_progress);

            _cancel = new FlatButton();
            _cancel.Text = "取消";
            _cancel.Ghost = true;
            _cancel.Font = UiFonts.SmallStrong;
            _cancel.SetBounds(648, 566, 100, 34);
            _cancel.Enabled = false;
            _cancel.Click += delegate { CancelDownload(); };
            Controls.Add(_cancel);

            Opacity = 0;
            Timer fade = new Timer();
            fade.Interval = 16;
            int step = 0;
            fade.Tick += delegate
            {
                step++;
                float t = Math.Min(1f, step / 10f);
                Opacity = t * t * (3f - 2f * t);
                if (t >= 1f)
                {
                    fade.Stop();
                    fade.Dispose();
                    Opacity = 1;
                }
            };
            fade.Start();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            using (GraphicsPath path = Theme.Rounded(new RectangleF(0, 0, Width, Height), 14))
                Region = new Region(path);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRounded(g, r, 14, Theme.Panel);
            Theme.DrawRoundedBorder(g, r, 14, Theme.Border, 1f);

            TextRenderer.DrawText(g, "内置资源包下载", UiFonts.H1,
                new Rectangle(24, 18, 500, 30), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "来自 Modrinth 官方 CDN · 版权归原作者所有 · 下载后自动载入",
                UiFonts.Small, new Rectangle(24, 48, 640, 20), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            for (int i = 0; i < PackDownloadCatalog.Packs.Length; i++)
            {
                PackCatalogEntry entry = PackDownloadCatalog.Packs[i];
                int y = 96 + i * 74;
                Rectangle card = new Rectangle(18, y, 744, 66);
                Theme.FillRounded(g, card, 10, Theme.Panel2);
                Theme.DrawRoundedBorder(g, card, 10, Theme.Border, 1f);
                using (SolidBrush accent = new SolidBrush(entry.Accent))
                    g.FillRectangle(accent, 18, y + 10, 4, 46);

                TextRenderer.DrawText(g, entry.Name, UiFonts.H2,
                    new Rectangle(36, y + 6, 590, 21), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, entry.Author + "   ·   " + entry.Tag, UiFonts.Small,
                    new Rectangle(36, y + 27, 590, 16), entry.Accent,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, entry.Description, UiFonts.Body,
                    new Rectangle(36, y + 44, 590, 17), Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            using (Pen pen = new Pen(Theme.BorderSoft, 1f))
                g.DrawLine(pen, 24, 540, 732, 540);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                if (_worker != null && _worker.IsBusy) CancelDownload();
                else Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_worker != null && _worker.IsBusy && !_closeAfterCancel)
            {
                _closeAfterCancel = true;
                _worker.CancelAsync();
                _status.Text = "正在取消下载…";
                _status.ForeColor = Theme.Muted;
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }

        private void StartDownload(PackCatalogEntry entry, FlatButton button)
        {
            if (_worker != null && _worker.IsBusy) return;
            _activeEntry = entry;
            _activeButton = button;
            SetBusy(true);
            _progress.Value = 4;
            _status.ForeColor = Theme.Muted;
            _status.Text = "正在获取 " + entry.Name + " 的版本信息…";

            _worker = new BackgroundWorker();
            _worker.WorkerReportsProgress = true;
            _worker.WorkerSupportsCancellation = true;
            _worker.DoWork += delegate(object sender, DoWorkEventArgs args)
            {
                BackgroundWorker worker = (BackgroundWorker)sender;
                args.Result = PackDownloader.Download(entry, worker);
            };
            _worker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs args)
            {
                _progress.Value = args.ProgressPercentage;
                if (args.UserState is string) _status.Text = (string)args.UserState;
            };
            _worker.RunWorkerCompleted += DownloadCompleted;
            _worker.RunWorkerAsync();
        }

        private void DownloadCompleted(object sender, RunWorkerCompletedEventArgs args)
        {
            _worker = null;
            if (args.Error != null)
            {
                if (args.Error is OperationCanceledException)
                {
                    _status.Text = "已取消下载。";
                    _status.ForeColor = Theme.Muted;
                    SetBusy(false);
                    if (_closeAfterCancel) Close();
                    return;
                }

                _status.Text = "下载失败：" + args.Error.Message;
                _status.ForeColor = Theme.Danger;
                SetBusy(false);
                return;
            }

            string path = args.Result as string;
            if (String.IsNullOrEmpty(path) || !File.Exists(path))
            {
                _status.Text = "下载失败：没有生成文件。";
                _status.ForeColor = Theme.Danger;
                SetBusy(false);
                return;
            }

            DownloadedPath = path;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void SetBusy(bool busy)
        {
            for (int i = 0; i < _buttons.Count; i++) _buttons[i].Enabled = !busy;
            _cancel.Enabled = busy;
            if (busy && _activeButton != null) _activeButton.Text = "下载中";
            else
            {
                for (int i = 0; i < _buttons.Count; i++) _buttons[i].Text = "下载";
            }
        }

        private void CancelDownload()
        {
            if (_worker != null && _worker.IsBusy)
            {
                _worker.CancelAsync();
                _status.Text = "正在取消下载…";
                _status.ForeColor = Theme.Muted;
                _cancel.Enabled = false;
            }
            else
            {
                Close();
            }
        }
    }
}
