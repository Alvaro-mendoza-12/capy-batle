using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CapyMergeDefense.Auth;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        internal const string NovvinPhotoAvatarId = "__novvin_photo__";

        private readonly ConcurrentQueue<Action> _authMainThreadQueue = new ConcurrentQueue<Action>();
        private NovvinAuthClient _novvinClient;
        private SecureTokenStorage _tokenVault;
        private LoopbackSsoListener _loopbackListener;
        private PendingPkceFlow _pendingSsoFlow;
        private CancellationTokenSource _ssoCts;
        private TaskCompletionSource<string> _deepLinkTcs;
        private Task _activeNovvinTask;
        private Task _restoringNovvinSession;
        private int _identityGeneration;
        internal int SsoStatusPollIntervalMs { get; set; } = 2500;
        internal string LastPurchaseVerificationStatus { get; private set; } = "";

        private bool _novvinAuthBusy;
        private bool _pendingSsoIsLinking;
        private bool _novvinEndpointOverridden;
        private Action<string> _externalUrlOpener;
        private Func<bool> _isNovvinAppInstalledOverride;
        private Texture2D _novvinAvatarTexture;
        private string _novvinAvatarLoadedUrl = "";
        private string _novvinAvatarOwner = "";

        private NovvinGameTokenResponseDto _pendingConflictTokens;
        private NovvinProfileLinkResponseDto _pendingConflictPayload;
        private bool _pendingConflictFromLinking;

        // UI elements for Lobby Identity Pill, Settings Account Tab, Conflict Modal & Logout Confirmation
        private RawImage _lobbyAvatar;
        private Image _lobbyAvatarRim;
        private Text _lobbyPlayerName, _lobbyAccountBadge;
        private Button _accountSettingsTab;
        private RectTransform _accountSettings;
        private Text _accountSettingsTitle, _accountSettingsInfo, _accountActionNotice;
        private Button _accountPrimaryBtn, _accountSecondaryBtn;
        private Text _accountPrimaryLabel, _accountSecondaryLabel;
        private Text _profileAccountBtnLabel;

        private RectTransform _linkConflictPanel;
        private Text _conflictCloudSummary, _conflictLocalSummary, _conflictNotice;
        private RectTransform _logoutConfirmPanel;

        internal AuthFailureReason LastAuthFailure { get; private set; }
        internal string LastAuthStatusMessage { get; private set; } = "";
        internal string LastOpenedExternalUrl { get; private set; } = "";
        internal bool IsNovvinAuthBusy => _novvinAuthBusy;
        internal bool HasNovvinAvatarTexture => HasCurrentNovvinPhoto;
        internal SecureTokenStorage TokenVault => _tokenVault;
        internal PendingPkceFlow ActivePkceFlow => _pendingSsoFlow;

        private bool IsUsingNovvinPhoto =>
            _profile?.identity != null &&
            _profile.identity.IsNovvinLinked &&
            string.Equals(_profile.identity.avatarSource, "novvin", StringComparison.OrdinalIgnoreCase);

        private string NovvinDisplayName => !string.IsNullOrWhiteSpace(_profile?.identity?.novvinDisplayName)
            ? _profile.identity.novvinDisplayName : DisplayName;

        private bool SameIdentity(int generation, string owner) =>
            generation == _identityGeneration && _profile?.identity?.IsNovvinLinked == true &&
            string.Equals(_profile.identity.novvinAccountId, owner, StringComparison.Ordinal);

        internal void ConfigureNovvinAuthEndpoint(
            string baseUrl,
            Action<string> externalUrlOpener = null,
            Func<bool> isNovvinAppInstalledOverride = null)
        {
            _novvinClient?.Dispose();
            _novvinClient = new NovvinAuthClient(baseUrl);
            if (AnalyticsAndRetentionTracker.ActiveSink != null)
                AnalyticsAndRetentionTracker.ActiveSink.ConfiguredCollectorEndpoint = _novvinClient.BaseUrl + "/v1/games/capy-battle/analytics/events";
            _novvinEndpointOverridden = true;
            _externalUrlOpener = externalUrlOpener;
            _isNovvinAppInstalledOverride = isNovvinAppInstalledOverride;
        }

        internal Task WaitForPendingNovvinTaskAsync() => _activeNovvinTask ?? Task.CompletedTask;
        internal Task WaitForPendingPurchaseSyncTaskAsync() => _billing?.LastPurchaseTask ?? Task.CompletedTask;

        internal void PumpNovvinAuth()
        {
            while (_authMainThreadQueue.TryDequeue(out var action))
            {
                try { action?.Invoke(); }
                catch (Exception ex) { Debug.LogWarning($"[CAPY-BATTLE Auth] UI dispatch warning: {ex.Message}"); }
            }
        }

        internal void HandleNovvinCallbackUri(string callbackUri)
        {
            if (string.IsNullOrWhiteSpace(callbackUri)) return;
            _deepLinkTcs?.TrySetResult(callbackUri);
        }

        private void InitializeNovvinAuth()
        {
            _tokenVault = new SecureTokenStorage(_save != null ? _save.StorageKey : "capybattle_default");
            string envUrl = Environment.GetEnvironmentVariable("CAPY_NOVVIN_API_URL");
            if (!string.IsNullOrWhiteSpace(envUrl)) _novvinEndpointOverridden = true;
            _novvinClient = new NovvinAuthClient();
            _playIntegrity.ConfiguredCloudProjectNumber = 524338870666L;
            _playIntegrity.BackendAttestationEndpointReady = true;
            _cachedIntegrityReceiverGoName = gameObject != null ? gameObject.name : "";
            if (AnalyticsAndRetentionTracker.ActiveSink != null)
                AnalyticsAndRetentionTracker.ActiveSink.ConfiguredCollectorEndpoint = _novvinClient.BaseUrl + "/v1/games/capy-battle/analytics/events";
            Application.deepLinkActivated += OnApplicationDeepLinkActivated;

            CreateNovvinAuthModals();
            RefreshLobbyIdentityChip();
            RefreshAccountSettingsView();

            if (!string.IsNullOrWhiteSpace(Application.absoluteURL))
                OnApplicationDeepLinkActivated(Application.absoluteURL);

            if (!Application.isBatchMode)
                _ = SyncAuthoritativeServerClockOnBootAsync();
        }

        private async Task SyncAuthoritativeServerClockOnBootAsync()
        {
            try
            {
                if (_novvinClient == null) return;
                var timeRes = await _novvinClient.FetchServerTimeAsync(CancellationToken.None);
                if (timeRes.Ok && timeRes.Data != null && timeRes.Data.serverUnixUtc > 0)
                {
                    long serverUtc = timeRes.Data.serverUnixUtc;
                    EnqueueMainThread(() => _clockGuard.SyncServerUtc(serverUtc, Time.realtimeSinceStartup));
                }
            }
            catch { }
        }

        private void DisposeNovvinAuth()
        {
            ++_identityGeneration;
            Application.deepLinkActivated -= OnApplicationDeepLinkActivated;
            CancelPendingNovvinSso(silent: true);
            _novvinClient?.Dispose();
            _novvinClient = null;
            if (_novvinAvatarTexture != null)
            {
                Destroy(_novvinAvatarTexture);
                _novvinAvatarTexture = null;
            }
        }

        private string _lastConsumedAbsoluteUrl = "";

        private void OnApplicationDeepLinkActivated(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            if (url.StartsWith(NovvinAuthClient.AndroidCallbackUri, StringComparison.OrdinalIgnoreCase))
            {
                _lastConsumedAbsoluteUrl = url;
                _deepLinkTcs?.TrySetResult(url);
            }
        }

        private void CheckPendingAndroidDeepLink()
        {
            string abs = Application.absoluteURL;
            if (!string.IsNullOrWhiteSpace(abs) &&
                !string.Equals(abs, _lastConsumedAbsoluteUrl, StringComparison.Ordinal) &&
                abs.StartsWith(NovvinAuthClient.AndroidCallbackUri, StringComparison.OrdinalIgnoreCase))
            {
                OnApplicationDeepLinkActivated(abs);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) CheckPendingAndroidDeepLink();
        }

        private void EnqueueMainThread(Action action)
        {
            if (action != null) _authMainThreadQueue.Enqueue(action);
        }

        private void CreateLobbyIdentityChip()
        {
            var pill = HubCard("Identidad del jugador", _home, new Vector2(-8, 218), new Vector2(490, 96), HubCoal, NovvinAqua);
            var hit = pill.GetComponent<Image>();
            hit.raycastTarget = true;
            var btn = pill.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;
            pill.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(btn);
            btn.onClick.AddListener(() => { PlayCue(0); ShowHubPage(HubPage.Profile); });

            CreateStudioMedallion("Marco avatar inicio", pill, new Vector2(-190, 0), 78f, GoldStar,
                out _lobbyAvatarRim, out var lobbySlot, out _, showCrest: false);
            var lobbyAvatarArt = AddArt(Rect("Avatar activo inicio", lobbySlot, Vector2.zero, lobbySlot.sizeDelta),
                HeroPortrait(CapyPlayerIdentity.DefaultAvatar), Color.white);
            lobbyAvatarArt.preserveAspect = true;
            _lobbyAvatar = lobbyAvatarArt;

            _lobbyPlayerName = Label("Nombre jugador inicio", pill, "", new Vector2(48, 18), new Vector2(366, 40), 31, Cream, true);
            _lobbyPlayerName.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(_lobbyPlayerName, PlumInk, 2);

            _lobbyAccountBadge = Label("Insignia cuenta inicio", pill, "", new Vector2(48, -20), new Vector2(366, 34), 24, NovvinAqua, true);
            _lobbyAccountBadge.alignment = TextAnchor.MiddleLeft;
        }

        private void RefreshLobbyIdentityChip()
        {
            if (_lobbyPlayerName == null || _lobbyAccountBadge == null || _profile == null) return;
            _lobbyPlayerName.supportRichText = false;
            _lobbyPlayerName.text = _profile.identity?.IsNovvinLinked == true ? NovvinDisplayName : DisplayName;
            int lvl = JourneyRules.GuardianLevel(_profile.journey.experience);
            if (_profile.identity != null && _profile.identity.IsNovvinLinked)
            {
                string stateTag = string.Equals(_profile.identity.sessionState, "offline_grace", StringComparison.OrdinalIgnoreCase)
                    ? "NOVVIN · Sin conexión"
                    : "NOVVIN";
                _lobbyAccountBadge.text = $"{stateTag} · Nv. {lvl}";
                _lobbyAccountBadge.color = NovvinAqua;
                if (_lobbyAvatarRim != null) _lobbyAvatarRim.color = NovvinAqua;
            }
            else
            {
                _lobbyAccountBadge.text = $"Invitado · Nv. {lvl}";
                _lobbyAccountBadge.color = HubAmber;
                if (_lobbyAvatarRim != null)
                {
                    _lobbyAvatarRim.color = _catalog.TryGetValue(_profile.avatarUnitId ?? "", out var unitEntry)
                        ? RarityColor(unitEntry.rarity)
                        : GoldStar;
                }
            }
            if (_profileAccountBtnLabel != null)
                _profileAccountBtnLabel.text = _profile.identity?.IsNovvinLinked == true ? "Cuenta NOVVIN" : "Vincular NOVVIN";
        }

        private void CreateAccountSettingsCard(RectTransform settingsPanel)
        {
            _accountSettings = HubCard("Cuenta NOVVIN", settingsPanel, new Vector2(0, -15), new Vector2(883, 667), HubSlate, NovvinAqua);
            var mark = StoryImage("Brand/NovvinMark");
            if (mark != null)
                AddArt(Rect("Logo cuenta NOVVIN", _accountSettings, new Vector2(-325, 250), Vector2.one * 74), mark, Color.white);
            _accountSettingsTitle = Label("Estado cuenta título", _accountSettings, "Modo Invitado",
                new Vector2(34, 250), new Vector2(640, 68), 46, GoldStar, true);
            _accountSettingsTitle.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(_accountSettingsTitle, PlumInk, 2);

            _accountSettingsInfo = Label("Detalle cuenta NOVVIN", _accountSettings, "",
                new Vector2(0, 95), new Vector2(796, 196), 30, Cream);
            _accountSettingsInfo.alignment = TextAnchor.MiddleLeft;

            _accountActionNotice = Label("Aviso cuenta NOVVIN", _accountSettings, "",
                new Vector2(0, -42), new Vector2(796, 74), 27, NovvinAqua);

            _accountPrimaryBtn = MakeButton("Acción cuenta NOVVIN", _accountSettings, new Vector2(0, -142),
                new Vector2(748, 98), DeepTeal, OnAccountPrimaryAction, out _accountPrimaryLabel);
            _accountPrimaryLabel.resizeTextMaxSize = 36;

            _accountSecondaryBtn = MakeButton("Cerrar sesión NOVVIN", _accountSettings, new Vector2(0, -258),
                new Vector2(748, 92), Clay, OnAccountSecondaryAction, out _accountSecondaryLabel);
            _accountSecondaryLabel.resizeTextMaxSize = 34;

            _accountSettings.gameObject.SetActive(false);
        }

        private void OpenAccountSettingsFromProfile()
        {
            OpenSettings();
            SwitchSettingsTab(2);
            RefreshAccountSettingsView();
        }

        private void RefreshAccountSettingsView()
        {
            if (_accountSettings == null || _profile == null) return;
            var id = _profile.identity ?? new PlayerIdentityProfile();
            string shortId = string.IsNullOrEmpty(_profile.playerId)
                ? "—"
                : (_profile.playerId.Length > 15 ? _profile.playerId.Substring(0, 15) + "…" : _profile.playerId);

            if (id.IsNovvinLinked)
            {
                bool offline = string.Equals(id.sessionState, "offline_grace", StringComparison.OrdinalIgnoreCase);
                _accountSettingsTitle.text = offline ? "NOVVIN (Sin conexión)" : "Cuenta NOVVIN vinculada";
                string vaultInfo = _tokenVault != null ? _tokenVault.BackendName : "N/A";
                string avatarTag = IsUsingNovvinPhoto ? "Foto de NOVVIN (solo lectura)" : "Avatar de CAPY-BATTLE";
                _accountSettingsInfo.text =
                    $"Jugador: {DisplayName}\n" +
                    $"ID permanente: {shortId}\n" +
                    $"Cuenta NOVVIN: {id.novvinDisplayName}\n" +
                    $"Sesión: {(offline ? "Gracia offline (reintenta al reconectar)" : "Activa")} · Bóveda: {vaultInfo}\n" +
                    $"Avatar activo: {avatarTag}";
                _accountPrimaryLabel.text = _novvinAuthBusy ? "Sincronizando con NOVVIN..." : "Sincronizar foto y perfil NOVVIN";
                _accountPrimaryBtn.interactable = !_novvinAuthBusy;
                _accountSecondaryBtn.gameObject.SetActive(true);
                _accountSecondaryLabel.text = "Cerrar sesión de NOVVIN";
                _accountSecondaryBtn.interactable = !_novvinAuthBusy;
            }
            else
            {
                _accountSettingsTitle.text = "Modo Invitado";
                _accountSettingsInfo.text =
                    $"Jugador: {DisplayName}\n" +
                    $"ID permanente: {shortId}\n" +
                    "Estado: Guardado local en este dispositivo.\n" +
                    "Vincula tu cuenta NOVVIN en cualquier momento sin perder\ntus monedas, gemas, mascotas ni evoluciones.";
                _accountPrimaryLabel.text = _novvinAuthBusy ? "Esperando autorización en NOVVIN..." : "Vincular cuenta NOVVIN";
                _accountPrimaryBtn.interactable = !_novvinAuthBusy;
                _accountSecondaryBtn.gameObject.SetActive(_novvinAuthBusy);
                _accountSecondaryLabel.text = "Cancelar autorización";
                _accountSecondaryBtn.interactable = true;
            }
            _accountActionNotice.text = LastAuthStatusMessage ?? "";
        }

        private void OnAccountPrimaryAction()
        {
            if (_novvinAuthBusy) return;
            if (_profile?.identity?.IsNovvinLinked == true)
                _activeNovvinTask = SyncLinkedNovvinProfileAndAvatarAsync();
            else
                BeginNovvinSignIn(isLinkingFromGuest: true);
        }

        private void OnAccountSecondaryAction()
        {
            if (_novvinAuthBusy)
            {
                CancelPendingNovvinSso(silent: false);
                return;
            }
            if (_profile?.identity?.IsNovvinLinked == true)
                OpenLogoutConfirmation();
        }

        private void CreateNovvinAuthModals()
        {
            // 1. Account Link Conflict Resolution Modal (409 PROFILE_LINK_CONFLICT)
            _linkConflictPanel = HubPanel("Conflicto de progreso NOVVIN", out var conflict, 1220);
            AddHeaderRibbon(conflict, "Conflicto de cuentas", new Vector2(0, 518), new Vector2(820, 112), 52);
            Label("Explicación conflicto", conflict,
                "Esta cuenta NOVVIN ya tiene progreso de CAPY-BATTLE.\nElige qué progreso conservar. El otro se archivará por seguridad.",
                new Vector2(0, 386), new Vector2(880, 114), 31, Parchment);

            var cloudCard = HubCard("Tarjeta progreso nube", conflict, new Vector2(-225, 132), new Vector2(424, 344), HubSlate, NovvinAqua);
            Label("Título nube", cloudCard, "PROGRESO NOVVIN", new Vector2(0, 126), new Vector2(390, 52), 30, NovvinAqua, true);
            _conflictCloudSummary = Label("Resumen nube", cloudCard, "", new Vector2(0, -18), new Vector2(384, 240), 28, Cream);

            var localCard = HubCard("Tarjeta progreso invitado", conflict, new Vector2(225, 132), new Vector2(424, 344), HubSlate, HubAmber);
            Label("Título local", localCard, "PROGRESO INVITADO", new Vector2(0, 126), new Vector2(390, 52), 30, HubAmber, true);
            _conflictLocalSummary = Label("Resumen local", localCard, "", new Vector2(0, -18), new Vector2(384, 240), 28, Cream);

            _conflictNotice = Label("Aviso conflicto", conflict, "", new Vector2(0, -68), new Vector2(860, 48), 26, GoldStar);

            MakeButton("Resolver conflicto conservar nube", conflict, new Vector2(0, -162), new Vector2(820, 96),
                DeepTeal, () => ResolveLinkConflict("keep_cloud"), out var keepCloudLbl);
            keepCloudLbl.text = "Mantener progreso de NOVVIN";

            MakeButton("Resolver conflicto conservar local", conflict, new Vector2(0, -278), new Vector2(820, 96),
                Moss, () => ResolveLinkConflict("keep_local"), out var keepLocalLbl);
            keepLocalLbl.text = "Conservar progreso de Invitado";

            MakeButton("Cancelar conflicto de cuenta", conflict, new Vector2(0, -394), new Vector2(820, 88),
                Clay, CancelLinkConflict, out var cancelConflictLbl);
            cancelConflictLbl.text = "Cancelar";

            // 2. Non-destructive Logout Confirmation Modal
            _logoutConfirmPanel = HubPanel("Confirmar cierre de sesión", out var logout, 860);
            AddHeaderRibbon(logout, "Cerrar sesión", new Vector2(0, 336), new Vector2(760, 108), 52);
            Label("Aviso cierre sesión", logout,
                "¿Cerrar sesión de NOVVIN en CAPY-BATTLE?\n\nSe revocará tu sesión de juego en este dispositivo.\nTu progreso local y tu cuenta social de NOVVIN NO se eliminarán.",
                new Vector2(0, 80), new Vector2(820, 310), 34, Cream);

            MakeButton("Confirmar cierre de sesión", logout, new Vector2(0, -166), new Vector2(760, 96),
                Clay, () => { _activeNovvinTask = ConfirmNovvinLogoutAsync(); }, out var confirmLogoutLbl);
            confirmLogoutLbl.text = "Sí, cerrar sesión";

            MakeButton("Cancelar cierre de sesión", logout, new Vector2(0, -286), new Vector2(760, 88),
                DeepTeal, () => _logoutConfirmPanel.gameObject.SetActive(false), out var cancelLogoutLbl);
            cancelLogoutLbl.text = "Cancelar";
        }

        private void OpenLogoutConfirmation()
        {
            if (_logoutConfirmPanel == null) return;
            _logoutConfirmPanel.SetAsLastSibling();
            _logoutConfirmPanel.gameObject.SetActive(true);
        }

        internal void BeginNovvinSignIn(bool isLinkingFromGuest)
        {
            if (_novvinAuthBusy) return;

            // In headless batch tests without an explicit test server endpoint, avoid outbound public internet calls
            // so legacy synchronous tests remain deterministic while showing the honest status message.
            if (Application.isBatchMode && !_novvinEndpointOverridden)
            {
                SetAuthStatus(AuthFailureReason.SsoEndpointNotDeployed, NovvinPending);
                return;
            }

            ++_identityGeneration;
            _pendingSsoIsLinking = isLinkingFromGuest;
            _activeNovvinTask = RunNovvinPkceSignInFlowAsync(isLinkingFromGuest);
        }

        internal void CancelPendingNovvinSso(bool silent)
        {
            try { _ssoCts?.Cancel(); } catch { }
            try { _ssoCts?.Dispose(); } catch { }
            _ssoCts = null;
            _deepLinkTcs?.TrySetCanceled();
            _deepLinkTcs = null;
            _loopbackListener?.Dispose();
            _loopbackListener = null;
            _pendingSsoFlow = null;
            _novvinAuthBusy = false;

            if (!silent)
            {
                SetAuthStatus(AuthFailureReason.Cancelled, "Autorización con NOVVIN cancelada.");
            }
            UpdateAccessWaitUi();
            RefreshAccountSettingsView();
        }

        private async Task RunNovvinPkceSignInFlowAsync(bool isLinkingFromGuest)
        {
            _novvinAuthBusy = true;
            _ssoCts = new CancellationTokenSource();
            var ct = _ssoCts.Token;

            EnqueueMainThread(() =>
            {
                SetAuthStatus(AuthFailureReason.None, "Iniciando autorización segura con NOVVIN...");
                UpdateAccessWaitUi();
                RefreshAccountSettingsView();
            });

            string redirectUri;
            bool useLoopback = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            redirectUri = NovvinAuthClient.AndroidCallbackUri;
#else
            _loopbackListener = new LoopbackSsoListener();
            if (_loopbackListener.Start())
            {
                redirectUri = _loopbackListener.RedirectUri;
                useLoopback = true;
            }
            else
            {
                redirectUri = NovvinAuthClient.AndroidCallbackUri;
            }
#endif
            try
            {
                var authStart = await _novvinClient.BeginAppSsoAsync(redirectUri, ct);
                if (!authStart.Ok)
                {
                    EnqueueMainThread(() =>
                    {
                        _novvinAuthBusy = false;
                        SetAuthStatus(authStart.Reason, authStart.UserMessage);
                        UpdateAccessWaitUi();
                        RefreshAccountSettingsView();
                    });
                    return;
                }

                _pendingSsoFlow = authStart.Data;
                _deepLinkTcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                using (ct.Register(() => _deepLinkTcs.TrySetCanceled()))
                {
                    bool novvinInstalled = _isNovvinAppInstalledOverride != null
                        ? _isNovvinAppInstalledOverride()
                        : NovvinAuthClient.IsNovvinAppInstalled();
                    string urlToOpen = novvinInstalled && !string.IsNullOrWhiteSpace(_pendingSsoFlow.AppDeepLink)
                        ? _pendingSsoFlow.AppDeepLink
                        : _pendingSsoFlow.WebAuthorizeUrl;

                    EnqueueMainThread(() =>
                    {
                        LastOpenedExternalUrl = urlToOpen ?? "";
                        string channelText = novvinInstalled
                            ? "Autoriza CAPY-BATTLE en la app de NOVVIN..."
                            : "NOVVIN no está instalado; autoriza desde la web oficial en tu navegador...";
                        SetAuthStatus(AuthFailureReason.None, channelText);
                        UpdateAccessWaitUi();
                        RefreshAccountSettingsView();
                        if (!string.IsNullOrWhiteSpace(urlToOpen))
                        {
                            if (_externalUrlOpener != null) _externalUrlOpener(urlToOpen);
                            else Application.OpenURL(urlToOpen);
                        }
                    });

                    string callbackUrl = null;
                    var pollTask = PollSsoRejectionOrExpiryAsync(_pendingSsoFlow.RequestId, _pendingSsoFlow.State, ct);
                    if (useLoopback && _loopbackListener != null)
                    {
                        var loopbackTask = _loopbackListener.WaitForCallbackAsync(ct);
                        var finished = await Task.WhenAny(loopbackTask, _deepLinkTcs.Task, pollTask);
                        callbackUrl = finished == loopbackTask
                            ? await loopbackTask
                            : finished == _deepLinkTcs.Task
                                ? await _deepLinkTcs.Task
                                : await pollTask;
                    }
                    else
                    {
                        var finished = await Task.WhenAny(_deepLinkTcs.Task, pollTask);
                        callbackUrl = finished == _deepLinkTcs.Task ? await _deepLinkTcs.Task : await pollTask;
                    }

                    if (ct.IsCancellationRequested || string.IsNullOrWhiteSpace(callbackUrl))
                    {
                        EnqueueMainThread(() =>
                        {
                            _novvinAuthBusy = false;
                            SetAuthStatus(AuthFailureReason.Cancelled, "Autorización con NOVVIN cancelada.");
                            UpdateAccessWaitUi();
                            RefreshAccountSettingsView();
                        });
                        return;
                    }

                    if (!NovvinAuthClient.TryParseCallbackUri(callbackUrl, _pendingSsoFlow.State, out string authCode, out AuthFailureReason cbError))
                    {
                        string msg = cbError == AuthFailureReason.Cancelled
                            ? "Cancelaste la autorización en NOVVIN."
                            : cbError == AuthFailureReason.InvalidState
                                ? "La verificación de seguridad (state) no coincidió. Inténtalo de nuevo."
                                : "Respuesta de autorización de NOVVIN inválida.";
                        EnqueueMainThread(() =>
                        {
                            _novvinAuthBusy = false;
                            SetAuthStatus(cbError, msg);
                            UpdateAccessWaitUi();
                            RefreshAccountSettingsView();
                        });
                        return;
                    }

                    var tokenRes = await _novvinClient.ExchangeSsoCodeAsync(_pendingSsoFlow, authCode, ct);
                    if (!tokenRes.Ok)
                    {
                        EnqueueMainThread(() =>
                        {
                            _novvinAuthBusy = false;
                            SetAuthStatus(tokenRes.Reason, tokenRes.UserMessage);
                            UpdateAccessWaitUi();
                            RefreshAccountSettingsView();
                        });
                        return;
                    }

                    await CompleteNovvinLoginAndLinkAsync(tokenRes.Data, isLinkingFromGuest, ct);
                }
            }
            catch (TaskCanceledException)
            {
                EnqueueMainThread(() =>
                {
                    _novvinAuthBusy = false;
                    SetAuthStatus(AuthFailureReason.Cancelled, "Autorización con NOVVIN cancelada.");
                    UpdateAccessWaitUi();
                    RefreshAccountSettingsView();
                });
            }
            catch
            {
                EnqueueMainThread(() =>
                {
                    _novvinAuthBusy = false;
                    SetAuthStatus(AuthFailureReason.UnknownError, "No se pudo completar la conexión con NOVVIN.");
                    UpdateAccessWaitUi();
                    RefreshAccountSettingsView();
                });
            }
            finally
            {
                _loopbackListener?.Dispose();
                _loopbackListener = null;
                _pendingSsoFlow = null;
            }
        }

        private async Task<string> PollSsoRejectionOrExpiryAsync(string requestId, string expectedState, CancellationToken ct)
        {
            // Periodically check SSO request status so if the user cancels in NOVVIN Web/App
            // or lets the 5-minute window expire without redirecting back, Unity exits waiting cleanly.
            while (!ct.IsCancellationRequested)
            {
                try { await Task.Delay(Mathf.Clamp(SsoStatusPollIntervalMs, 40, 10000), ct); }
                catch (TaskCanceledException) { return null; }

                if (ct.IsCancellationRequested || _novvinClient == null) return null;
                var statusRes = await _novvinClient.GetSsoStatusAsync(requestId, ct);
                if (!statusRes.Ok || statusRes.Data == null) continue;
                string st = (statusRes.Data.status ?? "").Trim().ToLowerInvariant();
                if (st == "rejected")
                    return $"{NovvinAuthClient.AndroidCallbackUri}?error=access_denied&state={Uri.EscapeDataString(expectedState ?? "")}";
                if (st == "expired")
                    return $"{NovvinAuthClient.AndroidCallbackUri}?error=expired&state={Uri.EscapeDataString(expectedState ?? "")}";
            }
            return null;
        }

        private async Task CompleteNovvinLoginAndLinkAsync(NovvinGameTokenResponseDto tokenDto, bool isLinkingFromGuest, CancellationToken ct)
        {
            ProfileProgressSummary localSummary = null;
            string currentPlayerId = "";
            string currentDisplayName = "";
            string currentAvatarSource = "novvin";
            string currentSelectedAvatar = CapyPlayerIdentity.DefaultAvatar;

            var tcsRead = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            EnqueueMainThread(() =>
            {
                localSummary = BuildCurrentProgressSummary();
                currentPlayerId = _profile.playerId;
                currentDisplayName = string.IsNullOrWhiteSpace(_profile.journey.displayName)
                    ? tokenDto.user.BestDisplayName
                    : _profile.journey.displayName;
                currentAvatarSource = isLinkingFromGuest && _profile.avatarUnitId != CapyPlayerIdentity.DefaultAvatar
                    ? "game"
                    : (!string.IsNullOrWhiteSpace(tokenDto.user.avatarUrl) ? "novvin" : "game");
                currentSelectedAvatar = _profile.avatarUnitId;
                tcsRead.TrySetResult(true);
            });
            await tcsRead.Task;

            var linkRes = await _novvinClient.LinkProfileAsync(
                tokenDto.accessToken,
                currentPlayerId,
                currentDisplayName,
                currentAvatarSource,
                currentSelectedAvatar,
                localSummary,
                resolution: "",
                ct: ct);

            if (linkRes.Reason == AuthFailureReason.LinkConflict && linkRes.Data != null)
            {
                EnqueueMainThread(() =>
                {
                    _novvinAuthBusy = false;
                    _pendingConflictTokens = tokenDto;
                    _pendingConflictPayload = linkRes.Data;
                    _pendingConflictFromLinking = isLinkingFromGuest;
                    OpenLinkConflictModal(linkRes.Data);
                    UpdateAccessWaitUi();
                    RefreshAccountSettingsView();
                });
                return;
            }

            if (!linkRes.Ok)
            {
                // Clean up temporary token if link was forbidden/failed (e.g., 403 PLAYER_ID_OWNED_BY_ANOTHER_ACCOUNT)
                await _novvinClient.LogoutGameSessionAsync(tokenDto.refreshToken, CancellationToken.None);
                EnqueueMainThread(() =>
                {
                    _novvinAuthBusy = false;
                    SetAuthStatus(linkRes.Reason, linkRes.UserMessage);
                    UpdateAccessWaitUi();
                    RefreshAccountSettingsView();
                });
                return;
            }

            await FinalizeAuthenticatedNovvinSessionAsync(tokenDto, linkRes.Data?.profile, applyCloudOverwrite: false, ct: ct);
        }

        private void OpenLinkConflictModal(NovvinProfileLinkResponseDto conflict)
        {
            if (_linkConflictPanel == null || conflict == null) return;
            _conflictCloudSummary.text = FormatSummaryCard(conflict.cloudSummary);
            _conflictLocalSummary.text = FormatSummaryCard(conflict.localSummary);
            _conflictNotice.text = "Ningún progreso se perderá: el descartado se archiva automáticamente.";
            _linkConflictPanel.SetAsLastSibling();
            _linkConflictPanel.gameObject.SetActive(true);
            SetAuthStatus(AuthFailureReason.LinkConflict, "Conflicto detectado: elige qué progreso conservar.");
        }

        private static string FormatSummaryCard(ProfileProgressSummary s)
        {
            if (s == null) return "Sin datos";
            string name = string.IsNullOrWhiteSpace(s.displayName) ? "Guardián" : s.displayName;
            return $"{name}\n" +
                   $"Nivel guardián: {Mathf.Max(1, s.guardianLevel)}\n" +
                   $"Etapa: {Mathf.Max(1, s.chapter)}\n" +
                   $"Oro: {s.gold:N0} · Gemas: {s.gems:N0}\n" +
                   $"Mascotas: {s.unlockedUnits} · Estrellas: {s.stars}";
        }

        internal void ResolveLinkConflict(string resolution)
        {
            if (_pendingConflictTokens == null) return;
            _activeNovvinTask = ResolveLinkConflictAsync(resolution);
        }

        private async Task ResolveLinkConflictAsync(string resolution)
        {
            var tokenDto = _pendingConflictTokens;
            bool fromLinking = _pendingConflictFromLinking;
            if (tokenDto == null) return;

            _novvinAuthBusy = true;
            ProfileProgressSummary localSummary = null;
            string currentPlayerId = "";
            string currentDisplayName = "";
            string currentSelectedAvatar = CapyPlayerIdentity.DefaultAvatar;

            var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            EnqueueMainThread(() =>
            {
                localSummary = BuildCurrentProgressSummary();
                currentPlayerId = _profile.playerId;
                currentDisplayName = DisplayName;
                currentSelectedAvatar = _profile.avatarUnitId;
                _conflictNotice.text = "Aplicando tu elección de forma segura...";
                tcs.TrySetResult(true);
            });
            await tcs.Task;

            var res = await _novvinClient.LinkProfileAsync(
                tokenDto.accessToken,
                currentPlayerId,
                currentDisplayName,
                !string.IsNullOrWhiteSpace(tokenDto.user?.avatarUrl) ? "novvin" : "game",
                currentSelectedAvatar,
                localSummary,
                resolution: resolution,
                ct: CancellationToken.None);

            if (!res.Ok)
            {
                EnqueueMainThread(() =>
                {
                    _novvinAuthBusy = false;
                    _conflictNotice.text = res.UserMessage;
                    SetAuthStatus(res.Reason, res.UserMessage);
                });
                return;
            }

            bool applyCloud = string.Equals(resolution, "keep_cloud", StringComparison.OrdinalIgnoreCase);
            _pendingConflictTokens = null;
            _pendingConflictPayload = null;
            await FinalizeAuthenticatedNovvinSessionAsync(tokenDto, res.Data?.profile, applyCloudOverwrite: applyCloud, ct: CancellationToken.None);
        }

        internal void CancelLinkConflict()
        {
            var pending = _pendingConflictTokens;
            _pendingConflictTokens = null;
            _pendingConflictPayload = null;
            _linkConflictPanel?.gameObject.SetActive(false);
            SetAuthStatus(AuthFailureReason.Cancelled, "Vinculación cancelada. Tu progreso de invitado no cambió.");
            UpdateAccessWaitUi();
            RefreshAccountSettingsView();
            if (pending != null && !string.IsNullOrWhiteSpace(pending.refreshToken))
                _activeNovvinTask = _novvinClient.LogoutGameSessionAsync(pending.refreshToken, CancellationToken.None);
        }

        private async Task FinalizeAuthenticatedNovvinSessionAsync(
            NovvinGameTokenResponseDto tokenDto,
            LinkedGameProfileDto linkedProfile,
            bool applyCloudOverwrite,
            CancellationToken ct)
        {
            int generation = _identityGeneration;
            string account = tokenDto.user?.CanonicalAccountId;
            byte[] avatarBytes = null;
            string avatarUrl = tokenDto.user?.avatarUrl ?? "";
            if (!string.IsNullOrWhiteSpace(avatarUrl))
            {
                var imgRes = await _novvinClient.DownloadAvatarBytesAsync(avatarUrl, tokenDto.accessToken, ct);
                if (imgRes.Ok) avatarBytes = imgRes.Data;
            }

            var stored = new StoredAuthTokens
            {
                accessToken = tokenDto.accessToken,
                refreshToken = tokenDto.refreshToken,
                novvinAccountId = tokenDto.user?.CanonicalAccountId ?? "",
                accessTokenExpiresAtUnixUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + Math.Max(60, tokenDto.expiresIn)
            };
            if (ct.IsCancellationRequested || generation != _identityGeneration) return;
            _tokenVault?.Save(stored);

            var purchasesRes = await _novvinClient.FetchVerifiedPurchasesAsync(tokenDto.accessToken, ct);

            string attestedPlayerId = linkedProfile != null && CapyPlayerIdentity.IsPlayerId(linkedProfile.playerId)
                ? linkedProfile.playerId
                : (_profile?.playerId ?? "");
            if (!Application.isBatchMode && !string.IsNullOrWhiteSpace(attestedPlayerId))
                _ = AttestAndroidDeviceIntegrityAsync(tokenDto.accessToken, attestedPlayerId, "session");

            var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            EnqueueMainThread(() =>
            {
                if (ct.IsCancellationRequested || generation != _identityGeneration) { done.TrySetResult(false); return; }
                if (applyCloudOverwrite && linkedProfile != null)
                {
                    ApplyCloudLinkedProfile(linkedProfile);
                }

                _profile.identity ??= new PlayerIdentityProfile();
                if (linkedProfile != null && CapyPlayerIdentity.IsPlayerId(linkedProfile.playerId))
                    _profile.playerId = linkedProfile.playerId;

                _profile.guestEntered = true;
                _profile.identity.playerId = _profile.playerId;
                _profile.identity.accountMode = "novvin";
                _profile.identity.sessionState = "active";
                _profile.identity.authMethod = "novvin_pkce_sso";
                _profile.identity.novvinAccountId = tokenDto.user?.CanonicalAccountId ?? "";
                if (string.IsNullOrWhiteSpace(_profile.identity.linkedAtUtc))
                    _profile.identity.linkedAtUtc = DateTime.UtcNow.ToString("O");

                ApplySocialIdentity(account, tokenDto.user, avatarBytes, avatarUrl);

                if (linkedProfile != null && !string.IsNullOrWhiteSpace(linkedProfile.avatarSource))
                    _profile.identity.avatarSource = linkedProfile.avatarSource;
                else
                    _profile.identity.avatarSource = !string.IsNullOrWhiteSpace(avatarUrl) ? "novvin" : "game";

                _profile.identity.selectedAvatarId = _profile.avatarStage > 0
                    ? $"{_profile.avatarUnitId}#e{_profile.avatarStage}"
                    : _profile.avatarUnitId;

                if (purchasesRes.Ok && purchasesRes.Data?.entitlements != null)
                    ApplyServerPurchaseEntitlements(purchasesRes.Data.entitlements);

                SaveProfile();
                CacheCurrentAccountInRegistry();
                _billing?.RestorePurchases();

                _novvinAuthBusy = false;
                _linkConflictPanel?.gameObject.SetActive(false);
                SetAuthStatus(AuthFailureReason.None, $"Sesión activa con NOVVIN ({_profile.identity.novvinDisplayName}).");
                UpdateAccessWaitUi();

                if (_guestAccess != null && _guestAccess.gameObject.activeSelf)
                {
                    _guestAccess.gameObject.SetActive(false);
                    EnterRefugeFromIntro();
                }

                RefreshHud();
                RefreshLobbyIdentityChip();
                RefreshJourneyProfile();
                RefreshAccountSettingsView();
                if (_avatarGallery != null && _avatarGallery.gameObject.activeSelf)
                    OpenAvatarGallery();
                done.TrySetResult(true);
            });
            await done.Task;
        }

        private void ApplyCloudLinkedProfile(LinkedGameProfileDto cloud)
        {
            if (cloud == null) return;
            // If we have an archived full signed save for this exact NOVVIN account on device, restore it faithfully first
            var localRecord = LocalAccountLinkRegistry.FindByNovvinAccount(_save.StorageKey, cloud.novvinAccountId);
            if (localRecord != null && !string.IsNullOrWhiteSpace(localRecord.saveJson))
            {
                var imported = _save.ImportSignedJson(localRecord.saveJson);
                if (imported != null && imported.playerId == cloud.playerId)
                {
                    _profile = imported;
                    _economy.currentChapter = Mathf.Max(1, _profile.chapter);
                    _economy.permanentGold = _profile.gold;
                    _economy.gems = _profile.gems;
                    _gacha.pullsWithoutLegendary = _profile.pityCounter;
                    _offlineClaimable = _profile.pendingOfflineGold;
                    return;
                }
            }

            if (CapyPlayerIdentity.IsPlayerId(cloud.playerId))
                _profile.playerId = cloud.playerId;
            if (!string.IsNullOrWhiteSpace(cloud.displayName))
                _profile.journey.displayName = JourneyRules.CleanName(cloud.displayName);
            if (cloud.summary != null)
            {
                _economy.currentChapter = Mathf.Max(1, cloud.summary.chapter);
                _economy.permanentGold = Math.Max(0L, cloud.summary.gold);
                _economy.gems = Math.Max(0, cloud.summary.gems);
                _profile.chapter = _economy.currentChapter;
                _profile.gold = _economy.permanentGold;
                _profile.gems = _economy.gems;
            }
        }

        internal Task RestoreNovvinSessionAsync()
        {
            if (_profile?.identity?.IsNovvinLinked != true) return Task.CompletedTask;
            if (Application.isBatchMode && !_novvinEndpointOverridden) return Task.CompletedTask;
            if (_novvinAuthBusy) return _activeNovvinTask ?? Task.CompletedTask;
            if (_restoringNovvinSession != null && !_restoringNovvinSession.IsCompleted) return _restoringNovvinSession;
            _restoringNovvinSession = RunRestoreNovvinSessionAsync();
            _activeNovvinTask = _restoringNovvinSession;
            return _activeNovvinTask;
        }

        private async Task RunRestoreNovvinSessionAsync()
        {
            int generation = _identityGeneration;
            string account = _profile.identity.novvinAccountId;
            var stored = _tokenVault?.Load();
            if (stored == null || stored.novvinAccountId != account || string.IsNullOrWhiteSpace(stored.refreshToken))
            {
                EnqueueMainThread(() => { if (SameIdentity(generation, account)) HandleInvalidatedSession(
                    AuthFailureReason.SessionExpired,
                    "Tu sesión de NOVVIN requiere autorización de nuevo. Tu progreso local sigue a salvo."); });
                return;
            }

            var refreshRes = await _novvinClient.RefreshGameSessionAsync(stored.refreshToken, CancellationToken.None);
            if (!SameIdentity(generation, account)) return;
            if (!refreshRes.Ok)
            {
                if (refreshRes.Reason == AuthFailureReason.NoInternet || refreshRes.Reason == AuthFailureReason.ServerUnavailable)
                {
                    EnqueueMainThread(() =>
                    {
                        if (!SameIdentity(generation, account)) return;
                        if (_profile?.identity != null && _profile.identity.IsNovvinLinked)
                        {
                            _profile.identity.sessionState = "offline_grace";
                            SaveProfile();
                        }
                        SetAuthStatus(refreshRes.Reason, "Sin conexión con NOVVIN. Jugando en modo sin conexión con tu progreso local.");
                        RefreshLobbyIdentityChip();
                        RefreshAccountSettingsView();
                    });
                    return;
                }

                EnqueueMainThread(() => { if (SameIdentity(generation, account)) HandleInvalidatedSession(refreshRes.Reason, refreshRes.UserMessage); });
                return;
            }

            // Persist rotated cba_ & cbr_ credentials immediately!
            var rotated = new StoredAuthTokens
            {
                accessToken = refreshRes.Data.accessToken,
                refreshToken = refreshRes.Data.refreshToken,
                novvinAccountId = stored.novvinAccountId,
                accessTokenExpiresAtUnixUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + Math.Max(60, refreshRes.Data.expiresIn)
            };
            _tokenVault?.Save(rotated);

            var profRes = await _novvinClient.FetchGameProfileAsync(rotated.accessToken, CancellationToken.None);
            if (!SameIdentity(generation, account)) return;
            var social = profRes.Ok ? profRes.Data?.user : null;
            if (social != null && social.CanonicalAccountId != account) return;
            byte[] avatarBytes = null;
            string avatarUrl = (social != null ? social.avatarUrl : _profile.identity.novvinAvatarUrl) ?? "";
            if (!string.IsNullOrWhiteSpace(avatarUrl) && (!HasCurrentNovvinPhoto || _novvinAvatarLoadedUrl != avatarUrl ||
                    DateTimeOffset.UtcNow.ToUnixTimeSeconds() - _profile.identity.lastAvatarSyncUnixUtc >= 600))
            {
                var imgRes = await _novvinClient.DownloadAvatarBytesAsync(avatarUrl, rotated.accessToken, CancellationToken.None);
                if (imgRes.Ok) avatarBytes = imgRes.Data;
            }

            var purchasesRes = await _novvinClient.FetchVerifiedPurchasesAsync(rotated.accessToken, CancellationToken.None);
            if (!SameIdentity(generation, account)) return;
            if (!Application.isBatchMode && !string.IsNullOrWhiteSpace(_profile?.playerId))
                _ = AttestAndroidDeviceIntegrityAsync(rotated.accessToken, _profile.playerId, "session");

            EnqueueMainThread(() =>
            {
                if (!SameIdentity(generation, account)) return;
                if (_profile?.identity != null && _profile.identity.IsNovvinLinked)
                {
                    _profile.identity.sessionState = "active";
                    ApplySocialIdentity(account, social, avatarBytes, avatarUrl);
                    if (purchasesRes.Ok && purchasesRes.Data?.entitlements != null)
                        ApplyServerPurchaseEntitlements(purchasesRes.Data.entitlements);
                    SaveProfile();
                    _billing?.RestorePurchases();
                }
                string statusMsg = profRes.Ok && profRes.Data?.linked == true
                    ? "Sesión de NOVVIN restaurada y rotada correctamente."
                    : "Sesión de NOVVIN restaurada.";
                SetAuthStatus(AuthFailureReason.None, statusMsg);
                RefreshLobbyIdentityChip();
                RefreshJourneyProfile();
                RefreshAccountSettingsView();
            });
        }

        private void HandleInvalidatedSession(AuthFailureReason reason, string message)
        {
            ++_identityGeneration;
            _restoringNovvinSession = null;
            _novvinAuthBusy = false;
            _tokenVault?.Clear();
            ClearNovvinAvatarTexture();
            if (_profile?.identity != null)
            {
                RemoveSocialNameFromGuest();
                _profile.identity.sessionState = reason == AuthFailureReason.SessionRevoked ? "revoked" : "expired";
                _profile.identity.accountMode = "guest";
                _profile.identity.novvinAccountId = "";
                _profile.identity.novvinDisplayName = "";
                _profile.identity.novvinAvatarUrl = "";
                _profile.identity.novvinUsername = "";
                _profile.identity.avatarSource = "game";
                _profile.guestEntered = false;
                SaveProfile();
            }
            SetAuthStatus(reason, message);
            RefreshLobbyIdentityChip();
            RefreshJourneyProfile();
            RefreshAccountSettingsView();
            ShowGuestAccess(requireChoice: true);
            if (_accessStatus != null) _accessStatus.text = message;
        }

        internal async Task SyncLinkedNovvinProfileAndAvatarAsync()
        {
            if (_profile?.identity?.IsNovvinLinked != true) return;
            int generation = _identityGeneration;
            string account = _profile.identity.novvinAccountId;
            if (_restoringNovvinSession != null && !_restoringNovvinSession.IsCompleted)
                await _restoringNovvinSession;
            if (!SameIdentity(generation, account) || _novvinAuthBusy) return;
            _novvinAuthBusy = true;
            EnqueueMainThread(() =>
            {
                if (!SameIdentity(generation, account)) return;
                SetAuthStatus(AuthFailureReason.None, "Sincronizando perfil y foto de NOVVIN...");
                RefreshAccountSettingsView();
            });

            var stored = _tokenVault?.Load();
            if (stored == null || stored.novvinAccountId != account || string.IsNullOrWhiteSpace(stored.accessToken))
            {
                EnqueueMainThread(() =>
                {
                    if (!SameIdentity(generation, account)) return;
                    _novvinAuthBusy = false;
                    HandleInvalidatedSession(AuthFailureReason.SessionExpired, "Sesión expirada. Vuelve a iniciar sesión con NOVVIN.");
                });
                return;
            }

            string access = stored.accessToken;
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= stored.accessTokenExpiresAtUnixUtc - 30)
            {
                var refRes = await _novvinClient.RefreshGameSessionAsync(stored.refreshToken, CancellationToken.None);
                if (!SameIdentity(generation, account)) return;
                if (!refRes.Ok)
                {
                    EnqueueMainThread(() =>
                    {
                        if (!SameIdentity(generation, account)) return;
                        _novvinAuthBusy = false;
                        if (refRes.Reason == AuthFailureReason.NoInternet || refRes.Reason == AuthFailureReason.ServerUnavailable)
                        {
                            _profile.identity.sessionState = "offline_grace";
                            SaveProfile();
                            SetAuthStatus(refRes.Reason, refRes.UserMessage);
                            RefreshLobbyIdentityChip();
                            RefreshAccountSettingsView();
                        }
                        else
                        {
                            HandleInvalidatedSession(refRes.Reason, refRes.UserMessage);
                        }
                    });
                    return;
                }
                access = refRes.Data.accessToken;
                _tokenVault.Save(new StoredAuthTokens
                {
                    accessToken = refRes.Data.accessToken,
                    refreshToken = refRes.Data.refreshToken,
                    novvinAccountId = stored.novvinAccountId,
                    accessTokenExpiresAtUnixUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + Math.Max(60, refRes.Data.expiresIn)
                });
            }

            ProfileProgressSummary summary = null;
            string pid = "", name = "", src = "game", sel = CapyPlayerIdentity.DefaultAvatar, avatarUrl = "";
            var snapTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            EnqueueMainThread(() =>
            {
                if (!SameIdentity(generation, account)) { snapTcs.TrySetResult(false); return; }
                summary = BuildCurrentProgressSummary();
                pid = _profile.playerId;
                name = DisplayName;
                src = IsUsingNovvinPhoto ? "novvin" : "game";
                sel = _profile.avatarUnitId;
                avatarUrl = _profile.identity.novvinAvatarUrl ?? "";
                snapTcs.TrySetResult(true);
            });
            if (!await snapTcs.Task || !SameIdentity(generation, account)) return;

            var syncRes = await _novvinClient.SyncProfileAsync(access, pid, name, src, sel, summary, CancellationToken.None);
            if (!SameIdentity(generation, account)) return;
            var cloudPush = await _cloudSync.PushWithConflictRecoveryAsync(_novvinClient, access, _profile, _save, Time.realtimeSinceStartup, CancellationToken.None);
            if (!SameIdentity(generation, account)) return;
            var analyticsSink = AnalyticsAndRetentionTracker.ActiveSink;
            if (analyticsSink != null && analyticsSink.IsExternalBackendConnected && analyticsSink.QueuedRemoteBatchCount > 0)
            {
                string installHash = ConsentAwareRemoteAnalyticsSink.ComputeAnonymousInstallHash(pid);
                await analyticsSink.FlushBatchAsync(_novvinClient.SharedHttpClient, installHash, TelemetryDataOrigin.RealHumanSession, CancellationToken.None);
            }
            var presentation = await _novvinClient.FetchGameProfileAsync(access, CancellationToken.None);
            if (!SameIdentity(generation, account)) return;
            var social = presentation.Ok ? presentation.Data?.user : null;
            if (social?.CanonicalAccountId == account) avatarUrl = social.avatarUrl ?? "";
            else social = null;
            byte[] avatarBytes = null;
            if (!string.IsNullOrWhiteSpace(avatarUrl))
            {
                var imgRes = await _novvinClient.DownloadAvatarBytesAsync(avatarUrl, access, CancellationToken.None);
                if (imgRes.Ok) avatarBytes = imgRes.Data;
            }

            EnqueueMainThread(() =>
            {
                if (!SameIdentity(generation, account)) return;
                _novvinAuthBusy = false;
                if (cloudPush.ServerUnixUtc > 0)
                    _clockGuard.SyncServerUtc(cloudPush.ServerUnixUtc, Time.realtimeSinceStartup);
                if (cloudPush.Ok && cloudPush.MergedProfile != null && !ReferenceEquals(cloudPush.MergedProfile, _profile))
                {
                    _profile = cloudPush.MergedProfile;
                    _economy.currentChapter = Mathf.Max(1, _profile.chapter);
                    _economy.permanentGold = _profile.gold;
                    _economy.gems = _profile.gems;
                }
                ApplySocialIdentity(account, social, avatarBytes, avatarUrl);
                if (syncRes.Ok || cloudPush.Ok)
                {
                    _profile.identity.sessionState = "active";
                    SaveProfile();
                    CacheCurrentAccountInRegistry();
                    int rev = cloudPush.Ok ? _cloudSync.LastSyncedServerRevision : (syncRes.Data?.revision ?? 1);
                    SetAuthStatus(AuthFailureReason.None, $"Sincronizado con NOVVIN (rev. {rev}).");
                }
                else
                {
                    SetAuthStatus(syncRes.Reason, syncRes.UserMessage);
                }
                RefreshLobbyIdentityChip();
                RefreshJourneyProfile();
                RefreshAccountSettingsView();
            });
        }

        internal async Task ConfirmNovvinLogoutAsync()
        {
            ++_identityGeneration;
            _restoringNovvinSession = null;
            _novvinAuthBusy = true;
            var stored = _tokenVault?.Load();
            string refresh = stored?.refreshToken ?? "";
            var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            EnqueueMainThread(() =>
            {
                CacheCurrentAccountInRegistry();
                _tokenVault?.Clear();
                ClearNovvinAvatarTexture();
                _logoutConfirmPanel?.gameObject.SetActive(false);
                _settingsPanel?.gameObject.SetActive(false);

                if (_profile?.identity != null)
                {
                    RemoveSocialNameFromGuest();
                    _profile.identity.accountMode = "guest";
                    _profile.identity.sessionState = "signed_out";
                    _profile.identity.novvinAccountId = "";
                    _profile.identity.novvinDisplayName = "";
                    _profile.identity.novvinAvatarUrl = "";
                    _profile.identity.novvinUsername = "";
                    _profile.identity.avatarSource = "game";
                }
                _profile.guestEntered = false;
                _novvinAuthBusy = false;
                SaveProfile();

                SetAuthStatus(AuthFailureReason.None, "Sesión de NOVVIN cerrada. Tu progreso local sigue a salvo.");
                RefreshLobbyIdentityChip();
                RefreshJourneyProfile();
                RefreshAccountSettingsView();
                ShowGuestAccess(requireChoice: true);
                if (_accessStatus != null) _accessStatus.text = LastAuthStatusMessage;
                done.TrySetResult(true);
            });
            await done.Task;
            if (!string.IsNullOrWhiteSpace(refresh))
                await _novvinClient.LogoutGameSessionAsync(refresh, CancellationToken.None);
        }

        private bool HasCurrentNovvinPhoto => _novvinAvatarTexture != null && _profile?.identity?.IsNovvinLinked == true &&
            _novvinAvatarOwner == _profile.identity.novvinAccountId;

        private void RemoveSocialNameFromGuest()
        {
            // Old saves seeded the editable guardian nickname with the social account's name.
            if (_profile.journey != null && _profile.identity != null &&
                _profile.journey.displayName == JourneyRules.CleanName(_profile.identity.novvinDisplayName))
                _profile.journey.displayName = "";
        }

        private void ApplySocialIdentity(string owner, NovvinUserDto social, byte[] bytes, string sourceUrl)
        {
            var identity = _profile?.identity;
            if (identity?.IsNovvinLinked != true || owner != identity.novvinAccountId ||
                (social != null && social.CanonicalAccountId != owner)) return;
            if (_novvinAvatarOwner != owner || _novvinAvatarLoadedUrl != sourceUrl)
                ClearNovvinAvatarTexture();
            if (social != null)
            {
                string name = social.NameForDisplay;
                if (identity.novvinDisplayName != name) RemoveSocialNameFromGuest();
                identity.novvinDisplayName = name;
                identity.novvinAvatarUrl = sourceUrl ?? "";
            }
            if (!string.IsNullOrEmpty(sourceUrl) && bytes != null) ApplyNovvinAvatarBytes(bytes, sourceUrl, owner);
        }

        private void ApplyNovvinAvatarBytes(byte[] bytes, string sourceUrl, string owner)
        {
            if (bytes == null || bytes.Length == 0) return;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "NOVVIN_Synced_Avatar" };
            if (!tex.LoadImage(bytes, markNonReadable: true))
            {
                Destroy(tex);
                return;
            }
            ClearNovvinAvatarTexture();
            _novvinAvatarTexture = tex;
            _novvinAvatarOwner = owner;
            _novvinAvatarLoadedUrl = sourceUrl ?? "";
            if (_profile?.identity != null)
                _profile.identity.lastAvatarSyncUnixUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        private void ClearNovvinAvatarTexture()
        {
            if (_novvinAvatarTexture != null)
            {
                void Detach(RawImage view)
                {
                    if (view != null && view.texture == _novvinAvatarTexture) view.texture = null;
                }
                Detach(_lobbyAvatar);
                Detach(_profileAvatar);
                Detach(_avatarPreview);
                foreach (var choice in _avatarChoices) Detach(choice.Portrait);
                Destroy(_novvinAvatarTexture);
                _novvinAvatarTexture = null;
            }
            _novvinAvatarLoadedUrl = "";
            _novvinAvatarOwner = "";
        }

        private ProfileProgressSummary BuildCurrentProgressSummary()
        {
            int unlocked = _catalogOrder.Count(u => IsUnitUnlocked(u));
            return new ProfileProgressSummary
            {
                playerId = _profile.playerId,
                displayName = DisplayName,
                guardianLevel = JourneyRules.GuardianLevel(_profile.journey.experience),
                chapter = _economy.currentChapter,
                gold = _economy.permanentGold,
                gems = _economy.gems,
                unlockedUnits = Mathf.Max(1, unlocked),
                stars = JourneyRules.Stars(_profile.journey),
                updatedAt = DateTime.UtcNow.ToString("O")
            };
        }

        private void CacheCurrentAccountInRegistry()
        {
            if (_profile?.identity?.IsNovvinLinked != true || _save == null) return;
            LocalAccountLinkRegistry.Upsert(_save.StorageKey, new LocalAccountLinkRecord
            {
                novvinAccountId = _profile.identity.novvinAccountId,
                playerId = _profile.playerId,
                saveJson = _save.ExportSignedJson(_profile),
                summary = BuildCurrentProgressSummary()
            });
        }

        private TaskCompletionSource<string> _pendingIntegrityTokenTcs;
        private string _cachedIntegrityReceiverGoName = "";

        private async Task AttestAndroidDeviceIntegrityAsync(string accessToken, string playerId, string purpose = "session")
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (_novvinClient == null || string.IsNullOrWhiteSpace(accessToken) || string.IsNullOrWhiteSpace(playerId))
                    return;
                string goName = _cachedIntegrityReceiverGoName;
                if (string.IsNullOrWhiteSpace(goName)) return;

                await _playIntegrity.AttestWithBackendAsync(
                    _novvinClient,
                    accessToken,
                    playerId,
                    purpose,
                    async serverNonce =>
                    {
                        var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                        _pendingIntegrityTokenTcs = tcs;
                        EnqueueMainThread(() =>
                        {
                            try { _playIntegrity.RequestNativeAndroidToken(goName, serverNonce); }
                            catch { tcs.TrySetResult(""); }
                        });
                        var completed = await Task.WhenAny(tcs.Task, Task.Delay(12000));
                        return completed == tcs.Task ? await tcs.Task : "";
                    },
                    CancellationToken.None);
            }
            catch { }
