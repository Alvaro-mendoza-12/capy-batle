using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CapyMergeDefense.Data;
using UnityEngine;

namespace CapyMergeDefense.Auth
{
    public enum AuthFailureReason
    {
        None,
        NoInternet,
        ServerUnavailable,
        SsoEndpointNotDeployed,
        NovvinNotInstalled,
        Cancelled,
        SessionExpired,
        SessionRevoked,
        AccountUnavailable,
        ScopeMissing,
        InvalidToken,
        InvalidState,
        PkceFailed,
        LinkConflict,
        OwnedByAnotherAccount,
        NotLinked,
        UnknownError
    }

    [Serializable]
    public sealed class NovvinUserDto
    {
        public string novvinAccountId = "";
        public string displayName = "";
        public string avatarUrl = "";

        public string CanonicalAccountId => (novvinAccountId ?? "").Trim();

        public string NameForDisplay
        {
            get
            {
                var name = new StringBuilder();
                var words = StringInfo.GetTextElementEnumerator((displayName ?? "").Trim());
                for (int i = 0; i < 40 && words.MoveNext(); i++)
                {
                    string symbol = words.GetTextElement();
                    if (!char.IsControl(symbol, 0) && symbol != "<" && symbol != ">") name.Append(symbol);
                }
                return name.ToString().Trim();
            }
        }
        public string BestDisplayName => NameForDisplay.Length == 0 ? "Guardián NOVVIN" : NameForDisplay;
    }

    [Serializable]
    public sealed class NovvinSsoAuthorizeResponseDto
    {
        public string requestId = "";
        public string clientId = "";
        public string status = "";
        public string[] scopes;
        public string expiresAt = "";
        public string appDeepLink = "";
        public string webAuthorizeUrl = "";
        public string error = "";
        public string message = "";
    }

    [Serializable]
    public sealed class NovvinSsoStatusResponseDto
    {
        public string requestId = "";
        public string clientId = "";
        public string status = "";
        public string state = "";
        public string[] scopes;
        public string expiresAt = "";
        public string approvedAt = "";
        public string rejectedAt = "";
        public string consumedAt = "";
        public string error = "";
    }

    [Serializable]
    public sealed class NovvinGameTokenResponseDto
    {
        public string accessToken = "";
        public string refreshToken = "";
        public string tokenType = "Bearer";
        public int expiresIn;
        public string nonce = "";
        public string[] scopes;
        public NovvinUserDto user;
        public string error = "";
        public string message = "";

        public bool HasValidGameCredentials =>
            !string.IsNullOrWhiteSpace(accessToken) &&
            accessToken.StartsWith("cba_", StringComparison.Ordinal) &&
            !string.IsNullOrWhiteSpace(refreshToken) &&
            refreshToken.StartsWith("cbr_", StringComparison.Ordinal) &&
            expiresIn > 0;
    }

    [Serializable]
    public sealed class LinkedGameProfileDto
    {
        public string playerId = "";
        public string novvinAccountId = "";
        public string displayName = "";
        public string avatarSource = "novvin";
        public string selectedAvatarId = "mascot";
        public ProfileProgressSummary summary;
        public int revision;
        public string linkedAt = "";
        public string updatedAt = "";
    }

    [Serializable]
    public sealed class NovvinProfileGetResponseDto
    {
        public bool linked;
        public LinkedGameProfileDto profile;
        public NovvinUserDto user;
        public string error = "";
        public string message = "";
    }

    [Serializable]
    public sealed class NovvinProfileLinkResponseDto
    {
        public string status = "";
        public string error = "";
        public string message = "";
        public ProfileProgressSummary cloudSummary;
        public ProfileProgressSummary localSummary;
        public LinkedGameProfileDto profile;
    }

    [Serializable]
    public sealed class NovvinProfileSyncResponseDto
    {
        public bool ok;
        public int revision;
        public string updatedAt = "";
        public string error = "";
        public string message = "";
    }

    [Serializable]
    public sealed class NovvinPurchaseVerifyResponseDto
    {
        public string status = "";
        public string sku = "";
        public string orderId = "";
        public int grantedGems;
        public int grantedGold;
        public string grantedUnitId = "";
        public bool noAdsUnlocked;
        public bool isFirstRecharge;
        public bool verifiedByServer;
        [NonSerialized] internal bool restoringAcknowledgedEntitlement;
        public long serverUnixUtc;
        public string error = "";
        public string message = "";
    }

    [Serializable]
    public sealed class NovvinPurchaseEntitlementsDto
    {
        public bool welcomePackPurchased;
        public bool noAdsPassPurchased;
        public string[] claimedFirstRechargeSkus;
        public string[] revokedSkus;
        public string[] activeReceiptHashes;
    }

    [Serializable]
    public sealed class NovvinPurchasesListResponseDto
    {
        public NovvinPurchaseEntitlementsDto entitlements;
        public long serverUnixUtc;
        public string error = "";
    }

    [Serializable]
    public sealed class NovvinTimeResponseDto
    {
        public long serverUnixUtc;
        public string utcIso = "";
        public int utcDay;
    }

    [Serializable]
    public sealed class NovvinIntegrityChallengeResponseDto
    {
        public string challengeId = "";
        public string nonce = "";
        public string purpose = "";
        public string expiresAt = "";
        public bool cloudProjectNumberConfigured;
        public long serverUnixUtc;
        public string error = "";
    }

    [Serializable]
    public sealed class NovvinIntegrityVerifyResponseDto
    {
        public bool ok;
        public bool attested;
        public string decision = "";
        public int riskScore;
        public string[] reasons;
        public long serverUnixUtc;
        public string error = "";
    }

