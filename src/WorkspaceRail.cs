using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MCResourcePackConverter
{
    internal sealed class RailButton : Control
    {
        private readonly bool _download;
        private readonly Color _accent;
        private bool _selected;
        private bool _hover;

        public RailButton(bool download, string title, string subtitle, Color accent, bool selected)
        {
            _download = download;
            _accent = accent;
            _selected = selected;
            Text = title;
            Tag = subtitle;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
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
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill = _selected
                ? Color.FromArgb(28, _accent)
                : (_hover ? Theme.Panel3 : Color.Transparent);
            if (fill.A > 0) Theme.FillRounded(g, r, 11, fill);
            Theme.DrawRoundedBorder(g, r, 11,
                _selected ? Color.FromArgb(95, _accent) : (_hover ? Theme.Border : Color.Transparent), 1f);

            if (_selected)
            {
                using (SolidBrush brush = new SolidBrush(_accent))
                    g.FillRectangle(brush, 0, 14, 3, Height - 28);
            }

            Rectangle icon = new Rectangle(14, 16, 34, 34);
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(30, _accent)))
                g.FillEllipse(brush, icon);
            using (Pen pen = new Pen(_accent, 2.1f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float cx = icon.X + icon.Width / 2f;
                float cy = icon.Y + icon.Height / 2f;
                if (_download)
                {
                    g.DrawLine(pen, cx, cy - 7, cx, cy + 5);
                    g.DrawLine(pen, cx - 5, cy, cx, cy + 6);
                    g.DrawLine(pen, cx + 5, cy, cx, cy + 6);
                    g.DrawLine(pen, cx - 7, cy + 9, cx + 7, cy + 9);
                }
                else
                {
                    g.DrawArc(pen, cx - 8, cy - 8, 16, 16, 30, 290);
                    g.DrawLine(pen, cx + 4, cy - 10, cx + 8, cy - 8);
                    g.DrawLine(pen, cx + 4, cy - 10, cx + 2, cy - 6);
                }
            }

            TextRenderer.DrawText(g, Text, UiFonts.BodyStrong,
                new Rectangle(56, 14, Width - 62, 24), _selected ? _accent : Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Convert.ToString(Tag), UiFonts.Tiny,
                new Rectangle(56, 39, Width - 62, 18), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class WorkspaceRail : Control
    {
        private readonly RailButton _convert;
        private readonly RailButton _download;

        public event EventHandler DownloadChosen;

        public WorkspaceRail()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Theme.Panel2;

            _convert = new RailButton(false, "版本转换", "格式转换",
                Theme.Accent, true);
            _convert.SetBounds(16, 48, 158, 88);
            Controls.Add(_convert);

            _download = new RailButton(true, "资源包下载", "Modrinth",
                Color.FromArgb(91, 151, 235), false);
            _download.SetBounds(16, 146, 158, 88);
            _download.Click += delegate { if (DownloadChosen != null) DownloadChosen(this, EventArgs.Empty); };
            Controls.Add(_download);
        }

        public void SetActive(bool download)
        {
            _convert.Selected = !download;
            _download.Selected = download;
        }

        public void ApplyTheme()
        {
            BackColor = Theme.Panel2;
            _convert.Invalidate();
            _download.Invalidate();
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            int width = Width - 32;
            if (width < 100) width = 100;
            _convert.Width = width;
            _download.Width = width;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush brush = new SolidBrush(Theme.Panel2))
                g.FillRectangle(brush, ClientRectangle);
            using (Pen pen = new Pen(Theme.BorderSoft, 1f))
                g.DrawLine(pen, Width - 1, 0, Width - 1, Height);

            TextRenderer.DrawText(g, "工作区", UiFonts.SmallStrong,
                new Rectangle(20, 14, 150, 22), Theme.Dim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "选择功能", UiFonts.Tiny,
                new Rectangle(20, 248, 150, 18), Theme.Dim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, "MC 材质包转换器", UiFonts.Tiny,
                new Rectangle(20, Height - 38, 154, 18), Theme.Dim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
