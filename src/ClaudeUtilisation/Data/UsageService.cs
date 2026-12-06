using System;
using System.Threading.Tasks;
using ClaudeUtilisation.Core;

namespace ClaudeUtilisation.Data
{
    /// <summary>Gets usage from claude.ai (WebView2), falling back to Claude Code's credentials.</summary>
    internal sealed class UsageService : IDisposable
    {
        public UsageService(Settings settings)
        {
            Web = new ClaudeWebSession(() => settings.SessionKey);
        }

        public ClaudeWebSession Web { get; }

        public async Task<UsageSnapshot> FetchAsync()
        {
            Exception webError;
            try
            {
                return await Web.FetchAsync();
            }
            catch (Exception ex)
            {
                webError = ex;
            }

            string token = ClaudeCodeSource.TryGetAccessToken();
            if (token != null) return await ClaudeCodeSource.FetchAsync(token);
            throw webError;
        }

        public void Dispose() => Web.Dispose();
    }
}