    [Serializable]
    public sealed class NovvinCloudSaveGetResponseDto
    {
        public bool hasCloudSave;
        public CloudSaveEnvelopeDto cloudEnvelope;
        public NovvinPurchaseEntitlementsDto entitlements;
        public long serverUnixUtc;
        public string error = "";
    }

    [Serializable]
    public sealed class NovvinCloudSaveSyncResponseDto
    {
        public bool ok;
        public int saveRevision;
        public string etag = "";
        public long highWaterUnixUtc;
        public long serverUnixUtc;
        public bool anomalyFlagged;
        public CloudSaveEnvelopeDto cloudEnvelope;
        public NovvinPurchaseEntitlementsDto entitlements;
        public string error = "";
        public string message = "";
    }

    public sealed class AuthResult<T>
    {
        public bool Ok;
        public int StatusCode;
        public AuthFailureReason Reason;
        public string UserMessage = "";
        public T Data;

        public static AuthResult<T> Success(T data, int statusCode = 200) =>
            new AuthResult<T> { Ok = true, StatusCode = statusCode, Reason = AuthFailureReason.None, Data = data };

        public static AuthResult<T> Fail(AuthFailureReason reason, string message, int statusCode = 0, T data = default) =>
            new AuthResult<T> { Ok = false, StatusCode = statusCode, Reason = reason, UserMessage = message, Data = data };
    }

    public sealed class PendingPkceFlow
    {
        public string RequestId = "";
        public string CodeVerifier = "";
        public string CodeChallenge = "";
        public string State = "";
        public string Nonce = "";
        public string RedirectUri = "";
        public string AppDeepLink = "";
        public string WebAuthorizeUrl = "";
        public string[] Scopes;
    }

    /// <summary>
    /// RFC 8252 + OAuth 2.0 PKCE (S256) client for CAPY-BATTLE <-> NOVVIN game-scoped SSO.
    /// Exclusively uses isolated game-scoped endpoints (/v1/auth/app-sso/* and /v1/games/capy-battle/*)
    /// and opaque game credentials (cba_ access / cbr_ rotating refresh).
    /// NEVER prompts for NOVVIN passwords inside Unity, NEVER calls general social auth endpoints,
    /// and NEVER logs tokens.
    /// </summary>
    public sealed class NovvinAuthClient : IDisposable
    {
        public const string DefaultProductionBaseUrl = "https://conectate.tail9b267c.ts.net";
        public const string ClientId = "capy-battle";
        public const string AndroidCallbackUri = "capybattle://auth/callback";

        private readonly HttpClient _http;
        private readonly bool _ownsHttp;
        private readonly NovvinBackendDiscovery _discovery;
        public string BaseUrl { get; private set; }

        public NovvinAuthClient(string baseUrl = null, HttpMessageHandler customHandler = null)
        {
            string envUrl = Environment.GetEnvironmentVariable("CAPY_NOVVIN_API_URL");
            string chosen = !string.IsNullOrWhiteSpace(baseUrl) ? baseUrl :
                !string.IsNullOrWhiteSpace(envUrl) ? envUrl : DefaultProductionBaseUrl;
            BaseUrl = chosen.Trim().TrimEnd('/');

            _ownsHttp = customHandler == null;
            _http = customHandler != null ? new HttpClient(customHandler, false) :
                new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
            if (BaseUrl == DefaultProductionBaseUrl) _discovery = new NovvinBackendDiscovery();
            _http.Timeout = TimeSpan.FromSeconds(10);
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", $"CAPY-BATTLE/{Application.version}");
        }

        public void Dispose()
        {
            if (_ownsHttp) _http.Dispose();
        }

        public static bool IsNovvinAppInstalled() => SupportsNativeNovvinAppSso();

