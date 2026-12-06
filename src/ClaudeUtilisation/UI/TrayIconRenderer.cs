using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using ClaudeUtilisation.Core;

namespace ClaudeUtilisation.UI
{
    /// <summary>What the tray icon shows.</summary>
    internal struct IconState
    {
        public bool HasData;
        public double? SessionPercent;
        public double? SessionTime;
        public double? WeekPercent;
        public double? WeekTime;
    }

    /// <summary>Draws the five-column tray icon and owns the native icon handle.</summary>
    internal sealed class TrayIconRenderer : IDisposable
    {
        private IntPtr _handle = IntPtr.Zero;
        private Icon _icon;

        public Icon Render(IconState state)
        {
            var size = Dpi.TrayIconSize;
            using (var bmp = Draw(size.Width, size.Height, state))
            {
                IntPtr h = bmp.GetHicon();
                var icon = Icon.FromHandle(h);
                Release();
                _handle = h;
                _icon = icon;
                return icon;
            }
        }

        public static Bitmap Draw(int width, int height, IconState s)
        {
            var layout = IconLayout.Compute(width);
            var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.None;
                Gauges.DrawTime(g, new Rectangle(0, 0, layout.SessionTimeWidth, height), s.SessionTime, true);
                Gauges.DrawUsage(g, new Rectangle(layout.B1, 0, layout.SessionGaugeWidth, height), s.SessionPercent, true, Gauges.GaugeBackground);
                using (var black = new SolidBrush(Color.Black))
                    g.FillRectangle(black, new Rectangle(layout.B2, 0, IconLayout.SeparatorWidth, height));
                Gauges.DrawUsage(g, new Rectangle(layout.B3, 0, layout.WeekGaugeWidth, height), s.WeekPercent, true, Gauges.GaugeBackground);
                Gauges.DrawTime(g, new Rectangle(layout.B4, 0, layout.WeekTimeWidth, height), s.WeekTime, true);

                if (!s.HasData)
                {
                    using (var f = new Font("Segoe UI", height * 0.75f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                        g.DrawString("?", f, Brushes.Orange, new RectangleF(0, 0, width, height), sf);
                    }
                }
            }
            return bmp;
        }

        private void Release()
        {
            _icon?.Dispose();
            _icon = null;
            if (_handle != IntPtr.Zero) NativeMethods.DestroyIcon(_handle);
            _handle = IntPtr.Zero;
        }

        public void Dispose() => Release();
    }
}
