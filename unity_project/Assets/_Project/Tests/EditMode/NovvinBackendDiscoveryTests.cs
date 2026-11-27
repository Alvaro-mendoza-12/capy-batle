using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CapyMergeDefense.Auth;
using NUnit.Framework;

namespace CapyMergeDefense.Tests.EditMode
{
    public sealed class NovvinBackendDiscoveryTests
    {
        private const long Now = 1795743700;
        private const string Official = "novvin1:1795830081:aHR0cHM6Ly9jb25lY3RhdGUudGFpbDliMjY3Yy50cy5uZXQ:MEQCICVJclnMXC2H_nkwAZ1JOzxG21cQgJoTkKxJi1GbtQU-AiAud5m4Zqu96QMygmAzEnMYOM0EDKMNcPUNLTdlEZywyQ";
        // Independent synthetic P-256 key. The fixture's private half is discarded.
        private const string TestKey = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEsjPrcKz9K/KWmj4WcA3/aT41sVO+1NGhH2pJ+cd1+k9z1pWoxEEvauuESayzR+V2FkHzb2KTXL6dZh/OgCaa8A==";
        private const string Alternate = "novvin1:1795830081:aHR0cHM6Ly9hcGkubm92dmluYXBwLmNvbQ:MEUCIQDN-gKYgdKew1boF_HXYQvbvRILptmwMFCix61AsBWpTwIgaI0WGnBjjrszhEwpOb0ZysTmxWzYJTKQjy6xz8KhDEw";
        private const string Ephemeral = "novvin1:1795830081:aHR0cHM6Ly9zeW50aGV0aWMudGVzdC50cnljbG91ZGZsYXJlLmNvbQ:MEQCIHLaXfZ1vz_ofxv7qaY2zTeuE5oTLE9fMP-BOZjZFiPLAiARXwS_D_dEYQVWdmPZ8bQLGLkyOyHsRBinVD5e50toVw";
        private const string RequestId = "sso_0123456789ABCDEFGHIJKLMN";
        private const string Query = "?requestId=" + RequestId + "&client=capy-battle";

        [Test]
        public void PublishedRecordAcceptsOnlyItsPinnedSignatureAndLifetime()
        {
            string split = "\"" + Official.Insert(68, "\" \"") + "\"";
            Assert.IsTrue(NovvinBackendDiscovery.TryReadSignedOrigin(split, Now, out var origin, out var expiry));
            Assert.AreEqual(NovvinAuthClient.DefaultProductionBaseUrl, origin);
            Assert.AreEqual(1795830081L, expiry);
            Assert.IsFalse(NovvinBackendDiscovery.TryReadSignedOrigin(Official, expiry, out _, out _));
            Assert.IsFalse(NovvinBackendDiscovery.TryReadSignedOrigin(Official, expiry - 8 * 86400, out _, out _));
            Assert.IsFalse(NovvinBackendDiscovery.TryReadSignedOrigin(Official.Replace("MEQCI", "MFQCI"), Now, out _, out _));
            Assert.IsFalse(NovvinBackendDiscovery.TryReadSignedOrigin(Alternate, Now, out _, out _));
            Assert.IsTrue(NovvinBackendDiscovery.TryReadSignedOrigin(Alternate, Now, out var alt, out _, TestKey));
            Assert.AreEqual("https://api.novvinapp.com", alt);
            Assert.IsFalse(NovvinBackendDiscovery.TryReadSignedOrigin(Ephemeral, Now, out _, out _, TestKey));
        }

        [Test]
        public async Task HealthyCanonicalWinsWithoutLookingUpDns()
        {
            var handler = new ProbeHandler { CanonicalHealthy = true };
            using var http = new HttpClient(handler);
            var discovery = new NovvinBackendDiscovery(() => Now);
            Assert.AreEqual(NovvinAuthClient.DefaultProductionBaseUrl, await discovery.ResolveAsync(http, CancellationToken.None));
            Assert.AreEqual(1, handler.Uris.Count);
            Assert.AreEqual(NovvinAuthClient.DefaultProductionBaseUrl, await discovery.ResolveAsync(http, CancellationToken.None));
            Assert.AreEqual(1, handler.Uris.Count);
        }

        [Test]
        public async Task PermanentRelayWorksWithoutDnsWhenPublic443IsUnavailable()
        {
            var handler = new ProbeHandler { StableRelayHealthy = true };
            using var http = new HttpClient(handler);
            var discovery = new NovvinBackendDiscovery(() => Now);
            Assert.AreEqual(NovvinBackendDiscovery.StableApiRelay, await discovery.ResolveAsync(http, CancellationToken.None));
            Assert.AreEqual(2, handler.Uris.Count);
            Assert.IsFalse(handler.Uris.Contains(NovvinBackendDiscovery.DnsUrl));
        }

