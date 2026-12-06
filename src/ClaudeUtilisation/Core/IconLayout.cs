using System;

namespace ClaudeUtilisation.Core
{
    /// <summary>
    /// Horizontal layout of the tray icon, left to right:
    /// session time (20 %) | session usage (rest) | 2-px black separator | week usage (rest) | week time (20 %).
    /// All columns span the full icon height. The split is symmetric.
    /// </summary>
    internal struct IconLayout
    {
        public const int SeparatorWidth = 2;
        public const double TimeBarRatio = 0.20;

        public int Width;
        /// <summary>End of the session time bar / start of the session gauge.</summary>
        public int B1;
        /// <summary>Start of the separator.</summary>
        public int B2;
        /// <summary>End of the separator / start of the week gauge.</summary>
        public int B3;
        /// <summary>End of the week gauge / start of the week time bar.</summary>
        public int B4;

        public int SessionTimeWidth => B1;
        public int SessionGaugeWidth => B2 - B1;
        public int WeekGaugeWidth => B4 - B3;
        public int WeekTimeWidth => Width - B4;

        public static IconLayout Compute(int width)
        {
            if (width < 8) throw new ArgumentOutOfRangeException(nameof(width));
            int b1 = Math.Max(1, (int)Math.Round(width * TimeBarRatio, MidpointRounding.AwayFromZero));
            int b2 = (width - SeparatorWidth) / 2;
            return new IconLayout { Width = width, B1 = b1, B2 = b2, B3 = b2 + SeparatorWidth, B4 = width - b1 };
        }

        /// <summary>Number of filled pixels for a fraction of a bar of the given length.</summary>
        public static int Fill(int length, double fraction, bool atLeastOneIfPositive)
        {
            int n = (int)Math.Round(length * Math.Max(0.0, Math.Min(1.0, fraction)), MidpointRounding.AwayFromZero);
            if (atLeastOneIfPositive && fraction > 0 && n < 1) n = 1;
            return n;
        }
    }
}
