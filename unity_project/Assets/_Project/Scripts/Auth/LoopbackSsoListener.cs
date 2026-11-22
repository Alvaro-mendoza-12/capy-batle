using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CapyMergeDefense.Auth
{
    /// <summary>
    /// RFC 8252 native desktop loopback HTTP callback listener for OAuth 2.0 + PKCE SSO.
    /// Binds exclusively to 127.0.0.1 on an ephemeral unprivileged port (&gt;= 1024) at /capybattle/callback.
    /// </summary>
    public sealed class LoopbackSsoListener : IDisposable
    {
        private HttpListener _listener;
        private CancellationTokenSource _cts;
        private volatile bool _disposed;

        public int Port { get; private set; }
        public string RedirectUri => Port > 0 ? $"http://127.0.0.1:{Port}/capybattle/callback" : "";
        public bool IsListening => _listener != null && _listener.IsListening && !_disposed;

        public bool Start()
        {
            Stop();
            for (int attempt = 0; attempt < 6; attempt++)
            {
                int candidate = AllocateEphemeralPort();
                if (candidate < 1024 || candidate > 65535) continue;
                try
                {
                    var listener = new HttpListener();
                    listener.Prefixes.Add($"http://127.0.0.1:{candidate}/capybattle/");
                    listener.Start();
                    _listener = listener;
                    Port = candidate;
                    _cts = new CancellationTokenSource();
                    return true;
                }
                catch
                {
                    Port = 0;
                }
            }
            return false;
        }

        public async Task<string> WaitForCallbackAsync(CancellationToken externalCt = default)
        {
            if (_listener == null || !_listener.IsListening) return null;
            using (var linked = CancellationTokenSource.CreateLinkedTokenSource(
                _cts?.Token ?? CancellationToken.None, externalCt))
            {
                try
                {
                    while (!linked.Token.IsCancellationRequested && _listener != null && _listener.IsListening)
                    {
                        var ctxTask = _listener.GetContextAsync();
                        var cancelTask = Task.Delay(Timeout.Infinite, linked.Token);
                        var completed = await Task.WhenAny(ctxTask, cancelTask).ConfigureAwait(false);
                        if (completed != ctxTask) return null;

                        HttpListenerContext ctx = await ctxTask.ConfigureAwait(false);
                        string path = ctx.Request.Url?.AbsolutePath ?? "";
                        if (!string.Equals(path, "/capybattle/callback", StringComparison.OrdinalIgnoreCase))
                        {
                            WriteHtmlResponse(ctx.Response, 404, "CAPY-BATTLE", "Ruta no válida.");
                            continue;
                        }

                        string callbackUrl = ctx.Request.Url?.AbsoluteUri ?? "";
                        bool hasError = !string.IsNullOrWhiteSpace(ctx.Request.QueryString["error"]);
                        WriteHtmlResponse(
                            ctx.Response,
                            200,
                            hasError ? "Autorización cancelada" : "¡Autorizado en NOVVIN!",
                            hasError
                                ? "La autorización se canceló. Puedes volver a CAPY-BATTLE."
                                : "Tu sesión de CAPY-BATTLE está lista. Ya puedes cerrar esta pestaña y volver al juego.");
                        return callbackUrl;
                    }
                }
                catch
                {
                    return null;
                }
            }
            return null;
        }

        public void Stop()
        {
            try { _cts?.Cancel(); } catch { }
            try { _cts?.Dispose(); } catch { }
            _cts = null;
            if (_listener != null)
            {
                try { _listener.Stop(); } catch { }
                try { _listener.Close(); } catch { }
                _listener = null;
            }
            Port = 0;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
        }

        private static int AllocateEphemeralPort()
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            try
            {
                probe.Start();
                return ((IPEndPoint)probe.LocalEndpoint).Port;
            }
            finally
            {
                probe.Stop();
            }
        }

        private static void WriteHtmlResponse(HttpListenerResponse response, int statusCode, string heading, string body)
        {
            try
            {
                string html =
                    "<!doctype html><html lang=\"es\"><head><meta charset=\"utf-8\">" +
                    "<title>CAPY-BATTLE · NOVVIN</title>" +
                    "<style>body{margin:0;min-height:100vh;display:flex;align-items:center;justify-content:center;" +
                    "background:#0f172a;color:#f8fafc;font-family:system-ui,-apple-system,sans-serif;padding:24px;}" +
                    ".card{max-width:440px;background:#1e293b;border:1px solid #38bdf8;border-radius:18px;padding:28px;text-align:center;" +
                    "box-shadow:0 16px 40px rgba(0,0,0,.45);}h1{margin:0 0 12px;font-size:22px;color:#38bdf8;}" +
                    "p{margin:0;line-height:1.5;color:#e2e8f0;font-size:15px;}</style></head>" +
                    $"<body><div class=\"card\"><h1>{WebUtility.HtmlEncode(heading)}</h1><p>{WebUtility.HtmlEncode(body)}</p></div></body></html>";
                byte[] buffer = Encoding.UTF8.GetBytes(html);
                response.StatusCode = statusCode;
                response.ContentType = "text/html; charset=utf-8";
                response.ContentLength64 = buffer.Length;
                response.Headers["Cache-Control"] = "no-store";
                response.OutputStream.Write(buffer, 0, buffer.Length);
                response.OutputStream.Close();
            }
            catch { }
        }
    }
}
