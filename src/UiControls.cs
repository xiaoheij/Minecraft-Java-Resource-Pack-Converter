using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MCResourcePackConverter
{
    internal static class Theme
    {
        public static bool IsDark { get; private set; }
        public static Color Bg { get; private set; }
        public static Color Bg2 { get; private set; }
        public static Color Panel { get; private set; }
        public static Color Panel2 { get; private set; }
        public static Color Panel3 { get; private set; }
        public static Color Border { get; private set; }
        public static Color BorderSoft { get; private set; }
        public static Color Text { get; private set; }
        public static Color Muted { get; private set; }
        public static Color Dim { get; private set; }
        public static Color Accent { get; private set; }
        public static Color Accent2 { get; private set; }
        public static Color AccentDark { get; private set; }
        public static Color Blue { get; private set; }
        public static Color Warning { get; private set; }
        public static Color WarningDark { get; private set; }
        public static Color Danger { get; private set; }
        public static Color DangerDark { get; private set; }
        public static Color GoodDark { get; private set; }
        public static Color PrimaryText { get; private set; }
        public static Color DangerButton { get; private set; }
        public static Color DangerHover { get; private set; }
        public static Color DangerPressed { get; private set; }
        public static Color CloseHover { get; private set; }
        public static Color DropFill { get; private set; }
        public static Color DropFillHover { get; private set; }
        public static Color ToggleKnobOff { get; private set; }
        public static Color WorkingFill { get; private set; }
        public static Color ScrollTrack { get; private set; }
        public static Color ScrollThumb { get; private set; }
        public static Color TitleBarTint { get; private set; }
        public static Color WindowBorder { get; private set; }
        public static Color GlowGreen { get; private set; }
        public static Color GlowGreenSoft { get; private set; }
        public static Color GlowBlue { get; private set; }

        static Theme()
        {
            Apply(false);
        }

        public static void Apply(bool dark)
        {
            IsDark = dark;
            if (dark) SetDark();
            else SetLight();
        }

        private static void SetLight()
        {
            Bg = Color.FromArgb(244, 247, 251);
            Bg2 = Color.FromArgb(233, 239, 246);
            Panel = Color.FromArgb(255, 255, 255);
            Panel2 = Color.FromArgb(247, 249, 252);
            Panel3 = Color.FromArgb(236, 241, 247);
            Border = Color.FromArgb(208, 218, 230);
            BorderSoft = Color.FromArgb(229, 235, 243);
            Text = Color.FromArgb(25, 36, 49);
            Muted = Color.FromArgb(86, 102, 120);
            Dim = Color.FromArgb(132, 146, 163);
            Accent = Color.FromArgb(38, 143, 78);
            Accent2 = Color.FromArgb(25, 111, 60);
            AccentDark = Color.FromArgb(226, 246, 233);
            Blue = Color.FromArgb(45, 124, 210);
            Warning = Color.FromArgb(176, 112, 22);
            WarningDark = Color.FromArgb(255, 244, 218);
            Danger = Color.FromArgb(202, 55, 62);
            DangerDark = Color.FromArgb(253, 233, 234);
            GoodDark = Color.FromArgb(226, 246, 233);
            PrimaryText = Color.White;
            DangerButton = Color.FromArgb(202, 55, 62);
            DangerHover = Color.FromArgb(218, 68, 75);
            DangerPressed = Color.FromArgb(168, 42, 49);
            CloseHover = Color.FromArgb(196, 62, 70);
            DropFill = Color.FromArgb(252, 253, 252);
            DropFillHover = Color.FromArgb(240, 249, 243);
            ToggleKnobOff = Color.FromArgb(145, 155, 169);
            WorkingFill = Color.FromArgb(232, 242, 253);
            ScrollTrack = Panel2;
            ScrollThumb = Border;
            TitleBarTint = Color.FromArgb(235, 252, 253, 255);
            WindowBorder = Border;
            GlowGreen = Color.FromArgb(16, 72, 190, 105);
            GlowGreenSoft = Color.FromArgb(10, 72, 190, 105);
            GlowBlue = Color.FromArgb(8, 90, 140, 220);
        }

        private static void SetDark()
        {
            Bg = Color.FromArgb(11, 13, 17);
            Bg2 = Color.FromArgb(15, 18, 23);
            Panel = Color.FromArgb(20, 23, 29);
            Panel2 = Color.FromArgb(26, 30, 37);
            Panel3 = Color.FromArgb(32, 37, 45);
            Border = Color.FromArgb(42, 48, 58);
            BorderSoft = Color.FromArgb(32, 37, 45);
            Text = Color.FromArgb(234, 239, 245);
            Muted = Color.FromArgb(137, 147, 162);
            Dim = Color.FromArgb(94, 104, 119);
            Accent = Color.FromArgb(105, 220, 132);
            Accent2 = Color.FromArgb(56, 186, 112);
            AccentDark = Color.FromArgb(21, 53, 34);
            Blue = Color.FromArgb(86, 165, 255);
            Warning = Color.FromArgb(240, 193, 88);
            WarningDark = Color.FromArgb(59, 46, 22);
            Danger = Color.FromArgb(244, 104, 110);
            DangerDark = Color.FromArgb(61, 27, 31);
            GoodDark = Color.FromArgb(23, 48, 31);
            PrimaryText = Color.FromArgb(8, 20, 12);
            DangerButton = Color.FromArgb(120, 43, 49);
            DangerHover = Color.FromArgb(196, 72, 79);
            DangerPressed = Color.FromArgb(168, 60, 66);
            CloseHover = Color.FromArgb(196, 62, 70);
            DropFill = Color.FromArgb(18, 21, 26);
            DropFillHover = Color.FromArgb(24, 31, 27);
            ToggleKnobOff = Color.FromArgb(145, 155, 169);
            WorkingFill = Color.FromArgb(20, 40, 65);
            ScrollTrack = Color.FromArgb(25, 30, 37);
            ScrollThumb = Color.FromArgb(68, 79, 94);
            TitleBarTint = Color.FromArgb(120, 11, 13, 17);
            WindowBorder = Color.FromArgb(35, 41, 50);
            GlowGreen = Color.FromArgb(10, 70, 190, 105);
            GlowGreenSoft = Color.FromArgb(7, 70, 190, 105);
            GlowBlue = Color.FromArgb(6, 60, 120, 210);
        }

        public sealed class Snapshot
        {
            public Color Bg, Bg2, Panel, Panel2, Panel3, Border, BorderSoft;
            public Color Text, Muted, Dim, Accent, Accent2, AccentDark, Blue;
            public Color Warning, WarningDark, Danger, DangerDark, GoodDark;
            public Color PrimaryText, DangerButton, DangerHover, DangerPressed, CloseHover;
            public Color DropFill, DropFillHover, ToggleKnobOff, WorkingFill;
            public Color ScrollTrack, ScrollThumb, TitleBarTint, WindowBorder;
            public Color GlowGreen, GlowGreenSoft, GlowBlue;
        }

        public static Snapshot Capture()
        {
            Snapshot s = new Snapshot();
            s.Bg = Bg; s.Bg2 = Bg2; s.Panel = Panel; s.Panel2 = Panel2; s.Panel3 = Panel3;
            s.Border = Border; s.BorderSoft = BorderSoft;
            s.Text = Text; s.Muted = Muted; s.Dim = Dim;
            s.Accent = Accent; s.Accent2 = Accent2; s.AccentDark = AccentDark; s.Blue = Blue;
            s.Warning = Warning; s.WarningDark = WarningDark; s.Danger = Danger; s.DangerDark = DangerDark;
            s.GoodDark = GoodDark; s.PrimaryText = PrimaryText;
            s.DangerButton = DangerButton; s.DangerHover = DangerHover; s.DangerPressed = DangerPressed;
            s.CloseHover = CloseHover; s.DropFill = DropFill; s.DropFillHover = DropFillHover;
            s.ToggleKnobOff = ToggleKnobOff; s.WorkingFill = WorkingFill;
            s.ScrollTrack = ScrollTrack; s.ScrollThumb = ScrollThumb;
            s.TitleBarTint = TitleBarTint; s.WindowBorder = WindowBorder;
            s.GlowGreen = GlowGreen; s.GlowGreenSoft = GlowGreenSoft; s.GlowBlue = GlowBlue;
            return s;
        }

        public static Snapshot CreateTarget(bool dark)
        {
            Snapshot saved = Capture();
            if (dark) SetDark();
            else SetLight();
            Snapshot target = Capture();
            SetSnapshot(saved);
            return target;
        }

        public static void SetSnapshot(Snapshot s)
        {
            Bg = s.Bg; Bg2 = s.Bg2; Panel = s.Panel; Panel2 = s.Panel2; Panel3 = s.Panel3;
            Border = s.Border; BorderSoft = s.BorderSoft;
            Text = s.Text; Muted = s.Muted; Dim = s.Dim;
            Accent = s.Accent; Accent2 = s.Accent2; AccentDark = s.AccentDark; Blue = s.Blue;
            Warning = s.Warning; WarningDark = s.WarningDark; Danger = s.Danger; DangerDark = s.DangerDark;
            GoodDark = s.GoodDark; PrimaryText = s.PrimaryText;
            DangerButton = s.DangerButton; DangerHover = s.DangerHover; DangerPressed = s.DangerPressed;
            CloseHover = s.CloseHover; DropFill = s.DropFill; DropFillHover = s.DropFillHover;
            ToggleKnobOff = s.ToggleKnobOff; WorkingFill = s.WorkingFill;
            ScrollTrack = s.ScrollTrack; ScrollThumb = s.ScrollThumb;
            TitleBarTint = s.TitleBarTint; WindowBorder = s.WindowBorder;
            GlowGreen = s.GlowGreen; GlowGreenSoft = s.GlowGreenSoft; GlowBlue = s.GlowBlue;
        }

        public static Snapshot Lerp(Snapshot a, Snapshot b, float t)
        {
            Snapshot s = new Snapshot();
            s.Bg = Mix(a.Bg, b.Bg, t); s.Bg2 = Mix(a.Bg2, b.Bg2, t);
            s.Panel = Mix(a.Panel, b.Panel, t); s.Panel2 = Mix(a.Panel2, b.Panel2, t);
            s.Panel3 = Mix(a.Panel3, b.Panel3, t); s.Border = Mix(a.Border, b.Border, t);
            s.BorderSoft = Mix(a.BorderSoft, b.BorderSoft, t);
            s.Text = Mix(a.Text, b.Text, t); s.Muted = Mix(a.Muted, b.Muted, t);
            s.Dim = Mix(a.Dim, b.Dim, t); s.Accent = Mix(a.Accent, b.Accent, t);
            s.Accent2 = Mix(a.Accent2, b.Accent2, t); s.AccentDark = Mix(a.AccentDark, b.AccentDark, t);
            s.Blue = Mix(a.Blue, b.Blue, t); s.Warning = Mix(a.Warning, b.Warning, t);
            s.WarningDark = Mix(a.WarningDark, b.WarningDark, t);
            s.Danger = Mix(a.Danger, b.Danger, t); s.DangerDark = Mix(a.DangerDark, b.DangerDark, t);
            s.GoodDark = Mix(a.GoodDark, b.GoodDark, t); s.PrimaryText = Mix(a.PrimaryText, b.PrimaryText, t);
            s.DangerButton = Mix(a.DangerButton, b.DangerButton, t);
            s.DangerHover = Mix(a.DangerHover, b.DangerHover, t);
            s.DangerPressed = Mix(a.DangerPressed, b.DangerPressed, t);
            s.CloseHover = Mix(a.CloseHover, b.CloseHover, t);
            s.DropFill = Mix(a.DropFill, b.DropFill, t);
            s.DropFillHover = Mix(a.DropFillHover, b.DropFillHover, t);
            s.ToggleKnobOff = Mix(a.ToggleKnobOff, b.ToggleKnobOff, t);
            s.WorkingFill = Mix(a.WorkingFill, b.WorkingFill, t);
            s.ScrollTrack = Mix(a.ScrollTrack, b.ScrollTrack, t);
            s.ScrollThumb = Mix(a.ScrollThumb, b.ScrollThumb, t);
            s.TitleBarTint = Mix(a.TitleBarTint, b.TitleBarTint, t);
            s.WindowBorder = Mix(a.WindowBorder, b.WindowBorder, t);
            s.GlowGreen = Mix(a.GlowGreen, b.GlowGreen, t);
            s.GlowGreenSoft = Mix(a.GlowGreenSoft, b.GlowGreenSoft, t);
            s.GlowBlue = Mix(a.GlowBlue, b.GlowBlue, t);
            return s;
        }

        public static void SetDarkFlag(bool dark)
        {
            IsDark = dark;
        }

        public static Color RoleColor(string role)
        {
            if (role == "muted") return Muted;
            if (role == "dim") return Dim;
            if (role == "accent") return Accent2;
            if (role == "warning") return Warning;
            if (role == "danger") return Danger;
            return Text;
        }

        public static Color Mix(Color a, Color b, float amount)
        {
            if (amount < 0) amount = 0;
            if (amount > 1) amount = 1;
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * amount),
                (int)(a.R + (b.R - a.R) * amount),
                (int)(a.G + (b.G - a.G) * amount),
                (int)(a.B + (b.B - a.B) * amount));
        }

        public static GraphicsPath Rounded(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            if (radius <= 0.1f)
            {
                path.AddRectangle(rect);
                return path;
            }
            float d = radius * 2f;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRounded(Graphics g, Rectangle r, int radius, Color color)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath path = Rounded(new RectangleF(r.X, r.Y, r.Width, r.Height), radius))
            using (SolidBrush brush = new SolidBrush(color))
                g.FillPath(brush, path);
        }

        public static void DrawRoundedBorder(Graphics g, Rectangle r, int radius, Color color, float width)
        {
            if (r.Width <= 1 || r.Height <= 1) return;
            RectangleF rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
            using (GraphicsPath path = Rounded(rf, radius))
            using (Pen pen = new Pen(color, width))
            {
                pen.Alignment = PenAlignment.Inset;
                g.DrawPath(pen, path);
            }
        }
    }

    internal static class UiFonts
    {
        private const string Family = "Microsoft YaHei UI";
        public static readonly Font Brand = new Font(Family, 20.5f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font H1 = new Font(Family, 15f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font H2 = new Font(Family, 11.5f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font ReportH = new Font(Family, 13f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font Body = new Font(Family, 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font BodyStrong = new Font(Family, 9.5f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font Small = new Font(Family, 8.3f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font SmallStrong = new Font(Family, 8.3f, FontStyle.Bold, GraphicsUnit.Point);
        public static readonly Font Tiny = new Font(Family, 7.5f, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Mono = new Font("Consolas", 8.8f, FontStyle.Regular, GraphicsUnit.Point);
    }

    internal sealed class FlatButton : Control
    {
        private bool _hover;
        private bool _pressed;
        private bool _primary;
        private bool _ghost;
        private bool _danger;
        private bool _showArrow;

        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = UiFonts.BodyStrong;
            ForeColor = Theme.Text;
            Cursor = Cursors.Hand;
            Size = new Size(120, 40);
            TabStop = true;
        }

        public bool Primary
        {
            get { return _primary; }
            set { _primary = value; Invalidate(); }
        }

        public bool Ghost
        {
            get { return _ghost; }
            set { _ghost = value; Invalidate(); }
        }

        public bool Danger
        {
            get { return _danger; }
            set { _danger = value; Invalidate(); }
        }

        public bool ShowArrow
        {
            get { return _showArrow; }
            set { _showArrow = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle r = new Rectangle(0, 0, Width, Height);
            if (r.Width < 2 || r.Height < 2) return;
            r.Width -= 1;
            r.Height -= 1;

            Color fill;
            Color text;
            Color border = Color.Transparent;
            if (!Enabled)
            {
                fill = Theme.Panel2;
                text = Theme.Dim;
            }
            else if (_primary)
            {
                fill = _pressed ? Theme.Accent2 : (_hover ? Theme.Mix(Theme.Accent, Color.White, 0.10f) : Theme.Accent);
                text = Theme.PrimaryText;
            }
            else if (_danger)
            {
                fill = _pressed ? Theme.DangerPressed : (_hover ? Theme.DangerHover : Theme.DangerButton);
                text = Color.White;
            }
            else if (_ghost)
            {
                fill = _pressed ? Theme.Panel3 : (_hover ? Theme.Panel2 : Color.Transparent);
                text = _hover ? Theme.Text : Theme.Muted;
                border = _hover ? Theme.Border : Theme.BorderSoft;
            }
            else
            {
                fill = _pressed ? Theme.Panel3 : (_hover ? Theme.Panel3 : Theme.Panel2);
                text = Theme.Text;
                border = Theme.Border;
            }

            if (fill.A > 0)
                Theme.FillRounded(g, r, 9, fill);
            if (border.A > 0)
                Theme.DrawRoundedBorder(g, r, 9, border, 1f);
            if (Focused && Enabled)
                Theme.DrawRoundedBorder(g, r, 9, Color.FromArgb(100, Theme.Accent), 1f);

            int textRight = r.Right - 12;
            if (_showArrow && Enabled)
            {
                using (Font arrowFont = new Font(Font.FontFamily, Font.Size + 1.5f, FontStyle.Regular))
                {
                    Size arrow = TextRenderer.MeasureText("→", arrowFont);
                    Rectangle arrowRect = new Rectangle(r.Right - 28 - arrow.Width / 2, r.Y, arrow.Width + 8, r.Height);
                    TextRenderer.DrawText(g, "→", arrowFont, arrowRect, text,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
                }
                textRight -= 24;
            }

            Rectangle textRect = new Rectangle(12, r.Y, textRight - 12, r.Height);
            TextRenderer.DrawText(g, Text, Font, textRect, text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class TitleButton : Control
    {
        public bool IsClose;
        public bool IsTheme;
        private bool _hover;

        public TitleButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(42, 32);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_hover)
            {
                Color fill = IsClose ? Theme.CloseHover : Theme.Panel3;
                Theme.FillRounded(g, new Rectangle(0, 0, Width - 1, Height - 1), 7, fill);
            }
            Color color = _hover ? (IsClose ? Color.White : Theme.Text) : Theme.Muted;
            using (Pen pen = new Pen(color, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float cx = Width / 2f;
                float cy = Height / 2f;
                if (IsClose)
                {
                    g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5);
                    g.DrawLine(pen, cx + 5, cy - 5, cx - 5, cy + 5);
                }
                else if (IsTheme)
                {
                    DrawThemeGlyph(g, pen, cx, cy, color);
                }
                else
                {
                    g.DrawLine(pen, cx - 6, cy + 1, cx + 6, cy + 1);
                }
            }
        }

        private void DrawThemeGlyph(Graphics g, Pen pen, float cx, float cy, Color color)
        {
            if (Theme.IsDark)
            {
                // Sun: switch to light.
                g.DrawEllipse(pen, cx - 4.5f, cy - 4.5f, 9f, 9f);
                for (int i = 0; i < 8; i++)
                {
                    double angle = i * Math.PI / 4.0;
                    float x1 = cx + (float)Math.Cos(angle) * 7.2f;
                    float y1 = cy + (float)Math.Sin(angle) * 7.2f;
                    float x2 = cx + (float)Math.Cos(angle) * 9.6f;
                    float y2 = cy + (float)Math.Sin(angle) * 9.6f;
                    g.DrawLine(pen, x1, y1, x2, y2);
                }
            }
            else
            {
                // Crescent moon: switch to dark.
                using (GraphicsPath clip = new GraphicsPath())
                {
                    clip.AddEllipse(cx - 6f, cy - 6f, 12f, 12f);
                    GraphicsState state = g.Save();
                    g.SetClip(clip);
                    using (GraphicsPath moon = new GraphicsPath())
                    {
                        moon.FillMode = FillMode.Alternate;
                        moon.AddEllipse(cx - 6f, cy - 6f, 12f, 12f);
                        moon.AddEllipse(cx - 1.5f, cy - 7.5f, 12f, 12f);
                        using (SolidBrush brush = new SolidBrush(color))
                            g.FillPath(brush, moon);
                    }
                    g.Restore(state);
                }
            }
        }
    }

    /// <summary>
    /// Full-client screenshot overlay used to cross-fade between themes at a
    /// steady frame rate instead of repainting every control with intermediate
    /// palette values.
    /// </summary>
    internal sealed class FadeOverlay : Control
    {
        private Bitmap _image;
        private float _alpha = 1f;

        public FadeOverlay(Bitmap image)
        {
            _image = image;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Black;
            Dock = DockStyle.Fill;
            Enabled = false;
            TabStop = false;
        }

        public float Alpha
        {
            get { return _alpha; }
            set
            {
                float a = value;
                if (a < 0f) a = 0f;
                if (a > 1f) a = 1f;
                if (Math.Abs(_alpha - a) < 0.001f) return;
                _alpha = a;
                Invalidate();
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // The screenshot covers the entire control; avoid a background flash.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (_image == null || _alpha <= 0f) return;
            e.Graphics.CompositingMode = CompositingMode.SourceOver;
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            ColorMatrix matrix = new ColorMatrix();
            matrix.Matrix33 = _alpha;
            using (ImageAttributes attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                e.Graphics.DrawImage(_image,
                    new Rectangle(0, 0, ClientSize.Width, ClientSize.Height),
                    0, 0, _image.Width, _image.Height, GraphicsUnit.Pixel, attributes);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _image != null)
            {
                _image.Dispose();
                _image = null;
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class CardPanel : Panel
    {
        public int Radius = 14;
        public Color FillColor = Color.Empty;
        public Color BorderColor = Color.Empty;
        public bool ShowBorder = true;

        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Padding = new Padding(1);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill = FillColor.IsEmpty ? Theme.Panel : FillColor;
            Theme.FillRounded(e.Graphics, new Rectangle(0, 0, Width, Height), Radius, fill);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!ShowBorder) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color border = BorderColor.IsEmpty ? Theme.Border : BorderColor;
            Theme.DrawRoundedBorder(e.Graphics, new Rectangle(0, 0, Width, Height), Radius, border, 1f);
        }
    }

    internal sealed class StepHeader : Control
    {
        public string Number = "1";
        public string Caption = "";

        public StepHeader()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 24;
            Font = UiFonts.H2;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle circle = new Rectangle(0, 2, 20, 20);
            using (SolidBrush brush = new SolidBrush(Theme.AccentDark))
                g.FillEllipse(brush, circle);
            using (Pen pen = new Pen(Color.FromArgb(70, Theme.Accent), 1f))
                g.DrawEllipse(pen, circle);
            TextRenderer.DrawText(g, Number, UiFonts.SmallStrong, circle, Theme.Accent2,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            Rectangle textRect = new Rectangle(30, 0, Width - 30, Height);
            TextRenderer.DrawText(g, Text, Font, textRect, Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            if (!String.IsNullOrEmpty(Caption))
            {
                TextRenderer.DrawText(g, Caption, UiFonts.Small,
                    new Rectangle(0, 0, Width - 2, Height), Theme.Dim,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal sealed class DropZone : Panel
    {
        private bool _hover;
        private bool _dragging;
        private string _selectedPath;
        private string _detail;
        private Icon _icon;
        private readonly Timer _animTimer;
        private float _dashOffset;
        private float _floatPhase;

        public event EventHandler ChooseZip;
        public event EventHandler ChooseFolder;
        public event EventHandler DownloadPack;

        private readonly FlatButton _zipButton;
        private readonly FlatButton _folderButton;
        private readonly FlatButton _downloadButton;

        public DropZone()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;

            _zipButton = new FlatButton();
            _zipButton.Text = "选择 ZIP";
            _zipButton.Ghost = true;
            _zipButton.Size = new Size(92, 27);
            _zipButton.Font = UiFonts.SmallStrong;
            _zipButton.Click += delegate { if (ChooseZip != null) ChooseZip(this, EventArgs.Empty); };
            Controls.Add(_zipButton);

            _folderButton = new FlatButton();
            _folderButton.Text = "选择文件夹";
            _folderButton.Ghost = true;
            _folderButton.Size = new Size(104, 27);
            _folderButton.Font = UiFonts.SmallStrong;
            _folderButton.Click += delegate { if (ChooseFolder != null) ChooseFolder(this, EventArgs.Empty); };
            Controls.Add(_folderButton);

            _downloadButton = new FlatButton();
            _downloadButton.Text = "下载资源包";
            _downloadButton.Ghost = true;
            _downloadButton.Size = new Size(112, 27);
            _downloadButton.Font = UiFonts.SmallStrong;
            _downloadButton.Click += delegate { if (DownloadPack != null) DownloadPack(this, EventArgs.Empty); };
            Controls.Add(_downloadButton);

            _animTimer = new Timer();
            _animTimer.Interval = 30;
            _animTimer.Tick += delegate
            {
                _dashOffset += 0.45f;
                if (_dashOffset > 16f) _dashOffset = 0f;
                _floatPhase += 0.15f;
                if (_floatPhase > (float)(Math.PI * 2)) _floatPhase = 0;
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        public Icon AppIcon
        {
            get { return _icon; }
            set { _icon = value; Invalidate(); }
        }

        public string SelectedPath
        {
            get { return _selectedPath; }
        }

        public void SetSelected(string path, string detail)
        {
            _selectedPath = path;
            _detail = detail;
            _zipButton.Text = path == null ? "选择 ZIP" : "重新选择";
            _folderButton.Visible = path == null;
            _downloadButton.Visible = true;
            LayoutButtons();
            Invalidate();
        }

        public void SetDrag(bool dragging)
        {
            _dragging = dragging;
            if (dragging || _hover) _animTimer.Start();
            else _animTimer.Stop();
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutButtons();
        }

        private void LayoutButtons()
        {
            int y = Height - 37;
            if (_selectedPath == null)
            {
                _zipButton.Location = new Point(76, y);
                _folderButton.Location = new Point(176, y);
                _downloadButton.Location = new Point(292, y);
            }
            else
            {
                _zipButton.Location = new Point(76, y);
                _downloadButton.Location = new Point(176, y);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            _animTimer.Start();
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            if (!_dragging) _animTimer.Stop();
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnClick(EventArgs e)
        {
            if (ChooseZip != null) ChooseZip(this, EventArgs.Empty);
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            bool active = _hover || _dragging || _selectedPath != null;
            Color fill = _hover || _dragging ? Theme.DropFillHover : Theme.DropFill;
            Theme.FillRounded(g, r, 12, fill);
            using (Pen pen = new Pen(active ? Color.FromArgb(105, Theme.Accent) : Theme.Border, 1.2f))
            {
                pen.DashStyle = DashStyle.Dash;
                pen.DashPattern = new float[] { 4f, 4f };
                pen.DashOffset = _dashOffset;
                using (GraphicsPath path = Theme.Rounded(new RectangleF(1, 1, r.Width - 1, r.Height - 1), 11))
                    g.DrawPath(pen, path);
            }

            if (_icon != null)
            {
                int floatY = (_hover || _dragging) ? (int)Math.Round(Math.Sin(_floatPhase) * 2.0) : 0;
                using (Bitmap bmp = new Bitmap(_icon.ToBitmap(), new Size(44, 44)))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(bmp, new Rectangle(22, 24 + floatY, 44, 44));
                }
            }

            int x = 80;
            if (_selectedPath == null)
            {
                TextRenderer.DrawText(g, "拖入材质包，或点击选择", UiFonts.H2,
                    new Rectangle(x, 20, Width - x - 18, 26), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, "支持 .zip 文件，或包含 pack.mcmeta 的文件夹", UiFonts.Small,
                    new Rectangle(x, 46, Width - x - 18, 20), Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            else
            {
                string name = System.IO.Path.GetFileName(_selectedPath.TrimEnd('\\', '/'));
                if (String.IsNullOrEmpty(name)) name = _selectedPath;
                TextRenderer.DrawText(g, name, UiFonts.H2,
                    new Rectangle(x, 17, Width - x - 92, 26), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, _detail, UiFonts.Small,
                    new Rectangle(x, 43, Width - x - 18, 20), Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                Rectangle badge = new Rectangle(Width - 76, 21, 56, 22);
                Theme.FillRounded(g, badge, 11, Theme.GoodDark);
                TextRenderer.DrawText(g, "已载入", UiFonts.Tiny, badge, Theme.Accent2,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }

    internal sealed class ToggleRow : Control
    {
        private bool _checked;
        private bool _hover;
        public string Description = "";

        public event EventHandler CheckedChanged;

        public ToggleRow()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Height = 44;
            Cursor = Cursors.Hand;
            TabStop = true;
            Font = UiFonts.BodyStrong;
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                Checked = !Checked;
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            if (_hover)
                Theme.FillRounded(g, new Rectangle(0, 0, Width - 1, Height - 1), 8, Color.FromArgb(120, Theme.Panel2));

            Rectangle textRect = new Rectangle(2, 0, Width - 58, Height);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(textRect.X, 1, textRect.Width, 22), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            if (!String.IsNullOrEmpty(Description))
                TextRenderer.DrawText(g, Description, UiFonts.Small,
                    new Rectangle(textRect.X, 21, textRect.Width, 20), Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            int trackW = 40;
            int trackH = 22;
            int tx = Width - trackW - 6;
            int ty = (Height - trackH) / 2;
            Rectangle track = new Rectangle(tx, ty, trackW, trackH);
            Theme.FillRounded(g, track, trackH / 2, _checked ? Theme.Accent2 : Theme.Panel3);
            if (!_checked)
                Theme.DrawRoundedBorder(g, track, trackH / 2, Theme.Border, 1f);
            int knob = 16;
            int kx = _checked ? tx + trackW - knob - 3 : tx + 3;
            using (SolidBrush brush = new SolidBrush(_checked ? Color.FromArgb(240, 255, 243) : Theme.ToggleKnobOff))
                g.FillEllipse(brush, new Rectangle(kx, ty + 3, knob, knob));
        }
    }

    internal enum PillState
    {
        Idle,
        Working,
        Success,
        Error
    }

    internal sealed class StatusPill : Control
    {
        private PillState _state = PillState.Idle;
        private readonly Timer _pulseTimer;
        private float _pulsePhase;

        public StatusPill()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(92, 26);
            Font = UiFonts.SmallStrong;

            _pulseTimer = new Timer();
            _pulseTimer.Interval = 40;
            _pulseTimer.Tick += delegate
            {
                _pulsePhase += 0.18f;
                if (_pulsePhase > (float)(Math.PI * 2)) _pulsePhase = 0;
                Invalidate();
            };
        }

        public PillState State
        {
            get { return _state; }
            set
            {
                _state = value;
                UpdatePulse();
                Invalidate();
            }
        }

        public void SetState(PillState state, string text)
        {
            Text = text;
            _state = state;
            UpdatePulse();
            Invalidate();
        }

        private void UpdatePulse()
        {
            if (_state == PillState.Working)
            {
                _pulsePhase = 0;
                _pulseTimer.Start();
            }
            else
            {
                _pulseTimer.Stop();
                _pulsePhase = 0;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _pulseTimer.Stop();
                _pulseTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Color color;
            Color fill;
            switch (_state)
            {
                case PillState.Working:
                    color = Theme.Blue;
                    fill = Theme.WorkingFill;
                    break;
                case PillState.Success:
                    color = Theme.Accent2;
                    fill = Theme.GoodDark;
                    break;
                case PillState.Error:
                    color = Theme.Danger;
                    fill = Theme.DangerDark;
                    break;
                default:
                    color = Theme.Muted;
                    fill = Theme.Panel2;
                    break;
            }
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRounded(g, r, Height / 2, fill);

            if (_state == PillState.Working)
            {
                float pulse = (float)((Math.Sin(_pulsePhase) + 1.0) * 0.5);
                int outer = 10 + (int)Math.Round(pulse * 4);
                using (SolidBrush halo = new SolidBrush(Color.FromArgb(45 + (int)(pulse * 40), color)))
                    g.FillEllipse(halo, new Rectangle(14 - outer / 2, Height / 2 - outer / 2, outer, outer));
            }
            using (SolidBrush brush = new SolidBrush(color))
                g.FillEllipse(brush, new Rectangle(11, Height / 2 - 3, 6, 6));
            TextRenderer.DrawText(g, Text, Font, new Rectangle(23, 0, Width - 28, Height), color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    internal sealed class CustomProgressBar : Control
    {
        private int _value;
        private float _display;
        private readonly Timer _timer;

        public CustomProgressBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 5;

            _timer = new Timer();
            _timer.Interval = 16;
            _timer.Tick += delegate
            {
                float delta = _value - _display;
                if (Math.Abs(delta) < 0.4f)
                {
                    _display = _value;
                    _timer.Stop();
                }
                else
                {
                    _display += delta * 0.18f;
                }
                Invalidate();
            };
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int v = value;
                if (v < 0) v = 0;
                if (v > 100) v = 100;
                if (_value == v) return;
                _value = v;
                if (!_timer.Enabled) _timer.Start();
                Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(0, 0, Width, Height);
            Theme.FillRounded(g, track, Height / 2, Theme.Panel2);
            if (_display <= 0.2f) return;
            int w = (int)Math.Round(Width * (_display / 100.0));
            if (w < Height) w = Height;
            Theme.FillRounded(g, new Rectangle(0, 0, w, Height), Height / 2, Theme.Accent);
        }
    }

    internal sealed class InputBox : Panel
    {
        private readonly TextBox _inner;
        private bool _focused;

        public InputBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Padding = new Padding(12, 9, 12, 9);

            _inner = new TextBox();
            _inner.BorderStyle = BorderStyle.None;
            _inner.BackColor = Theme.Panel2;
            _inner.ForeColor = Theme.Text;
            _inner.Font = UiFonts.Body;
            _inner.AutoSize = false;
            _inner.ShortcutsEnabled = true;
            _inner.TextChanged += delegate { Invalidate(); };
            _inner.GotFocus += delegate { _focused = true; Invalidate(); };
            _inner.LostFocus += delegate { _focused = false; Invalidate(); };
            Controls.Add(_inner);
            Height = 40;
        }

        public TextBox Inner
        {
            get { return _inner; }
        }

        public override string Text
        {
            get { return _inner.Text; }
            set { _inner.Text = value; }
        }

        public bool ReadOnly
        {
            get { return _inner.ReadOnly; }
            set
            {
                _inner.ReadOnly = value;
                _inner.BackColor = Theme.Panel2;
            }
        }

        public void ApplyTheme()
        {
            _inner.BackColor = Theme.Panel2;
            _inner.ForeColor = Theme.Text;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_inner == null) return;
            _inner.SetBounds(12, (Height - 20) / 2, Math.Max(10, Width - 24), 20);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRounded(g, r, 9, Theme.Panel2);
            Theme.DrawRoundedBorder(g, r, 9, _focused ? Color.FromArgb(150, Theme.Accent) : Theme.Border, 1f);
        }
    }

    internal sealed class VersionPicker : Control
    {
        private List<VersionInfo> _items;
        private VersionInfo _selected;
        private bool _hover;
        private VersionPopup _popup;

        public event EventHandler SelectedVersionChanged;

        public VersionPicker(List<VersionInfo> items)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            _items = items;
            Height = 46;
            Cursor = Cursors.Hand;
            TabStop = true;
            Font = UiFonts.H2;
        }

        public void SetItems(List<VersionInfo> items)
        {
            if (items == null || items.Count == 0) return;
            if (_popup != null && !_popup.IsDisposed)
            {
                _popup.Close();
                _popup = null;
            }

            VersionInfo current = _selected;
            _items = items;
            VersionInfo keep = null;
            if (current != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if (String.Equals(items[i].ShortName, current.ShortName, StringComparison.Ordinal) ||
                        (items[i].Format == current.Format && items[i].Minor == current.Minor))
                    {
                        keep = items[i];
                        break;
                    }
                }
            }
            if (keep == null && items.Count > 0)
                keep = VersionCatalog.Stable;
            _selected = keep;
            Invalidate();
        }

        public VersionInfo SelectedVersion
        {
            get { return _selected; }
            set
            {
                if (Object.ReferenceEquals(_selected, value)) return;
                _selected = value;
                Invalidate();
                if (SelectedVersionChanged != null) SelectedVersionChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnClick(EventArgs e)
        {
            OpenDropdown();
            base.OnClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter || e.KeyCode == Keys.Down)
            {
                OpenDropdown();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        public void OpenDropdown()
        {
            if (_popup != null && !_popup.IsDisposed)
            {
                _popup.Close();
                _popup = null;
                return;
            }
            _popup = new VersionPopup(_items, _selected, this);
            _popup.VersionChosen += delegate(object sender, VersionChosenEventArgs args)
            {
                SelectedVersion = args.Version;
            };
            _popup.FormClosed += delegate { _popup = null; };
            _popup.Show(this);
            _popup.BringToFront();
            _popup.Activate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRounded(g, r, 9, _hover ? Theme.Panel3 : Theme.Panel2);
            Theme.DrawRoundedBorder(g, r, 9, _hover ? Color.FromArgb(90, Theme.Accent) : Theme.Border, 1f);

            if (_selected != null)
            {
                TextRenderer.DrawText(g, _selected.Display, Font,
                    new Rectangle(14, 7, Width - 76, 21), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, _selected.FormatLabel, UiFonts.Small,
                    new Rectangle(14, 26, Width - 76, 16), Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            else
            {
                TextRenderer.DrawText(g, "选择目标版本", Font,
                    new Rectangle(14, 0, Width - 70, Height), Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            using (Pen pen = new Pen(_hover ? Theme.Text : Theme.Muted, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float cx = Width - 22;
                float cy = Height / 2f;
                g.DrawLine(pen, cx - 4, cy - 2, cx, cy + 3);
                g.DrawLine(pen, cx, cy + 3, cx + 4, cy - 2);
            }
        }
    }

    internal sealed class VersionChosenEventArgs : EventArgs
    {
        public readonly VersionInfo Version;
        public VersionChosenEventArgs(VersionInfo version) { Version = version; }
    }

    internal sealed class ThinScrollBar : Control
    {
        private int _minimum;
        private int _maximum;
        private int _value;
        private int _viewport = 1;
        private bool _dragging;
        private int _dragOffset;
        private int _thumbTop;
        private int _thumbHeight;

        public event EventHandler ValueChanged;

        public ThinScrollBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Width = 7;
            Cursor = Cursors.Hand;
        }

        public bool IsDragging { get { return _dragging; } }

        public int Value
        {
            get { return _value; }
            set
            {
                int v = value;
                if (v < _minimum) v = _minimum;
                if (v > _minimum + _maximum) v = _minimum + _maximum;
                if (_value == v) return;
                _value = v;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        public void SetRange(int minimum, int maximum, int viewport)
        {
            _minimum = minimum;
            _maximum = Math.Max(0, maximum);
            _viewport = Math.Max(1, viewport);
            if (_value > _minimum + _maximum) _value = _minimum + _maximum;
            if (_value < _minimum) _value = _minimum;
            Invalidate();
        }

        public void SetValueSilent(int value)
        {
            int v = Math.Max(_minimum, Math.Min(_minimum + _maximum, value));
            if (_value == v) return;
            _value = v;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Rectangle thumb = ThumbRect();
            if (thumb.Contains(e.Location))
            {
                _dragging = true;
                _dragOffset = e.Y - thumb.Top;
            }
            else
            {
                Value += e.Y < thumb.Top ? -_viewport : _viewport;
            }
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!_dragging) return;
            int track = Math.Max(1, Height - _thumbHeight);
            int top = Math.Max(0, Math.Min(track, e.Y - _dragOffset));
            int range = Math.Max(1, _maximum);
            int newValue = _minimum + (int)Math.Round(range * (top / (double)track));
            Value = newValue;
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _dragging = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Value -= Math.Sign(e.Delta) * Math.Max(1, _viewport / 2);
            base.OnMouseWheel(e);
        }

        private Rectangle ThumbRect()
        {
            int track = Height;
            if (_maximum <= 0)
                return new Rectangle(0, 0, Width, track);
            _thumbHeight = Math.Max(26, (int)Math.Round(track * (_viewport / (double)(_maximum + _viewport))));
            _thumbHeight = Math.Min(track, _thumbHeight);
            int travel = Math.Max(1, track - _thumbHeight);
            _thumbTop = (int)Math.Round(travel * ((_value - _minimum) / (double)Math.Max(1, _maximum)));
            return new Rectangle(0, _thumbTop, Width, _thumbHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(1, 0, Math.Max(1, Width - 2), Height);
            Theme.FillRounded(g, track, Math.Max(1, track.Width / 2), Theme.ScrollTrack);
            if (_maximum <= 0) return;
            Rectangle thumb = ThumbRect();
            thumb = new Rectangle(1, thumb.Y, Math.Max(2, Width - 2), thumb.Height);
            Theme.FillRounded(g, thumb, Math.Max(1, thumb.Width / 2),
                _dragging ? Theme.Accent : Theme.ScrollThumb);
        }
    }

    internal sealed class VersionList : Control
    {
        private readonly List<VersionInfo> _items;
        private int _selectedIndex;
        private int _hoverIndex = -1;
        private int _firstIndex;

        public event EventHandler SelectionChanged;
        public event EventHandler Chosen;
        public event EventHandler ScrollChanged;

        public VersionList(List<VersionInfo> items, int selectedIndex)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            _items = items;
            _selectedIndex = Math.Max(0, Math.Min(selectedIndex, items.Count - 1));
            EnsureVisible(_selectedIndex);
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int index = Math.Max(0, Math.Min(value, _items.Count - 1));
                if (_selectedIndex == index) return;
                _selectedIndex = index;
                EnsureVisible(index);
                Invalidate();
                if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
            }
        }

        public int FirstVisibleIndex
        {
            get { return _firstIndex; }
        }

        public int VisibleCount
        {
            get { return Math.Max(1, Height / 40); }
        }

        public int MaximumFirstIndex
        {
            get { return Math.Max(0, _items.Count - VisibleCount); }
        }

        public void SetFirstVisible(int index)
        {
            int value = Math.Max(0, Math.Min(index, MaximumFirstIndex));
            if (_firstIndex == value) return;
            _firstIndex = value;
            Invalidate();
            if (ScrollChanged != null) ScrollChanged(this, EventArgs.Empty);
        }

        public void ScrollBy(int delta)
        {
            SetFirstVisible(_firstIndex + delta);
        }

        public void ChooseCurrent()
        {
            if (Chosen != null) Chosen(this, EventArgs.Empty);
        }

        private void EnsureVisible(int index)
        {
            if (index < _firstIndex) _firstIndex = index;
            else if (index >= _firstIndex + VisibleCount) _firstIndex = index - VisibleCount + 1;
            _firstIndex = Math.Max(0, Math.Min(_firstIndex, MaximumFirstIndex));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            EnsureVisible(_selectedIndex);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int index = _firstIndex + e.Y / 40;
            if (index >= _items.Count) index = -1;
            if (_hoverIndex != index)
            {
                _hoverIndex = index;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoverIndex = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int index = _firstIndex + e.Y / 40;
            if (e.Button == MouseButtons.Left && index >= 0 && index < _items.Count)
            {
                SelectedIndex = index;
                if (Chosen != null) Chosen(this, EventArgs.Empty);
            }
            base.OnMouseClick(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            ScrollBy(e.Delta > 0 ? -1 : 1);
            base.OnMouseWheel(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Up) { SelectedIndex--; e.Handled = true; }
            else if (e.KeyCode == Keys.Down) { SelectedIndex++; e.Handled = true; }
            else if (e.KeyCode == Keys.PageUp) { SelectedIndex -= VisibleCount; e.Handled = true; }
            else if (e.KeyCode == Keys.PageDown) { SelectedIndex += VisibleCount; e.Handled = true; }
            else if (e.KeyCode == Keys.Enter) { ChooseCurrent(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush back = new SolidBrush(Theme.Panel))
                g.FillRectangle(back, ClientRectangle);

            int first = _firstIndex;
            for (int i = first; i < _items.Count; i++)
            {
                int y = (i - first) * 40;
                if (y >= Height) break;
                Rectangle row = new Rectangle(0, y, Width, 40);
                bool selected = i == _selectedIndex;
                bool hover = i == _hoverIndex;
                if (selected || hover)
                {
                    Rectangle fillRect = new Rectangle(2, y + 2, Width - 4, 36);
                    Theme.FillRounded(g, fillRect, 7, selected ? Theme.GoodDark : Theme.Panel2);
                }

                VersionInfo item = _items[i];
                TextRenderer.DrawText(g, item.Display, UiFonts.BodyStrong,
                    new Rectangle(12, y + 3, Width - 70, 20), selected ? Theme.Accent2 : Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, item.FormatLabel, UiFonts.Small,
                    new Rectangle(12, y + 20, Width - 24, 16), Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                if (selected)
                {
                    using (SolidBrush dot = new SolidBrush(Theme.Accent))
                        g.FillEllipse(dot, new Rectangle(Width - 22, y + 17, 6, 6));
                }
            }
        }
    }

    internal sealed class VersionPopup : Form
    {
        public event EventHandler<VersionChosenEventArgs> VersionChosen;

        private readonly VersionList _list;
        private readonly ThinScrollBar _bar;
        private readonly Timer _animTimer;
        private readonly int _targetTop;
        private int _animStep;
        private bool _syncBar;

        public VersionPopup(List<VersionInfo> items, VersionInfo selected, Control anchor)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Panel;
            DoubleBuffered = true;
            KeyPreview = true;
            Size = new Size(anchor.Width, 408);
            Padding = new Padding(1);

            int selectedIndex = 0;
            for (int i = 0; i < items.Count; i++)
            {
                if (Object.ReferenceEquals(items[i], selected)) { selectedIndex = i; break; }
            }

            _list = new VersionList(items, selectedIndex);
            _list.SetBounds(8, 42, Width - 26, Height - 52);
            _list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _list.SelectionChanged += delegate { SyncBar(); };
            _list.ScrollChanged += delegate { SyncBar(); };
            _list.Chosen += delegate
            {
                VersionInfo chosen = items[_list.SelectedIndex];
                if (VersionChosen != null)
                    VersionChosen(this, new VersionChosenEventArgs(chosen));
                Close();
            };
            Controls.Add(_list);

            _bar = new ThinScrollBar();
            _bar.SetBounds(Width - 18, 50, 7, Height - 62);
            _bar.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
            _bar.ValueChanged += delegate
            {
                if (_syncBar) return;
                _list.SetFirstVisible(_bar.Value);
            };
            Controls.Add(_bar);
            _bar.BringToFront();
            SyncBar();

            Point target = CalculateLocation(anchor);
            _targetTop = target.Y;
            Location = new Point(target.X, target.Y + 10);
            Opacity = 0;
            _animTimer = new Timer();
            _animTimer.Interval = 16;
            _animTimer.Tick += delegate
            {
                _animStep++;
                float t = Math.Min(1f, _animStep / 16f);
                float eased = t * t * (3f - 2f * t);
                Opacity = eased;
                Top = _targetTop + (int)Math.Round((1f - eased) * 10f);
                if (t >= 1f)
                {
                    _animTimer.Stop();
                    Opacity = 1;
                    Top = _targetTop;
                }
            };
            Deactivate += delegate { Close(); };
            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) Close();
            };
        }

        private void SyncBar()
        {
            _syncBar = true;
            int visible = _list.VisibleCount;
            int maximum = Math.Max(0, _list.MaximumFirstIndex);
            _bar.SetRange(0, maximum, visible);
            _bar.SetValueSilent(_list.FirstVisibleIndex);
            _bar.Visible = maximum > 0;
            _syncBar = false;
        }

        private Point CalculateLocation(Control anchor)
        {
            Point below = anchor.PointToScreen(new Point(0, anchor.Height + 6));
            Rectangle wa = Screen.FromControl(anchor).WorkingArea;
            int x = below.X;
            int y = below.Y;
            if (x + Width > wa.Right) x = wa.Right - Width - 8;
            if (x < wa.Left) x = wa.Left + 8;
            if (y + Height > wa.Bottom)
                y = anchor.PointToScreen(Point.Empty).Y - Height - 6;
            if (y < wa.Top) y = wa.Top + 8;
            return new Point(x, y);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            using (GraphicsPath path = Theme.Rounded(new RectangleF(0, 0, Width, Height), 10))
                Region = new Region(path);
            _list.Focus();
            _animTimer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush brush = new SolidBrush(Theme.Panel))
                e.Graphics.FillRectangle(brush, ClientRectangle);
            using (Pen pen = new Pen(Theme.Border, 1f))
            {
                using (GraphicsPath path = Theme.Rounded(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 10))
                    e.Graphics.DrawPath(pen, path);
            }
            TextRenderer.DrawText(e.Graphics, "选择目标版本", UiFonts.SmallStrong,
                new Rectangle(14, 8, Width - 28, 26), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            using (Pen pen = new Pen(Theme.BorderSoft, 1f))
                e.Graphics.DrawLine(pen, 12, 38, Width - 12, 38);
        }
    }

    internal sealed class MessageDialog : Form
    {
        private readonly Timer _animTimer;
        private int _animStep;

        private MessageDialog(string title, string message, string primaryText, string secondaryText, bool danger)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Panel;
            DoubleBuffered = true;
            ClientSize = new Size(460, 230);
            KeyPreview = true;
            Padding = new Padding(1);

            Label titleLabel = new Label();
            titleLabel.Text = title;
            titleLabel.Font = UiFonts.H1;
            titleLabel.ForeColor = Theme.Text;
            titleLabel.BackColor = Color.Transparent;
            titleLabel.SetBounds(28, 22, 400, 30);
            Controls.Add(titleLabel);

            Label messageLabel = new Label();
            messageLabel.Text = message;
            messageLabel.Font = UiFonts.Body;
            messageLabel.ForeColor = Theme.Muted;
            messageLabel.BackColor = Color.Transparent;
            int textHeight = TextRenderer.MeasureText(message, UiFonts.Body,
                new Size(400, 1000), TextFormatFlags.WordBreak).Height;
            if (textHeight < 40) textHeight = 40;
            messageLabel.SetBounds(28, 58, 404, textHeight + 4);
            Controls.Add(messageLabel);

            int buttonY = Math.Max(150, 58 + textHeight + 24);
            ClientSize = new Size(460, buttonY + 64);

            if (!String.IsNullOrEmpty(secondaryText))
            {
                FlatButton secondary = new FlatButton();
                secondary.Text = secondaryText;
                secondary.Ghost = true;
                secondary.Size = new Size(104, 38);
                secondary.SetBounds(ClientSize.Width - 244, buttonY, 104, 38);
                secondary.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
                Controls.Add(secondary);
            }

            FlatButton primary = new FlatButton();
            primary.Text = primaryText;
            primary.Primary = !danger;
            primary.Danger = danger;
            primary.Size = new Size(116, 38);
            primary.SetBounds(ClientSize.Width - 128, buttonY, 100, 38);
            primary.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(primary);

            Opacity = 0;
            _animTimer = new Timer();
            _animTimer.Interval = 16;
            _animTimer.Tick += delegate
            {
                _animStep++;
                float t = Math.Min(1f, _animStep / 12f);
                Opacity = t * t * (3f - 2f * t);
                if (t >= 1f)
                {
                    _animTimer.Stop();
                    Opacity = 1;
                }
            };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            using (GraphicsPath path = Theme.Rounded(new RectangleF(0, 0, Width, Height), 14))
                Region = new Region(path);
            _animTimer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.DrawRoundedBorder(e.Graphics, new Rectangle(0, 0, Width, Height), 14, Theme.Border, 1f);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public static bool Confirm(IWin32Window owner, string title, string message,
            string primaryText, string secondaryText, bool danger)
        {
            using (MessageDialog dialog = new MessageDialog(title, message, primaryText, secondaryText, danger))
                return dialog.ShowDialog(owner) == DialogResult.OK;
        }

        public static void Info(IWin32Window owner, string title, string message)
        {
            using (MessageDialog dialog = new MessageDialog(title, message, "知道了", null, false))
                dialog.ShowDialog(owner);
        }
    }
}
