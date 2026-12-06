using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using ClaudeUtilisation.Core;

namespace ClaudeUtilisation.Data
{
    /// <summary>Shared HttpClient for plain HTTPS calls (GitHub releases, api.anthropic.com).</summary>
    internal static class Http
    {
        public static readonly HttpClient Client = Create();

        private static HttpClient Create()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                UseProxy = true,
            };
            var c = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.Name + "/" + AppInfo.VersionString);
            return c;
        }

        public static async Task<Dictionary<string, object>> GetJsonAsync(string url, IDictionary<string, string> headers = null)
        {
            using (var req = new HttpRequestMessage(HttpMethod.Get, url))
            {
                req.Headers.Accept.ParseAdd("application/json");
                if (headers != null)
                    foreach (var h in headers) req.Headers.TryAddWithoutValidation(h.Key, h.Value);
                using (var resp = await Client.SendAsync(req).ConfigureAwait(true))
                {
                    if (resp.StatusCode == HttpStatusCode.Unauthorized || resp.StatusCode == HttpStatusCode.Forbidden)
                        throw new InvalidOperationException(string.Format(L.T.Culture, L.T.ErrUnauthorized, (int)resp.StatusCode));
                    resp.EnsureSuccessStatusCode();
                    return Json.ParseObject(await resp.Content.ReadAsStringAsync().ConfigureAwait(true));
                }
            }
        }
    }
}