        [Test]
        public async Task OnlySignedHealthyAlternateIsUsedAndItsLeaseMustBeRenewed()
        {
            long now = Now;
            var handler = new ProbeHandler();
            using var http = new HttpClient(handler);
            var discovery = new NovvinBackendDiscovery(() => now, TestKey);
            Assert.AreEqual("https://api.novvinapp.com", await discovery.ResolveAsync(http, CancellationToken.None));
            Assert.AreEqual(4, handler.Uris.Count);
            now = 1795830081;
            Assert.ThrowsAsync<HttpRequestException>(async () => await discovery.ResolveAsync(http, CancellationToken.None));
            Assert.AreEqual(7, handler.Uris.Count);
        }

        [Test]
        public void WebConsentStaysAtPermanentNovvinOriginsAndBindsTheOriginalRequest()
        {
            var dto = new NovvinSsoAuthorizeResponseDto {
                requestId = RequestId, clientId = "capy-battle", appDeepLink = "conectate://app-sso" + Query,
                webAuthorizeUrl = "https://novvinapp.com/app/capy-battle/authorize" + Query
            };
            Assert.IsTrue(NovvinAuthClient.TryGetSsoLinks(dto, "https://alternate.test", out var app, out var web));
            Assert.AreEqual(dto.appDeepLink, app);
            Assert.AreEqual(dto.webAuthorizeUrl, web);
            dto.webAuthorizeUrl = NovvinAuthClient.DefaultProductionBaseUrl + "/app/capy-battle/authorize" + Query;
            Assert.IsTrue(NovvinAuthClient.TryGetSsoLinks(dto, "https://alternate.test", out _, out _));
            dto.webAuthorizeUrl = "https://alternate.test/app/capy-battle/authorize" + Query;
            Assert.IsFalse(NovvinAuthClient.TryGetSsoLinks(dto, "https://alternate.test", out _, out _));
            dto.webAuthorizeUrl = "https://novvinapp.com/app/capy-battle/authorize" + Query + "&next=/other";
            Assert.IsFalse(NovvinAuthClient.TryGetSsoLinks(dto, "https://alternate.test", out _, out _));
        }

        [Test]
        public async Task ProfileDoesNotFollowHttpRedirectToAnotherListener()
        {
            var source = new TcpListener(IPAddress.Loopback, 0);
            var other = new TcpListener(IPAddress.Loopback, 0);
            source.Start();
            other.Start();
            try
            {
                int targetPort = ((IPEndPoint)other.LocalEndpoint).Port;
                int sourcePort = ((IPEndPoint)source.LocalEndpoint).Port;
                string redirect = $"HTTP/1.1 307 Temporary Redirect\r\nLocation: http://127.0.0.1:{targetPort}/discard\r\nContent-Length: 0\r\nConnection: close\r\n\r\n";
                var serve = Task.Run(async () =>
                {
                    using var socket = await source.AcceptTcpClientAsync();
                    var stream = socket.GetStream();
                    var buffer = new byte[8192];
                    await stream.ReadAsync(buffer, 0, buffer.Length);
                    byte[] bytes = Encoding.ASCII.GetBytes(redirect);
                    await stream.WriteAsync(bytes, 0, bytes.Length);
                });
                using var client = new NovvinAuthClient($"http://127.0.0.1:{sourcePort}");
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(4));
                var result = await client.FetchGameProfileAsync("cba_synthetic-token", timeout.Token);
                Assert.IsFalse(result.Ok);
                Assert.AreEqual(307, result.StatusCode);
                Assert.IsFalse(other.Pending());
                await serve;
            }
            finally { source.Stop(); other.Stop(); }
        }

        private sealed class ProbeHandler : HttpMessageHandler
        {
            public bool CanonicalHealthy;
            public bool StableRelayHealthy;
            public readonly List<string> Uris = new List<string>();
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            {
                string url = request.RequestUri.AbsoluteUri;
                Uris.Add(url);
                Assert.IsNull(request.Headers.Authorization);
                bool dns = url == NovvinBackendDiscovery.DnsUrl;
                bool relay = url.StartsWith(NovvinBackendDiscovery.StableApiRelay + "/", StringComparison.Ordinal);
                bool up = dns || CanonicalHealthy || (relay && StableRelayHealthy) || url.StartsWith("https://api.novvinapp.com/", StringComparison.Ordinal);
                string json = dns ? "{\"Answer\":[{\"type\":16,\"data\":\"" + Alternate + "\"}]}" : "{\"serverUnixUtc\":1795743700}";
                return Task.FromResult(new HttpResponseMessage(up ? HttpStatusCode.OK : HttpStatusCode.ServiceUnavailable) {
                    Content = new StringContent(json)
                });
            }
        }
    }
}
