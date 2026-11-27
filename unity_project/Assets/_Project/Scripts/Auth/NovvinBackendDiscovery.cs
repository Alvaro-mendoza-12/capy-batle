using System;
using System.Globalization;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace CapyMergeDefense.Auth
{
    // NOVVIN publishes a signed, expiring HTTPS origin in this public DNS record.
    internal sealed class NovvinBackendDiscovery
    {
        internal const string DnsUrl = "https://dns.google/resolve?name=conectate-alvaro.duckdns.org&type=TXT";
        internal const string StableApiRelay = NovvinAuthClient.DefaultProductionBaseUrl + ":8443";
        private const string PublicKey = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEfgFj8SeBLApE8Q/79Fz1UhS3Jwk4aDFvVjATCK1BH0dahUCbW5c62e1RmZzYqjtMxgRsT41UeA9SYYa3B6cosA==";
        private readonly SemaphoreSlim _resolveLock = new SemaphoreSlim(1, 1);
        private readonly Func<long> _now;
        private readonly string _signerSpki;
        private string _origin = NovvinAuthClient.DefaultProductionBaseUrl;
        private long _checkedUntil;

        [Serializable] private class DnsResult { public Answer[] Answer = null; }
        [Serializable] private class Answer { public int type = 0; public string data = null; }

        internal NovvinBackendDiscovery(Func<long> now = null, string signerSpki = PublicKey)
        {
            _now = now ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            _signerSpki = signerSpki;
        }

        internal async Task<string> ResolveAsync(HttpClient client, CancellationToken ct)
        {
            await _resolveLock.WaitAsync(ct);
            try
            {
                long now = _now();
                if (_checkedUntil > now) return _origin;

                const string canonical = NovvinAuthClient.DefaultProductionBaseUrl;
                if (await HasGameClock(client, canonical, ct))
                {
                    _origin = canonical;
                    _checkedUntil = _now() + 60;
                    return _origin;
                }
                // The same permanent TLS identity also serves NOVVIN's authenticated API on 8443.
                if (await HasGameClock(client, StableApiRelay, ct))
                {
                    _origin = StableApiRelay;
                    _checkedUntil = _now() + 60;
                    return _origin;
                }

                using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
                limit.CancelAfter(TimeSpan.FromSeconds(4));
                using var reply = await client.GetAsync(DnsUrl, limit.Token);
                if (!reply.IsSuccessStatusCode) throw new HttpRequestException("NOVVIN discovery unavailable.");
                var dns = JsonUtility.FromJson<DnsResult>(await reply.Content.ReadAsStringAsync());
                foreach (var answer in dns?.Answer ?? Array.Empty<Answer>())
                {
                    if (answer == null || answer.type != 16 ||
                        !TryReadSignedOrigin(answer.data, _now(), out string origin, out long expiry, _signerSpki) ||
                        origin == canonical || !await HasGameClock(client, origin, ct)) continue;
                    // A rotated hostname must be re-authorized as soon as its signed lease expires.
                    if (expiry <= _now()) continue;
                    _origin = origin;
                    _checkedUntil = Math.Min(expiry, _now() + 60);
                    return origin;
                }

                throw new HttpRequestException("La dirección autorizada de NOVVIN no está disponible.");
            }
            finally
            {
                _resolveLock.Release();
            }
        }

        private static async Task<bool> HasGameClock(HttpClient client, string origin, CancellationToken ct)
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limit.CancelAfter(TimeSpan.FromSeconds(3));
            try
            {
                using var reply = await client.GetAsync(origin + "/v1/games/capy-battle/time", limit.Token);
                return reply.IsSuccessStatusCode &&
                    JsonUtility.FromJson<NovvinTimeResponseDto>(await reply.Content.ReadAsStringAsync())?.serverUnixUtc > 0;
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return false; }
            catch (HttpRequestException) { return false; }
            catch (ArgumentException) { return false; }
        }

        internal static bool TryReadSignedOrigin(string txt, long now, out string origin, out long expires, string signerSpki = PublicKey)
        {
            origin = null;
            expires = 0;
            if (string.IsNullOrWhiteSpace(txt) || txt.Length > 2048) return false;
            // DNS over HTTPS returns quoted TXT fragments, optionally split at 255 bytes.
            string value = txt.Trim().Replace("\" \"", "").Trim('"');
            var parts = value.Split(':');
            if (parts.Length != 4 || parts[0] != "novvin1" ||
                !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out long expiry) ||
                expiry <= now || expiry > now + 7 * 86400L + 300) return false;
            try
            {
                string decoded = new UTF8Encoding(false, true).GetString(DecodeUrlBase64(parts[2]));
                if (!Uri.TryCreate(decoded, UriKind.Absolute, out var uri) ||
                    uri.Scheme != Uri.UriSchemeHttps || uri.HostNameType != UriHostNameType.Dns ||
                    uri.IsLoopback || !string.IsNullOrEmpty(uri.UserInfo) || uri.Port != 443 ||
                    decoded != uri.GetLeftPart(UriPartial.Authority) || !string.IsNullOrEmpty(uri.Query) ||
                    !string.IsNullOrEmpty(uri.Fragment)) return false;
                // Anonymous tunnel names can be recycled before their TXT lease expires.
                // A browser-trusted certificate and a signed lease must both identify permanent NOVVIN DNS.
                if (uri.Host != "novvinapp.com" && !uri.Host.EndsWith(".novvinapp.com", StringComparison.Ordinal) &&
                    !uri.Host.EndsWith(".tail9b267c.ts.net", StringComparison.Ordinal)) return false;
                byte[] signed = Encoding.UTF8.GetBytes("novvin1\n" + parts[1] + "\n" + decoded);
                byte[] signature = DecodeUrlBase64(parts[3]);
                if (signature.Length < 8 || signature.Length > 72 || !Verify(signerSpki, signed, signature)) return false;
                origin = decoded;
                expires = expiry;
                return true;
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException)) { return false; }
        }

        private static byte[] DecodeUrlBase64(string value)
        {
            string normalized = value.Replace('-', '+').Replace('_', '/');
            return Convert.FromBase64String(normalized.PadRight((normalized.Length + 3) / 4 * 4, '='));
        }

        private static bool Verify(string signerSpki, byte[] data, byte[] der)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var crypto = new AndroidJavaClass("com.novvin.capybattle.auth.CapyNovvinDiscovery");
            return crypto.CallStatic<bool>("verify", signerSpki, Convert.ToBase64String(data), Convert.ToBase64String(der));
