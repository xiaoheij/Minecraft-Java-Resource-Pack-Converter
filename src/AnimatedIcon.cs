using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace MCResourcePackConverter
{
    /// <summary>
    /// Generates the animated taskbar/title-bar icon frames. Only the
    /// circular refresh badge is rotated; the grass block stays still.
    /// The original 256px icon is embedded as AnimatedIconSource.png.
    /// </summary>
    internal sealed class AnimatedAppIcon : IDisposable
    {
        public readonly Icon[] Frames;
        private bool _disposed;

        public AnimatedAppIcon()
        {
            Frames = BuildFrames();
        }

        private static Icon[] BuildFrames()
        {
            try
            {
                using (Stream stream = Assembly.GetExecutingAssembly()
                    .GetManifestResourceStream("AnimatedIconSource.png"))
                {
                    if (stream == null) return new Icon[0];
                    using (Bitmap source = new Bitmap(stream))
                    {
                        const int frameCount = 24;
                        Icon[] frames = new Icon[frameCount];
                        for (int i = 0; i < frameCount; i++)
                        {
                            using (Bitmap frame = RenderFrame(source, i * 360f / frameCount))
                                frames[i] = CreateIcon(frame);
                        }
                        return frames;
                    }
                }
            }
            catch
            {
                return new Icon[0];
            }
        }

        private static Bitmap RenderFrame(Bitmap source, float angle)
        {
            float scale = source.Width / 256f;
            float cx = 197.5f * scale;
            float cy = 199.5f * scale;
            float radius = 28f * scale;
            int diskSize = (int)Math.Ceiling(radius * 2f) + 8;
            float diskCenter = diskSize / 2f;

            using (Bitmap disk = new Bitmap(diskSize, diskSize, PixelFormat.Format32bppArgb))
            {
                using (Graphics dg = Graphics.FromImage(disk))
                {
                    dg.Clear(Color.Transparent);
                    dg.SmoothingMode = SmoothingMode.AntiAlias;
                    dg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    dg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    using (GraphicsPath clip = new GraphicsPath())
                    {
                        clip.AddEllipse(diskCenter - radius, diskCenter - radius,
                            radius * 2f, radius * 2f);
                        dg.SetClip(clip, CombineMode.Replace);
                        dg.DrawImage(source,
                            new RectangleF(diskCenter - radius, diskCenter - radius,
                                radius * 2f, radius * 2f),
                            new RectangleF(cx - radius, cy - radius,
                                radius * 2f, radius * 2f),
                            GraphicsUnit.Pixel);
                    }
                }

                using (Bitmap rotated = new Bitmap(diskSize, diskSize, PixelFormat.Format32bppArgb))
                {
                    using (Graphics rg = Graphics.FromImage(rotated))
                    {
                        rg.Clear(Color.Transparent);
                        rg.SmoothingMode = SmoothingMode.AntiAlias;
                        rg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        rg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        rg.TranslateTransform(diskCenter, diskCenter);
                        rg.RotateTransform(angle);
                        rg.TranslateTransform(-diskCenter, -diskCenter);
                        rg.DrawImage(disk, 0, 0, diskSize, diskSize);
                    }

                    Bitmap frame = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(frame))
                    {
                        g.Clear(Color.Transparent);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height));
                        g.DrawImage(rotated,
                            new RectangleF(cx - diskCenter, cy - diskCenter, diskSize, diskSize));
                    }
                    return frame;
                }
            }
        }

        private static Icon CreateIcon(Bitmap bitmap)
        {
            IntPtr handle = bitmap.GetHicon();
            try
            {
                using (Icon temporary = Icon.FromHandle(handle))
                {
                    return (Icon)temporary.Clone();
                }
            }
            finally
            {
                DestroyIcon(handle);
            }
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            for (int i = 0; i < Frames.Length; i++)
            {
                if (Frames[i] != null) Frames[i].Dispose();
            }
        }
    }
}
