using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using ClaudeUtilisation.Core;

namespace ClaudeUtilisation.UI
{
    /// <summary>Shared painting of usage gauges and time bars (tray icon and detail popup).</summary>
    internal static class Gauges
    {
        public static readonly Color Green = Color.FromArgb(0, 200, 70);
        public static readonly Color Yellow = Color.FromArgb(255, 210, 0);
        public static readonly Color Red = Color.FromArgb(235, 30, 30);
        public static readonly Color GaugeBackground = Color.FromArgb(45, 45, 48);
        public static readonly Color Navy = Color.FromArgb(10, 28, 72);
        public static readonly Color LightBlue = Color.FromArgb(125, 200, 255);

        /// <summary>
        /// Usage gauge: green → yellow → red gradient spanning the WHOLE bar (bottom/left is always green,
        /// top/right always red); only the used part is painted.
        /// </summary>
        public static void DrawUsage(Graphics g, Rectangle r, double? percent, bool vertical, Color background)
        {
            using (var bg = new SolidBrush(background)) g.FillRectangle(bg, r);
            if (!percent.HasValue || r.Width <= 0 || r.Height <= 0) return;

            int n = IconLayout.Fill(vertical ? r.Height : r.Width, percent.Value / 100.0, true);
            if (n <= 0) return;
            var fill = vertical
                ? new Rectangle(r.X, r.Bottom - n, r.Width, n)
                : new Rectangle(r.X, r.Y, n, r.Height);

            // Points one pixel outside the bar avoid GDI+ wrapping the end colour onto the first row.
            var start = vertical ? new PointF(r.X, r.Bottom + 1) : new PointF(r.Left - 1, r.Y);
            var end = vertical ? new PointF(r.X, r.Top - 1) : new PointF(r.Right + 1, r.Y);
            using (var brush = new LinearGradientBrush(start, end, Green, Red))
            {
                brush.InterpolationColors = new ColorBlend
                {
                    Colors = new[] { Green, Yellow, Red },
                    Positions = new[] { 0f, 0.5f, 1f },
                };
                g.FillRectangle(brush, fill);
            }
        }

        /// <summary>Time bar: solid light blue on navy, full just before a reset, empty right after.</summary>
        public static void DrawTime(Graphics g, Rectangle r, double? fraction, bool vertical)
        {
            using (var bg = new SolidBrush(Navy)) g.FillRectangle(bg, r);
            if (!fraction.HasValue || r.Width <= 0 || r.Height <= 0) return;
            int n = IconLayout.Fill(vertical ? r.Height : r.Width, fraction.Value, false);
            if (n <= 0) return;
            var fill = vertical
                ? new Rectangle(r.X, r.Bottom - n, r.Width, n)
                : new Rectangle(r.X, r.Y, n, r.Height);
            using (var fg = new SolidBrush(LightBlue)) g.FillRectangle(fg, fill);
        }
    }
}
