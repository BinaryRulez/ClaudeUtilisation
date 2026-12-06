using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ClaudeUtilisation.Core
{
    /// <summary>
    /// User settings stored as JSON in %LOCALAPPDATA%\ClaudeUtilisation\config.json.
    /// The format is compatible with the former PowerShell version (same keys, same DPAPI encoding
    /// of the session key as PowerShell's ConvertFrom-SecureString), so existing settings are kept.
    /// Unknown keys are preserved.
    /// </summary>
    internal sealed class Settings
    {
        private const string KeySessionKey = "SessionKeyEnc";
        private const string KeyLanguage = "Language";
        private const string KeyWeeklyReset = "WeeklyReset";
        private const string KeyLastUpdateCheck = "LastUpdateCheck";

        private readonly string _path;
        private readonly Dictionary<string, object> _values;

        private Settings(string path, Dictionary<string, object> values)
        {
            _path = path;
            _values = values;
        }

        public static Settings Load(string path)
        {
            var values = new Dictionary<string, object>(StringComparer.Ordinal);
            try
            {
                if (File.Exists(path))
                {
                    foreach (var kv in Json.ParseObject(File.ReadAllText(path, Encoding.UTF8))) values[kv.Key] = kv.Value;
                }
            }
            catch (Exception ex)
            {
                Log.Error("Unreadable settings, starting fresh", ex);
            }
            return new Settings(path, values);
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllText(_path, Json.Serialize(_values), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Log.Error("Could not save settings", ex);
            }
        }

        /// <summary>"auto", "en" or "fr".</summary>
        public string Language
        {
            get => _values.TryGetValue(KeyLanguage, out var v) && v is string s ? s : "auto";
            set { _values[KeyLanguage] = value; Save(); }
        }

        public DateTimeOffset? RememberedWeeklyReset
        {
            get => ReadDate(KeyWeeklyReset);
            set
            {
                // Rounded to the minute so tiny API jitter does not rewrite the file every refresh.
                if (value.HasValue) value = value.Value.AddTicks(-(value.Value.Ticks % TimeSpan.TicksPerMinute));
                if (ReadDate(KeyWeeklyReset) == value) return;
                _values[KeyWeeklyReset] = value?.ToString("o", CultureInfo.InvariantCulture);
                Save();
            }
        }

        public DateTimeOffset? LastUpdateCheck
        {
            get => ReadDate(KeyLastUpdateCheck);
            set { _values[KeyLastUpdateCheck] = value?.ToString("o", CultureInfo.InvariantCulture); Save(); }
        }

        public bool HasSessionKey => _values.TryGetValue(KeySessionKey, out var v) && v is string s && s.Length > 0;

        /// <summary>The claude.ai session key, decrypted with DPAPI (current user), or null.</summary>
        public string SessionKey
        {
            get
            {
                if (!(_values.TryGetValue(KeySessionKey, out var v) && v is string hex) || hex.Length == 0) return null;
                try { return Dpapi.Unprotect(hex); }
                catch (Exception ex) { Log.Error("Could not decrypt the session key", ex); return null; }
            }
            set
            {
                if (string.IsNullOrWhiteSpace(value)) _values.Remove(KeySessionKey);
                else _values[KeySessionKey] = Dpapi.Protect(value.Trim());
                Save();
            }
        }

        private DateTimeOffset? ReadDate(string key)
        {
            if (!_values.TryGetValue(key, out var v) || !(v is string s) || s.Length == 0) return null;
            return DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d)
                ? d : (DateTimeOffset?)null;
        }

        /// <summary>Same encoding as PowerShell's ConvertFrom-SecureString without a key: hex DPAPI blob of UTF-16 text.</summary>
        internal static class Dpapi
        {
            public static string Protect(string plain)
            {
                var blob = ProtectedData.Protect(Encoding.Unicode.GetBytes(plain), null, DataProtectionScope.CurrentUser);
                var sb = new StringBuilder(blob.Length * 2);
                foreach (var b in blob) sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }

            public static string Unprotect(string hex)
            {
                var blob = new byte[hex.Length / 2];
                for (int i = 0; i < blob.Length; i++)
                    blob[i] = byte.Parse(hex.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                return Encoding.Unicode.GetString(ProtectedData.Unprotect(blob, null, DataProtectionScope.CurrentUser));
            }
        }
    }
}