        /// <summary>
        /// Returns true ONLY if an installed NOVVIN APK explicitly declares native Capy Battle SSO support
        /// via &lt;meta-data android:name="novvin.capy_battle_sso_v1" android:value="true" /&gt;.
        /// Older NOVVIN APKs have a wildcard conectate:// scheme filter that opens the home feed instead of SSO,
        /// so checking explicit capability meta-data guarantees safe fallback to the official web consent page!
        /// </summary>
        public static bool SupportsNativeNovvinAppSso()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                const int GET_META_DATA = 128;
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var pm = activity.Call<AndroidJavaObject>("getPackageManager"))
                {
                    foreach (string pkg in new[] { "conectate.com", "conectate.com.qa" })
                    {
                        try
                        {
                            using (var appInfo = pm.Call<AndroidJavaObject>("getApplicationInfo", pkg, GET_META_DATA))
                            {
                                var meta = appInfo?.Get<AndroidJavaObject>("metaData");
                                if (meta != null && meta.Call<bool>("getBoolean", "novvin.capy_battle_sso_v1", false))
                                    return true;
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
#endif
            return false;
        }

        public static string GenerateBase64UrlRandom(int byteCount)
        {
            byte[] buf = new byte[byteCount];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(buf);
            return Base64UrlEncode(buf);
        }

        public static string ComputePkceChallengeS256(string codeVerifier)
        {
            using (var sha = SHA256.Create())
            {
                byte[] digest = sha.ComputeHash(Encoding.UTF8.GetBytes(codeVerifier ?? ""));
                return Base64UrlEncode(digest);
            }
        }

        public static string Base64UrlEncode(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        public static bool TryParseCallbackUri(string callbackUrl, string expectedState, out string code, out AuthFailureReason errorReason)
        {
            code = "";
            errorReason = AuthFailureReason.None;
            if (string.IsNullOrWhiteSpace(callbackUrl))
            {
                errorReason = AuthFailureReason.InvalidToken;
                return false;
            }
            if (!Uri.TryCreate(callbackUrl, UriKind.Absolute, out Uri uri))
            {
                errorReason = AuthFailureReason.InvalidToken;
                return false;
            }
            var query = ParseQueryString(uri.Query);
            query.TryGetValue("state", out string returnedState);
            if (!ConstantTimeEqual(returnedState, expectedState))
            {
                errorReason = AuthFailureReason.InvalidState;
                return false;
            }
            if (query.TryGetValue("error", out string err) && !string.IsNullOrWhiteSpace(err))
            {
                errorReason = string.Equals(err, "access_denied", StringComparison.OrdinalIgnoreCase)
                    ? AuthFailureReason.Cancelled
                    : AuthFailureReason.InvalidToken;
                return false;
            }
            if (!query.TryGetValue("code", out code) || string.IsNullOrWhiteSpace(code))
            {
                errorReason = AuthFailureReason.InvalidToken;
                return false;
            }
            return true;
        }

        public async Task<AuthResult<PendingPkceFlow>> BeginAppSsoAsync(string redirectUri, CancellationToken ct = default)
        {
            string verifier = GenerateBase64UrlRandom(48);
            string challenge = ComputePkceChallengeS256(verifier);
            string state = GenerateBase64UrlRandom(24);
            string nonce = GenerateBase64UrlRandom(24);

            string jsonBody =
                $"{{\"clientId\":\"{EscapeJson(ClientId)}\"," +
                $"\"redirectUri\":\"{EscapeJson(redirectUri)}\"," +
                $"\"codeChallenge\":\"{EscapeJson(challenge)}\"," +
                $"\"codeChallengeMethod\":\"S256\"," +
                $"\"state\":\"{EscapeJson(state)}\"," +
                $"\"nonce\":\"{EscapeJson(nonce)}\"," +
                $"\"scopes\":[\"profile:read\",\"avatar:read\",\"game:capy_battle\"]}}";

            var raw = await SendJsonAsync(HttpMethod.Post, "/v1/auth/app-sso/authorize", jsonBody, null, ct);
            if (!raw.Ok)
            {
                if (raw.StatusCode == 404)
                {
                    return AuthResult<PendingPkceFlow>.Fail(
                        AuthFailureReason.SsoEndpointNotDeployed,
                        "El acceso con NOVVIN todavía no está habilitado en el servidor público de NOVVIN.",
                        404);
                }
                return AuthResult<PendingPkceFlow>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode);
            }

            var dto = JsonUtility.FromJson<NovvinSsoAuthorizeResponseDto>(raw.Data);
            if (dto == null || !TryGetSsoLinks(dto, BaseUrl, out var appLink, out var webLink))
                return AuthResult<PendingPkceFlow>.Fail(AuthFailureReason.ServerUnavailable, "Respuesta SSO incompleta desde NOVVIN.", raw.StatusCode);

            return AuthResult<PendingPkceFlow>.Success(new PendingPkceFlow
            {
                RequestId = dto.requestId,
                CodeVerifier = verifier,
                CodeChallenge = challenge,
                State = state,
                Nonce = nonce,
                RedirectUri = redirectUri,
                AppDeepLink = appLink,
                WebAuthorizeUrl = webLink,
                Scopes = dto.scopes
            });
        }

        internal static bool TryGetSsoLinks(NovvinSsoAuthorizeResponseDto dto, string apiOrigin, out string app, out string web)
        {
            app = "";
            web = "";
            string id = dto?.requestId;
            if (id == null || id.Length != 28 || !id.StartsWith("sso_", StringComparison.Ordinal) ||
                !string.Equals(dto.clientId, ClientId, StringComparison.Ordinal)) return false;
            for (int i = 4; i < id.Length; i++)
            {
                char c = id[i];
                if (!(c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_' || c == '-')) return false;
            }
            string query = "?requestId=" + id + "&client=" + ClientId;
            string reverse = "?client=" + ClientId + "&requestId=" + id;
            const string native = "conectate://app-sso";
            if (dto.appDeepLink == native + query || dto.appDeepLink == native + reverse) app = native + query;
            if (Uri.TryCreate(dto.webAuthorizeUrl, UriKind.Absolute, out Uri uri) && string.IsNullOrEmpty(uri.UserInfo) &&
                string.IsNullOrEmpty(uri.Fragment) && uri.AbsolutePath == "/app/capy-battle/authorize" &&
                (uri.Query == query || uri.Query == reverse))
            {
                string origin = uri.GetLeftPart(UriPartial.Authority);
                // Only permanent NOVVIN web origins own the user's web session. An expiring API alias is not a login host.
                bool official = origin == "https://novvinapp.com" || origin == "https://www.novvinapp.com" || origin == DefaultProductionBaseUrl;
                bool localFixture = uri.IsLoopback && origin == apiOrigin;
                if (official || localFixture) web = origin + uri.AbsolutePath + query;
            }
            return web.Length != 0;
        }

        public async Task<AuthResult<NovvinSsoStatusResponseDto>> GetSsoStatusAsync(string requestId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(requestId))
                return AuthResult<NovvinSsoStatusResponseDto>.Fail(AuthFailureReason.InvalidToken, "Solicitud SSO inválida.");

            var raw = await SendJsonAsync(HttpMethod.Get, "/v1/auth/app-sso/status/" + Uri.EscapeDataString(requestId.Trim()), null, null, ct);
            if (!raw.Ok)
                return AuthResult<NovvinSsoStatusResponseDto>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode);

            var dto = JsonUtility.FromJson<NovvinSsoStatusResponseDto>(raw.Data);
            if (dto == null || string.IsNullOrWhiteSpace(dto.status))
                return AuthResult<NovvinSsoStatusResponseDto>.Fail(AuthFailureReason.ServerUnavailable, "Estado SSO incompleto.", raw.StatusCode);

            return AuthResult<NovvinSsoStatusResponseDto>.Success(dto, raw.StatusCode);
        }

        public async Task<AuthResult<NovvinGameTokenResponseDto>> ExchangeSsoCodeAsync(PendingPkceFlow flow, string code, CancellationToken ct = default)
        {
            if (flow == null || string.IsNullOrWhiteSpace(code))
                return AuthResult<NovvinGameTokenResponseDto>.Fail(AuthFailureReason.InvalidToken, "Código de autorización inválido.");

            string jsonBody =
                $"{{\"clientId\":\"{EscapeJson(ClientId)}\"," +
                $"\"redirectUri\":\"{EscapeJson(flow.RedirectUri)}\"," +
                $"\"code\":\"{EscapeJson(code)}\"," +
                $"\"codeVerifier\":\"{EscapeJson(flow.CodeVerifier)}\"}}";

            var raw = await SendJsonAsync(HttpMethod.Post, "/v1/auth/app-sso/token", jsonBody, null, ct);
            if (!raw.Ok) return AuthResult<NovvinGameTokenResponseDto>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode);

            var dto = JsonUtility.FromJson<NovvinGameTokenResponseDto>(raw.Data);
            if (dto == null || !dto.HasValidGameCredentials || dto.user == null || string.IsNullOrWhiteSpace(dto.user.CanonicalAccountId))
                return AuthResult<NovvinGameTokenResponseDto>.Fail(AuthFailureReason.InvalidToken, "Credenciales de juego inválidas o incompletas desde NOVVIN.", raw.StatusCode);

            if (!string.IsNullOrWhiteSpace(flow.Nonce) && !ConstantTimeEqual(dto.nonce, flow.Nonce))
                return AuthResult<NovvinGameTokenResponseDto>.Fail(AuthFailureReason.InvalidState, "La validación criptográfica de la sesión (nonce) no coincidió.", 401);

            return AuthResult<NovvinGameTokenResponseDto>.Success(dto, raw.StatusCode);
        }

        public async Task<AuthResult<NovvinGameTokenResponseDto>> RefreshGameSessionAsync(string refreshToken, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(refreshToken) || !refreshToken.StartsWith("cbr_", StringComparison.Ordinal))
                return AuthResult<NovvinGameTokenResponseDto>.Fail(AuthFailureReason.SessionExpired, "No hay un token de juego válido para renovar la sesión.", 401);

            string body = $"{{\"refreshToken\":\"{EscapeJson(refreshToken)}\"}}";
            var raw = await SendJsonAsync(HttpMethod.Post, "/v1/games/capy-battle/session/refresh", body, null, ct);
            if (!raw.Ok)
                return AuthResult<NovvinGameTokenResponseDto>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode);

            var dto = JsonUtility.FromJson<NovvinGameTokenResponseDto>(raw.Data);
            if (dto == null || !dto.HasValidGameCredentials)
                return AuthResult<NovvinGameTokenResponseDto>.Fail(AuthFailureReason.SessionExpired, "No se pudo renovar la sesión de juego con NOVVIN.", raw.StatusCode);

            return AuthResult<NovvinGameTokenResponseDto>.Success(dto, raw.StatusCode);
        }

