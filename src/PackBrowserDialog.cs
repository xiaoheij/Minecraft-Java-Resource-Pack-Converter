using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace MCResourcePackConverter
{
    internal sealed class BrowserTab : Control
    {
        private bool _selected;
        private bool _hover;
        private readonly bool _compact;

        public BrowserTab(string text, bool compact)
        {
            Text = text;
            _compact = compact;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = compact ? UiFonts.SmallStrong : UiFonts.BodyStrong;
            Height = compact ? 28 : 32;
        }

        public bool Selected
        {
            get { return _selected; }
            set { if (_selected != value) { _selected = value; Invalidate(); } }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true; Invalidate(); base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false; Invalidate(); base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (_selected)
                Theme.FillRounded(g, r, 7, Color.FromArgb(36, Theme.Accent));
            else if (_hover)
                Theme.FillRounded(g, r, 7, Theme.Panel2);

            if (_selected)
            {
                using (SolidBrush brush = new SolidBrush(Theme.Accent))
                    g.FillRectangle(brush, 0, 8, 3, Height - 16);
            }

            TextRenderer.DrawText(g, Text, Font,
                _compact ? r : new Rectangle(12, 0, Width - 18, Height),
                _selected ? Theme.Accent : (_hover ? Theme.Text : Theme.Muted),
                (_compact ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left) |
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class PackCard : Control
    {
        private bool _hover;
        private readonly PackSearchItem _item;

        public event EventHandler Open;

        public PackSearchItem Item
        {
            get { return _item; }
        }

        public PackCard(PackSearchItem item)
        {
            _item = item;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(258, 148);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true; Invalidate(); base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false; Invalidate(); base.OnMouseLeave(e);
        }

        protected override void OnClick(EventArgs e)
        {
            if (Open != null) Open(this, EventArgs.Empty);
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRounded(g, r, 11, _hover ? Theme.Panel3 : Theme.Panel2);
            Theme.DrawRoundedBorder(g, r, 11, _hover ? Color.FromArgb(120, Theme.Accent) : Theme.Border, 1f);

            Color accent = AccentColor();
            using (SolidBrush brush = new SolidBrush(accent))
                g.FillRectangle(brush, 0, 12, 3, Height - 24);

            Rectangle logo = new Rectangle(14, 14, 44, 44);
            Theme.FillRounded(g, logo, 10, accent);
            TextRenderer.DrawText(g, _item.Initials, UiFonts.H2,
                logo, Color.White, TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, _item.Title, UiFonts.H2,
                new Rectangle(70, 13, 174, 22), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, _item.Author, UiFonts.Small,
                new Rectangle(70, 36, 174, 16), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, _item.Description, UiFonts.Body,
                new Rectangle(14, 70, 230, 42), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "下载 " + _item.DownloadLabel + "   ·   " + _item.Categories,
                UiFonts.Small, new Rectangle(14, 121, 230, 16), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private Color AccentColor()
        {
            int color = _item.Color;
            if (color != 0)
            {
                int r = (color >> 16) & 0xFF;
                int g = (color >> 8) & 0xFF;
                int b = color & 0xFF;
                return Color.FromArgb(r, g, b);
            }
            int hash = _item.Title == null ? 0 : _item.Title.GetHashCode();
            int hue = Math.Abs(hash) % 360;
            return ColorFromHue(hue);
        }

        private static Color ColorFromHue(int hue)
        {
            // Small HSV-to-RGB conversion keeps iconless cards colorful.
            double h = hue / 60.0;
            double c = 0.55;
            double x = c * (1 - Math.Abs(h % 2 - 1));
            double r = 0, g = 0, b = 0;
            if (h < 1) { r = c; g = x; }
            else if (h < 2) { r = x; g = c; }
            else if (h < 3) { g = c; b = x; }
            else if (h < 4) { g = x; b = c; }
            else if (h < 5) { r = x; b = c; }
            else { r = c; b = x; }
            double m = 0.38;
            return Color.FromArgb((int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255));
        }
    }

    internal sealed class PackBrowserDialog : Form
    {
        private readonly InputBox _search;
        private readonly FlatButton _searchButton;
        private readonly FlatButton _close;
        private readonly Label _countLabel;
        private readonly Label _status;
        private readonly FlatButton _prev;
        private readonly FlatButton _next;
        private readonly Label _pageLabel;
        private readonly List<PackCard> _cards = new List<PackCard>();
        private readonly List<BrowserTab> _sortTabs = new List<BrowserTab>();
        private readonly List<BrowserTab> _categoryTabs = new List<BrowserTab>();

        private int _searchGeneration;
        private int _offset;
        private int _total;
        private string _category;
        private string _sort = "downloads";
        private bool _busy;
        private bool _searchHint;

        private sealed class CategoryTag
        {
            public string Category;
            public string Sort;
        }

        public string DownloadedPath { get; private set; }

        public PackBrowserDialog()
        {
            Text = "资源包下载中心";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Panel;
            DoubleBuffered = true;
            ClientSize = new Size(1060, 700);
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            Padding = new Padding(1);

            _close = new FlatButton();
            _close.Text = "关闭";
            _close.Ghost = true;
            _close.Font = UiFonts.SmallStrong;
            _close.SetBounds(972, 18, 64, 30);
            _close.Click += delegate { Close(); };
            Controls.Add(_close);

            _search = new InputBox();
            _search.SetBounds(220, 76, 650, 40);
            _searchHint = true;
            _search.Inner.Text = "搜索资源包…";
            _search.Inner.ForeColor = Theme.Dim;
            _search.Inner.GotFocus += delegate
            {
                if (_searchHint)
                {
                    _searchHint = false;
                    _search.Inner.Text = "";
                    _search.Inner.ForeColor = Theme.Text;
                }
            };
            _search.Inner.LostFocus += delegate
            {
                if (String.IsNullOrEmpty(_search.Inner.Text))
                {
                    _searchHint = true;
                    _search.Inner.Text = "搜索资源包…";
                    _search.Inner.ForeColor = Theme.Dim;
                }
            };
            _search.Inner.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    BeginSearch(0);
                }
            };
            Controls.Add(_search);

            _searchButton = new FlatButton();
            _searchButton.Text = "搜索";
            _searchButton.Primary = true;
            _searchButton.Font = UiFonts.BodyStrong;
            _searchButton.SetBounds(882, 76, 150, 40);
            _searchButton.Click += delegate { BeginSearch(0); };
            Controls.Add(_searchButton);

            _countLabel = new Label();
            _countLabel.Text = "正在加载资源包…";
            _countLabel.Font = UiFonts.Small;
            _countLabel.ForeColor = Theme.Muted;
            _countLabel.BackColor = Color.Transparent;
            _countLabel.SetBounds(220, 130, 520, 20);
            Controls.Add(_countLabel);

            CreateSortTab("下载最多", "downloads", 720);
            CreateSortTab("最近更新", "updated", 806);
            CreateSortTab("最新发布", "newest", 892);
            _sortTabs[0].Selected = true;

            CreateCategoryTab("推荐", null, "downloads", 0);
            CreateCategoryTab("全部", null, "relevance", 1);
            CreateCategoryTab("16x", "16x", "downloads", 2);
            CreateCategoryTab("32x", "32x", "downloads", 3);
            CreateCategoryTab("64x+", "64x", "downloads", 4);
            CreateCategoryTab("原版风", "vanilla-like", "downloads", 5);
            CreateCategoryTab("简约", "simplistic", "downloads", 6);
            CreateCategoryTab("写实", "realistic", "downloads", 7);
            CreateCategoryTab("动画", "animated", "downloads", 8);
            CreateCategoryTab("界面", "gui", "downloads", 9);
            CreateCategoryTab("方块", "blocks", "downloads", 10);
            CreateCategoryTab("物品", "items", "downloads", 11);
            CreateCategoryTab("实体", "entities", "downloads", 12);
            _categoryTabs[0].Selected = true;

            _status = new Label();
            _status.Text = "";
            _status.Font = UiFonts.Small;
            _status.ForeColor = Theme.Muted;
            _status.BackColor = Color.Transparent;
            _status.SetBounds(220, 654, 520, 22);
            Controls.Add(_status);

            _prev = new FlatButton();
            _prev.Text = "上一页";
            _prev.Ghost = true;
            _prev.Font = UiFonts.SmallStrong;
            _prev.SetBounds(760, 646, 92, 30);
            _prev.Enabled = false;
            _prev.Click += delegate { if (_offset > 0) BeginSearch(Math.Max(0, _offset - PackBrowserService.PageSize)); };
            Controls.Add(_prev);

            _next = new FlatButton();
            _next.Text = "下一页";
            _next.Ghost = true;
            _next.Font = UiFonts.SmallStrong;
            _next.SetBounds(858, 646, 92, 30);
            _next.Enabled = false;
            _next.Click += delegate { BeginSearch(_offset + PackBrowserService.PageSize); };
            Controls.Add(_next);

            _pageLabel = new Label();
            _pageLabel.Text = "第 1 页";
            _pageLabel.Font = UiFonts.Small;
            _pageLabel.ForeColor = Theme.Muted;
            _pageLabel.BackColor = Color.Transparent;
            _pageLabel.SetBounds(958, 654, 84, 22);
            _pageLabel.TextAlign = ContentAlignment.MiddleRight;
            Controls.Add(_pageLabel);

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
            BeginSearch(0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRounded(g, r, 14, Theme.Panel);
            Theme.DrawRoundedBorder(g, r, 14, Theme.Border, 1f);

            TextRenderer.DrawText(g, "资源包下载中心", UiFonts.H1,
                new Rectangle(24, 18, 600, 30), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "搜索 Modrinth 资源包 · 下载后自动载入 · 版权归原作者所有",
                UiFonts.Small, new Rectangle(24, 48, 700, 20), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            Rectangle sidebar = new Rectangle(16, 80, 184, 570);
            Theme.FillRounded(g, sidebar, 12, Theme.Panel2);
            Theme.DrawRoundedBorder(g, sidebar, 12, Theme.Border, 1f);
            TextRenderer.DrawText(g, "分类", UiFonts.SmallStrong,
                new Rectangle(32, 94, 150, 18), Theme.Accent,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "数据来源：Modrinth", UiFonts.Tiny,
                new Rectangle(32, 610, 152, 18), Theme.Dim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            using (Pen pen = new Pen(Theme.BorderSoft, 1f))
                g.DrawLine(pen, 220, 642, 1036, 642);
        }

        private void CreateCategoryTab(string text, string category, string sort, int index)
        {
            BrowserTab tab = new BrowserTab(text, false);
            tab.SetBounds(26, 118 + index * 36, 164, 32);
            CategoryTag tag = new CategoryTag();
            tag.Category = category;
            tag.Sort = sort;
            tab.Tag = tag;
            tab.Click += delegate(object sender, EventArgs e)
            {
                BrowserTab clicked = (BrowserTab)sender;
                CategoryTag data = (CategoryTag)clicked.Tag;
                _category = data.Category;
                _sort = data.Sort;
                SetSelectedTab(_categoryTabs, clicked);
                SyncSortTabs();
                BeginSearch(0);
            };
            _categoryTabs.Add(tab);
            Controls.Add(tab);
        }

        private void CreateSortTab(string text, string sort, int x)
        {
            BrowserTab tab = new BrowserTab(text, true);
            tab.SetBounds(x, 126, 80, 28);
            tab.Tag = sort;
            tab.Click += delegate(object sender, EventArgs e)
            {
                BrowserTab clicked = (BrowserTab)sender;
                _sort = (string)clicked.Tag;
                SetSelectedTab(_sortTabs, clicked);
                BeginSearch(0);
            };
            _sortTabs.Add(tab);
            Controls.Add(tab);
        }

        private static void SetSelectedTab(List<BrowserTab> tabs, BrowserTab selected)
        {
            for (int i = 0; i < tabs.Count; i++) tabs[i].Selected = tabs[i] == selected;
        }

        private void SyncSortTabs()
        {
            for (int i = 0; i < _sortTabs.Count; i++)
                _sortTabs[i].Selected = String.Equals((string)_sortTabs[i].Tag, _sort, StringComparison.Ordinal);
        }

        private void BeginSearch(int offset)
        {
            if (_busy) return;
            _offset = Math.Max(0, offset);
            string query = _searchHint || _search.Text == null ? "" : _search.Text.Trim();
            string category = _category;
            string sort = _sort;
            int generation = ++_searchGeneration;

            _busy = true;
            _next.Enabled = false;
            _prev.Enabled = false;
            _status.ForeColor = Theme.Muted;
            _status.Text = "正在搜索资源包…";
            _countLabel.Text = "正在加载…";

            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs args)
            {
                args.Result = PackBrowserService.Search(query, category, sort, null, _offset);
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs args)
            {
                if (IsDisposed || generation != _searchGeneration) return;
                _busy = false;
                if (args.Error != null)
                {
                    _status.ForeColor = Theme.Danger;
                    _status.Text = "搜索失败：" + args.Error.Message;
                    _countLabel.Text = "无法连接 Modrinth";
                    return;
                }

                PackSearchPage page = args.Result as PackSearchPage;
                if (page == null)
                {
                    _status.Text = "搜索没有返回结果。";
                    return;
                }

                _total = page.Total;
                BuildCards(page.Hits);
                int pages = Math.Max(1, (page.Total + PackBrowserService.PageSize - 1) / PackBrowserService.PageSize);
                int current = _offset / PackBrowserService.PageSize + 1;
                _pageLabel.Text = "第 " + current + " / " + pages + " 页";
                _prev.Enabled = _offset > 0;
                _next.Enabled = _offset + PackBrowserService.PageSize < page.Total;
                _countLabel.Text = "共 " + page.Total + " 个资源包";
                _status.Text = page.Hits.Count == 0
                    ? "没有找到资源包，换个关键词或分类试试。"
                    : "点击卡片查看详情和版本。";
            };
            worker.RunWorkerAsync();
        }

        private void BuildCards(List<PackSearchItem> items)
        {
            for (int i = 0; i < _cards.Count; i++) _cards[i].Dispose();
            _cards.Clear();

            for (int i = 0; i < items.Count && i < PackBrowserService.PageSize; i++)
            {
                PackCard card = new PackCard(items[i]);
                int col = i % 3;
                int row = i / 3;
                card.SetBounds(220 + col * 266, 168 + row * 156, 258, 148);
                card.Open += delegate(object sender, EventArgs e)
                {
                    OpenDetails(((PackCard)sender).Item);
                };
                _cards.Add(card);
                Controls.Add(card);
            }
        }

        private void OpenDetails(PackSearchItem item)
        {
            using (PackDetailDialog dialog = new PackDetailDialog(item))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK &&
                    !String.IsNullOrEmpty(dialog.DownloadedPath))
                {
                    DownloadedPath = dialog.DownloadedPath;
                    DialogResult = DialogResult.OK;
                    Close();
                }
            }
        }
    }

    internal sealed class PackDetailDialog : Form
    {
        private readonly PackSearchItem _item;
        private readonly Label _title;
        private readonly Label _info;
        private readonly TextBox _body;
        private readonly ComboBox _versions;
        private readonly FlatButton _download;
        private readonly FlatButton _close;
        private readonly CustomProgressBar _progress;
        private readonly Label _status;
        private readonly FlatButton _page;

        private BackgroundWorker _loadWorker;
        private BackgroundWorker _downloadWorker;
        private List<PackVersionItem> _versionItems = new List<PackVersionItem>();
        private bool _busy;

        public string DownloadedPath { get; private set; }

        public PackDetailDialog(PackSearchItem item)
        {
            _item = item;
            Text = item.Title;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Panel;
            DoubleBuffered = true;
            ClientSize = new Size(780, 600);
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            Padding = new Padding(1);

            _title = new Label();
            _title.Text = item.Title;
            _title.Font = UiFonts.H1;
            _title.ForeColor = Theme.Text;
            _title.BackColor = Color.Transparent;
            _title.SetBounds(26, 18, 650, 30);
            Controls.Add(_title);

            _info = new Label();
            _info.Text = item.Author + "   ·   " + item.Categories;
            _info.Font = UiFonts.Small;
            _info.ForeColor = Theme.Muted;
            _info.BackColor = Color.Transparent;
            _info.SetBounds(26, 50, 650, 20);
            Controls.Add(_info);

            _close = new FlatButton();
            _close.Text = "关闭";
            _close.Ghost = true;
            _close.Font = UiFonts.SmallStrong;
            _close.SetBounds(692, 18, 62, 30);
            _close.Click += delegate { Close(); };
            Controls.Add(_close);

            _body = new TextBox();
            _body.Multiline = true;
            _body.ReadOnly = true;
            _body.ScrollBars = ScrollBars.Vertical;
            _body.BorderStyle = BorderStyle.None;
            _body.BackColor = Theme.Panel2;
            _body.ForeColor = Theme.Muted;
            _body.Font = UiFonts.Body;
            _body.SetBounds(26, 88, 728, 226);
            Controls.Add(_body);

            Label versionLabel = new Label();
            versionLabel.Text = "版本";
            versionLabel.Font = UiFonts.BodyStrong;
            versionLabel.ForeColor = Theme.Text;
            versionLabel.BackColor = Color.Transparent;
            versionLabel.SetBounds(26, 338, 60, 24);
            Controls.Add(versionLabel);

            _versions = new ComboBox();
            _versions.DropDownStyle = ComboBoxStyle.DropDownList;
            _versions.FlatStyle = FlatStyle.Flat;
            _versions.BackColor = Theme.Panel2;
            _versions.ForeColor = Theme.Text;
            _versions.Font = UiFonts.Body;
            _versions.DrawMode = DrawMode.OwnerDrawFixed;
            _versions.ItemHeight = 26;
            _versions.SetBounds(86, 334, 548, 28);
            _versions.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                e.DrawBackground();
                if (e.Index >= 0 && e.Index < _versions.Items.Count)
                {
                    bool selected = (e.State & DrawItemState.Selected) != 0;
                    using (SolidBrush brush = new SolidBrush(selected ? Color.FromArgb(35, Theme.Accent) : Theme.Panel2))
                        e.Graphics.FillRectangle(brush, e.Bounds);
                    TextRenderer.DrawText(e.Graphics, _versions.Items[e.Index].ToString(),
                        UiFonts.Body, e.Bounds, selected ? Theme.Text : Theme.Muted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            };
            Controls.Add(_versions);

            _download = new FlatButton();
            _download.Text = "下载并载入";
            _download.Primary = true;
            _download.Font = UiFonts.BodyStrong;
            _download.SetBounds(632, 332, 122, 32);
            _download.Enabled = false;
            _download.Click += delegate { StartDownload(); };
            Controls.Add(_download);

            _progress = new CustomProgressBar();
            _progress.SetBounds(26, 386, 728, 6);
            Controls.Add(_progress);

            _status = new Label();
            _status.Text = "正在加载资源包信息…";
            _status.Font = UiFonts.Small;
            _status.ForeColor = Theme.Muted;
            _status.BackColor = Color.Transparent;
            _status.SetBounds(26, 400, 728, 22);
            Controls.Add(_status);

            _page = new FlatButton();
            _page.Text = "Modrinth 页面";
            _page.Ghost = true;
            _page.Font = UiFonts.SmallStrong;
            _page.SetBounds(26, 548, 130, 30);
            _page.Click += delegate { OpenProjectPage(); };
            Controls.Add(_page);

            Opacity = 0;
            Timer fade = new Timer();
            fade.Interval = 16;
            int step = 0;
            fade.Tick += delegate
            {
                step++;
                float t = Math.Min(1f, step / 10f);
                Opacity = t * t * (3f - 2f * t);
                if (t >= 1f) { fade.Stop(); fade.Dispose(); Opacity = 1; }
            };
            fade.Start();

            _loadWorker = new BackgroundWorker();
            _loadWorker.DoWork += delegate(object sender, DoWorkEventArgs args)
            {
                PackProjectDetails details = PackBrowserService.GetProject(item.ProjectId);
                List<PackVersionItem> versions = PackBrowserService.GetVersions(item.ProjectId);
                args.Result = new object[] { details, versions };
            };
            _loadWorker.RunWorkerCompleted += LoadCompleted;
            _loadWorker.RunWorkerAsync();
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
            Theme.DrawRoundedBorder(g, new Rectangle(26, 76, 728, 246), 9, Theme.Border, 1f);
            Theme.DrawRoundedBorder(g, new Rectangle(26, 326, 728, 46), 9, Theme.Border, 1f);
        }

        private void LoadCompleted(object sender, RunWorkerCompletedEventArgs args)
        {
            if (IsDisposed) return;
            if (args.Error != null)
            {
                _status.ForeColor = Theme.Danger;
                _status.Text = "加载失败：" + args.Error.Message;
                return;
            }

            object[] result = args.Result as object[];
            if (result == null) return;
            PackProjectDetails details = result[0] as PackProjectDetails;
            _versionItems = result[1] as List<PackVersionItem> ?? new List<PackVersionItem>();
            if (details != null)
            {
                _title.Text = details.Title;
                _info.Text = _item.Author + "   ·   " + details.Categories +
                    "   ·   下载 " + PackBrowserService.FormatDownloads(details.Downloads);
                _body.Text = MarkdownToText(details.Body);
                if (String.IsNullOrEmpty(_body.Text)) _body.Text = details.Description;
            }

            _versions.Items.Clear();
            int releaseIndex = 0;
            for (int i = 0; i < _versionItems.Count; i++)
            {
                _versions.Items.Add(_versionItems[i]);
                if (_versionItems[i].Type == "release" && releaseIndex == 0) releaseIndex = i;
            }
            if (_versions.Items.Count == 0)
            {
                _status.Text = "没有找到可下载的版本。";
                return;
            }
            _versions.SelectedIndex = releaseIndex;
            _download.Enabled = true;
            _status.Text = "共 " + _versionItems.Count + " 个版本，选择版本后下载。";
        }

        private void StartDownload()
        {
            if (_busy) return;
            PackVersionItem version = _versions.SelectedItem as PackVersionItem;
            if (version == null || version.File == null) return;

            _busy = true;
            _download.Enabled = false;
            _download.Text = "下载中";
            _status.ForeColor = Theme.Muted;
            _status.Text = "准备下载 " + version.File.FileName;
            _progress.Value = 2;

            _downloadWorker = new BackgroundWorker();
            _downloadWorker.WorkerReportsProgress = true;
            _downloadWorker.WorkerSupportsCancellation = true;
            _downloadWorker.DoWork += delegate(object sender, DoWorkEventArgs args)
            {
                BackgroundWorker worker = (BackgroundWorker)sender;
                args.Result = PackDownloader.DownloadFile(version.File, worker);
            };
            _downloadWorker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs args)
            {
                _progress.Value = args.ProgressPercentage;
                if (args.UserState is string) _status.Text = (string)args.UserState;
            };
            _downloadWorker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs args)
            {
                _busy = false;
                _download.Text = "下载并载入";
                if (args.Error != null)
                {
                    _download.Enabled = true;
                    _status.ForeColor = Theme.Danger;
                    _status.Text = "下载失败：" + args.Error.Message;
                    return;
                }
                string path = args.Result as string;
                if (String.IsNullOrEmpty(path) || !System.IO.File.Exists(path))
                {
                    _download.Enabled = true;
                    _status.Text = "下载失败：没有生成文件。";
                    return;
                }
                DownloadedPath = path;
                DialogResult = DialogResult.OK;
                Close();
            };
            _downloadWorker.RunWorkerAsync();
        }

        private void OpenProjectPage()
        {
            try
            {
                string slug = String.IsNullOrEmpty(_item.Slug) ? _item.ProjectId : _item.Slug;
                Process.Start("https://modrinth.com/resourcepack/" + slug);
            }
            catch
            {
            }
        }

        private static string MarkdownToText(string text)
        {
            if (String.IsNullOrEmpty(text)) return "";
            string value = Regex.Replace(text, "<[^>]+>", " ");
            value = Regex.Replace(value, @"!\[[^\]]*\]\([^\)]*\)", " ");
            value = Regex.Replace(value, @"\[([^\]]*)\]\([^\)]*\)", "$1");
            value = Regex.Replace(value, @"[#*_`>~]+", " ");
            value = Regex.Replace(value, @"\r", "");
            value = Regex.Replace(value, @"\n{3,}", "\n\n");
            if (value.Length > 4000) value = value.Substring(0, 4000) + "…";
            return value.Trim();
        }
    }
}
