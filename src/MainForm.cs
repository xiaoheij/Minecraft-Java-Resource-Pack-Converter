using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace MCResourcePackConverter
{
    internal sealed class MainForm : Form
    {
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;
        private const int CS_DROPSHADOW = 0x20000;

        private readonly TitleBar _titleBar;
        private readonly Label _brandTitle;
        private readonly Label _brandSubtitle;
        private readonly Panel _brandAccent;
        private readonly StepHeader _stepPack;
        private readonly DropZone _dropZone;
        private readonly StepHeader _stepTarget;
        private readonly VersionPicker _targetPicker;
        private readonly StepHeader _stepOptions;
        private readonly ToggleRow _layoutToggle;
        private readonly ToggleRow _itemsToggle;
        private readonly ToggleRow _shaderToggle;
        private readonly Label _outputLabel;
        private readonly InputBox _outputBox;
        private readonly FlatButton _browseButton;
        private readonly FlatButton _convertButton;
        private readonly Label _reportTitle;
        private readonly Label _reportSubtitle;
        private readonly StatusPill _statusPill;
        private readonly CardPanel _reportCard;
        private readonly RichTextBox _report;
        private readonly ThinScrollBar _reportBar;
        private readonly Timer _reportSync;
        private bool _syncingReport;
        private readonly CustomProgressBar _progress;
        private readonly Label _statusLine;
        private readonly FlatButton _openButton;
        private readonly FlatButton _copyButton;

        private string _inputPath;
        private int _sourceFormat = -1;
        private VersionInfo _sourceVersion;
        private bool _outputEdited;
        private bool _suppressOutputChange;
        private BackgroundWorker _worker;
        private ConversionResult _lastResult;
        private bool _closeRequested;
        private readonly Icon _appIcon;
        private readonly AnimatedAppIcon _animatedAppIcon;
        private readonly Timer _iconTimer;
        private int _iconFrameIndex;
        private Bitmap _backgroundCache;
        private Size _backgroundCacheSize;
        private string _pendingInitialPath;
        private bool _catalogUpdateStarted;
        private bool _updateCheckStarted;
        private bool _catalogUpdated;
        private VersionCatalogUpdateResult _pendingCatalogResult;
        private readonly WorkspaceRail _rail;
        private readonly TitleButton _themeButton;
        private readonly ToolTip _toolTip;
        private readonly Timer _themeFadeTimer;
        private readonly Timer _startupTimer;
        private int _startupStep;
        private int _themeFadeStep;
        private const int ThemeFadeSteps = 18;
        private FadeOverlay _fadeOverlay;
        private string _loadedSourceLabel;
        private string _loadedDescription;
        private int _loadedFileCount;
        private long _loadedTotalBytes;

        public MainForm(string initialPath)
        {
            Theme.Apply(LoadThemePreference());
            _appIcon = LoadAppIcon();
            _animatedAppIcon = new AnimatedAppIcon();
            _iconTimer = new Timer();
            _iconTimer.Interval = 80;
            _iconTimer.Tick += delegate { AdvanceAppIcon(); };

            Text = "材质包版本转换器";
            Icon = _appIcon;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1120, 680);
            MinimumSize = new Size(1120, 680);
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Bg;
            Font = UiFonts.Body;
            ForeColor = Theme.Text;
            DoubleBuffered = true;
            KeyPreview = true;
            AllowDrop = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _titleBar = new TitleBar();
            _titleBar.AppIcon = _appIcon;
            _titleBar.Height = 44;
            _titleBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _titleBar.SetBounds(0, 0, ClientSize.Width, 44);
            _titleBar.MouseDown += DragWindow;
            Controls.Add(_titleBar);

            _themeButton = new TitleButton();
            _themeButton.IsTheme = true;
            _themeButton.SetBounds(ClientSize.Width - 136, 6, 34, 32);
            _themeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _themeButton.Click += delegate { ToggleTheme(); };
            _titleBar.Controls.Add(_themeButton);

            _toolTip = new ToolTip();
            _toolTip.SetToolTip(_themeButton, "切换浅色 / 深色 (Ctrl+D)");

            _themeFadeTimer = new Timer();
            _themeFadeTimer.Interval = 16;
            _themeFadeTimer.Tick += ThemeFadeTick;

            _startupTimer = new Timer();
            _startupTimer.Interval = 16;
            _startupTimer.Tick += delegate
            {
                _startupStep++;
                float t = Math.Min(1f, _startupStep / 16f);
                Opacity = t * t * (3f - 2f * t);
                if (t >= 1f)
                {
                    _startupTimer.Stop();
                    Opacity = 1;
                }
            };

            TitleButton close = new TitleButton();
            close.IsClose = true;
            close.SetBounds(ClientSize.Width - 46, 6, 42, 32);
            close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            close.Click += delegate { Close(); };
            _titleBar.Controls.Add(close);

            TitleButton minimize = new TitleButton();
            minimize.SetBounds(ClientSize.Width - 90, 6, 42, 32);
            minimize.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            minimize.Click += delegate { WindowState = FormWindowState.Minimized; };
            _titleBar.Controls.Add(minimize);

            _brandAccent = new Panel();
            _brandAccent.BackColor = Theme.Accent;
            _brandAccent.SetBounds(26, 66, 3, 40);
            Controls.Add(_brandAccent);

            _brandTitle = MakeLabel("材质包版本转换器", UiFonts.Brand, "text");
            _brandTitle.SetBounds(40, 58, 520, 38);
            Controls.Add(_brandTitle);

            _brandSubtitle = MakeLabel("Minecraft Java · Resource Pack Converter", UiFonts.Small, "muted");
            _brandSubtitle.SetBounds(42, 96, 500, 20);
            Controls.Add(_brandSubtitle);

            _stepPack = new StepHeader();
            _stepPack.Number = "1";
            _stepPack.Text = "选择材质包";
            _stepPack.Caption = "ZIP / 文件夹";
            _stepPack.SetBounds(26, 126, 540, 24);
            Controls.Add(_stepPack);

            _dropZone = new DropZone();
            _dropZone.AppIcon = _appIcon;
            _dropZone.SetBounds(26, 153, 540, 132);
            _dropZone.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            _dropZone.ChooseZip += delegate { ChooseZip(); };
            _dropZone.ChooseFolder += delegate { ChooseFolder(); };
            _dropZone.DownloadPack += delegate { DownloadPack(); };
            _dropZone.AllowDrop = true;
            _dropZone.DragEnter += HandleDragEnter;
            _dropZone.DragLeave += HandleDragLeave;
            _dropZone.DragDrop += HandleDragDrop;
            Controls.Add(_dropZone);

            _stepTarget = new StepHeader();
            _stepTarget.Number = "2";
            _stepTarget.Text = "选择目标版本";
            _stepTarget.Caption = "pack_format";
            _stepTarget.SetBounds(26, 300, 540, 24);
            Controls.Add(_stepTarget);

            _targetPicker = new VersionPicker(VersionCatalog.NewestFirst());
            _targetPicker.SetBounds(26, 326, 540, 46);
            _targetPicker.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            _targetPicker.SelectedVersion = VersionCatalog.Stable;
            _targetPicker.SelectedVersionChanged += delegate { TargetChanged(); };
            Controls.Add(_targetPicker);

            _stepOptions = new StepHeader();
            _stepOptions.Number = "3";
            _stepOptions.Text = "转换选项";
            _stepOptions.Caption = "建议保持开启";
            _stepOptions.SetBounds(26, 385, 540, 24);
            Controls.Add(_stepOptions);

            _layoutToggle = new ToggleRow();
            _layoutToggle.Text = "智能修复路径与引用";
            _layoutToggle.Description = "1.13 扁平化、1.20.3 short_grass、语言与模型路径";
            _layoutToggle.Checked = true;
            _layoutToggle.SetBounds(26, 408, 540, 44);
            Controls.Add(_layoutToggle);

            _itemsToggle = new ToggleRow();
            _itemsToggle.Text = "生成 1.21.4+ 物品定义";
            _itemsToggle.Description = "从 models/item 生成 items/，保留 custom_model_data 覆盖";
            _itemsToggle.Checked = true;
            _itemsToggle.SetBounds(26, 453, 540, 44);
            Controls.Add(_itemsToggle);

            _shaderToggle = new ToggleRow();
            _shaderToggle.Text = "26.3 着色器安全模式";
            _shaderToggle.Description = "禁用自定义核心着色器，使用原版避免重载失败";
            _shaderToggle.Checked = true;
            _shaderToggle.SetBounds(26, 492, 540, 42);
            Controls.Add(_shaderToggle);

            _outputLabel = MakeLabel("输出文件", UiFonts.BodyStrong, "text");
            _outputLabel.SetBounds(26, 540, 200, 20);
            Controls.Add(_outputLabel);

            _outputBox = new InputBox();
            _outputBox.SetBounds(26, 560, 436, 40);
            _outputBox.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            _outputBox.Inner.TextChanged += delegate
            {
                if (!_suppressOutputChange) _outputEdited = true;
            };
            Controls.Add(_outputBox);

            _browseButton = new FlatButton();
            _browseButton.Text = "浏览";
            _browseButton.Ghost = true;
            _browseButton.SetBounds(474, 560, 92, 40);
            _browseButton.Click += delegate { BrowseOutput(); };
            Controls.Add(_browseButton);

            _convertButton = new FlatButton();
            _convertButton.Text = "开始转换";
            _convertButton.Primary = true;
            _convertButton.ShowArrow = true;
            _convertButton.Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
            _convertButton.SetBounds(26, 612, 540, 48);
            _convertButton.Enabled = false;
            _convertButton.Click += delegate { ConvertOrCancel(); };
            Controls.Add(_convertButton);

            _reportTitle = MakeLabel("转换报告", UiFonts.H1, "text");
            _reportTitle.SetBounds(590, 56, 230, 28);
            _reportTitle.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            Controls.Add(_reportTitle);

            _reportSubtitle = MakeLabel("转换过程与兼容性提示 · 文件不会离开本机", UiFonts.Small, "muted");
            _reportSubtitle.SetBounds(590, 86, 310, 20);
            _reportSubtitle.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            Controls.Add(_reportSubtitle);

            _statusPill = new StatusPill();
            _statusPill.SetState(PillState.Idle, "等待");
            _statusPill.SetBounds(842, 60, 92, 26);
            _statusPill.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            Controls.Add(_statusPill);

            _reportCard = new CardPanel();
            _reportCard.SetBounds(590, 116, 344, 444);
            _reportCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right;
            Controls.Add(_reportCard);

            _report = new RichTextBox();
            _report.BorderStyle = BorderStyle.None;
            _report.BackColor = Theme.Panel;
            _report.ForeColor = Theme.Text;
            _report.Font = UiFonts.Body;
            _report.ReadOnly = true;
            _report.DetectUrls = false;
            _report.WordWrap = true;
            _report.ScrollBars = RichTextBoxScrollBars.None;
            _report.SetBounds(14, 14, _reportCard.Width - 42, _reportCard.Height - 28);
            _report.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            _reportCard.Controls.Add(_report);

            _reportBar = new ThinScrollBar();
            _reportBar.SetBounds(_reportCard.Width - 18, 14, 7, _reportCard.Height - 28);
            _reportBar.Anchor = AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom;
            _reportBar.ValueChanged += delegate
            {
                if (!_syncingReport) ScrollReportToLine(_reportBar.Value);
            };
            _reportCard.Controls.Add(_reportBar);
            _reportBar.BringToFront();

            _reportSync = new Timer();
            _reportSync.Interval = 160;
            _reportSync.Tick += delegate { SyncReportScroll(); };
            _reportSync.Start();

            _progress = new CustomProgressBar();
            _progress.SetBounds(590, 574, 344, 5);
            _progress.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            Controls.Add(_progress);

            _statusLine = MakeLabel("等待选择材质包", UiFonts.Small, "muted");
            _statusLine.SetBounds(590, 585, 344, 18);
            _statusLine.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            Controls.Add(_statusLine);

            _openButton = new FlatButton();
            _openButton.Text = "打开输出文件夹";
            _openButton.Ghost = true;
            _openButton.SetBounds(590, 608, 178, 38);
            _openButton.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            _openButton.Enabled = false;
            _openButton.Click += delegate { OpenOutputFolder(); };
            Controls.Add(_openButton);

            _copyButton = new FlatButton();
            _copyButton.Text = "复制报告";
            _copyButton.Ghost = true;
            _copyButton.SetBounds(778, 608, 156, 38);
            _copyButton.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            _copyButton.Enabled = false;
            _copyButton.Click += delegate { CopyReport(); };
            Controls.Add(_copyButton);

            _rail = new WorkspaceRail();
            _rail.SetBounds(0, 44, 190, ClientSize.Height - 44);
            _rail.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom;
            _rail.DownloadChosen += delegate { DownloadPack(); };
            Controls.Add(_rail);
            _rail.BringToFront();
            ShiftContentForRail();

            DragEnter += HandleDragEnter;
            DragLeave += HandleDragLeave;
            DragDrop += HandleDragDrop;
            FormClosing += OnFormClosing;
            KeyDown += OnKeyDown;

            ShowPlaceholder();
            SetStatus(PillState.Idle, "等待");
            _pendingInitialPath = initialPath;
        }

        private void ShiftContentForRail()
        {
            const int dx = 190;
            for (int i = 0; i < Controls.Count; i++)
            {
                Control control = Controls[i];
                if (control == _titleBar || control == _rail) continue;
                control.Left += dx;
            }

            _reportCard.Width = 310;
            _report.Width = _reportCard.Width - 42;
            _reportBar.Left = _reportCard.Width - 18;
            _progress.Width = 310;
            _statusLine.Width = 310;
            _openButton.Width = 150;
            _copyButton.Left = 940;
            _copyButton.Width = 150;
            _statusPill.Left = 998;
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (icon != null) return icon;
            }
            catch
            {
            }
            return SystemIcons.Application;
        }

        private static Label MakeLabel(string text, Font font, string role)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = font;
            label.Tag = role;
            label.ForeColor = Theme.RoleColor(role);
            label.BackColor = Color.Transparent;
            label.AutoSize = false;
            label.TextAlign = ContentAlignment.MiddleLeft;
            return label;
        }

        private static string ThemeSettingsPath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MCResourcePackConverter");
                return Path.Combine(dir, "settings.ini");
            }
        }

        private static string ThemeSettingsFallbackPath
        {
            get { return Path.Combine(Application.StartupPath, "settings.ini"); }
        }

        private static bool LoadThemePreference()
        {
            string[] paths = new string[] { ThemeSettingsPath, ThemeSettingsFallbackPath };
            for (int i = 0; i < paths.Length; i++)
            {
                try
                {
                    if (!File.Exists(paths[i])) continue;
                    string value = File.ReadAllText(paths[i]).Trim();
                    return String.Equals(value, "dark", StringComparison.OrdinalIgnoreCase);
                }
                catch
                {
                }
            }
            return false;
        }

        private static void SaveThemePreference(bool dark)
        {
            string[] paths = new string[] { ThemeSettingsPath, ThemeSettingsFallbackPath };
            for (int i = 0; i < paths.Length; i++)
            {
                try
                {
                    string dir = Path.GetDirectoryName(paths[i]);
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllText(paths[i], dark ? "dark" : "light");
                    return;
                }
                catch
                {
                }
            }
        }

        private void ToggleTheme()
        {
            if (_worker != null && _worker.IsBusy) return;
            if (_themeFadeTimer.Enabled) return;

            bool dark = !Theme.IsDark;
            Bitmap snapshot = CaptureClient();
            if (snapshot != null)
            {
                _fadeOverlay = new FadeOverlay(snapshot);
                _fadeOverlay.Dock = DockStyle.Fill;
                Controls.Add(_fadeOverlay);
                _fadeOverlay.BringToFront();
            }

            Theme.Apply(dark);
            ApplyTheme();
            SaveThemePreference(dark);

            if (_fadeOverlay != null)
            {
                _themeFadeStep = 0;
                _themeFadeTimer.Start();
            }
        }

        private Bitmap CaptureClient()
        {
            try
            {
                Rectangle screen = RectangleToScreen(ClientRectangle);
                Bitmap bitmap = new Bitmap(ClientSize.Width, ClientSize.Height,
                    System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(bitmap))
                    g.CopyFromScreen(screen.Location, Point.Empty, ClientSize);
                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        private void ThemeFadeTick(object sender, EventArgs e)
        {
            if (_fadeOverlay == null || _fadeOverlay.IsDisposed)
            {
                _themeFadeTimer.Stop();
                return;
            }
            _themeFadeStep++;
            float t = Math.Min(1f, _themeFadeStep / (float)ThemeFadeSteps);
            float eased = t * t * (3f - 2f * t);
            _fadeOverlay.Alpha = 1f - eased;
            if (t >= 1f)
            {
                _themeFadeTimer.Stop();
                Controls.Remove(_fadeOverlay);
                _fadeOverlay.Dispose();
                _fadeOverlay = null;
            }
        }

        private void ApplyTheme()
        {
            ApplyThemeChrome();
            RefreshReportForTheme();
        }

        private void ApplyThemeChrome()
        {
            SuspendLayout();
            try
            {
                BackColor = Theme.Bg;
                ForeColor = Theme.Text;
                _brandAccent.BackColor = Theme.Accent;
                _outputBox.ApplyTheme();
                _report.BackColor = Theme.Panel;
                _report.ForeColor = Theme.Text;
                _reportCard.Invalidate(true);
                _report.Invalidate();
                _statusLine.Invalidate();
                ApplyLabelTheme(this);
                if (_backgroundCache != null)
                {
                    _backgroundCache.Dispose();
                    _backgroundCache = null;
                    _backgroundCacheSize = Size.Empty;
                }
                _themeButton.Invalidate();
                if (_rail != null) _rail.ApplyTheme();
                _titleBar.Invalidate(true);
                _dropZone.Invalidate(true);
                _targetPicker.Invalidate();
                _layoutToggle.Invalidate();
                _itemsToggle.Invalidate();
                _shaderToggle.Invalidate();
                _statusPill.Invalidate();
                _reportBar.Invalidate();
                _progress.Invalidate();
                Invalidate(true);
            }
            finally
            {
                ResumeLayout(true);
            }
        }

        private static void ApplyLabelTheme(Control parent)
        {
            for (int i = 0; i < parent.Controls.Count; i++)
            {
                Control child = parent.Controls[i];
                Label label = child as Label;
                if (label != null && label.Tag is string)
                    label.ForeColor = Theme.RoleColor((string)label.Tag);
                ApplyLabelTheme(child);
            }
        }

        private void RefreshReportForTheme()
        {
            if (_lastResult != null)
            {
                ShowResult(_lastResult);
            }
            else if (!String.IsNullOrEmpty(_inputPath))
            {
                ShowLoadedReport();
            }
            else
            {
                ShowPlaceholder();
            }
        }

        private void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_animatedAppIcon.Frames.Length > 1)
            {
                ApplyAppIconFrame(0);
                _iconTimer.Start();
            }
            Opacity = 0;
            _startupStep = 0;
            _startupTimer.Start();
            if (!String.IsNullOrEmpty(_pendingInitialPath))
            {
                string path = _pendingInitialPath;
                _pendingInitialPath = null;
                SelectInput(path);
            }
            try
            {
                VersionCatalogUpdateResult cached = VersionCatalogUpdater.ApplyCache();
                if (cached.Added > 0) RefreshCatalog(cached);
            }
            catch
            {
            }
            StartCatalogUpdate();
            StartUpdateCheck();
        }

        private void ApplyAppIconFrame(int index)
        {
            if (_animatedAppIcon.Frames.Length == 0) return;
            _iconFrameIndex = index % _animatedAppIcon.Frames.Length;
            Icon frame = _animatedAppIcon.Frames[_iconFrameIndex];
            Icon = frame;
            _titleBar.AppIcon = frame;
            _dropZone.AppIcon = frame;
        }

        private void AdvanceAppIcon()
        {
            ApplyAppIconFrame(_iconFrameIndex + 1);
        }

        private void StartUpdateCheck()
        {
            if (_updateCheckStarted) return;
            _updateCheckStarted = true;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                AppUpdateResult result = AppUpdater.CheckAndDownload();
                if (IsDisposed) return;
                try
                {
                    BeginInvoke(new MethodInvoker(delegate { PromptUpdate(result); }));
                }
                catch (InvalidOperationException)
                {
                }
            });
        }

        private void PromptUpdate(AppUpdateResult result)
        {
            if (result == null || !result.Available || IsDisposed) return;
            string current = AppUpdater.CurrentVersion.ToString(3);
            string message = "发现新版本 v" + result.Version +
                "（当前 v" + current + "）。\n\n" +
                (String.IsNullOrEmpty(result.Notes) ? "" : result.Notes + "\n\n") +
                "是否立即更新并重启？";
            if (!MessageDialog.Confirm(this, "发现新版本", message, "立即更新", "稍后", false))
                return;
            try
            {
                AppUpdater.ApplyAndRestart(result.DownloadedPath);
                Close();
            }
            catch (Exception ex)
            {
                MessageDialog.Info(this, "更新失败", ex.Message);
            }
        }

        private void StartCatalogUpdate()
        {
            if (_catalogUpdateStarted) return;
            _catalogUpdateStarted = true;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                VersionCatalogUpdateResult result = VersionCatalogUpdater.UpdateNetwork();
                if (IsDisposed) return;
                try
                {
                    BeginInvoke(new MethodInvoker(delegate { ApplyCatalogUpdate(result); }));
                }
                catch (InvalidOperationException)
                {
                }
            });
        }

        private void ApplyCatalogUpdate(VersionCatalogUpdateResult result)
        {
            if (result == null || IsDisposed) return;
            if (_worker != null && _worker.IsBusy)
            {
                _pendingCatalogResult = result;
                return;
            }
            RefreshCatalog(result);
        }

        private void RefreshCatalog(VersionCatalogUpdateResult result)
        {
            _targetPicker.SetItems(VersionCatalog.NewestFirst());
            TargetChanged();

            if (result.Added > 0)
                _catalogUpdated = true;

            string caption;
            if (_catalogUpdated)
                caption = "pack_format · 已更新";
            else if (result.FromNetwork)
                caption = "pack_format · 已是最新";
            else
                caption = "pack_format · 离线内置";
            _stepTarget.Caption = caption;
            _stepTarget.Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_backgroundCache != null) _backgroundCache.Dispose();
                if (_iconTimer != null)
                {
                    _iconTimer.Stop();
                    _iconTimer.Dispose();
                }
                if (_animatedAppIcon != null) _animatedAppIcon.Dispose();
                if (_appIcon != null) _appIcon.Dispose();
                if (_reportSync != null)
                {
                    _reportSync.Stop();
                    _reportSync.Dispose();
                }
                if (_themeFadeTimer != null)
                {
                    _themeFadeTimer.Stop();
                    _themeFadeTimer.Dispose();
                }
                if (_fadeOverlay != null)
                {
                    _fadeOverlay.Dispose();
                    _fadeOverlay = null;
                }
                if (_startupTimer != null)
                {
                    _startupTimer.Stop();
                    _startupTimer.Dispose();
                }
                if (_toolTip != null) _toolTip.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath path = Theme.Rounded(new RectangleF(0, 0, Width, Height), 16))
                Region = new Region(path);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
            if (_backgroundCache == null || _backgroundCacheSize != ClientSize)
            {
                if (_backgroundCache != null) _backgroundCache.Dispose();
                _backgroundCache = new Bitmap(ClientSize.Width, ClientSize.Height);
                _backgroundCacheSize = ClientSize;
                using (Graphics bg = Graphics.FromImage(_backgroundCache))
                    DrawBackground(bg);
            }
            e.Graphics.DrawImageUnscaled(_backgroundCache, 0, 0);
        }

        private void DrawBackground(Graphics g)
        {
            using (LinearGradientBrush brush = new LinearGradientBrush(ClientRectangle,
                Theme.Bg, Theme.Bg2, 115f))
                g.FillRectangle(brush, ClientRectangle);

            // Soft ambient glow. Drawing simple translucent ellipses avoids the
            // GDI+ quirks older builds show with PathGradientBrush.
            using (SolidBrush glow = new SolidBrush(Theme.GlowGreen))
                g.FillEllipse(glow, new Rectangle(-220, -260, 820, 640));
            using (SolidBrush glow = new SolidBrush(Theme.GlowGreenSoft))
                g.FillEllipse(glow, new Rectangle(-120, -180, 620, 480));
            using (SolidBrush glow = new SolidBrush(Theme.GlowBlue))
                g.FillEllipse(glow, new Rectangle(640, 400, 480, 380));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(Theme.WindowBorder, 1f))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        private void ShowPlaceholder()
        {
            _report.Clear();
            AppendLine("准备转换", Theme.Text, UiFonts.ReportH);
            AppendLine("选择一个材质包，然后挑选目标版本。", Theme.Muted, UiFonts.Body);
            AppendLine("", Theme.Muted, UiFonts.Body);
            AppendBullet("支持 .zip 和未打包文件夹");
            AppendBullet("自动识别源 pack_format");
            AppendBullet("原文件不会被修改，输出为新的 ZIP");
            AppendLine("", Theme.Muted, UiFonts.Body);
            AppendLine("提示：1.13 与 1.21.4 是两次较大的资源结构变化。", Theme.Dim, UiFonts.Small);
        }

        private void AppendLine(string text, Color color, Font font)
        {
            if (text == null) text = "";
            _report.SelectionStart = _report.TextLength;
            _report.SelectionLength = 0;
            _report.SelectionColor = color;
            _report.SelectionFont = font;
            _report.AppendText(text + "\n");
        }

        private void AppendBullet(string text)
        {
            _report.SelectionStart = _report.TextLength;
            _report.SelectionLength = 0;
            _report.SelectionColor = Theme.Accent;
            _report.SelectionFont = UiFonts.BodyStrong;
            _report.AppendText("  ·  ");
            _report.SelectionColor = Theme.Muted;
            _report.SelectionFont = UiFonts.Body;
            _report.AppendText(text + "\n");
        }

        private void AppendHeading(string text, Color color)
        {
            _report.SelectionStart = _report.TextLength;
            _report.SelectionLength = 0;
            _report.SelectionColor = color;
            _report.SelectionFont = UiFonts.ReportH;
            _report.AppendText(text + "\n");
        }

        private void AppendWrapped(string text, Color color, Font font)
        {
            _report.SelectionStart = _report.TextLength;
            _report.SelectionLength = 0;
            _report.SelectionColor = color;
            _report.SelectionFont = font;
            _report.AppendText(text + "\n");
        }

        private void SetStatus(PillState state, string text)
        {
            _statusPill.SetState(state, text);
        }

        private void ChooseZip()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择材质包 ZIP";
                dialog.Filter = "Minecraft 材质包 (*.zip)|*.zip|所有文件 (*.*)|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    SelectInput(dialog.FileName);
            }
        }

        private void ChooseFolder()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择材质包文件夹（其中应包含 pack.mcmeta）";
                dialog.ShowNewFolderButton = false;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    SelectInput(dialog.SelectedPath);
            }
        }

        private void DownloadPack()
        {
            if (_worker != null && _worker.IsBusy) return;
            _rail.SetActive(true);
            try
            {
                using (PackBrowserDialog dialog = new PackBrowserDialog())
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK &&
                        !String.IsNullOrEmpty(dialog.DownloadedPath))
                    {
                        SelectInput(dialog.DownloadedPath);
                        _statusLine.Text = "已下载并载入：" + Path.GetFileName(dialog.DownloadedPath);
                    }
                }
            }
            finally
            {
                _rail.SetActive(false);
            }
        }

        private void SelectInput(string path)
        {
            if (String.IsNullOrEmpty(path)) return;
            if (!File.Exists(path) && !Directory.Exists(path))
            {
                MessageDialog.Info(this, "找不到材质包", "路径不存在：\n" + path);
                return;
            }

            Cursor previous = Cursor;
            Cursor = Cursors.WaitCursor;
            try
            {
                int format;
                string description;
                int fileCount;
                long totalBytes;
                using (PackInput pack = new PackInput(path))
                {
                    format = PackConverter.GetPackFormat(pack.Metadata);
                    description = PackConverter.ReadDescription(pack.Metadata);
                    fileCount = pack.Files.Count;
                    totalBytes = 0;
                    for (int i = 0; i < pack.Files.Count; i++)
                        totalBytes += pack.Files[i].Length;
                }

                _inputPath = Path.GetFullPath(path);
                _sourceFormat = format;
                _sourceVersion = VersionCatalog.FindByFormat(format);
                string sourceLabel = _sourceVersion != null
                    ? _sourceVersion.Display + "  ·  format " + format
                    : (format > 0 ? "未知版本  ·  format " + format : "未声明 format");
                string detail = sourceLabel + "  ·  " + fileCount + " 个文件  ·  " + FormatSize(totalBytes);
                _dropZone.SetSelected(_inputPath, detail);
                _outputEdited = false;
                _suppressOutputChange = true;
                _outputBox.Text = PackConverter.SuggestOutputPath(_inputPath, _targetPicker.SelectedVersion);
                _outputBox.Inner.SelectionStart = _outputBox.Text.Length;
                _outputBox.Inner.SelectionLength = 0;
                _suppressOutputChange = false;
                _convertButton.Enabled = true;
                _openButton.Enabled = false;
                _copyButton.Enabled = false;
                _lastResult = null;
                _progress.Value = 0;
                SetStatus(PillState.Idle, "等待转换");
                _statusLine.Text = "已载入 · " + sourceLabel;

                _loadedSourceLabel = sourceLabel;
                _loadedDescription = description;
                _loadedFileCount = fileCount;
                _loadedTotalBytes = totalBytes;
                ShowLoadedReport();
            }
            catch (Exception ex)
            {
                _inputPath = null;
                _sourceFormat = -1;
                _sourceVersion = null;
                _loadedSourceLabel = null;
                _loadedDescription = null;
                _loadedFileCount = 0;
                _loadedTotalBytes = 0;
                _dropZone.SetSelected(null, null);
                _convertButton.Enabled = false;
                MessageDialog.Info(this, "无法读取材质包", ex.Message);
                SetStatus(PillState.Error, "读取失败");
                _statusLine.Text = "无法读取材质包";
            }
            finally
            {
                Cursor = previous;
            }
        }

        private void ShowLoadedReport()
        {
            _report.Clear();
            AppendHeading("已载入材质包", Theme.Text);
            AppendWrapped(Path.GetFileName(_inputPath.TrimEnd('\\', '/')), Theme.Accent, UiFonts.BodyStrong);
            AppendWrapped("源版本：" + _loadedSourceLabel, Theme.Muted, UiFonts.Body);
            if (!String.IsNullOrEmpty(_loadedDescription))
                AppendWrapped("描述：" + _loadedDescription, Theme.Muted, UiFonts.Body);
            AppendWrapped("文件数：" + _loadedFileCount + "  ·  大小：" + FormatSize(_loadedTotalBytes),
                Theme.Muted, UiFonts.Body);
            if (_sourceFormat <= 0)
                AppendWrapped("注意：pack.mcmeta 中没有可识别的 pack_format。", Theme.Warning, UiFonts.Body);
            else if (_sourceVersion == null)
                AppendWrapped("注意：该 format 不在已知版本表中，将只应用通用路径规则。", Theme.Warning, UiFonts.Body);
            AppendWrapped("", Theme.Muted, UiFonts.Body);
            AppendWrapped("选择目标版本后即可开始转换。", Theme.Dim, UiFonts.Small);
            _report.SelectionStart = 0;
            _report.SelectionLength = 0;
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024L * 1024L) return (bytes / 1024.0).ToString("0.0") + " KB";
            if (bytes < 1024L * 1024L * 1024L) return (bytes / 1024.0 / 1024.0).ToString("0.0") + " MB";
            return (bytes / 1024.0 / 1024.0 / 1024.0).ToString("0.00") + " GB";
        }

        private void TargetChanged()
        {
            if (String.IsNullOrEmpty(_inputPath)) return;
            if (!_outputEdited)
            {
                _suppressOutputChange = true;
                _outputBox.Text = PackConverter.SuggestOutputPath(_inputPath, _targetPicker.SelectedVersion);
                _outputBox.Inner.SelectionStart = _outputBox.Text.Length;
                _outputBox.Inner.SelectionLength = 0;
                _suppressOutputChange = false;
            }
            if (_lastResult == null)
                _statusLine.Text = "目标：" + _targetPicker.SelectedVersion.Display +
                                   "  ·  " + _targetPicker.SelectedVersion.MetadataLabel;
        }

        private void BrowseOutput()
        {
            if (String.IsNullOrEmpty(_inputPath))
            {
                MessageDialog.Info(this, "还没有选择材质包", "请先选择一个材质包，再设置输出文件。");
                return;
            }
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "保存转换后的材质包";
                dialog.Filter = "Minecraft 材质包 (*.zip)|*.zip";
                dialog.FileName = Path.GetFileName(_outputBox.Text);
                string dir = Path.GetDirectoryName(_outputBox.Text);
                if (!String.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    dialog.InitialDirectory = dir;
                dialog.OverwritePrompt = true;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _suppressOutputChange = true;
                    _outputBox.Text = dialog.FileName;
                    _suppressOutputChange = false;
                    _outputEdited = true;
                }
            }
        }

        private void ConvertOrCancel()
        {
            if (_worker != null && _worker.IsBusy)
            {
                _worker.CancelAsync();
                _convertButton.Enabled = false;
                _convertButton.Text = "正在取消…";
                _statusLine.Text = "正在取消转换…";
                return;
            }
            StartConversion();
        }

        private void StartConversion()
        {
            if (String.IsNullOrEmpty(_inputPath))
            {
                MessageDialog.Info(this, "还没有选择材质包", "请先选择一个 .zip 文件或文件夹。");
                return;
            }
            VersionInfo target = _targetPicker.SelectedVersion;
            if (target == null) return;

            string output = _outputBox.Text.Trim();
            if (output.Length == 0)
            {
                MessageDialog.Info(this, "还没有输出文件", "请指定转换后 ZIP 的保存位置。");
                return;
            }
            if (!output.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                output += ".zip";
            try
            {
                output = Path.GetFullPath(output);
            }
            catch (Exception ex)
            {
                MessageDialog.Info(this, "输出路径无效", ex.Message);
                return;
            }
            string dir = Path.GetDirectoryName(output);
            if (String.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                MessageDialog.Info(this, "输出文件夹不存在", "请选择一个存在的文件夹：\n" + dir);
                return;
            }
            _suppressOutputChange = true;
            _outputBox.Text = output;
            _suppressOutputChange = false;

            bool overwrite = false;
            if (File.Exists(output))
            {
                if (!MessageDialog.Confirm(this, "覆盖已有文件？",
                    "输出文件已经存在：\n" + output + "\n\n继续会覆盖这个文件。", "覆盖", "取消", true))
                    return;
                overwrite = true;
            }

            ConversionOptions options = new ConversionOptions();
            options.InputPath = _inputPath;
            options.OutputPath = output;
            options.Target = target;
            options.SmartLayout = _layoutToggle.Checked;
            options.GenerateItemDefinitions = _itemsToggle.Checked;
            options.SafeShaderFallback = _shaderToggle.Checked;
            options.Overwrite = overwrite;

            _lastResult = null;
            _progress.Value = 0;
            _report.Clear();
            AppendHeading("正在转换", Theme.Text);
            AppendWrapped("目标：" + target.Display + "  ·  " + target.MetadataLabel, Theme.Muted, UiFonts.Body);
            AppendWrapped("输出：" + output, Theme.Muted, UiFonts.Body);
            AppendWrapped("", Theme.Muted, UiFonts.Body);
            AppendWrapped("正在读取并写入文件，请稍候…", Theme.Dim, UiFonts.Small);

            _statusLine.Text = "正在转换…";
            SetStatus(PillState.Working, "转换中");
            SetBusy(true);

            _worker = new BackgroundWorker();
            _worker.WorkerReportsProgress = true;
            _worker.WorkerSupportsCancellation = true;
            _worker.DoWork += delegate(object sender, DoWorkEventArgs args)
            {
                BackgroundWorker worker = (BackgroundWorker)sender;
                PackConverter converter = new PackConverter();
                converter.Progress = delegate(int percent, string message)
                {
                    worker.ReportProgress(percent, message);
                };
                converter.IsCancelled = delegate { return worker.CancellationPending; };
                args.Result = converter.Convert((ConversionOptions)args.Argument);
            };
            _worker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs args)
            {
                _progress.Value = args.ProgressPercentage;
                if (args.UserState is string)
                    _statusLine.Text = (string)args.UserState;
            };
            _worker.RunWorkerCompleted += WorkerCompleted;
            _worker.RunWorkerAsync(options);
        }

        private void SetBusy(bool busy)
        {
            _dropZone.Enabled = !busy;
            _targetPicker.Enabled = !busy;
            _layoutToggle.Enabled = !busy;
            _itemsToggle.Enabled = !busy;
            _browseButton.Enabled = !busy;
            _themeButton.Enabled = !busy;
            _openButton.Enabled = !busy && _lastResult != null;
            _copyButton.Enabled = !busy && _lastResult != null;
            _convertButton.Text = busy ? "取消转换" : "开始转换";
            _convertButton.Primary = !busy;
            _convertButton.Danger = busy;
            _convertButton.ShowArrow = !busy;
            _convertButton.Enabled = busy || !String.IsNullOrEmpty(_inputPath);
        }

        private void WorkerCompleted(object sender, RunWorkerCompletedEventArgs args)
        {
            ConversionResult result = args.Result as ConversionResult;
            _worker = null;
            SetBusy(false);
            _convertButton.Enabled = !String.IsNullOrEmpty(_inputPath);
            if (_pendingCatalogResult != null)
            {
                VersionCatalogUpdateResult pending = _pendingCatalogResult;
                _pendingCatalogResult = null;
                RefreshCatalog(pending);
            }

            if (_closeRequested)
            {
                BeginInvoke(new MethodInvoker(Close));
                return;
            }

            if (args.Error != null)
            {
                SetStatus(PillState.Error, "失败");
                _statusLine.Text = "转换失败";
                AppendHeading("转换失败", Theme.Danger);
                AppendWrapped(args.Error.Message, Theme.Danger, UiFonts.Body);
                MessageDialog.Info(this, "转换失败", args.Error.Message);
                return;
            }

            if (result == null)
            {
                SetStatus(PillState.Error, "失败");
                _statusLine.Text = "转换失败";
                MessageDialog.Info(this, "转换失败", "转换器没有返回结果。");
                return;
            }

            if (!result.Success)
            {
                if (result.Error != null && result.Error.IndexOf("取消", StringComparison.Ordinal) >= 0)
                {
                    SetStatus(PillState.Idle, "已取消");
                    _statusLine.Text = "转换已取消，原文件未修改";
                    AppendHeading("已取消", Theme.Warning);
                    AppendWrapped(result.Error, Theme.Muted, UiFonts.Body);
                }
                else
                {
                    SetStatus(PillState.Error, "失败");
                    _statusLine.Text = "转换失败";
                    AppendHeading("转换失败", Theme.Danger);
                    AppendWrapped(result.Error, Theme.Danger, UiFonts.Body);
                    MessageDialog.Info(this, "转换失败", result.Error);
                }
                return;
            }

            _lastResult = result;
            _progress.Value = 100;
            SetStatus(PillState.Success, "完成");
            _statusLine.Text = "已生成 " + Path.GetFileName(result.OutputPath);
            _openButton.Enabled = true;
            _copyButton.Enabled = true;
            ShowResult(result);

        }

        private void ShowResult(ConversionResult result)
        {
            _report.Clear();
            AppendHeading("转换完成", Theme.Accent);
            AppendWrapped("源：" + (result.SourceVersion != null
                ? result.SourceVersion.Display + "  ·  format " + result.SourceFormat
                : "未知格式 " + result.SourceFormat), Theme.Muted, UiFonts.Body);
            AppendWrapped("目标：" + result.Target.Display + "  ·  " + result.Target.MetadataLabel,
                Theme.Muted, UiFonts.Body);
            AppendWrapped("", Theme.Muted, UiFonts.Body);

            AppendWrapped("文件  " + result.CopiedFiles +
                          "     重命名  " + result.RenamedFiles, Theme.Text, UiFonts.BodyStrong);
            AppendWrapped("JSON 修复  " + result.JsonFixed +
                          "     生成  " + result.GeneratedFiles, Theme.Text, UiFonts.BodyStrong);
            if (result.ShaderFixed > 0)
                AppendWrapped("着色器升级  " + result.ShaderFixed, Theme.Text, UiFonts.BodyStrong);
            if (result.ShaderFallback > 0)
                AppendWrapped("着色器回退  " + result.ShaderFallback, Theme.Warning, UiFonts.BodyStrong);
            if (result.LanguageFiles > 0)
                AppendWrapped("语言文件转换  " + result.LanguageFiles, Theme.Muted, UiFonts.Body);
            if (result.SkippedFiles > 0)
                AppendWrapped("跳过重复文件  " + result.SkippedFiles, Theme.Warning, UiFonts.Body);
            AppendWrapped("", Theme.Muted, UiFonts.Body);

            AppendWrapped("输出", Theme.Text, UiFonts.BodyStrong);
            AppendWrapped(result.OutputPath, Theme.Accent, UiFonts.Small);
            AppendWrapped("", Theme.Muted, UiFonts.Body);

            if (result.Details.Count > 0)
            {
                AppendWrapped("处理摘要", Theme.Text, UiFonts.BodyStrong);
                for (int i = 0; i < result.Details.Count; i++)
                    AppendBullet(result.Details[i]);
                AppendWrapped("", Theme.Muted, UiFonts.Body);
            }

            if (result.Warnings.Count > 0)
            {
                AppendWrapped("需要注意  (" + result.Warnings.Count + ")", Theme.Warning, UiFonts.BodyStrong);
                for (int i = 0; i < result.Warnings.Count; i++)
                {
                    _report.SelectionStart = _report.TextLength;
                    _report.SelectionLength = 0;
                    _report.SelectionColor = Theme.Warning;
                    _report.SelectionFont = UiFonts.BodyStrong;
                    _report.AppendText("  !  ");
                    _report.SelectionColor = Theme.Muted;
                    _report.SelectionFont = UiFonts.Body;
                    _report.AppendText(result.Warnings[i] + "\n");
                }
                AppendWrapped("", Theme.Muted, UiFonts.Body);
            }
            else
            {
                AppendWrapped("未发现需要手动处理的项目。", Theme.Accent, UiFonts.Body);
                AppendWrapped("", Theme.Muted, UiFonts.Body);
            }

            AppendWrapped("原文件未修改。建议在 Minecraft 中实际加载检查一次。", Theme.Dim, UiFonts.Small);
            _report.SelectionStart = 0;
            _report.SelectionLength = 0;
        }

        private const int EM_GETLINECOUNT = 0x00BA;
        private const int EM_LINEINDEX = 0x00BB;
        private const int EM_SETSEL = 0x00B1;
        private const int EM_SCROLLCARET = 0x00B7;
        private const int EM_GETFIRSTVISIBLELINE = 0x00CE;

        private void SyncReportScroll()
        {
            if (_report == null || _report.IsDisposed || !_report.IsHandleCreated) return;
            if (_reportBar == null || _reportBar.IsDisposed) return;
            int total = SendMessage(_report.Handle, EM_GETLINECOUNT, 0, 0).ToInt32();
            int first = SendMessage(_report.Handle, EM_GETFIRSTVISIBLELINE, 0, 0).ToInt32();
            int lineHeight = TextRenderer.MeasureText("Ag", _report.Font).Height;
            if (lineHeight < 1) lineHeight = 16;
            int visible = Math.Max(1, _report.ClientSize.Height / lineHeight);
            int maximum = Math.Max(0, total - visible);

            _syncingReport = true;
            _reportBar.SetRange(0, maximum, visible);
            _reportBar.SetValueSilent(first);
            _syncingReport = false;
            _reportBar.Visible = maximum > 0;
        }

        private void ScrollReportToLine(int line)
        {
            if (_report == null || !_report.IsHandleCreated) return;
            int index = SendMessage(_report.Handle, EM_LINEINDEX, line, 0).ToInt32();
            if (index < 0) return;
            SendMessage(_report.Handle, EM_SETSEL, index, index);
            SendMessage(_report.Handle, EM_SCROLLCARET, 0, 0);
        }

        private void OpenOutputFolder()
        {
            if (_lastResult == null || String.IsNullOrEmpty(_lastResult.OutputPath)) return;
            try
            {
                Process.Start("explorer.exe", "/select,\"" + _lastResult.OutputPath + "\"");
            }
            catch (Exception ex)
            {
                MessageDialog.Info(this, "无法打开文件夹", ex.Message);
            }
        }

        private void CopyReport()
        {
            try
            {
                if (_report.TextLength == 0) return;
                Clipboard.SetText(_report.Text);
                _statusLine.Text = "报告已复制到剪贴板";
            }
            catch (Exception ex)
            {
                MessageDialog.Info(this, "无法复制", ex.Message);
            }
        }

        private void HandleDragEnter(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length != 1) return;
            if (File.Exists(files[0]) && files[0].EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ||
                Directory.Exists(files[0]))
            {
                e.Effect = DragDropEffects.Copy;
                _dropZone.SetDrag(true);
            }
        }

        private void HandleDragLeave(object sender, EventArgs e)
        {
            _dropZone.SetDrag(false);
        }

        private void HandleDragDrop(object sender, DragEventArgs e)
        {
            _dropZone.SetDrag(false);
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length != 1) return;
            SelectInput(files[0]);
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.O && e.Shift)
            {
                ChooseFolder();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.O)
            {
                ChooseZip();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.Enter)
            {
                ConvertOrCancel();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.T)
            {
                _targetPicker.OpenDropdown();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.D)
            {
                ToggleTheme();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape && _worker == null)
            {
                Close();
            }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_worker != null && _worker.IsBusy)
            {
                if (!MessageDialog.Confirm(this, "转换尚未完成",
                    "现在退出会取消转换，并删除未完成的输出文件。", "退出", "继续转换", true))
                {
                    e.Cancel = true;
                    return;
                }
                _closeRequested = true;
                _worker.CancelAsync();
                e.Cancel = true;
            }
        }
    }

    internal sealed class TitleBar : Control
    {
        private Icon _appIcon;

        public TitleBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 44;
        }

        public Icon AppIcon
        {
            get { return _appIcon; }
            set { _appIcon = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush brush = new SolidBrush(Theme.TitleBarTint))
                g.FillRectangle(brush, ClientRectangle);
            if (_appIcon != null)
            {
                using (Bitmap bmp = new Bitmap(_appIcon.ToBitmap(), new Size(22, 22)))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(bmp, new Rectangle(26, 11, 22, 22));
                }
            }
            TextRenderer.DrawText(g, "材质包版本转换器", UiFonts.SmallStrong,
                new Rectangle(56, 0, 260, 44), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "v1.5.2", UiFonts.Tiny,
                new Rectangle(Width - 204, 0, 54, 44), Theme.Dim,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            using (Pen pen = new Pen(Theme.BorderSoft, 1f))
                g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
        }
    }
}