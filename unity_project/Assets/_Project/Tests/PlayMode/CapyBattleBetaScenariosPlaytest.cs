using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using CapyMergeDefense.Auth;
using CapyMergeDefense.Core;
using CapyMergeDefense.Data;
using CapyMergeDefense.Economy;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CapyMergeDefense.Tests.PlayMode
{
    /// <summary>
    /// End-to-end PlayMode verification for CAPY-BATTLE v2.0.0-beta.1 covering ALL 7 mandatory scenarios (A–G)
    /// against an isolated in-process HTTP server implementing the exact NOVVIN game-scoped SSO contract
    /// (PKCE S256, cba_/cbr_ rotation & revocation, 409 conflict resolution, read-only avatar PNG sync,
    /// Windows DPAPI SecureTokenStorage, and real GPU screenshot captures).
    /// </summary>
    public sealed class CapyBattleBetaScenariosPlaytest
    {
        private LocalNovvinSsoTestServer _server;
        private GameObject _root;
        private PortraitMatch _game;
        private SaveAndBackendSyncService _save;
        private EconomyAndOfflineManager _economy;
        private string _storageKey;
        private byte[] _sampleNovvinPng;

        [SetUp]
        public void SetUp()
        {
            _sampleNovvinPng = CreateSampleNovvinAvatarPng();
            _server = new LocalNovvinSsoTestServer(_sampleNovvinPng);
            _server.Start();
            _storageKey = "CAPY_BETA_QA_" + Guid.NewGuid().ToString("N");
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                Object.DestroyImmediate(_root);
                _root = null;
            }
            new SecureTokenStorage(_storageKey).Clear();
            LocalAccountLinkRegistry.Clear(_storageKey);
            PlayerPrefs.DeleteKey(_storageKey);
            PlayerPrefs.DeleteKey(_storageKey + "_backup");
            PlayerPrefs.Save();
            _server?.Dispose();
            _server = null;
        }

        private void SpawnGameInstance(
            string baseUrlOverride = null,
            Action<string> externalUrlOpener = null,
            Func<bool> isNovvinInstalled = null)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("CAPY_BATTLE_BETA_QA");
            _root.SetActive(false);
            _save = _root.AddComponent<SaveAndBackendSyncService>();
            _save.StorageKey = _storageKey;
            _game = _root.AddComponent<PortraitMatch>();
            _economy = _root.GetComponent<EconomyAndOfflineManager>();
            _root.SetActive(true);
            _game.ConfigureNovvinAuthEndpoint(
                baseUrlOverride ?? _server.BaseUrl,
                externalUrlOpener ?? (_ => { }),
                isNovvinInstalled ?? (() => false));
        }

        private void CompleteIntroToAccessOrLobby()
        {
            for (int i = 0; i < 36; i++) _game.AdvanceIntro(0.1f);
        }

        private IEnumerator WaitAuthTask(float timeoutSeconds = 5f)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                _game.PumpNovvinAuth();
                var task = _game.WaitForPendingNovvinTaskAsync();
                if (task.IsCompleted && !_game.IsNovvinAuthBusy)
                {
                    _game.PumpNovvinAuth();
                    yield break;
                }
                yield return null;
            }
            _game.PumpNovvinAuth();
        }

        // =========================================================================
        // SCENARIO A: Primer inicio — Corporate Splash (NOVVIN) -> Title -> Access
        // =========================================================================
        [UnityTest]
        public IEnumerator ScenarioA_FirstLaunchShowsNovvinSplashTitleAndAccessScreen()
        {
            SpawnGameInstance();
            var introGo = FindObj("Presentación del estudio");
            Assert.IsNotNull(introGo);
            Assert.IsTrue(introGo.activeInHierarchy, "Corporate NOVVIN splash must appear first.");
            Assert.IsNotNull(FindObj("Símbolo NOVVIN"));

            // Advance into CAPY-BATTLE title/loading stage
            for (int i = 0; i < 18; i++) _game.AdvanceIntro(0.1f);
            Assert.IsFalse(introGo.activeInHierarchy);
            var loadingGo = FindObj("Carga de Aguas de Junco");
            Assert.IsTrue(loadingGo != null && loadingGo.activeInHierarchy, "CAPY-BATTLE loading/title stage must appear.");

            // Finish intro into Access Screen
            for (int i = 0; i < 20; i++) _game.AdvanceIntro(0.1f);
            yield return null;

            Assert.IsTrue(SceneButton("Continuar como invitado").gameObject.activeInHierarchy);
            Assert.IsTrue(SceneButton("Iniciar sesión con NOVVIN").gameObject.activeInHierarchy);
            Assert.IsNotNull(FindObj("Icono oficial de NOVVIN"));
        }

        // =========================================================================
        // SCENARIO B: Modo Invitado — Creación, Progreso y Persistencia tras reinicio
        // =========================================================================
        [UnityTest]
        public IEnumerator ScenarioB_GuestModeCreatesPlayerIdSavesProgressAndPersistsOnRestart()
        {
            SpawnGameInstance();
            CompleteIntroToAccessOrLobby();
            Press("Continuar como invitado");
            yield return null;

            var afterGuest = _save.LoadLocal();
            Assert.IsTrue(CapyPlayerIdentity.IsPlayerId(afterGuest.playerId));
            Assert.IsTrue(afterGuest.guestEntered);
            Assert.AreEqual(17, afterGuest.formatVersion);
            string originalPlayerId = afterGuest.playerId;

            // Simulate playing & earning rewards as guest
            afterGuest.gold += 450;
            afterGuest.gems += 85;
            afterGuest.chapter = 3;
            afterGuest.journey.displayName = "Capibara Invitado";
            _save.SaveLocal(afterGuest);

            // Cold restart
            SpawnGameInstance();
            CompleteIntroToAccessOrLobby();
            yield return null;

            Assert.IsFalse(SceneButton("Continuar como invitado").gameObject.activeInHierarchy,
                "Returning guest must skip Access Screen directly to Lobby.");
            var reloaded = _save.LoadLocal();
            Assert.AreEqual(originalPlayerId, reloaded.playerId);
            Assert.AreEqual(afterGuest.gold, reloaded.gold);
            Assert.AreEqual(85, reloaded.gems);
            Assert.AreEqual(3, reloaded.chapter);
            Assert.AreEqual("Capibara Invitado", reloaded.journey.displayName);
        }

        // =========================================================================
        // SCENARIO C & D: Login Real PKCE con NOVVIN + Foto + Reinicio + Rotación
        // =========================================================================
        [UnityTest]
        public IEnumerator ScenarioCAndD_NovvinPkceLoginDownloadsPhotoAndRestoresRotatingSessionOnRestart()
        {
            string capturedBrowserUrl = "";
            SpawnGameInstance(
                externalUrlOpener: url =>
                {
                    capturedBrowserUrl = url;
                    // Simulate user approving consent on NOVVIN web page -> server redirects browser to loopback callback!
                    string reqId = ExtractQueryParam(url, "requestId");
                    string callbackUrl = _server.ApproveRequest(reqId, "usr_novvin_alpha", "Sofía Novvin", "/avatars/novvin_user.png");
                    Task.Run(async () =>
                    {
                        using (var http = new HttpClient()) await http.GetAsync(callbackUrl);
                    });
                },
                isNovvinInstalled: () => false);

            CompleteIntroToAccessOrLobby();
            Press("Iniciar sesión con NOVVIN");
            yield return WaitAuthTask(6f);

            // Verify Scenario C: web fallback used, PKCE exchanged, DPAPI vault populated, photo synced, Lobby entered!
            Assert.That(capturedBrowserUrl, Does.Contain("/app/capy-battle/authorize?requestId="));
            Assert.IsFalse(SceneButton("Continuar como invitado").gameObject.activeInHierarchy, "Must enter Lobby after NOVVIN SSO.");
            Assert.IsTrue(_game.HasNovvinAvatarTexture, "Authorized NOVVIN profile photo must be downloaded and loaded.");

            var saved = _save.LoadLocal();
            Assert.AreEqual(18, saved.formatVersion);
            Assert.IsTrue(saved.identity.IsNovvinLinked);
            Assert.AreEqual("usr_novvin_alpha", saved.identity.novvinAccountId);
            Assert.AreEqual("Sofía Novvin", saved.identity.novvinDisplayName);
            Assert.AreEqual("novvin", saved.identity.avatarSource);
            Assert.AreEqual("active", saved.identity.sessionState);

            var vaultTokensBefore = _game.TokenVault.Load();
            Assert.IsNotNull(vaultTokensBefore);
            Assert.That(vaultTokensBefore.accessToken, Does.StartWith("cba_"));
            Assert.That(vaultTokensBefore.refreshToken, Does.StartWith("cbr_"));
            string firstRefreshToken = vaultTokensBefore.refreshToken;
            string linkedPlayerId = saved.playerId;

            // --- SCENARIO D: Cold restart must skip Access Screen AND rotate cba_/cbr_ silently ---
            SpawnGameInstance();
            CompleteIntroToAccessOrLobby();
            yield return WaitAuthTask(5f);

            Assert.IsFalse(SceneButton("Continuar como invitado").gameObject.activeInHierarchy,
                "Returning NOVVIN session must skip Access Screen without re-asking credentials.");
            Assert.GreaterOrEqual(_server.RefreshCalls, 1, "Must validate & rotate game session via /session/refresh.");

            var vaultTokensAfter = _game.TokenVault.Load();
            Assert.IsNotNull(vaultTokensAfter);
            Assert.AreNotEqual(firstRefreshToken, vaultTokensAfter.refreshToken, "Refresh token MUST rotate on restore.");
            Assert.IsFalse(_server.IsRefreshTokenActive(firstRefreshToken), "Old refresh token must be invalidated after rotation.");
            Assert.IsTrue(_server.IsRefreshTokenActive(vaultTokensAfter.refreshToken));
            Assert.AreEqual(linkedPlayerId, _save.LoadLocal().playerId);
            Assert.IsTrue(_game.HasNovvinAvatarTexture, "NOVVIN photo must restore cleanly after restart.");
        }

        // =========================================================================
        // SCENARIO E: Invitado -> Vincular con NOVVIN + Conflicto 409 (keep_local, keep_cloud, cancel)
        // =========================================================================
        [UnityTest]
        public IEnumerator ScenarioE_GuestLinkingPreservesProgressAndResolves409ConflictsExplicitly()
        {
            // E1: Guest builds progress, then links to clean NOVVIN account -> zero data loss, same playerId
            SpawnGameInstance(externalUrlOpener: url =>
            {
                string reqId = ExtractQueryParam(url, "requestId");
                string callbackUrl = _server.ApproveRequest(reqId, "usr_clean_link", "Diego Novvin", "/avatars/novvin_user.png");
                Task.Run(async () => { using (var http = new HttpClient()) await http.GetAsync(callbackUrl); });
            });
            CompleteIntroToAccessOrLobby();
            Press("Continuar como invitado");
            yield return null;

            var guestBefore = _save.LoadLocal();
            guestBefore.gold = 777;
            guestBefore.gems = 150;
            guestBefore.chapter = 4;
            guestBefore.journey.adopted.Add("capi_pyro");
            _save.SaveLocal(guestBefore);
            _game.SendMessage("LoadProfile");
            string guestPlayerId = guestBefore.playerId;

            Press("Perfil");
            Press("Cuenta NOVVIN perfil");
            Press("Acción cuenta NOVVIN");
            yield return WaitAuthTask(6f);

            var linked = _save.LoadLocal();
            Assert.IsTrue(linked.identity.IsNovvinLinked);
            Assert.AreEqual(guestPlayerId, linked.playerId, "Guest playerId must be preserved when linking.");
            Assert.AreEqual(777L, linked.gold);
            Assert.AreEqual(150, linked.gems);
            Assert.AreEqual(4, linked.chapter);
            Assert.IsTrue(linked.journey.adopted.Contains("capi_pyro"));

            // E2: New Guest attempts to link with a NOVVIN account that ALREADY has another profile -> 409 Conflict UI!
            TearDown();
            SetUp();
            _server.PreseedProfile("usr_conflict", "cb_11112222333344445555666677778888", "Nube Veterana", chapter: 9, gold: 9500, gems: 320);

            SpawnGameInstance(externalUrlOpener: url =>
            {
                string reqId = ExtractQueryParam(url, "requestId");
                string callbackUrl = _server.ApproveRequest(reqId, "usr_conflict", "Nube Veterana", "/avatars/novvin_user.png");
                Task.Run(async () => { using (var http = new HttpClient()) await http.GetAsync(callbackUrl); });
            });
            CompleteIntroToAccessOrLobby();
            Press("Continuar como invitado");
            var localGuest = _save.LoadLocal();
            localGuest.gold = 333;
            localGuest.gems = 44;
            _save.SaveLocal(localGuest);
            _game.SendMessage("LoadProfile");
            string localGuestId = localGuest.playerId;

            Press("Perfil");
            Press("Cuenta NOVVIN perfil");
            Press("Acción cuenta NOVVIN");
            yield return WaitAuthTask(6f);

            // Conflict modal MUST be open (never silent overwrite!)
            Assert.IsTrue(SceneButton("Resolver conflicto conservar nube").gameObject.activeInHierarchy);
            Assert.IsTrue(SceneButton("Resolver conflicto conservar local").gameObject.activeInHierarchy);
            Assert.IsTrue(SceneButton("Cancelar conflicto de cuenta").gameObject.activeInHierarchy);
            Assert.IsFalse(_save.LoadLocal().identity.IsNovvinLinked, "Must NOT link before user resolves conflict.");

            // Test Cancel -> Guest untouched
            Press("Cancelar conflicto de cuenta");
            yield return WaitAuthTask(4f);
            Assert.IsFalse(_save.LoadLocal().identity.IsNovvinLinked);
            Assert.AreEqual(localGuestId, _save.LoadLocal().playerId);
            Assert.AreEqual(333L, _save.LoadLocal().gold);

            // Trigger again & resolve with KEEP_LOCAL -> keeps Guest playerId & gold, archives cloud!
            Press("Acción cuenta NOVVIN");
            yield return WaitAuthTask(6f);
            Assert.IsTrue(SceneButton("Resolver conflicto conservar local").gameObject.activeInHierarchy);
            Press("Resolver conflicto conservar local");
            yield return WaitAuthTask(6f);

            var keptLocal = _save.LoadLocal();
            Assert.IsTrue(keptLocal.identity.IsNovvinLinked);
            Assert.AreEqual(localGuestId, keptLocal.playerId);
            Assert.AreEqual(333L, keptLocal.gold);
            Assert.AreEqual(1, _server.ArchivedProfilesCount, "Archived cloud profile must be recorded for safety.");

            // Now test KEEP_CLOUD on a separate fresh guest!
            TearDown();
            SetUp();
            _server.PreseedProfile("usr_conflict_cloud", "cb_aaaa222233334444555566667777bbbb", "Héroe Nube", chapter: 7, gold: 4200, gems: 210);
            SpawnGameInstance(externalUrlOpener: url =>
            {
                string reqId = ExtractQueryParam(url, "requestId");
                string callbackUrl = _server.ApproveRequest(reqId, "usr_conflict_cloud", "Héroe Nube", "/avatars/novvin_user.png");
                Task.Run(async () => { using (var http = new HttpClient()) await http.GetAsync(callbackUrl); });
            });
            CompleteIntroToAccessOrLobby();
            Press("Continuar como invitado");
            Press("Perfil");
            Press("Cuenta NOVVIN perfil");
            Press("Acción cuenta NOVVIN");
            yield return WaitAuthTask(6f);

            Assert.IsTrue(SceneButton("Resolver conflicto conservar nube").gameObject.activeInHierarchy);
            Press("Resolver conflicto conservar nube");
            yield return WaitAuthTask(6f);

            var keptCloud = _save.LoadLocal();
            Assert.IsTrue(keptCloud.identity.IsNovvinLinked);
            Assert.AreEqual("cb_aaaa222233334444555566667777bbbb", keptCloud.playerId);
            Assert.AreEqual(7, keptCloud.chapter);
            Assert.AreEqual(4200L, keptCloud.gold);
            Assert.AreEqual(1, _server.ArchivedProfilesCount);
        }

        // =========================================================================
        // SCENARIO F: Todos los casos de fallo, seguridad, offline grace, revocación y logout
        // =========================================================================
        [UnityTest]
        public IEnumerator ScenarioF_HandlesAllFailureModesOfflineGraceRevocationAndLogout()
        {
            // F1: NOVVIN installed -> opens conectate://app-sso deep link; Cancelled via access_denied
            string openedUrl = "";
            SpawnGameInstance(
                externalUrlOpener: url =>
                {
                    openedUrl = url;
                    string cb = _game.ActivePkceFlow.RedirectUri + $"?error=access_denied&state={_game.ActivePkceFlow.State}";
                    Task.Run(async () => { using (var http = new HttpClient()) await http.GetAsync(cb); });
                },
                isNovvinInstalled: () => true);
            CompleteIntroToAccessOrLobby();
            Press("Iniciar sesión con NOVVIN");
            yield return WaitAuthTask(5f);
            Assert.That(openedUrl, Does.StartWith("conectate://app-sso?requestId="));
            Assert.AreEqual(AuthFailureReason.Cancelled, _game.LastAuthFailure);
            Assert.IsTrue(SceneButton("Continuar como invitado").gameObject.activeInHierarchy);

            // F2: Forged anti-CSRF state rejected!
            SpawnGameInstance(externalUrlOpener: _ =>
            {
                string cb = _game.ActivePkceFlow.RedirectUri + "?code=forged_code_1234567890123456&state=TAMPERED_STATE";
                Task.Run(async () => { using (var http = new HttpClient()) await http.GetAsync(cb); });
            });
            CompleteIntroToAccessOrLobby();
            Press("Iniciar sesión con NOVVIN");
            yield return WaitAuthTask(5f);
            Assert.AreEqual(AuthFailureReason.InvalidState, _game.LastAuthFailure);

            // F3: Server 503 Unavailable
            _server.Force503 = true;
            Press("Iniciar sesión con NOVVIN");
            yield return WaitAuthTask(5f);
            Assert.AreEqual(AuthFailureReason.ServerUnavailable, _game.LastAuthFailure);
            _server.Force503 = false;

            // F4: Server 404 (CAPY_BATTLE_SSO_ENABLED=0)
            _server.Force404SsoDisabled = true;
            Press("Iniciar sesión con NOVVIN");
            yield return WaitAuthTask(5f);
            Assert.AreEqual(AuthFailureReason.SsoEndpointNotDeployed, _game.LastAuthFailure);
            _server.Force404SsoDisabled = false;

            // F5: 403 PLAYER_ID_OWNED_BY_ANOTHER_ACCOUNT
            string hijackedId = _save.LoadLocal().playerId;
            _server.PreseedProfile("usr_owner_other", hijackedId, "Otro Dueño", 5, 1000, 50);
            SpawnGameInstance(externalUrlOpener: url =>
            {
                string reqId = ExtractQueryParam(url, "requestId");
                string cb = _server.ApproveRequest(reqId, "usr_intruder", "Intruso", "");
                Task.Run(async () => { using (var http = new HttpClient()) await http.GetAsync(cb); });
            });
            CompleteIntroToAccessOrLobby();
            Press("Iniciar sesión con NOVVIN");
            yield return WaitAuthTask(5f);
            Assert.AreEqual(AuthFailureReason.OwnedByAnotherAccount, _game.LastAuthFailure);
            Assert.IsFalse(_save.LoadLocal().identity.IsNovvinLinked);

            // F6: Sign in cleanly, then test Offline Grace -> Online Recovery -> Server Revocation -> Logout!
            TearDown();
            SetUp();
            SpawnGameInstance(externalUrlOpener: url =>
            {
                string reqId = ExtractQueryParam(url, "requestId");
                string cb = _server.ApproveRequest(reqId, "usr_resilient", "Resiliente", "/avatars/novvin_user.png");
                Task.Run(async () => { using (var http = new HttpClient()) await http.GetAsync(cb); });
            });
            CompleteIntroToAccessOrLobby();
            Press("Iniciar sesión con NOVVIN");
            yield return WaitAuthTask(5f);
            var p = _save.LoadLocal();
            p.gold = 888;
            _save.SaveLocal(p);

            // Restart with unreachable server (NoInternet) -> Offline Grace, preserves save & stays in Lobby!
            SpawnGameInstance(baseUrlOverride: "http://127.0.0.1:1");
            CompleteIntroToAccessOrLobby();
            yield return WaitAuthTask(5f);
            Assert.AreEqual("offline_grace", _save.LoadLocal().identity.sessionState);
            Assert.AreEqual(888L, _save.LoadLocal().gold);
            Assert.IsFalse(SceneButton("Continuar como invitado").gameObject.activeInHierarchy);

            // Reconnect to live server -> Recovers to active!
            _game.ConfigureNovvinAuthEndpoint(_server.BaseUrl);
            _game.RestoreNovvinSessionAsync();
            yield return WaitAuthTask(5f);
            Assert.AreEqual("active", _save.LoadLocal().identity.sessionState);

            // Test explicit Logout via UI confirmation -> revokes server token, wipes vault, preserves 888 gold!
            string activeRefreshBeforeLogout = _game.TokenVault.Load().refreshToken;
            Press("Ajustes");
            Press("Ver ajustes de cuenta");
            Press("Cerrar sesión NOVVIN");
            Assert.IsTrue(SceneButton("Confirmar cierre de sesión").gameObject.activeInHierarchy);
            Press("Confirmar cierre de sesión");
            yield return WaitAuthTask(5f);

            Assert.IsFalse(_server.IsRefreshTokenActive(activeRefreshBeforeLogout), "Logout must revoke refresh token on server.");
            Assert.IsNull(_game.TokenVault.Load(), "Logout must wipe encrypted token vault.");
            Assert.AreEqual(888L, _save.LoadLocal().gold, "Logout must NEVER delete local progress.");
            Assert.IsTrue(SceneButton("Continuar como invitado").gameObject.activeInHierarchy, "Logout must return to Access Screen.");

            // Test Server-Side Revocation on restart -> re-authenticate as same owner, revoke on server, restart -> clears vault, keeps 888 gold, prompts re-auth!
            SpawnGameInstance(externalUrlOpener: url =>
            {
                string reqId = ExtractQueryParam(url, "requestId");
                string cb = _server.ApproveRequest(reqId, "usr_resilient", "Resiliente", "/avatars/novvin_user.png");
                Task.Run(async () => { using (var http = new HttpClient()) await http.GetAsync(cb); });
            });
            CompleteIntroToAccessOrLobby();
            Press("Iniciar sesión con NOVVIN");
            yield return WaitAuthTask(5f);
            Assert.IsTrue(_save.LoadLocal().identity.IsNovvinLinked);
            _server.RevokeAllSessions();

            SpawnGameInstance();
            CompleteIntroToAccessOrLobby();
            yield return WaitAuthTask(5f);
            Assert.IsNull(_game.TokenVault.Load());
            Assert.AreEqual(888L, _save.LoadLocal().gold);
            Assert.IsTrue(SceneButton("Continuar como invitado").gameObject.activeInHierarchy);
        }

        // =========================================================================
        // SCENARIO G: Foto NOVVIN vs Avatares CAPY-BATTLE + Desbloqueo + Evolución + Persistencia
        // =========================================================================
        [UnityTest]
        public IEnumerator ScenarioG_NovvinPhotoAndUnlockableEvolvedAvatarsWorkIndependentlyAndPersist()
        {
            SpawnGameInstance(externalUrlOpener: url =>
            {
                string reqId = ExtractQueryParam(url, "requestId");
                string cb = _server.ApproveRequest(reqId, "usr_avatar_qa", "Artista Capi", "/avatars/novvin_user.png");
                Task.Run(async () => { using (var http = new HttpClient()) await http.GetAsync(cb); });
            });
            CompleteIntroToAccessOrLobby();
            Press("Iniciar sesión con NOVVIN");
            yield return WaitAuthTask(5f);

            // Starts displaying synced NOVVIN profile photo
            Assert.IsTrue(_game.HasNovvinAvatarTexture);
            Assert.AreEqual("novvin", _save.LoadLocal().identity.avatarSource);
            string originalNovvinPhotoUrl = _save.LoadLocal().identity.novvinAvatarUrl;

            Press("Perfil");
            Press("Abrir galería de avatares");

            // Locked pet cannot be equipped
            Press("Elegir avatar capi_pyro");
            Assert.IsFalse(SceneButton("Usar avatar de CAPY-BATTLE").interactable);

            // Switch from NOVVIN photo to CAPY-BATTLE archer avatar
            Press("Elegir avatar capi_archer");
            Press("Forma de avatar 2");
            Assert.IsFalse(SceneButton("Usar avatar de CAPY-BATTLE").interactable, "Stage 2 form must be locked before evolution.");
            Press("Forma de avatar 0");
            Press("Usar avatar de CAPY-BATTLE");

            var afterSwitch = _save.LoadLocal();
            Assert.AreEqual("game", afterSwitch.identity.avatarSource);
            Assert.AreEqual("capi_archer", afterSwitch.avatarUnitId);
            Assert.AreEqual(originalNovvinPhotoUrl, afterSwitch.identity.novvinAvatarUrl,
                "Changing CAPY-BATTLE avatar must NEVER erase or alter NOVVIN photo URL.");

            // Unlock capi_pyro AND evolve capi_archer to stage 2 -> higher avatar forms unlock!
            afterSwitch.journey.adopted.Add("capi_pyro");
            PlayerProgression.AddFragments(afterSwitch, "capi_archer", 5);
            PlayerProgression.Find(afterSwitch, "capi_archer").evolutionStage = 2;
            _save.SaveLocal(afterSwitch);
            _game.SendMessage("LoadProfile");

            Press("Elegir avatar capi_pyro");
            Assert.IsTrue(SceneButton("Usar avatar de CAPY-BATTLE").interactable, "Discovered pet avatar must unlock.");
            Press("Elegir avatar capi_archer");
            Press("Forma de avatar 2");
            Assert.IsTrue(SceneButton("Usar avatar de CAPY-BATTLE").interactable, "Evolved stage 2 avatar must unlock.");
            Press("Usar avatar de CAPY-BATTLE");
            Assert.AreEqual(2, _save.LoadLocal().avatarStage);

            // Cold restart -> evolved CAPY-BATTLE avatar persists AND NOVVIN photo remains intact to switch back!
            SpawnGameInstance();
            CompleteIntroToAccessOrLobby();
            yield return WaitAuthTask(5f);
            var afterRestart = _save.LoadLocal();
            Assert.AreEqual("game", afterRestart.identity.avatarSource);
            Assert.AreEqual("capi_archer", afterRestart.avatarUnitId);
            Assert.AreEqual(2, afterRestart.avatarStage);
            Assert.AreEqual(originalNovvinPhotoUrl, afterRestart.identity.novvinAvatarUrl);

            // Switch cleanly back to NOVVIN read-only photo!
            Press("Perfil");
            Press("Abrir galería de avatares");
            Press("Elegir avatar " + PortraitMatch.NovvinPhotoAvatarId);
            Assert.IsTrue(SceneButton("Usar avatar de CAPY-BATTLE").interactable);
            Press("Usar avatar de CAPY-BATTLE");
            Assert.AreEqual("novvin", _save.LoadLocal().identity.avatarSource);
        }

        [UnityTest]
        public IEnumerator NovvinPortraitAndNameRefreshInBothViewsAndClearAtLogout()
        {
            const string account = "usr_portrait_fixture";
            SpawnGameInstance(externalUrlOpener: url =>
            {
                var cb = _server.ApproveRequest(ExtractQueryParam(url, "requestId"), account, "Luna del río", "/avatars/novvin_user.png");
                Task.Run(async () => { using (var http = new HttpClient()) await http.GetAsync(cb); });
            });
            CompleteIntroToAccessOrLobby();
            Press("Iniciar sesión con NOVVIN");
            yield return WaitAuthTask(8f);
            yield return null;
            var homeName = FindObj("Nombre jugador inicio").GetComponent<Text>();
            var homePortrait = FindObj("Avatar activo inicio").GetComponentInChildren<RawImage>(true);
            Assert.That(homeName.text, Is.EqualTo("Luna del río"));
            Assert.That(homePortrait.texture?.name, Is.EqualTo("NOVVIN_Synced_Avatar"));
            Press("Perfil");
            yield return null;
            var profileName = FindObj("Estado de cuenta").GetComponent<Text>();
            var profilePortrait = FindObj("Avatar de CAPY-BATTLE").GetComponentInChildren<RawImage>(true);
            Assert.That(profileName.text, Does.Contain("Luna del río"));
            Assert.That(profilePortrait.texture, Is.SameAs(homePortrait.texture));

            _server.ChangePresentation(account, "Luna de otoño", "");
            _ = _game.RestoreNovvinSessionAsync();
            yield return WaitAuthTask(8f);
            yield return null;
            Assert.That(homeName.text, Is.EqualTo("Luna de otoño"));
            Assert.That(profileName.text, Does.Contain("Luna de otoño"));
            Assert.That(_game.HasNovvinAvatarTexture, Is.False);
            Assert.That(profilePortrait.texture?.name, Is.Not.EqualTo("NOVVIN_Synced_Avatar"));

            var logout = _game.ConfirmNovvinLogoutAsync();
            yield return WaitAuthTask(8f);
            Assert.That(_save.LoadLocal().identity.novvinDisplayName, Is.Empty);
            Assert.That(homeName.text, Does.Not.Contain("Luna"));
            Assert.That(profileName.text, Does.Not.Contain("Luna"));
            yield return new WaitUntil(() => logout.IsCompleted);
        }

        // =========================================================================
        // BILLING + SKINS + WEAPONS QA: Real Play Billing SKU grants (S/ 3 -> S/ 30),
        // deduplication, 1st-purchase 2x bonus, Skin & Weapon gem purchases + combat perks
        // =========================================================================
        [UnityTest]
        public IEnumerator BillingRechargeGrantsGemsAndUnlocksSkinsAndWeaponsWithRealCombatBonuses()
        {
            SpawnGameInstance();
            CompleteIntroToAccessOrLobby();
            Press("Continuar como invitado");
            yield return null;

            var billing = _root.GetComponent<GooglePlayBillingService>();
            Assert.IsNotNull(billing);
            int initialGems = _economy.gems;

            // A guest can browse live prices and link a game account before Google Play opens.
            Press("Gemas disponible");
            billing.OnPlayBillingState("READY");
            billing.OnPlayBillingProductsJson("{\"items\":[{\"sku\":\"gems_handful_099\",\"price\":\"S/ 3.00\"}]}");
            Press("Recarga gems_handful_099");
            Assert.IsTrue(SceneButton("Confirmar acción del refugio").gameObject.activeInHierarchy);
            Assert.That(_root.GetComponentsInChildren<Text>(true).Single(t => t.name == "Coste y efecto").text,
                Does.Contain("Vincula tu cuenta"));
            Assert.IsTrue(SceneButton("Confirmar acción del refugio").interactable);
            Press("Cancelar acción del refugio");
            Press("Política y reembolsos Google Play");
            Assert.That(_root.GetComponentsInChildren<Text>(true).Single(t => t.name == "Coste y efecto").text,
                Does.Contain("Política de reembolsos"));
            Press("Cancelar acción del refugio");
            Press("Cerrar recarga");

            // Simulate verified Play Billing S/ 3.00 purchase (60 gems x2 first time = +120 gems)
            billing.SimulateVerifiedPurchaseForTest("gems_handful_099", "GPA.TEST-0001");
            Assert.AreEqual(initialGems + 120, _economy.gems);
            // Duplicate callback with same orderId/token MUST be ignored (no double credit!)
            billing.SimulateVerifiedPurchaseForTest("gems_handful_099", "GPA.TEST-0001");
            Assert.AreEqual(initialGems + 120, _economy.gems);
            // Second purchase grants base 60 gems (no 2x repeat)
            billing.SimulateVerifiedPurchaseForTest("gems_handful_099", "GPA.TEST-0002");
            Assert.AreEqual(initialGems + 180, _economy.gems);

            // Simulate verified Play Billing S/ 30.00 max pack (5500 x2 = +11000 gems)
            billing.SimulateVerifiedPurchaseForTest("gems_chest_5500", "GPA.TEST-0003");
            Assert.AreEqual(initialGems + 11180, _economy.gems);

            // Purchase a Sanctuary Skin with recharged gems (Guardia Real = 150 gems)
            Press("Mercado");
            Press("Abrir vestidor del mercado");
            Press("Comprar skin 1");
            Press("Confirmar acción del refugio");
            var afterSkin = _save.LoadLocal();
            Assert.AreNotEqual(0, afterSkin.unlockedSkinsMask & (1 << 1));
            Assert.AreEqual(1, afterSkin.equippedSkin);

            // Purchase & equip a Combat Weapon with recharged gems (Hoja del Sol Eterno = 550 gems, +18% dmg & +12% spd)
            float baseDmg = _game.MasteryGlobalDamageMultiplier();
            float baseSpd = _game.MasteryGlobalSpeedBonus();
            Press("Pestaña armas vestidor");
            Press("Acción arma 3");
            Press("Confirmar acción del refugio");
            Assert.IsTrue(LocalContentRules.OwnsWeapon(_save.LoadLocal().localContent, 3));
            Assert.AreEqual(3, _save.LoadLocal().localContent.equippedWeapon);
            Assert.Greater(_game.MasteryGlobalDamageMultiplier(), baseDmg + 0.15f);
            Assert.Greater(_game.MasteryGlobalSpeedBonus(), baseSpd + 0.10f);

            var settled = _save.LoadLocal();
            Assert.AreEqual(3, settled.deliveredPlayReceipts.Count);
            Assert.AreEqual(21, settled.formatVersion);
            SpawnGameInstance();
            CompleteIntroToAccessOrLobby();
            yield return null;
            billing = _root.GetComponent<GooglePlayBillingService>();
            billing.SimulateVerifiedPurchaseForTest("gems_handful_099", "GPA.TEST-0001");
            Assert.AreEqual(settled.gems, _economy.gems);
            Assert.AreEqual(3, _save.LoadLocal().deliveredPlayReceipts.Count);
        }

        // =========================================================================
        // SCENARIO I: Status-poll rejection recovery + Server-side Play Purchase Verification & Entitlement Sync
        // =========================================================================
        [UnityTest]
        public IEnumerator ScenarioI_StatusPollAutoCancelsOnRejectionAndPurchasesVerifyWithNovvinServer()
        {
            // 1. User rejects SSO in NOVVIN without redirecting back -> PollSsoRejectionOrExpiryAsync exits cleanly!
            SpawnGameInstance(externalUrlOpener: url =>
            {
                string reqId = ExtractQueryParam(url, "requestId");
                _server.RejectRequest(reqId);
            });
            _game.SsoStatusPollIntervalMs = 60;
            CompleteIntroToAccessOrLobby();
            Press("Iniciar sesión con NOVVIN");
            yield return WaitAuthTask(4f);
            Assert.IsFalse(_game.IsNovvinAuthBusy, "Polling must exit waiting cleanly after remote rejection.");
            Assert.AreEqual(AuthFailureReason.Cancelled, _game.LastAuthFailure);
            Assert.IsFalse(_save.LoadLocal().identity.IsNovvinLinked);

            // 2. Now sign in cleanly with NOVVIN and perform a Google Play purchase -> verified on NOVVIN server!
            SpawnGameInstance(externalUrlOpener: url =>
            {
                string reqId = ExtractQueryParam(url, "requestId");
                string cb = _server.ApproveRequest(reqId, "usr_buyer_novvin", "Comprador Novvin", "/avatars/novvin_user.png");
                Task.Run(async () => { using (var http = new HttpClient()) await http.GetAsync(cb); });
            });
            CompleteIntroToAccessOrLobby();
            Press("Iniciar sesión con NOVVIN");
            yield return WaitAuthTask(5f);
            Assert.IsTrue(_save.LoadLocal().identity.IsNovvinLinked);

            var billing = _root.GetComponent<GooglePlayBillingService>();
            int balanceBefore = _economy.gems;
            billing.OnPlayBillingPurchaseReceived("gems_handful_099|test_token_GPA.NOVVIN-0001|GPA.NOVVIN-0001|false");
            float deadline = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < deadline && !_game.WaitForPendingPurchaseSyncTaskAsync().IsCompleted)
            {
                _game.PumpNovvinAuth();
                yield return null;
            }
            _game.PumpNovvinAuth();
            Assert.AreEqual(1, _server.VerifiedPurchasesCount, "Linked purchase must be recorded on NOVVIN server.");
            Assert.AreEqual("granted", _game.LastPurchaseVerificationStatus);
            Assert.AreEqual(balanceBefore + 120, _save.LoadLocal().gems);

            // 3. Pre-record No-Ads Pass on server for this account and verify relaunch restores entitlements automatically!
            _server.PreseedEntitlement("usr_buyer_novvin", noAds: true, welcomePack: false, firstRechargeSku: "gems_bag_499");
            Assert.IsFalse(_save.LoadLocal().noAdsPassPurchased);
            SpawnGameInstance();
            CompleteIntroToAccessOrLobby();
            yield return WaitAuthTask(5f);
            var restored = _save.LoadLocal();
            Assert.IsTrue(restored.noAdsPassPurchased, "Session restore must sync server-verified No-Ads entitlement.");
            Assert.AreNotEqual(0, restored.localContent.firstRechargeMask & (1 << 2),
                "Session restore must sync server-verified first-recharge SKU mask.");
        }

        // =========================================================================
        // SCENARIO J: Bard/Alchemist combat attacks + Wide attack ranges + New Arcade Modes (Stealth Manor & Viking Raid)
        // =========================================================================
        [UnityTest]
        public IEnumerator ScenarioJ_BardAndAlchemistAttackWithWideRangeAndNewArcadeModesPlay()
        {
            SpawnGameInstance();
            CompleteIntroToAccessOrLobby();
            Press("Continuar como invitado");
            yield return null;

            // 1. Verify ALL 25 units have generous range >= 5.0 and Bard (capi_wind_totem) + Alchemist deal damage
            var catalogAsset = Resources.Load<TextAsset>("CapyData/units_catalog");
            var catalog = JsonUtility.FromJson<UnitCatalog>(catalogAsset.text).units;
            foreach (var u in catalog)
            {
                Assert.GreaterOrEqual(u.attack_range, 5.0f, $"Unit {u.unit_id} range must cover wide arena lanes.");
                Assert.Greater(u.base_damage, 0f, $"Unit {u.unit_id} must actively deal damage.");
            }

            // 2. Verify UnitCombatController fires real attacks for capi_wind_totem (Guitar Bard) AND capi_alchemist
            var bardGo = new GameObject("BardUnitTest");
            var bard = bardGo.AddComponent<CapyMergeDefense.Combat.UnitCombatController>();
            var bardStats = catalog.First(u => u.unit_id == "capi_wind_totem");
            bard.Configure(new CapyMergeDefense.Grid.GridUnitInstance { unitId = "capi_wind_totem", rank = 1, slotIndex = 0 }, bardStats);
            var enemyGo = new GameObject("TargetDummy");
            enemyGo.transform.position = new Vector3(4.5f, 0f, 0f);
            var enemy = enemyGo.AddComponent<CapyMergeDefense.Combat.EnemyEntity>();
            enemy.maxHp = enemy.currentHp = 200f;
            int bardShots = 0;
            bard.OnAttack += (_, __, ___) => bardShots++;
            bard.TickCombat(1.2f, new List<CapyMergeDefense.Combat.EnemyEntity> { enemy }, _ => { });
            Assert.AreEqual(1, bardShots, "Guitar Bard (capi_wind_totem) MUST attack enemies in range.");
            Assert.Less(enemy.currentHp, 200f, "Guitar Bard attack must reduce enemy HP.");

            var alchGo = new GameObject("AlchemistUnitTest");
            var alch = alchGo.AddComponent<CapyMergeDefense.Combat.UnitCombatController>();
            var alchStats = catalog.First(u => u.unit_id == "capi_alchemist");
            alch.Configure(new CapyMergeDefense.Grid.GridUnitInstance { unitId = "capi_alchemist", rank = 1, slotIndex = 1 }, alchStats);
            float manaGenerated = 0f;
            int alchShots = 0;
            alch.OnAttack += (_, __, ___) => alchShots++;
            alch.TickCombat(4.2f, new List<CapyMergeDefense.Combat.EnemyEntity> { enemy }, m => manaGenerated += m);
            Assert.Greater(manaGenerated, 0f, "Alchemist must still generate mana.");
            Assert.AreEqual(1, alchShots, "Alchemist must ALSO attack enemies.");
            Object.DestroyImmediate(bardGo);
            Object.DestroyImmediate(alchGo);
            Object.DestroyImmediate(enemyGo);

            // 3. Open Modos -> Huerto -> Sigilo en la Mansión & Incursión Vikinga and run ticks cleanly
            Press("Batallas");
            Press("Elegir juegos del huerto");
            Press("Jugar sigilo en la mansión");
            Assert.IsTrue(FindObj("Sigilo en la Mansión").activeInHierarchy);
            Press("Capa de sombra");
            for (int i = 0; i < 6; i++) _game.TickStealthManor(0.05f);
            Press("Cerrar sigilo");
            Assert.IsFalse(FindObj("Sigilo en la Mansión").activeInHierarchy);

            Press("Jugar incursión vikinga");
            Assert.IsTrue(FindObj("Incursión Vikinga").activeInHierarchy);
            Press("Grito de tormenta");
            for (int i = 0; i < 20; i++) _game.TickVikingRaid(0.05f);
            Press("Cerrar incursión vikinga");
            Assert.IsFalse(FindObj("Incursión Vikinga").activeInHierarchy);
        }

        // =========================================================================
        // VISUAL PROOF: Real GPU 1080x1920 Screenshots of ALL New CAPY-BATTLE Beta Screens
        // =========================================================================
        [UnityTest]
        public IEnumerator CaptureBetaIdentityAndAuthScreenshots()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "playtest", "visual-capy-battle-beta"));
            Directory.CreateDirectory(outDir);

            var camGo = new GameObject("BetaShotCam", typeof(Camera));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(18, 22, 36, 255);
            cam.orthographic = true;
            var rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            try
            {
                SpawnGameInstance(externalUrlOpener: url =>
                {
                    string reqId = ExtractQueryParam(url, "requestId");
                    string cb = _server.ApproveRequest(reqId, "usr_visual_qa", "Luna Novvin", "/avatars/novvin_user.png");
                    Task.Run(async () => { using (var http = new HttpClient()) await http.GetAsync(cb); });
                });

                var canvas = _root.GetComponentInChildren<Canvas>(true);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5f;
                yield return null;

                // 1. Corporate NOVVIN Splash
                for (int f = 0; f < 10; f++) { _game.AdvanceIntro(0.09f); yield return null; }
                Snap(cam, rt, outDir, "01_novvin_corporate_splash.png");

                // 2. CAPY-BATTLE Title/Loading Screen
                for (int f = 0; f < 12; f++) { _game.AdvanceIntro(0.10f); yield return null; }
                Snap(cam, rt, outDir, "02_capy_battle_title_loading.png");

                // 3. Access Screen (Guest + NOVVIN)
                for (int f = 0; f < 18; f++) { _game.AdvanceIntro(0.10f); yield return null; }
                yield return new WaitForSecondsRealtime(0.32f);
                Snap(cam, rt, outDir, "03_access_screen.png");

                // 4. Sign in with NOVVIN -> Lobby with NOVVIN Identity Pill & Synced Photo
                Press("Iniciar sesión con NOVVIN");
                yield return WaitAuthTask(6f);
                yield return null;
                Snap(cam, rt, outDir, "04_lobby_novvin_identity_pill.png");

                // 5. Profile Screen with NOVVIN photo, PlayerId & Cuenta NOVVIN button
                Press("Perfil");
                yield return null;
                Snap(cam, rt, outDir, "05_profile_novvin_synced_photo.png");

                // 6. Avatar Gallery showing NOVVIN photo separated from CAPY-BATTLE avatars
                Press("Abrir galería de avatares");
                yield return new WaitForSecondsRealtime(0.25f);
                Snap(cam, rt, outDir, "06_avatar_gallery_novvin_vs_capy.png");
                Press("Cerrar galería de avatares");

                // 7. Settings -> Cuenta tab (NOVVIN status + vault + Sync + Logout)
                Press("Cuenta NOVVIN perfil");
                yield return new WaitForSecondsRealtime(0.25f);
                Snap(cam, rt, outDir, "07_settings_account_novvin_tab.png");

                // 8. Logout Confirmation Modal
                Press("Cerrar sesión NOVVIN");
                yield return new WaitForSecondsRealtime(0.25f);
                Snap(cam, rt, outDir, "08_logout_confirmation_modal.png");
                Press("Confirmar cierre de sesión");
                yield return WaitAuthTask(5f);

                // 9. Conflict Resolution Modal (409 PROFILE_LINK_CONFLICT) using a fresh guest profile
                _storageKey = "CAPY_BETA_QA_CONFLICT_" + Guid.NewGuid().ToString("N");
                _server.PreseedProfile("usr_conflict_visual", "cb_99998888777766665555444433332222", "Veterano Novvin", 8, 6400, 290);
                SpawnGameInstance(externalUrlOpener: url =>
                {
                    string reqId = ExtractQueryParam(url, "requestId");
                    string cb = _server.ApproveRequest(reqId, "usr_conflict_visual", "Veterano Novvin", "/avatars/novvin_user.png");
                    Task.Run(async () => { using (var http = new HttpClient()) await http.GetAsync(cb); });
                });
                canvas = _root.GetComponentInChildren<Canvas>(true);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5f;
                CompleteIntroToAccessOrLobby();
                Press("Continuar como invitado");
                Press("Perfil");
                Press("Cuenta NOVVIN perfil");
                Press("Acción cuenta NOVVIN");
                yield return WaitAuthTask(6f);
                yield return new WaitForSecondsRealtime(0.25f);
                Snap(cam, rt, outDir, "09_link_conflict_modal.png");
            }
            finally
            {
                cam.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(camGo);
            }
        }

        private static void Snap(Camera cam, RenderTexture rt, string dir, string file)
        {
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private GameObject FindObj(string name) =>
            _root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name)?.gameObject;

        private Button SceneButton(string name) =>
            _root.GetComponentsInChildren<Button>(true).Single(b => b.name == name);

        private void Press(string name)
        {
            var btn = SceneButton(name);
            Assert.IsTrue(btn.gameObject.activeInHierarchy, $"Button '{name}' must be active.");
            btn.onClick.Invoke();
        }

        private static string ExtractQueryParam(string url, string key)
        {
            var uri = new Uri(url);
            string q = uri.Query.TrimStart('?');
            foreach (string part in q.Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq > 0 && string.Equals(Uri.UnescapeDataString(part.Substring(0, eq)), key, StringComparison.OrdinalIgnoreCase))
                    return Uri.UnescapeDataString(part.Substring(eq + 1));
            }
            return "";
        }

        private static byte[] CreateSampleNovvinAvatarPng()
        {
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 31.5f;
                    float dy = (y - 31.5f) / 31.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = d < 0.85f
                        ? Color.Lerp(new Color32(14, 165, 233, 255), new Color32(139, 92, 246, 255), (float)y / 63f)
                        : new Color32(15, 23, 42, 255);
                    if (d < 0.34f) c = new Color32(255, 244, 214, 255);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            return png;
        }

        // =========================================================================
        // Isolated In-Process HTTP Server Implementing the Exact capy-battle-sso.js
        // + capy-battle-game-sessions.js Contract (PKCE S256, cba_/cbr_, 409, PNG)
        // =========================================================================
        private sealed class LocalNovvinSsoTestServer : IDisposable
        {
            private sealed class PendingReq
            {
                public string RequestId, RedirectUri, CodeChallenge, State, Nonce;
                public string Code, UserId, DisplayName, AvatarUrl;
                public bool Approved, Rejected, Consumed;
            }

            private sealed class AccountEntitlements
            {
                public bool WelcomePack;
                public bool NoAds;
                public readonly HashSet<string> FirstRechargeSkus = new HashSet<string>(StringComparer.Ordinal);
                public readonly Dictionary<string, bool> TokenFirstRecharge = new Dictionary<string, bool>(StringComparer.Ordinal);
            }

            private sealed class GameSession
            {
                public string AccessToken, RefreshToken, UserId;
            }

            private sealed class LinkedProfile
            {
                public string NovvinUserId, PlayerId, DisplayName, AvatarSource, SelectedAvatarId;
                public ProfileProgressSummary Summary;
                public int Revision;
            }

            private readonly byte[] _avatarPng;
            private readonly object _lock = new object();
            private readonly Dictionary<string, PendingReq> _requests = new Dictionary<string, PendingReq>();
            private readonly Dictionary<string, GameSession> _sessionsByAccess = new Dictionary<string, GameSession>();
            private readonly Dictionary<string, GameSession> _sessionsByRefresh = new Dictionary<string, GameSession>();
            private readonly Dictionary<string, LinkedProfile> _profilesByUser = new Dictionary<string, LinkedProfile>();
            private readonly Dictionary<string, string> _ownerByPlayerId = new Dictionary<string, string>();
            private readonly Dictionary<string, AccountEntitlements> _entitlementsByUser = new Dictionary<string, AccountEntitlements>();
            private HttpListener _listener;
            private bool _disposed;

            public string BaseUrl { get; private set; }
            public bool Force503 { get; set; }
            public bool Force404SsoDisabled { get; set; }
            public int RefreshCalls { get; private set; }
            public int ArchivedProfilesCount { get; private set; }
            public int VerifiedPurchasesCount { get; private set; }

            public LocalNovvinSsoTestServer(byte[] avatarPng) => _avatarPng = avatarPng;

            public void Start()
            {
                var probe = new TcpListener(IPAddress.Loopback, 0);
                probe.Start();
                int port = ((IPEndPoint)probe.LocalEndpoint).Port;
                probe.Stop();

                BaseUrl = $"http://127.0.0.1:{port}";
                _listener = new HttpListener();
                _listener.Prefixes.Add(BaseUrl + "/");
                _listener.Start();
                Task.Run(AcceptLoop);
            }

            public void PreseedProfile(string novvinUserId, string playerId, string displayName, int chapter, long gold, int gems)
            {
                lock (_lock)
                {
                    _profilesByUser[novvinUserId] = new LinkedProfile
                    {
                        NovvinUserId = novvinUserId,
                        PlayerId = playerId,
                        DisplayName = displayName,
                        AvatarSource = "novvin",
                        SelectedAvatarId = "capi_archer",
                        Revision = 1,
                        Summary = new ProfileProgressSummary
                        {
                            playerId = playerId,
                            displayName = displayName,
                            guardianLevel = Mathf.Max(1, chapter),
                            chapter = chapter,
                            gold = gold,
                            gems = gems,
                            unlockedUnits = 3,
                            stars = chapter * 2
                        }
                    };
                    _ownerByPlayerId[playerId] = novvinUserId;
                }
            }

            public string ApproveRequest(string requestId, string userId, string displayName, string avatarUrl)
            {
                lock (_lock)
                {
                    var req = _requests[requestId];
                    req.Approved = true;
                    req.UserId = userId;
                    req.DisplayName = displayName;
                    req.AvatarUrl = avatarUrl;
                    req.Code = NovvinAuthClient.GenerateBase64UrlRandom(32);
                    string sep = req.RedirectUri.Contains("?") ? "&" : "?";
                    return $"{req.RedirectUri}{sep}code={Uri.EscapeDataString(req.Code)}&state={Uri.EscapeDataString(req.State)}";
                }
            }

            public void ChangePresentation(string userId, string displayName, string avatarUrl)
            {
                lock (_lock)
                {
                    var owner = _requests.Values.First(r => r.UserId == userId && r.Consumed);
                    owner.DisplayName = displayName;
                    owner.AvatarUrl = avatarUrl;
                }
            }

            public void RejectRequest(string requestId)
            {
                lock (_lock)
                {
                    if (_requests.TryGetValue(requestId, out var req))
                        req.Rejected = true;
                }
            }

            public void PreseedEntitlement(string userId, bool noAds, bool welcomePack, string firstRechargeSku = "")
            {
                lock (_lock)
                {
                    if (!_entitlementsByUser.TryGetValue(userId, out var ent))
                    {
                        ent = new AccountEntitlements();
                        _entitlementsByUser[userId] = ent;
                    }
                    ent.NoAds |= noAds;
                    ent.WelcomePack |= welcomePack;
                    if (!string.IsNullOrWhiteSpace(firstRechargeSku))
                        ent.FirstRechargeSkus.Add(firstRechargeSku);
                }
            }

            public bool IsRefreshTokenActive(string refreshToken)
            {
                lock (_lock) return !string.IsNullOrEmpty(refreshToken) && _sessionsByRefresh.ContainsKey(refreshToken);
            }

            public void RevokeAllSessions()
            {
                lock (_lock)
                {
                    _sessionsByAccess.Clear();
                    _sessionsByRefresh.Clear();
                }
            }

            private async Task AcceptLoop()
            {
                while (!_disposed && _listener != null && _listener.IsListening)
                {
                    try
                    {
                        var ctx = await _listener.GetContextAsync().ConfigureAwait(false);
                        Handle(ctx);
                    }
                    catch { break; }
                }
            }

            private void Handle(HttpListenerContext ctx)
            {
                try
                {
                    string path = ctx.Request.Url.AbsolutePath;
                    string method = ctx.Request.HttpMethod;

                    if (Force503)
                    {
                        WriteJson(ctx.Response, 503, "{\"error\":\"SERVICE_UNAVAILABLE\"}");
                        return;
                    }
                    if (Force404SsoDisabled && path.StartsWith("/v1/auth/app-sso/", StringComparison.Ordinal))
                    {
                        WriteJson(ctx.Response, 404, "{\"error\":\"NOT_FOUND\"}");
                        return;
                    }

                    if (method == "GET" && path == "/avatars/novvin_user.png")
                    {
                        ctx.Response.StatusCode = 200;
                        ctx.Response.ContentType = "image/png";
                        ctx.Response.ContentLength64 = _avatarPng.Length;
                        ctx.Response.OutputStream.Write(_avatarPng, 0, _avatarPng.Length);
                        ctx.Response.OutputStream.Close();
                        return;
                    }

                    string body = "";
                    using (var reader = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                        body = reader.ReadToEnd();

                    if (method == "POST" && path == "/v1/auth/app-sso/authorize")
                    {
                        var dto = JsonUtility.FromJson<AuthorizeReq>(body);
                        string id = "sso_" + NovvinAuthClient.GenerateBase64UrlRandom(18);
                        lock (_lock)
                        {
                            _requests[id] = new PendingReq
                            {
                                RequestId = id,
                                RedirectUri = dto.redirectUri,
                                CodeChallenge = dto.codeChallenge,
                                State = dto.state,
                                Nonce = dto.nonce
                            };
                        }
                        string appLink = $"conectate://app-sso?requestId={Uri.EscapeDataString(id)}&client=capy-battle";
                        string webLink = $"{BaseUrl}/app/capy-battle/authorize?requestId={Uri.EscapeDataString(id)}&client=capy-battle";
                        WriteJson(ctx.Response, 200,
                            $"{{\"requestId\":\"{id}\",\"clientId\":\"capy-battle\",\"status\":\"pending\"," +
                            $"\"scopes\":[\"profile:read\",\"avatar:read\",\"game:capy_battle\"]," +
                            $"\"appDeepLink\":\"{appLink}\",\"webAuthorizeUrl\":\"{webLink}\"}}");
                        return;
                    }

                    if (method == "GET" && path.StartsWith("/v1/auth/app-sso/status/", StringComparison.Ordinal))
                    {
                        string reqId = Uri.UnescapeDataString(path.Substring("/v1/auth/app-sso/status/".Length));
                        lock (_lock)
                        {
                            if (!_requests.TryGetValue(reqId, out var req))
                            {
                                WriteJson(ctx.Response, 404, "{\"error\":\"SSO_REQUEST_NOT_FOUND\"}");
                                return;
                            }
                            string st = req.Consumed ? "consumed" : req.Rejected ? "rejected" : req.Approved ? "approved" : "pending";
                            WriteJson(ctx.Response, 200,
                                $"{{\"requestId\":\"{req.RequestId}\",\"clientId\":\"capy-battle\",\"status\":\"{st}\",\"state\":\"{req.State}\"}}");
                        }
                        return;
                    }

                    if (method == "POST" && path == "/v1/auth/app-sso/token")
                    {
                        var dto = JsonUtility.FromJson<TokenReq>(body);
                        lock (_lock)
                        {
                            var req = _requests.Values.FirstOrDefault(r => r.Code == dto.code);
                            if (req == null || !req.Approved)
                            {
                                WriteJson(ctx.Response, 401, "{\"error\":\"INVALID_AUTH_CODE\"}");
                                return;
                            }
                            if (req.Consumed)
                            {
                                WriteJson(ctx.Response, 409, "{\"error\":\"AUTH_CODE_ALREADY_USED\"}");
                                return;
                            }
                            string expected = NovvinAuthClient.ComputePkceChallengeS256(dto.codeVerifier);
                            if (expected != req.CodeChallenge)
                            {
                                WriteJson(ctx.Response, 401, "{\"error\":\"PKCE_VERIFICATION_FAILED\"}");
                                return;
                            }
                            req.Consumed = true;
                            var sess = IssueSession(req.UserId);
                            WriteJson(ctx.Response, 200,
                                $"{{\"accessToken\":\"{sess.AccessToken}\",\"refreshToken\":\"{sess.RefreshToken}\"," +
                                $"\"tokenType\":\"Bearer\",\"expiresIn\":900,\"nonce\":\"{req.Nonce}\"," +
                                $"\"scopes\":[\"profile:read\",\"avatar:read\",\"game:capy_battle\"]," +
                                $"\"user\":{{\"novvinAccountId\":\"{req.UserId}\",\"displayName\":\"{req.DisplayName}\",\"avatarUrl\":\"{req.AvatarUrl}\"}}}}");
                        }
                        return;
                    }

                    if (method == "POST" && path == "/v1/games/capy-battle/session/refresh")
                    {
                        var dto = JsonUtility.FromJson<RefreshReq>(body);
                        lock (_lock)
                        {
                            RefreshCalls++;
                            if (string.IsNullOrEmpty(dto.refreshToken) || !_sessionsByRefresh.TryGetValue(dto.refreshToken, out var old))
                            {
                                WriteJson(ctx.Response, 401, "{\"error\":\"GAME_REFRESH_INVALID\"}");
                                return;
                            }
                            _sessionsByRefresh.Remove(old.RefreshToken);
                            _sessionsByAccess.Remove(old.AccessToken);
                            var next = IssueSession(old.UserId);
                            WriteJson(ctx.Response, 200,
                                $"{{\"accessToken\":\"{next.AccessToken}\",\"refreshToken\":\"{next.RefreshToken}\",\"tokenType\":\"Bearer\",\"expiresIn\":900}}");
                        }
                        return;
                    }

                    if (method == "POST" && path == "/v1/games/capy-battle/session/logout")
                    {
                        var dto = JsonUtility.FromJson<RefreshReq>(body);
                        lock (_lock)
                        {
                            if (!string.IsNullOrEmpty(dto.refreshToken) && _sessionsByRefresh.TryGetValue(dto.refreshToken, out var old))
                            {
                                _sessionsByRefresh.Remove(old.RefreshToken);
                                _sessionsByAccess.Remove(old.AccessToken);
                            }
                        }
                        ctx.Response.StatusCode = 204;
                        ctx.Response.Close();
                        return;
                    }

                    // Authenticated game routes (Bearer cba_...)
                    string authHeader = ctx.Request.Headers["Authorization"] ?? "";
                    string bearer = authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                        ? authHeader.Substring(7).Trim() : "";
                    GameSession activeSess;
                    lock (_lock) _sessionsByAccess.TryGetValue(bearer, out activeSess);
                    if (activeSess == null || !bearer.StartsWith("cba_", StringComparison.Ordinal))
                    {
                        WriteJson(ctx.Response, 401, "{\"error\":\"GAME_SESSION_INVALID\"}");
                        return;
                    }

                    if (method == "GET" && path == "/v1/games/capy-battle/profile")
                    {
                        lock (_lock)
                        {
                            var owner = _requests.Values.FirstOrDefault(r => r.UserId == activeSess.UserId && r.Consumed);
                            string user = owner == null ? "null" : JsonUtility.ToJson(new NovvinUserDto {
                                novvinAccountId = owner.UserId, displayName = owner.DisplayName, avatarUrl = owner.AvatarUrl });
                            if (!_profilesByUser.TryGetValue(activeSess.UserId, out var prof))
                            {
                                WriteJson(ctx.Response, 200, $"{{\"linked\":false,\"profile\":null,\"user\":{user}}}");
                                return;
                            }
                            WriteJson(ctx.Response, 200, $"{{\"linked\":true,\"profile\":{SerializeLinked(prof)},\"user\":{user}}}");
                        }
                        return;
                    }

                    if (method == "POST" && path == "/v1/games/capy-battle/profile/link")
                    {
                        var dto = JsonUtility.FromJson<LinkReq>(body);
                        lock (_lock)
                        {
                            if (_ownerByPlayerId.TryGetValue(dto.playerId, out string owner) && owner != activeSess.UserId)
                            {
                                WriteJson(ctx.Response, 403, "{\"error\":\"PLAYER_ID_OWNED_BY_ANOTHER_ACCOUNT\"}");
                                return;
                            }
                            if (!_profilesByUser.TryGetValue(activeSess.UserId, out var existing))
                            {
                                var created = new LinkedProfile
                                {
                                    NovvinUserId = activeSess.UserId,
                                    PlayerId = dto.playerId,
                                    DisplayName = dto.displayName,
                                    AvatarSource = dto.avatarSource,
                                    SelectedAvatarId = dto.selectedAvatarId,
                                    Summary = dto.snapshot ?? new ProfileProgressSummary { playerId = dto.playerId },
                                    Revision = 1
                                };
                                _profilesByUser[activeSess.UserId] = created;
                                _ownerByPlayerId[dto.playerId] = activeSess.UserId;
                                WriteJson(ctx.Response, 200, $"{{\"status\":\"linked\",\"profile\":{SerializeLinked(created)}}}");
                                return;
                            }
                            if (existing.PlayerId == dto.playerId)
                            {
                                WriteJson(ctx.Response, 200, $"{{\"status\":\"already_linked\",\"profile\":{SerializeLinked(existing)}}}");
                                return;
                            }
                            if (string.IsNullOrEmpty(dto.resolution))
                            {
                                string cloudJson = JsonUtility.ToJson(existing.Summary ?? new ProfileProgressSummary { playerId = existing.PlayerId });
                                string localJson = JsonUtility.ToJson(dto.snapshot ?? new ProfileProgressSummary { playerId = dto.playerId });
                                WriteJson(ctx.Response, 409,
                                    $"{{\"error\":\"PROFILE_LINK_CONFLICT\",\"message\":\"Esta cuenta NOVVIN ya tiene progreso de CAPY-BATTLE.\"," +
                                    $"\"cloudSummary\":{cloudJson},\"localSummary\":{localJson}}}");
                                return;
                            }
                            if (dto.resolution == "keep_cloud")
                            {
                                ArchivedProfilesCount++;
                                WriteJson(ctx.Response, 200, $"{{\"status\":\"resolved_keep_cloud\",\"profile\":{SerializeLinked(existing)}}}");
                                return;
                            }
                            if (dto.resolution == "keep_local")
                            {
                                ArchivedProfilesCount++;
                                _ownerByPlayerId.Remove(existing.PlayerId);
                                existing.PlayerId = dto.playerId;
                                existing.DisplayName = dto.displayName;
                                existing.Summary = dto.snapshot ?? existing.Summary;
                                existing.Revision++;
                                _ownerByPlayerId[dto.playerId] = activeSess.UserId;
                                WriteJson(ctx.Response, 200, $"{{\"status\":\"resolved_keep_local\",\"profile\":{SerializeLinked(existing)}}}");
                                return;
                            }
                        }
                    }

                    if (method == "PUT" && path == "/v1/games/capy-battle/profile/sync")
                    {
                        var dto = JsonUtility.FromJson<LinkReq>(body);
                        lock (_lock)
                        {
                            if (!_profilesByUser.TryGetValue(activeSess.UserId, out var existing) || existing.PlayerId != dto.playerId)
                            {
                                WriteJson(ctx.Response, 403, "{\"error\":\"PLAYER_ID_MISMATCH_OR_NOT_LINKED\"}");
                                return;
                            }
                            existing.Revision++;
                            WriteJson(ctx.Response, 200, $"{{\"ok\":true,\"revision\":{existing.Revision}}}");
                        }
                        return;
                    }

                    if (method == "POST" && path == "/v1/games/capy-battle/purchases/verify")
                    {
                        var dto = JsonUtility.FromJson<PurchaseVerifyReq>(body);
                        lock (_lock)
                        {
                            if (!_entitlementsByUser.TryGetValue(activeSess.UserId, out var ent))
                            {
                                ent = new AccountEntitlements();
                                _entitlementsByUser[activeSess.UserId] = ent;
                            }
                            bool duplicate = ent.TokenFirstRecharge.TryGetValue(dto.purchaseToken, out bool firstRecharge);
                            if (!duplicate)
                            {
                                VerifiedPurchasesCount++;
                                firstRecharge = dto.sku.StartsWith("gems_", StringComparison.Ordinal) && ent.FirstRechargeSkus.Add(dto.sku);
                                ent.TokenFirstRecharge.Add(dto.purchaseToken, firstRecharge);
                            }
                            bool noAds = dto.sku == "pass_noads_299";
                            if (noAds) ent.NoAds = true;
                            if (dto.sku == "pack_welcome_099") ent.WelcomePack = true;
                            string st = duplicate ? "already_granted" : "granted";
                            int gems = dto.sku == "gems_handful_099" ? (firstRecharge ? 120 : 60) : 0;
                            WriteJson(ctx.Response, 200,
                                $"{{\"status\":\"{st}\",\"sku\":\"{dto.sku}\",\"orderId\":\"{dto.orderId}\"," +
                                $"\"verifiedByServer\":true,\"grantedGems\":{gems}," +
                                $"\"noAdsUnlocked\":{(noAds ? "true" : "false")},\"isFirstRecharge\":{(firstRecharge ? "true" : "false")}}}");
                        }
                        return;
                    }

                    if (method == "GET" && path == "/v1/games/capy-battle/purchases")
                    {
                        lock (_lock)
                        {
                            _entitlementsByUser.TryGetValue(activeSess.UserId, out var ent);
                            bool welcome = ent != null && ent.WelcomePack;
                            bool noAds = ent != null && ent.NoAds;
                            string skusJson = ent != null && ent.FirstRechargeSkus.Count > 0
                                ? string.Join(",", ent.FirstRechargeSkus.Select(s => $"\"{s}\""))
                                : "";
                            WriteJson(ctx.Response, 200,
                                $"{{\"entitlements\":{{\"welcomePackPurchased\":{(welcome ? "true" : "false")}," +
                                $"\"noAdsPassPurchased\":{(noAds ? "true" : "false")}," +
                                $"\"claimedFirstRechargeSkus\":[{skusJson}]}}}}");
                        }
                        return;
                    }

                    WriteJson(ctx.Response, 404, "{\"error\":\"NOT_FOUND\"}");
                }
                catch
                {
                    try { ctx.Response.StatusCode = 500; ctx.Response.Close(); } catch { }
                }
            }

            private GameSession IssueSession(string userId)
            {
                var sess = new GameSession
                {
                    AccessToken = "cba_" + NovvinAuthClient.GenerateBase64UrlRandom(32),
                    RefreshToken = "cbr_" + NovvinAuthClient.GenerateBase64UrlRandom(32),
                    UserId = userId
                };
                _sessionsByAccess[sess.AccessToken] = sess;
                _sessionsByRefresh[sess.RefreshToken] = sess;
                return sess;
            }

            private static string SerializeLinked(LinkedProfile p) =>
                $"{{\"playerId\":\"{p.PlayerId}\",\"novvinAccountId\":\"{p.NovvinUserId}\"," +
                $"\"displayName\":\"{p.DisplayName}\",\"avatarSource\":\"{p.AvatarSource}\"," +
                $"\"selectedAvatarId\":\"{p.SelectedAvatarId}\",\"revision\":{p.Revision}," +
                $"\"summary\":{JsonUtility.ToJson(p.Summary ?? new ProfileProgressSummary { playerId = p.PlayerId })}}}";

            private static void WriteJson(HttpListenerResponse res, int status, string json)
            {
                byte[] buf = Encoding.UTF8.GetBytes(json);
                res.StatusCode = status;
                res.ContentType = "application/json; charset=utf-8";
                res.ContentLength64 = buf.Length;
                res.OutputStream.Write(buf, 0, buf.Length);
                res.OutputStream.Close();
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                try { _listener?.Stop(); } catch { }
                try { _listener?.Close(); } catch { }
            }

            [Serializable] private class AuthorizeReq { public string clientId, redirectUri, codeChallenge, state, nonce; }
            [Serializable] private class TokenReq { public string clientId, redirectUri, code, codeVerifier; }
            [Serializable] private class RefreshReq { public string refreshToken; }
            [Serializable] private class PurchaseVerifyReq { public string playerId, sku, purchaseToken, orderId; }
            [Serializable] private class LinkReq
            {
                public string playerId, displayName, avatarSource, selectedAvatarId, resolution;
                public ProfileProgressSummary snapshot;
            }
        }
    }
}