#else
            await Task.CompletedTask;
#endif
        }

        [UnityEngine.Scripting.Preserve]
        public void OnPlayIntegrityTokenReceived(string token)
        {
            _pendingIntegrityTokenTcs?.TrySetResult(token ?? "");
        }

        [UnityEngine.Scripting.Preserve]
        public void OnPlayIntegrityTokenError(string payload)
        {
            _pendingIntegrityTokenTcs?.TrySetResult("");
        }

        internal async Task<Economy.ServerBillingVerificationOutcome> VerifyPurchaseAuthoritativelyBeforeDeliveryAsync(
            string sku, string purchaseToken, string orderId)
        {
            if (_novvinClient == null || _profile == null)
            {
                return new Economy.ServerBillingVerificationOutcome
                {
                    Accepted = false,
                    VerifiedByAuthoritativeServer = false,
                    Reason = "Cliente NOVVIN no inicializado para verificación de recibos."
                };
            }
            var stored = _tokenVault?.Load();
            string accountId = _profile.identity?.novvinAccountId;
            string playerId = _profile.playerId;
            if (_profile.identity?.IsNovvinLinked != true || stored == null ||
                stored.novvinAccountId != accountId || string.IsNullOrWhiteSpace(stored.accessToken))
            {
                return new Economy.ServerBillingVerificationOutcome
                {
                    Accepted = false,
                    VerifiedByAuthoritativeServer = false,
                    Reason = "Inicia sesión con NOVVIN para verificar compras en servidor."
                };
            }
            string access = stored.accessToken;
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= stored.accessTokenExpiresAtUnixUtc - 30 &&
                !string.IsNullOrWhiteSpace(stored.refreshToken))
            {
                var refRes = await _novvinClient.RefreshGameSessionAsync(stored.refreshToken, CancellationToken.None);
                if (refRes.Ok && refRes.Data != null && _profile?.identity?.novvinAccountId == accountId)
                {
                    access = refRes.Data.accessToken;
                    _tokenVault?.Save(new StoredAuthTokens
                    {
                        accessToken = refRes.Data.accessToken,
                        refreshToken = refRes.Data.refreshToken,
                        novvinAccountId = stored.novvinAccountId,
                        accessTokenExpiresAtUnixUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + Math.Max(60, refRes.Data.expiresIn)
                    });
                }
            }

            var verifyRes = await _novvinClient.VerifyGooglePlayPurchaseAsync(
                access, playerId, sku, purchaseToken, orderId, CancellationToken.None);

            if (verifyRes.StatusCode == 503)
            {
                LastPurchaseVerificationStatus = "server_unconfigured_503";
                return new Economy.ServerBillingVerificationOutcome
                {
                    Accepted = false,
                    VerifiedByAuthoritativeServer = false,
                    BackendUnconfigured = true,
                    Reason = "Servidor NOVVIN sin credenciales Google Play Developer API configuradas aún."
                };
            }
            if (!verifyRes.Ok || verifyRes.Data == null)
            {
                LastPurchaseVerificationStatus = $"rejected_{verifyRes.StatusCode}";
                return new Economy.ServerBillingVerificationOutcome
                {
                    Accepted = false,
                    VerifiedByAuthoritativeServer = false,
                    Reason = string.IsNullOrWhiteSpace(verifyRes.UserMessage)
                        ? "Recibo rechazado por el servidor NOVVIN."
                        : verifyRes.UserMessage
                };
            }
            bool sameAccount = _profile?.playerId == playerId && _profile.identity?.IsNovvinLinked == true &&
                               _profile.identity.novvinAccountId == accountId;
            bool serverOk = sameAccount && verifyRes.Data.verifiedByServer &&
                            (verifyRes.Data.status == "granted" || verifyRes.Data.status == "already_granted");
            LastPurchaseVerificationStatus = verifyRes.Data.status;
            return new Economy.ServerBillingVerificationOutcome
            {
                Accepted = serverOk,
                VerifiedByAuthoritativeServer = serverOk,
                Reason = serverOk ? "Verificado por NOVVIN." : "El pedido queda pendiente de confirmación en la cuenta que lo compró.",
                ServerPayload = verifyRes.Data
            };
        }

        private void SetAuthStatus(AuthFailureReason reason, string message)
        {
            LastAuthFailure = reason;
            LastAuthStatusMessage = message ?? "";
            if (_accessStatus != null && _guestAccess != null && _guestAccess.gameObject.activeSelf)
                _accessStatus.text = LastAuthStatusMessage;
            if (_accountActionNotice != null)
                _accountActionNotice.text = LastAuthStatusMessage;
        }
    }
}
