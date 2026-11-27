using System;
using System.IO;
using System.Net.Http;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CapyMergeDefense.Auth;
using CapyMergeDefense.Data;
using NUnit.Framework;
using UnityEngine;

namespace CapyMergeDefense.Tests.EditMode
{
    public sealed class CapyBattleAuthAndIdentityTests
    {
        private sealed class PortraitResponse : HttpMessageHandler
        {
            public byte[] Bytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAABUlEQVR42mP4DwABAQEAWk1zAQAAAABJRU5ErkJggg==");
            public string LastBearer;
            public int Requests;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            {
                Requests++;
                LastBearer = request.Headers.Authorization?.Parameter;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) {Content = new ByteArrayContent(Bytes)});
            }
        }

        [Test]
        public async Task SocialPortraitAuthenticatesOnlyToItsPrivateEndpoint()
        {
            using var handler = new PortraitResponse();
            using var client = new NovvinAuthClient("http://127.0.0.1:33221", handler);
            const string route = "/v1/games/capy-battle/profile/avatar?v=fixture";
            Assert.That((await client.DownloadAvatarBytesAsync(route, "fixture-token")).Ok, Is.True);
            Assert.That(handler.LastBearer, Is.EqualTo("fixture-token"));
            Assert.That((await client.DownloadAvatarBytesAsync("https://lh3.googleusercontent.com/example", "fixture-token")).Ok, Is.True);
            Assert.That(handler.LastBearer, Is.Null);
            Assert.That((await client.DownloadAvatarBytesAsync("/avatars/legacy.png", "fixture-token")).Ok, Is.True);
            Assert.That(handler.LastBearer, Is.Null);
            Assert.That((await client.DownloadAvatarBytesAsync("http://127.0.0.1:33222" + route, "fixture-token")).Ok, Is.False);
            Assert.That((await client.DownloadAvatarBytesAsync("https://external.invalid" + route, "fixture-token")).Ok, Is.False);
            Assert.That(handler.Requests, Is.EqualTo(3));
            handler.Bytes = Encoding.ASCII.GetBytes("synthetic MP4, not a Unity still image");
            Assert.That((await client.DownloadAvatarBytesAsync(route, "fixture-token")).Ok, Is.False);
        }

        [Test]
        public void SocialNameAndPortraitSizesAreBoundedBeforeRendering()
        {
            Assert.That(new NovvinUserDto {displayName="  Río\n <Guardián> 🍊  "}.NameForDisplay, Is.EqualTo("Río Guardián 🍊"));
            Assert.That(new NovvinUserDto {displayName=new string('ñ', 100)}.NameForDisplay.Length, Is.EqualTo(40));
            using var portrait = new PortraitResponse();
            var bytes = portrait.Bytes;
            Assert.That(NovvinAuthClient.SupportedPortrait(bytes), Is.True);
            bytes[16] = 0x7f;
            Assert.That(NovvinAuthClient.SupportedPortrait(bytes), Is.False);
        }

        [Test]
        public void PkceS256MatchesRfc7636Vector()
        {
            // RFC 7636 Appendix B official test vector
            const string verifier = "dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";
            const string expectedChallenge = "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM";
            Assert.AreEqual(expectedChallenge, NovvinAuthClient.ComputePkceChallengeS256(verifier));
        }

        [Test]
        public void CallbackUriValidationEnforcesStateAndHandlesCancellation()
        {
            const string expectedState = "state_token_1234567890abcdef";

            Assert.IsTrue(NovvinAuthClient.TryParseCallbackUri(
                $"http://127.0.0.1:45123/capybattle/callback?code=auth_code_xyz&state={expectedState}",
                expectedState, out string code, out AuthFailureReason err));
            Assert.AreEqual("auth_code_xyz", code);
            Assert.AreEqual(AuthFailureReason.None, err);

            Assert.IsFalse(NovvinAuthClient.TryParseCallbackUri(
                "http://127.0.0.1:45123/capybattle/callback?code=auth_code_xyz&state=tampered_state",
                expectedState, out _, out err));
            Assert.AreEqual(AuthFailureReason.InvalidState, err);

            Assert.IsFalse(NovvinAuthClient.TryParseCallbackUri(
                $"capybattle://auth/callback?error=access_denied&state={expectedState}",
                expectedState, out _, out err));
            Assert.AreEqual(AuthFailureReason.Cancelled, err);

            Assert.IsFalse(NovvinAuthClient.TryParseCallbackUri(
                $"capybattle://auth/callback?state={expectedState}",
                expectedState, out _, out err));
            Assert.AreEqual(AuthFailureReason.InvalidToken, err);
        }

        [Test]
        public void SecureTokenStorageEncryptsWithOsVaultAndWipesCleanly()
        {
            string ns = "qa_dpapi_" + Guid.NewGuid().ToString("N");
            var vault = new SecureTokenStorage(ns);
            try
            {
                var input = new StoredAuthTokens
                {
                    accessToken = "cba_secret_access_token_12345678901234567890123",
                    refreshToken = "cbr_secret_refresh_token_1234567890123456789012",
                    novvinAccountId = "usr_novvin_qa_01",
                    accessTokenExpiresAtUnixUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 900
                };

                Assert.IsTrue(vault.Save(input));
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                Assert.AreEqual("WindowsDPAPI", vault.BackendName);
                Assert.IsTrue(vault.IsPersistedSecurely);
                string vaultPath = Path.Combine(Application.persistentDataPath, $"cb_vault_{ns}.bin");
                Assert.IsTrue(File.Exists(vaultPath));
                string rawText = Encoding.UTF8.GetString(File.ReadAllBytes(vaultPath));
                Assert.IsFalse(rawText.Contains("cba_secret_access_token"), "Access token must NEVER be stored in plaintext!");
                Assert.IsFalse(rawText.Contains("cbr_secret_refresh_token"), "Refresh token must NEVER be stored in plaintext!");
#endif
                // Reload using a brand new instance to verify true persistence
                var vaultReloaded = new SecureTokenStorage(ns);
                var loaded = vaultReloaded.Load();
                Assert.IsNotNull(loaded);
                Assert.AreEqual(input.accessToken, loaded.accessToken);
                Assert.AreEqual(input.refreshToken, loaded.refreshToken);
                Assert.AreEqual(input.novvinAccountId, loaded.novvinAccountId);

                vaultReloaded.Clear();
                Assert.IsNull(new SecureTokenStorage(ns).Load());
            }
            finally
            {
                vault.Clear();
            }
        }

        [Test]
        public void PlayerIdFormatAndAvatarCatalogEvolutionUnlocksWorkCorrectly()
        {
            string id = PlayerIdentityProfile.GeneratePlayerId();
            Assert.IsTrue(PlayerIdentityProfile.IsValidPlayerId(id));
            Assert.IsTrue(CapyPlayerIdentity.IsPlayerId(id));
            Assert.IsFalse(PlayerIdentityProfile.IsValidPlayerId("invalid_id"));

            var profile = new PlayerSavePayload { chapter = 1 };
            PlayerProgression.AddFragments(profile, "capi_archer", 5);
            var archer = PlayerProgression.Find(profile, "capi_archer");
            archer.evolutionStage = 2;

            var catalog = new[]
            {
                new UnitCatalogEntry { unit_id = "capi_archer", name = "Arquero Capi", rarity = "Common", unlock_chapter = 1 },
                new UnitCatalogEntry { unit_id = "capi_pyro", name = "Capi Piro", rarity = "Rare", unlock_chapter = 2 }
            };

            var avatars = AvatarCatalog.BuildForProfile(profile, catalog, u => u.unit_id == "capi_archer");
            Assert.IsTrue(AvatarCatalog.FindById(avatars, "mascot").IsUnlocked);
            Assert.IsTrue(AvatarCatalog.FindById(avatars, "capi_archer").IsUnlocked);
            Assert.IsTrue(AvatarCatalog.FindById(avatars, "capi_archer#e2").IsUnlocked);
            Assert.IsFalse(AvatarCatalog.FindById(avatars, "capi_archer#e3").IsUnlocked);
            Assert.IsFalse(AvatarCatalog.FindById(avatars, "capi_pyro").IsUnlocked);
        }

        [Test]
        public void LoopbackSsoListenerReceivesCallbackAndRespondsWithHtml()
        {
            using (var listener = new LoopbackSsoListener())
            {
                Assert.IsTrue(listener.Start());
                Assert.That(listener.RedirectUri, Does.StartWith("http://127.0.0.1:"));
                Assert.That(listener.RedirectUri, Does.EndWith("/capybattle/callback"));

                var waitTask = listener.WaitForCallbackAsync();
                using (var http = new HttpClient())
                {
                    string target = listener.RedirectUri + "?code=test_code_1234567890&state=state_abc1234567890";
                    var resp = http.GetAsync(target).GetAwaiter().GetResult();
                    Assert.AreEqual(200, (int)resp.StatusCode);
                    string html = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    Assert.That(html, Does.Contain("CAPY-BATTLE"));
                }

                string captured = waitTask.GetAwaiter().GetResult();
                Assert.That(captured, Does.Contain("code=test_code_1234567890"));
                Assert.That(captured, Does.Contain("state=state_abc1234567890"));
            }
        }
    }
}