        public async Task<AuthResult<bool>> LogoutGameSessionAsync(string refreshToken, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                return AuthResult<bool>.Success(true, 204);

            string body = $"{{\"refreshToken\":\"{EscapeJson(refreshToken)}\"}}";
            var raw = await SendJsonAsync(HttpMethod.Post, "/v1/games/capy-battle/session/logout", body, null, ct);
            return raw.Ok
                ? AuthResult<bool>.Success(true, raw.StatusCode)
                : AuthResult<bool>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode);
        }

        public async Task<AuthResult<NovvinProfileGetResponseDto>> FetchGameProfileAsync(string accessToken, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(accessToken) || !accessToken.StartsWith("cba_", StringComparison.Ordinal))
                return AuthResult<NovvinProfileGetResponseDto>.Fail(AuthFailureReason.InvalidToken, "Token de sesión de juego inválido.", 401);

            var raw = await SendJsonAsync(HttpMethod.Get, "/v1/games/capy-battle/profile", null, accessToken, ct);
            if (!raw.Ok)
                return AuthResult<NovvinProfileGetResponseDto>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode);

            var dto = JsonUtility.FromJson<NovvinProfileGetResponseDto>(raw.Data);
            if (dto == null)
                return AuthResult<NovvinProfileGetResponseDto>.Fail(AuthFailureReason.ServerUnavailable, "No se pudo leer el perfil remoto de CAPY-BATTLE.", raw.StatusCode);

            return AuthResult<NovvinProfileGetResponseDto>.Success(dto, raw.StatusCode);
        }

        public async Task<AuthResult<NovvinProfileLinkResponseDto>> LinkProfileAsync(
            string accessToken,
            string playerId,
            string displayName,
            string avatarSource,
            string selectedAvatarId,
            ProfileProgressSummary summary,
            string resolution = "",
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(accessToken) || !accessToken.StartsWith("cba_", StringComparison.Ordinal))
                return AuthResult<NovvinProfileLinkResponseDto>.Fail(AuthFailureReason.InvalidToken, "Sesión de juego requerida para vincular perfil.", 401);

            string snapJson = summary != null ? JsonUtility.ToJson(summary) : "{}";
            var sb = new StringBuilder();
            sb.Append("{\"playerId\":\"").Append(EscapeJson(playerId)).Append("\",");
            sb.Append("\"displayName\":\"").Append(EscapeJson(displayName)).Append("\",");
            sb.Append("\"avatarSource\":\"").Append(EscapeJson(avatarSource)).Append("\",");
            sb.Append("\"selectedAvatarId\":\"").Append(EscapeJson(selectedAvatarId)).Append("\",");
            if (!string.IsNullOrWhiteSpace(resolution))
                sb.Append("\"resolution\":\"").Append(EscapeJson(resolution)).Append("\",");
            sb.Append("\"snapshot\":").Append(snapJson).Append('}');

            var raw = await SendJsonAsync(HttpMethod.Post, "/v1/games/capy-battle/profile/link", sb.ToString(), accessToken, ct);
            if (raw.StatusCode == 409)
            {
                var conflictDto = JsonUtility.FromJson<NovvinProfileLinkResponseDto>(raw.Data ?? "{}");
                return AuthResult<NovvinProfileLinkResponseDto>.Fail(
                    AuthFailureReason.LinkConflict,
                    conflictDto?.message ?? "Esta cuenta NOVVIN ya tiene otro progreso de CAPY-BATTLE.",
                    409,
                    conflictDto);
            }
            if (raw.StatusCode == 404)
            {
                return AuthResult<NovvinProfileLinkResponseDto>.Fail(
                    AuthFailureReason.SsoEndpointNotDeployed,
                    "El servicio de vinculación de CAPY-BATTLE aún no está habilitado en el servidor.",
                    404);
            }
            if (!raw.Ok)
                return AuthResult<NovvinProfileLinkResponseDto>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode);

            var dto = JsonUtility.FromJson<NovvinProfileLinkResponseDto>(raw.Data);
            return AuthResult<NovvinProfileLinkResponseDto>.Success(dto, raw.StatusCode);
        }

        public async Task<AuthResult<NovvinProfileSyncResponseDto>> SyncProfileAsync(
            string accessToken,
            string playerId,
            string displayName,
            string avatarSource,
            string selectedAvatarId,
            ProfileProgressSummary summary,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(accessToken) || !accessToken.StartsWith("cba_", StringComparison.Ordinal))
                return AuthResult<NovvinProfileSyncResponseDto>.Fail(AuthFailureReason.InvalidToken, "Sesión de juego inválida.", 401);

            string snapJson = summary != null ? JsonUtility.ToJson(summary) : "{}";
            var sb = new StringBuilder();
            sb.Append("{\"playerId\":\"").Append(EscapeJson(playerId)).Append("\",");
            sb.Append("\"displayName\":\"").Append(EscapeJson(displayName)).Append("\",");
            sb.Append("\"avatarSource\":\"").Append(EscapeJson(avatarSource)).Append("\",");
            sb.Append("\"selectedAvatarId\":\"").Append(EscapeJson(selectedAvatarId)).Append("\",");
            sb.Append("\"snapshot\":").Append(snapJson).Append('}');

            var raw = await SendJsonAsync(HttpMethod.Put, "/v1/games/capy-battle/profile/sync", sb.ToString(), accessToken, ct);
            if (!raw.Ok)
                return AuthResult<NovvinProfileSyncResponseDto>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode);

            var dto = JsonUtility.FromJson<NovvinProfileSyncResponseDto>(raw.Data);
            return AuthResult<NovvinProfileSyncResponseDto>.Success(dto, raw.StatusCode);
        }

        public async Task<AuthResult<NovvinPurchaseVerifyResponseDto>> VerifyGooglePlayPurchaseAsync(
            string accessToken,
            string playerId,
            string sku,
            string purchaseToken,
            string orderId = "",
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(accessToken) || !accessToken.StartsWith("cba_", StringComparison.Ordinal))
                return AuthResult<NovvinPurchaseVerifyResponseDto>.Fail(AuthFailureReason.InvalidToken, "Sesión de juego requerida para verificar compras.", 401);

            var sb = new StringBuilder();
            sb.Append("{\"playerId\":\"").Append(EscapeJson(playerId)).Append("\",");
            sb.Append("\"sku\":\"").Append(EscapeJson(sku)).Append("\",");
            sb.Append("\"purchaseToken\":\"").Append(EscapeJson(purchaseToken)).Append("\"");
            if (!string.IsNullOrWhiteSpace(orderId))
                sb.Append(",\"orderId\":\"").Append(EscapeJson(orderId)).Append("\"");
            sb.Append('}');

            var raw = await SendJsonAsync(HttpMethod.Post, "/v1/games/capy-battle/purchases/verify", sb.ToString(), accessToken, ct);
            if (!raw.Ok)
                return AuthResult<NovvinPurchaseVerifyResponseDto>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode);

            var dto = JsonUtility.FromJson<NovvinPurchaseVerifyResponseDto>(raw.Data);
            return AuthResult<NovvinPurchaseVerifyResponseDto>.Success(dto, raw.StatusCode);
        }

        public async Task<AuthResult<NovvinPurchasesListResponseDto>> FetchVerifiedPurchasesAsync(
            string accessToken,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(accessToken) || !accessToken.StartsWith("cba_", StringComparison.Ordinal))
                return AuthResult<NovvinPurchasesListResponseDto>.Fail(AuthFailureReason.InvalidToken, "Sesión de juego inválida.", 401);

            var raw = await SendJsonAsync(HttpMethod.Get, "/v1/games/capy-battle/purchases", null, accessToken, ct);
            if (!raw.Ok)
                return AuthResult<NovvinPurchasesListResponseDto>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode);

            var dto = JsonUtility.FromJson<NovvinPurchasesListResponseDto>(raw.Data);
            return AuthResult<NovvinPurchasesListResponseDto>.Success(dto, raw.StatusCode);
        }

        public async Task<AuthResult<NovvinTimeResponseDto>> FetchServerTimeAsync(CancellationToken ct = default)
        {
            var raw = await SendJsonAsync(HttpMethod.Get, "/v1/games/capy-battle/time", null, null, ct);
            if (!raw.Ok) return AuthResult<NovvinTimeResponseDto>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode);
            var dto = JsonUtility.FromJson<NovvinTimeResponseDto>(raw.Data);
            return AuthResult<NovvinTimeResponseDto>.Success(dto, raw.StatusCode);
        }

        public async Task<AuthResult<NovvinIntegrityChallengeResponseDto>> RequestIntegrityChallengeAsync(
            string accessToken, string playerId, string purpose = "session", CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(accessToken) || !accessToken.StartsWith("cba_", StringComparison.Ordinal))
                return AuthResult<NovvinIntegrityChallengeResponseDto>.Fail(AuthFailureReason.InvalidToken, "Sesión de juego requerida.", 401);
            string body = $"{{\"playerId\":\"{EscapeJson(playerId)}\",\"purpose\":\"{EscapeJson(purpose)}\"}}";
            var raw = await SendJsonAsync(HttpMethod.Post, "/v1/games/capy-battle/integrity/challenge", body, accessToken, ct);
            if (!raw.Ok) return AuthResult<NovvinIntegrityChallengeResponseDto>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode);
            var dto = JsonUtility.FromJson<NovvinIntegrityChallengeResponseDto>(raw.Data);
            return AuthResult<NovvinIntegrityChallengeResponseDto>.Success(dto, raw.StatusCode);
        }

        public async Task<AuthResult<NovvinIntegrityVerifyResponseDto>> VerifyIntegrityTokenAsync(
            string accessToken, string challengeId, string nonce, string integrityToken, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(accessToken) || !accessToken.StartsWith("cba_", StringComparison.Ordinal))
                return AuthResult<NovvinIntegrityVerifyResponseDto>.Fail(AuthFailureReason.InvalidToken, "Sesión de juego requerida.", 401);
            string body = $"{{\"challengeId\":\"{EscapeJson(challengeId)}\",\"nonce\":\"{EscapeJson(nonce)}\",\"integrityToken\":\"{EscapeJson(integrityToken)}\"}}";
            var raw = await SendJsonAsync(HttpMethod.Post, "/v1/games/capy-battle/integrity/verify", body, accessToken, ct);
            NovvinIntegrityVerifyResponseDto parsed = null;
            if (!string.IsNullOrWhiteSpace(raw.Data))
            {
                try { parsed = JsonUtility.FromJson<NovvinIntegrityVerifyResponseDto>(raw.Data); }
                catch { parsed = null; }
            }
            if (!raw.Ok) return AuthResult<NovvinIntegrityVerifyResponseDto>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode, parsed);
            return AuthResult<NovvinIntegrityVerifyResponseDto>.Success(parsed, raw.StatusCode);
        }

        public async Task<AuthResult<NovvinCloudSaveGetResponseDto>> FetchCloudSaveAsync(string accessToken, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(accessToken) || !accessToken.StartsWith("cba_", StringComparison.Ordinal))
                return AuthResult<NovvinCloudSaveGetResponseDto>.Fail(AuthFailureReason.InvalidToken, "Sesión de juego inválida.", 401);
            var raw = await SendJsonAsync(HttpMethod.Get, "/v1/games/capy-battle/cloud-save", null, accessToken, ct);
            if (!raw.Ok) return AuthResult<NovvinCloudSaveGetResponseDto>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode);
            var dto = JsonUtility.FromJson<NovvinCloudSaveGetResponseDto>(raw.Data);
            return AuthResult<NovvinCloudSaveGetResponseDto>.Success(dto, raw.StatusCode);
        }

        public async Task<AuthResult<NovvinCloudSaveSyncResponseDto>> SyncCloudSaveAsync(
            string accessToken, CloudSaveEnvelopeDto envelope, int expectedRevision, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(accessToken) || !accessToken.StartsWith("cba_", StringComparison.Ordinal))
                return AuthResult<NovvinCloudSaveSyncResponseDto>.Fail(AuthFailureReason.InvalidToken, "Sesión de juego inválida.", 401);
            if (envelope == null)
                return AuthResult<NovvinCloudSaveSyncResponseDto>.Fail(AuthFailureReason.UnknownError, "Sobre de guardado vacío.", 400);

            var sb = new StringBuilder(Math.Max(256, (envelope.signedSaveJson?.Length ?? 0) + 256));
            sb.Append("{\"schemaVersion\":\"").Append(EscapeJson(envelope.schemaVersion)).Append("\",");
            sb.Append("\"playerId\":\"").Append(EscapeJson(envelope.playerId)).Append("\",");
            sb.Append("\"expectedRevision\":").Append(expectedRevision).Append(',');
            sb.Append("\"highWaterUnixUtc\":").Append(envelope.highWaterUnixUtc).Append(',');
            sb.Append("\"hmacIntegrityTag\":\"").Append(EscapeJson(envelope.hmacIntegrityTag)).Append("\",");
            sb.Append("\"signedSaveJson\":\"").Append(EscapeJson(envelope.signedSaveJson)).Append("\"}");

            var raw = await SendJsonAsync(HttpMethod.Put, "/v1/games/capy-battle/cloud-save", sb.ToString(), accessToken, ct);
            NovvinCloudSaveSyncResponseDto parsed = null;
            if (!string.IsNullOrWhiteSpace(raw.Data))
            {
                try { parsed = JsonUtility.FromJson<NovvinCloudSaveSyncResponseDto>(raw.Data); }
                catch { parsed = null; }
            }
            if (raw.StatusCode == 409)
                return AuthResult<NovvinCloudSaveSyncResponseDto>.Fail(AuthFailureReason.LinkConflict, "Conflicto de revisión en Cloud Save.", 409, parsed);
            if (!raw.Ok)
                return AuthResult<NovvinCloudSaveSyncResponseDto>.Fail(raw.Reason, raw.UserMessage, raw.StatusCode, parsed);
            return AuthResult<NovvinCloudSaveSyncResponseDto>.Success(parsed, raw.StatusCode);
        }

        public HttpClient SharedHttpClient => _http;

        public async Task<AuthResult<byte[]>> DownloadAvatarBytesAsync(string avatarUrl, string accessToken = null, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(avatarUrl))
                return AuthResult<byte[]>.Fail(AuthFailureReason.InvalidToken, "La cuenta NOVVIN no tiene foto de perfil.");

            try
            {
                string resolved = avatarUrl.Trim();
                var baseUri = new Uri(await ResolveBaseUrlAsync(ct));
                if (resolved.StartsWith("/", StringComparison.Ordinal) && !resolved.StartsWith("//", StringComparison.Ordinal))
                    resolved = baseUri.GetLeftPart(UriPartial.Authority) + resolved;
                if (!Uri.TryCreate(resolved, UriKind.Absolute, out Uri uri) || !string.IsNullOrEmpty(uri.UserInfo) ||
                    (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)))
                    return AuthResult<byte[]>.Fail(AuthFailureReason.InvalidToken, "URL de foto de NOVVIN inválida.");
                bool sameOrigin = string.Equals(uri.GetLeftPart(UriPartial.Authority), baseUri.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase);
                bool googlePhoto = uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && string.IsNullOrEmpty(uri.Query) &&
                    string.IsNullOrEmpty(uri.Fragment) && uri.IdnHost.EndsWith(".googleusercontent.com", StringComparison.OrdinalIgnoreCase);
                if (!sameOrigin && !googlePhoto)
                    return AuthResult<byte[]>.Fail(AuthFailureReason.InvalidToken, "Origen de foto de NOVVIN no admitido.");
                using (var req = new HttpRequestMessage(HttpMethod.Get, uri))
                {
                    if (!string.IsNullOrWhiteSpace(accessToken) && sameOrigin && uri.AbsolutePath == "/v1/games/capy-battle/profile/avatar")
                    {
                        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                    }

                    using (var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct))
                    {
                        if (!resp.IsSuccessStatusCode)
                            return AuthResult<byte[]>.Fail(AuthFailureReason.ServerUnavailable, "No se pudo descargar la foto de NOVVIN.", (int)resp.StatusCode);

                        const int max = 2 * 1024 * 1024;
                        if (resp.Content == null || resp.Content.Headers.ContentLength > max)
                            return AuthResult<byte[]>.Fail(AuthFailureReason.ServerUnavailable, "Foto de NOVVIN vacía o demasiado grande.");
                        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(ct);
                        bounded.CancelAfter(TimeSpan.FromSeconds(8));
                        using var input = await resp.Content.ReadAsStreamAsync();
                        using var output = new MemoryStream();
                        byte[] buffer = new byte[16 * 1024];
                        int read;
                        while ((read = await input.ReadAsync(buffer, 0, buffer.Length, bounded.Token)) > 0)
                        {
                            if (output.Length + read > max) return AuthResult<byte[]>.Fail(AuthFailureReason.ServerUnavailable, "La foto supera el tamaño admitido.");
                            output.Write(buffer, 0, read);
                        }
                        byte[] bytes = output.ToArray();
                        if (!SupportedPortrait(bytes)) return AuthResult<byte[]>.Fail(AuthFailureReason.ServerUnavailable, "La foto aún no tiene una vista previa disponible.");
                        return AuthResult<byte[]>.Success(bytes, (int)resp.StatusCode);
                    }
                }
            }
            catch (TaskCanceledException)
            {
                return AuthResult<byte[]>.Fail(AuthFailureReason.ServerUnavailable, "Tiempo agotado al sincronizar la foto de NOVVIN.");
            }
            catch (HttpRequestException)
            {
                return AuthResult<byte[]>.Fail(AuthFailureReason.NoInternet, "Sin conexión para sincronizar la foto de NOVVIN.");
            }
            catch (IOException) { return AuthResult<byte[]>.Fail(AuthFailureReason.NoInternet, "La descarga de la foto se interrumpió."); }
        }

        internal static bool SupportedPortrait(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 24) return false;
            if (bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff)
            {
                int p = 2;
                while (p + 4 <= bytes.Length && bytes[p] == 0xff)
                {
                    while (p < bytes.Length && bytes[p] == 0xff) p++;
                    if (p + 3 > bytes.Length) return false;
                    byte marker = bytes[p++];
                    if (marker == 0xda || marker == 0xd9) return false;
                    int segment = bytes[p] << 8 | bytes[p + 1];
                    if (segment < 2 || p + segment > bytes.Length) return false;
                    if (marker >= 0xc0 && marker <= 0xcf && marker != 0xc4 && marker != 0xc8 && marker != 0xcc)
                    {
                        if (segment < 8) return false;
                        int h = bytes[p + 3] << 8 | bytes[p + 4];
                        int w = bytes[p + 5] << 8 | bytes[p + 6];
                        return w > 0 && h > 0 && (long)w * h <= 4194304;
                    }
                    p += segment;
                }
                return false;
            }
            if (bytes[0] != 137 || bytes[1] != 80 || bytes[2] != 78 || bytes[3] != 71 ||
                bytes[4] != 13 || bytes[5] != 10 || bytes[6] != 26 || bytes[7] != 10) return false;
            uint width = (uint)(bytes[16] << 24 | bytes[17] << 16 | bytes[18] << 8 | bytes[19]);
            uint height = (uint)(bytes[20] << 24 | bytes[21] << 16 | bytes[22] << 8 | bytes[23]);
            return width > 0 && height > 0 && (ulong)width * height <= 4194304;
        }

        private async Task<AuthResult<string>> SendJsonAsync(
            HttpMethod method, string path, string jsonBody, string bearerToken, CancellationToken ct)
        {
            try
            {
                string url = (await ResolveBaseUrlAsync(ct)) + (path.StartsWith("/") ? path : "/" + path);
                using (var req = new HttpRequestMessage(method, url))
                {
                    if (!string.IsNullOrWhiteSpace(bearerToken))
                        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
                    if (jsonBody != null)
                        req.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                    using (var resp = await _http.SendAsync(req, ct))
                    {
                        int status = (int)resp.StatusCode;
                        string text = resp.Content != null ? await resp.Content.ReadAsStringAsync() : "";
                        if (resp.IsSuccessStatusCode)
                            return AuthResult<string>.Success(text, status);

                        var errDto = SafeParseError(text);
                        var mapped = MapFailure(status, errDto?.error, errDto?.message);
                        return AuthResult<string>.Fail(mapped.Reason, mapped.Message, status, text);
                    }
                }
            }
            catch (TaskCanceledException)
            {
                return AuthResult<string>.Fail(
                    ct.IsCancellationRequested ? AuthFailureReason.Cancelled : AuthFailureReason.ServerUnavailable,
                    ct.IsCancellationRequested ? "Autorización cancelada por el usuario." : "El servidor de NOVVIN no respondió a tiempo.");
            }
            catch (HttpRequestException)
            {
                return AuthResult<string>.Fail(AuthFailureReason.NoInternet, "Sin conexión con NOVVIN. Comprueba tu Internet o continúa sin conexión.");
            }
            catch
            {
                return AuthResult<string>.Fail(AuthFailureReason.UnknownError, "Ocurrió un error al conectar con NOVVIN.");
            }
        }

        private async Task<string> ResolveBaseUrlAsync(CancellationToken ct)
        {
            if (_discovery != null) BaseUrl = await _discovery.ResolveAsync(_http, ct);
            return BaseUrl;
        }

        private static NovvinGameTokenResponseDto SafeParseError(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            try { return JsonUtility.FromJson<NovvinGameTokenResponseDto>(raw); }
            catch { return null; }
        }

        private static (AuthFailureReason Reason, string Message) MapFailure(int status, string code, string serverMsg)
        {
            string c = (code ?? "").Trim().ToUpperInvariant();
            switch (c)
            {
                case "GAME_REFRESH_INVALID":
                case "AUTH_CODE_EXPIRED":
                    return (AuthFailureReason.SessionExpired, "Tu sesión de NOVVIN expiró o fue cerrada. Inicia sesión de nuevo.");
                case "GAME_SESSION_REQUIRED":
                case "GAME_SESSION_INVALID":
                    return (AuthFailureReason.SessionRevoked, "La sesión de juego ya no es válida o fue revocada. Vuelve a iniciar sesión con NOVVIN.");
                case "GAME_SCOPE_REQUIRED":
                    return (AuthFailureReason.ScopeMissing, "Faltan permisos de CAPY-BATTLE en tu autorización de NOVVIN.");
                case "GAME_ACCOUNT_UNAVAILABLE":
                    return (AuthFailureReason.AccountUnavailable, "Esta cuenta NOVVIN no está disponible en este momento.");
                case "INVALID_AUTH_CODE":
                case "AUTH_CODE_ALREADY_USED":
                case "AUTH_CODE_NOT_APPROVED":
                case "SSO_CLIENT_OR_REDIRECT_MISMATCH":
                    return (AuthFailureReason.InvalidToken, "El código de autorización no es válido o ya fue utilizado.");
                case "PKCE_VERIFICATION_FAILED":
                    return (AuthFailureReason.PkceFailed, "Falló la validación PKCE de seguridad.");
                case "PROFILE_LINK_CONFLICT":
                    return (AuthFailureReason.LinkConflict, "Esta cuenta NOVVIN ya tiene un progreso de CAPY-BATTLE.");
                case "PLAYER_ID_OWNED_BY_ANOTHER_ACCOUNT":
                    return (AuthFailureReason.OwnedByAnotherAccount, "Este perfil local ya pertenece a otra cuenta NOVVIN.");
                case "PLAYER_ID_MISMATCH_OR_NOT_LINKED":
                    return (AuthFailureReason.NotLinked, "El perfil local no coincide con el vínculo de esta cuenta NOVVIN.");
                default:
                    if (status == 404)
                        return (AuthFailureReason.SsoEndpointNotDeployed, "El servicio SSO de CAPY-BATTLE aún no está habilitado en este servidor.");
                    if (status >= 500)
                        return (AuthFailureReason.ServerUnavailable, "El servidor de NOVVIN no está disponible temporalmente.");
                    if (status == 401)
                        return (AuthFailureReason.SessionExpired, "No se pudo validar tu sesión de juego con NOVVIN.");
                    return (AuthFailureReason.UnknownError, !string.IsNullOrWhiteSpace(serverMsg) ? serverMsg : "No se pudo completar la autenticación con NOVVIN.");
            }
        }

        private static Dictionary<string, string> ParseQueryString(string query)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(query)) return dict;
            string trimmed = query.TrimStart('?');
            foreach (string pair in trimmed.Split('&'))
            {
                if (string.IsNullOrEmpty(pair)) continue;
                int eq = pair.IndexOf('=');
                if (eq < 0) dict[Uri.UnescapeDataString(pair)] = "";
                else dict[Uri.UnescapeDataString(pair.Substring(0, eq))] = Uri.UnescapeDataString(pair.Substring(eq + 1));
            }
            return dict;
        }

        private static bool ConstantTimeEqual(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        private static string EscapeJson(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var sb = new StringBuilder(raw.Length + 8);
            foreach (char c in raw)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }
    }
}