#else
            // The Unity Mono runtime does not implement ECDsa.Create on Windows.
            byte[] spki = Convert.FromBase64String(signerSpki);
            byte[] raw = new byte[64];
            int offset = 2;
            if (der[0] != 0x30 || der[1] != der.Length - 2 ||
                !ReadDerCoordinate(der, ref offset, raw, 0) ||
                !ReadDerCoordinate(der, ref offset, raw, 32) || offset != der.Length) return false;
            using var sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(data);
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                return VerifyWithCng(spki, hash, raw);
            var x = new byte[32];
            var y = new byte[32];
            Array.Copy(spki, spki.Length - 64, x, 0, 32);
            Array.Copy(spki, spki.Length - 32, y, 0, 32);
            using var ecdsa = ECDsa.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = x, Y = y } });
            return ecdsa.VerifyHash(hash, raw);
#endif
        }

#if !UNITY_ANDROID || UNITY_EDITOR
        private static bool ReadDerCoordinate(byte[] bytes, ref int p, byte[] output, int start)
        {
            if (p + 2 > bytes.Length || bytes[p++] != 2) return false;
            int count = bytes[p++];
            if (count < 1 || count > 33 || p + count > bytes.Length || (bytes[p] & 0x80) != 0) return false;
            if (count > 1 && bytes[p] == 0)
            {
                if ((bytes[p + 1] & 0x80) == 0) return false;
                p++;
                count--;
            }
            if (count > 32) return false;
            Array.Copy(bytes, p, output, start + 32 - count, count);
            p += count;
            return true;
        }

        private static bool VerifyWithCng(byte[] spki, byte[] hash, byte[] signature)
        {
            var blob = new byte[72];
            // BCRYPT_ECCKEY_BLOB: ECDSA P-256 public magic, coordinate length, X and Y.
            Array.Copy(new byte[] { 0x45, 0x43, 0x53, 0x31, 32, 0, 0, 0 }, blob, 8);
            Array.Copy(spki, spki.Length - 64, blob, 8, 64);
            if (BCryptOpenAlgorithmProvider(out var alg, "ECDSA_P256", null, 0) != 0) return false;
            try
            {
                if (BCryptImportKeyPair(alg, IntPtr.Zero, "ECCPUBLICBLOB", out var key, blob, blob.Length, 0) != 0) return false;
                try { return BCryptVerifySignature(key, IntPtr.Zero, hash, hash.Length, signature, signature.Length, 0) == 0; }
                finally { BCryptDestroyKey(key); }
            }
            finally { BCryptCloseAlgorithmProvider(alg, 0); }
        }

        [DllImport("bcrypt.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int BCryptOpenAlgorithmProvider(out IntPtr alg, string name, string implementation, int flags);
        [DllImport("bcrypt.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int BCryptImportKeyPair(IntPtr alg, IntPtr wrappingKey, string type, out IntPtr key, byte[] blob, int size, int flags);
        [DllImport("bcrypt.dll")] private static extern int BCryptVerifySignature(IntPtr key, IntPtr padding, byte[] hash, int size, byte[] sig, int sigSize, int flags);
        [DllImport("bcrypt.dll")] private static extern int BCryptDestroyKey(IntPtr key);
        [DllImport("bcrypt.dll")] private static extern int BCryptCloseAlgorithmProvider(IntPtr alg, int flags);
#endif
    }
}
