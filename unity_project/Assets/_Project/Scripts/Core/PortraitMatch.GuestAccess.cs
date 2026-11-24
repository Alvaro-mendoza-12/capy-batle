using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _guestAccess;
        private CanvasGroup _guestAccessFade;
        private Text _accessStatus;
        private Button _novvinSignInBtn, _cancelAccessSsoBtn;
        private Text _novvinSignInLabel;
        private float _guestAccessOpened;
        private const string NovvinPending = "El acceso con NOVVIN aún no está habilitado en este servidor.";

        private void CreateGuestAccess()
        {
            _guestAccess = Rect("Acceso a CAPY-BATTLE", _stage, Vector2.zero, _stage.sizeDelta);
            var scenery = AddArt(Rect("Ilustración de acceso", _guestAccess, Vector2.zero, _stage.sizeDelta),
                StoryImage("Loading") ?? StoryImage("Refuge"), Color.white);
            FillPortraitViewport(scenery.rectTransform, scenery);
            scenery.raycastTarget = true;
            AddPortraitShade(_guestAccess, new Color(.05f, .04f, .13f, .35f));
            _guestAccessFade = _guestAccess.gameObject.AddComponent<CanvasGroup>();

            var logo = V2Tex("UI/GameLogo");
            if (logo != null)
                AddArt(Rect("Marca CAPY-BATTLE", _guestAccess, new Vector2(0, 532), new Vector2(868, 521)), logo, Color.white);
            else
                OutlinedTitle("Marca CAPY-BATTLE", _guestAccess, "CAPY-BATTLE", new Vector2(0, 540), new Vector2(944, 155), 112, Cream);

            var panel = HubCard("Opciones de acceso", _guestAccess, new Vector2(0, -448), new Vector2(936, 636), HubSlate, HubAmber);
            var tag = Label("Sello acceso", panel, "DEFENSA TÁCTICA · SANTUARIO DE JUNCO", new Vector2(0, 260), new Vector2(840, 36), 22, GoldStar, true);
            AddLabelOutline(tag, PlumInk, 2);
            var welcome = Label("Bienvenida", panel, "Tu aventura empieza aquí", new Vector2(0, 202), new Vector2(872, 76), 50, Cream, true);
            AddLabelOutline(welcome, PlumInk, 3);

            var trustBar = HubCard("Beneficios NOVVIN", panel, new Vector2(0, 116), new Vector2(832, 62), new Color32(22, 34, 58, 240), NovvinAqua);
            var trustLbl = Label("Texto beneficios", trustBar, "☁ Progreso en la nube  ·  ✓ Compras protegidas  ·  ✦ 100% gratis",
                Vector2.zero, new Vector2(800, 46), 23, NovvinAqua, true);
            AddLabelOutline(trustLbl, PlumInk, 1);

            _novvinSignInBtn = MakeButton("Iniciar sesión con NOVVIN", panel, new Vector2(0, 12), new Vector2(808, 108),
                DeepTeal, () => BeginNovvinSignIn(isLinkingFromGuest: false), out _novvinSignInLabel);
            _novvinSignInLabel.text = "Iniciar sesión con NOVVIN";
            _novvinSignInLabel.rectTransform.anchoredPosition += new Vector2(31, 0);
            var mark = StoryImage("Brand/NovvinMark");
            if (mark != null)
                AddArt(Rect("Icono oficial de NOVVIN", _novvinSignInBtn.transform, new Vector2(-330, 0), Vector2.one * 63), mark, Color.white);

            MakeButton("Continuar como invitado", panel, new Vector2(0, -118), new Vector2(808, 108),
                Moss, EnterGuest, out var guest);
            guest.text = "Continuar como invitado";

            _accessStatus = Label("Estado de acceso", panel, "Empieza al instante · Vincula NOVVIN cuando quieras respaldar tu cuenta.",
                new Vector2(0, -236), new Vector2(836, 82), 27, Parchment);

            _cancelAccessSsoBtn = MakeButton("Cancelar acceso NOVVIN", _guestAccess, new Vector2(0, -834), new Vector2(520, 74),
                Clay, () => CancelPendingNovvinSso(silent: false), out var cancelLbl);
            cancelLbl.text = "Cancelar autorización";
            _cancelAccessSsoBtn.gameObject.SetActive(false);

            _guestAccess.gameObject.SetActive(false);
        }

        private void UpdateAccessWaitUi()
        {
            if (_novvinSignInBtn != null) _novvinSignInBtn.interactable = !_novvinAuthBusy;
            if (_novvinSignInLabel != null)
                _novvinSignInLabel.text = _novvinAuthBusy ? "Autorizando en NOVVIN..." : "Iniciar sesión con NOVVIN";
            if (_cancelAccessSsoBtn != null)
                _cancelAccessSsoBtn.gameObject.SetActive(_novvinAuthBusy && _guestAccess != null && _guestAccess.gameObject.activeSelf);
        }

        private void ShowGuestAccess(bool requireChoice)
        {
            if (!requireChoice && _profile.identity?.IsNovvinLinked == true && _profile.identity.HasActiveSession)
            {
                EnterRefugeFromIntro();
                RestoreNovvinSessionAsync();
                return;
            }
            if (!requireChoice && _profile.guestEntered)
            {
                EnterRefugeFromIntro();
                return;
            }
            if (string.IsNullOrWhiteSpace(LastAuthStatusMessage))
                _accessStatus.text = "Tu partida de invitado se guarda en este dispositivo.";
            else
                _accessStatus.text = LastAuthStatusMessage;
            _guestAccessOpened = Time.unscaledTime;
            _guestAccessFade.alpha = 0;
            _guestAccess.SetAsLastSibling();
            _guestAccess.gameObject.SetActive(true);
            UpdateAccessWaitUi();
        }

        private void AnimateGuestAccess(float now)
        {
            if (_guestAccess.gameObject.activeSelf)
                _guestAccessFade.alpha = Mathf.SmoothStep(0, 1, (now - _guestAccessOpened) / .27f);
        }

        private void EnterGuest()
        {
            if (!_guestAccess.gameObject.activeSelf) return;
            if (_novvinAuthBusy) CancelPendingNovvinSso(silent: true);
            _profile.guestEntered = true;
            if (_profile.identity != null && !_profile.identity.IsNovvinLinked)
            {
                _profile.identity.accountMode = "guest";
                _profile.identity.sessionState = "active";
                _profile.identity.authMethod = "guest";
            }
            SaveProfile();
            _guestAccess.gameObject.SetActive(false);
            RefreshLobbyIdentityChip();
            EnterRefugeFromIntro();
        }

        private void EnterRefugeFromIntro()
        {
            RefreshLobbyIdentityChip();
            if (!Application.isBatchMode && !StartFirstPlayTutorial() && _profile.journey.openCabin)
                BeginLodgeVisit();
        }
    }
}
