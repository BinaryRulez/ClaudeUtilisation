using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace ClaudeUtilisation.UI
{
    internal static class NativeMethods
    {
        public const int SM_CXSMICON = 49;
        public const int SM_CYSMICON = 50;

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int index);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyIcon(IntPtr handle);
    }

    /// <summary>Screen scaling helpers (the process is system-DPI aware, see app.manifest).</summary>
    internal static class Dpi
    {
        private static float? _scale;

        public static float Scale
        {
            get
            {
                if (!_scale.HasValue)
                {
                    using (var g = Graphics.FromHwnd(IntPtr.Zero)) _scale = g.DpiX / 96f;
                }
                return _scale.Value;
            }
        }

        /// <summary>Size of a notification-area icon in physical pixels (16 at 100 %, 24 at 150 %…).</summary>
        public static Size TrayIconSize
        {
            get
            {
                int w = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSMICON);
                int h = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSMICON);
                return new Size(Math.Max(16, w), Math.Max(16, h));
            }
        }
    }
}
