using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;

namespace ClaudeUtilisation.UI
{
    /// <summary>
    /// Borderless, non-activating popup shown while the mouse rests on the tray icon.
    /// </summary>
    internal sealed class DetailPopup : Form
    {
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private readonly Font _titleFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        private readonly Font _rowFont = new Font("Segoe UI", 9f, FontStyle.Bold);
        private readonly Font _subFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        private readonly Color _text = Color.FromArgb(240, 240, 240);
        private readonly Color _gray = Color.FromArgb(165, 165, 170);
        private readonly Color _error = Color.FromArgb(255, 120, 110);
        private readonly Color _barBackground = Color.FromArgb(62, 62, 66);
        private readonly Color _border = Color.FromArgb(90, 90, 95);
        private readonly Color _separator = Color.FromArgb(60, 60, 64);

        private List<PopupRow> _rows = new List<PopupRow>();
        private string _title = "";

        public DetailPopup()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(32, 32, 34);
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST;
                return cp;
            }
        }

        private static int PopupWidth => (int)(400 * Dpi.Scale);

        /// <summary>Updates the content and shows the popup next to the cursor (near the tray icon).</summary>
        public void ShowNearCursor(string title, List<PopupRow> rows)
        {
            _title = title;
            _rows = rows;
            int width = PopupWidth;
            int height;
            using (var g = CreateGraphics()) height = MeasureOrPaint(g, false);

            var cursor = Cursor.Position;
            var screen = Screen.FromPoint(cursor);
            Rectangle wa = screen.WorkingArea, b = screen.Bounds;
            int gap = (int)(10 * Dpi.Scale);
            int x = cursor.X - width / 2;
            int y = cursor.Y - height - 2 * gap;
            if (wa.Bottom < b.Bottom && cursor.Y >= wa.Bottom) y = wa.Bottom - height - gap;          // taskbar at the bottom
            else if (wa.Top > b.Top && cursor.Y < wa.Top) y = wa.Top + gap;                           // at the top
            else if (wa.Left > b.Left && cursor.X < wa.Left) { x = wa.Left + gap; y = cursor.Y - height / 2; }
            else if (wa.Right < b.Right && cursor.X >= wa.Right) { x = wa.Right - width - gap; y = cursor.Y - height / 2; }
            x = Math.Max(wa.Left + gap, Math.Min(x, wa.Right - width - gap));
            y = Math.Max(wa.Top + gap, Math.Min(y, wa.Bottom - height - gap));

            SetBounds(x, y, width, height);
            if (!Visible) Show();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            MeasureOrPaint(e.Graphics, true);
        }

        /// <summary>Measures (and optionally paints) the content; returns the total height.</summary>
        private int MeasureOrPaint(Graphics g, bool paint)
        {
            float k = Dpi.Scale;
            int width = PopupWidth;
            int pad = (int)(14 * k);
            int inner = width - 2 * pad;
            float y = pad;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (var text = new SolidBrush(_text))
            using (var gray = new SolidBrush(_gray))
            using (var error = new SolidBrush(_error))
            using (var separator = new Pen(_separator))
            {
                if (paint) g.DrawString(_title, _titleFont, text, pad, y);
                y += _titleFont.GetHeight(g) + 10 * k;

                foreach (var r in _rows)
                {
                    switch (r.Kind)
                    {
                        case PopupRowKind.UsageBar:
                        case PopupRowKind.TimeBar:
                            {
                                if (paint)
                                {
                                    g.DrawString(r.Title, _rowFont, text, pad, y);
                                    string pct = Core.Formatting.Percent(r.Percent, Core.L.T);
                                    var size = g.MeasureString(pct, _rowFont);
                                    g.DrawString(pct, _rowFont, text, pad + inner - size.Width, y);
                                }
                                y += _rowFont.GetHeight(g) + 4 * k;
                                int barHeight = (int)(8 * k);
                                if (paint)
                                {
                                    var bar = new Rectangle(pad, (int)y, inner, barHeight);
                                    if (r.Kind == PopupRowKind.TimeBar) Gauges.DrawTime(g, bar, r.Percent / 100.0, false);
                                    else Gauges.DrawUsage(g, bar, r.Percent, false, _barBackground);
                                }
                                y += barHeight + 4 * k;
                                if (!string.IsNullOrEmpty(r.Subtitle))
                                {
                                    var size = g.MeasureString(r.Subtitle, _subFont, inner);
                                    if (paint) g.DrawString(r.Subtitle, _subFont, gray, new RectangleF(pad, y, inner, size.Height));
                                    y += size.Height;
                                }
                                y += 10 * k;
                                break;
                            }
                        case PopupRowKind.Text:
                        case PopupRowKind.ErrorText:
                            {
                                var size = g.MeasureString(r.Title, _subFont, inner);
                                if (paint)
                                    g.DrawString(r.Title, _subFont, r.Kind == PopupRowKind.ErrorText ? error : gray,
                                        new RectangleF(pad, y, inner, size.Height));
                                y += size.Height + 3 * k;
                                break;
                            }
                        case PopupRowKind.Separator:
                            y += 2 * k;
                            if (paint) g.DrawLine(separator, pad, y, pad + inner, y);
                            y += 7 * k;
                            break;
                    }
                }
            }

            int total = (int)(y + pad - 3 * k);
            if (paint)
                using (var border = new Pen(_border)) g.DrawRectangle(border, 0, 0, width - 1, total - 1);
            return total;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _rowFont.Dispose();
                _subFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
