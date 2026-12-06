using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using ClaudeUtilisation.Core;
using ClaudeUtilisation.Data;

namespace ClaudeUtilisation.UI
{
    /// <summary>Lets the user paste the claude.ai "sessionKey" cookie (alternative to signing in).</summary>
    internal sealed class SessionKeyDialog : Form
    {
        private readonly TextBox _key;

        public SessionKeyDialog(string currentKey)
        {
            var t = L.T;
            float k = Dpi.Scale;
            Text = string.Format(t.Culture, t.KeyDialogTitle, AppInfo.VersionString);
            Icon = Program.AppIcon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Font = new Font("Segoe UI", 9f);

            var layout = new TableLayoutPanel
            {
                ColumnCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding((int)(12 * k)),
            };

            string message = t.KeyDialogText;
            if (ClaudeCodeSource.TryGetAccessToken() != null) message += "\r\n\r\n" + t.KeyDialogClaudeCode;
            var label = new Label
            {
                Text = message,
                AutoSize = true,
                MaximumSize = new Size((int)(540 * k), 0),
                Margin = new Padding(0, 0, 0, (int)(10 * k)),
            };

            _key = new TextBox { Width = (int)(540 * k), UseSystemPasswordChar = true, Text = currentKey ?? "" };

            var buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, (int)(10 * k), 0, 0),
            };
            var save = new Button { Text = t.KeyDialogSave, AutoSize = true, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = t.KeyDialogCancel, AutoSize = true, DialogResult = DialogResult.Cancel };
            var open = new Button { Text = t.KeyDialogOpen, AutoSize = true };
            open.Click += (s, e) => Process.Start("https://claude.ai");
            buttons.Controls.AddRange(new Control[] { save, cancel, open });
            AcceptButton = save;
            CancelButton = cancel;

            layout.Controls.Add(label);
            layout.Controls.Add(_key);
            layout.Controls.Add(buttons);
            Controls.Add(layout);
        }

        /// <summary>The key as typed, tolerant of a pasted "sessionKey=…; …" cookie string.</summary>
        public string Key
        {
            get
            {
                string v = _key.Text.Trim();
                if (v.StartsWith("sessionKey=", System.StringComparison.OrdinalIgnoreCase)) v = v.Substring("sessionKey=".Length);
                int semi = v.IndexOf(';');
                if (semi >= 0) v = v.Substring(0, semi);
                return v.Trim();
            }
        }
    }
}
