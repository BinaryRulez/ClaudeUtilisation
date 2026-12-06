using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using ClaudeUtilisation.Core;

namespace ClaudeUtilisation.Data
{
    /// <summary>
    /// Fallback source: when Claude Code is signed in on this PC, its OAuth token
    /// (~/.claude/.credentials.json) gives access to the same usage data on api.anthropic.com.
    /// </summary>
    internal static class ClaudeCodeSource
    {
        private const string UsageUrl = "https://api.anthropic.com/api/oauth/usage";
        private const string BetaHeader = "oauth-2025-04-20";

        public static string TryGetAccessToken()
        {
            try
            {
                string dir = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
                if (string.IsNullOrEmpty(dir))
                    dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");
                string file = Path.Combine(dir, ".credentials.json");
                if (!File.Exists(file)) return null;

                var oauth = Json.ParseObject(File.ReadAllText(file)).GetObject("claudeAiOauth");
                string token = oauth.GetString("accessToken");
                if (string.IsNullOrEmpty(token)) return null;
                var expiresAt = oauth.GetDouble("expiresAt");
                if (expiresAt.HasValue && DateTimeOffset.FromUnixTimeMilliseconds((long)expiresAt.Value) < DateTimeOffset.UtcNow)
                    return null;
                return token;
            }
            catch (Exception ex)
            {
                Log.Error("Unreadable Claude Code credentials", ex);
                return null;
            }
        }

        public static async Task<UsageSnapshot> FetchAsync(string token)
        {
            var json = await Http.GetJsonAsync(UsageUrl, new Dictionary<string, string>
            {
                ["Authorization"] = "Bearer " + token,
                ["anthropic-beta"] = BetaHeader,
            }).ConfigureAwait(true);
            var s = UsageSnapshot.FromJson(json);
            s.Source = L.T.SourceClaudeCode;
            return s;
        }
    }
}
