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
        private float _guestAccessOpened;
        private const string NovvinPending = "El acceso con NOVVIN aún no está habilitado en esta beta.";

        private void CreateGuestAccess()
        {
            _guestAccess = Rect("Acceso a CAPY-BATTLE", _stage, Vector2.zero, _stage.sizeDelta);
            var scenery = AddArt(_guestAccess, StoryImage("Loading") ?? StoryImage("Refuge"), Color.white);
            scenery.raycastTarget = true;
            var vignette = Surface(Rect("Contraste de portada", _guestAccess, Vector2.zero, _stage.sizeDelta),
                new Color(.05f, .04f, .13f, .35f));
            vignette.raycastTarget = true;
            _guestAccessFade = _guestAccess.gameObject.AddComponent<CanvasGroup>();

            var logo = V2Tex("UI/GameLogo");
            if (logo != null)
                AddArt(Rect("Marca CAPY-BATTLE", _guestAccess, new Vector2(0, 532), new Vector2(868, 521)), logo, Color.white);
            else
                OutlinedTitle("Marca CAPY-BATTLE", _guestAccess, "CAPY-BATTLE", new Vector2(0, 540), new Vector2(944, 155), 112, Cream);

            var panel = HubCard("Opciones de acceso", _guestAccess, new Vector2(0, -481), new Vector2(936, 568), HubSlate, HubAmber);
            Label("Bienvenida", panel, "Tu aventura empieza aquí", new Vector2(0, 188), new Vector2(872, 94), 54, Cream, true);
            MakeButton("Continuar como invitado", panel, new Vector2(0, 46), new Vector2(808, 123),
                Moss, EnterGuest, out var guest);
            guest.text = "Continuar como invitado";
            var novvin = MakeButton("Iniciar sesión con NOVVIN", panel, new Vector2(0, -111), new Vector2(808, 111),
                DeepTeal, () => _accessStatus.text = NovvinPending, out var signIn);
            signIn.text = "Iniciar sesión con NOVVIN";
            signIn.rectTransform.anchoredPosition += new Vector2(31, 0);
            var mark = StoryImage("Brand/NovvinMark");
            if (mark != null)
                AddArt(Rect("Icono oficial de NOVVIN", novvin.transform, new Vector2(-330, 0), Vector2.one * 63), mark, Color.white);
            _accessStatus = Label("Estado de acceso", panel, "Tu partida de invitado se guarda en este dispositivo.",
                new Vector2(0, -214), new Vector2(836, 76), 31, Parchment);
            _guestAccess.gameObject.SetActive(false);
        }

        private void ShowGuestAccess(bool requireChoice)
        {
            if (!requireChoice && _profile.guestEntered)
            {
                EnterRefugeFromIntro();
                return;
            }
            _accessStatus.text = "Tu partida de invitado se guarda en este dispositivo.";
            _guestAccessOpened = Time.unscaledTime;
            _guestAccessFade.alpha = 0;
            _guestAccess.SetAsLastSibling();
            _guestAccess.gameObject.SetActive(true);
        }

        private void AnimateGuestAccess(float now)
        {
            if (_guestAccess.gameObject.activeSelf)
                _guestAccessFade.alpha = Mathf.SmoothStep(0, 1, (now - _guestAccessOpened) / .27f);
        }

        private void EnterGuest()
        {
            if (!_guestAccess.gameObject.activeSelf) return;
            _profile.guestEntered = true;
            SaveProfile();
            _guestAccess.gameObject.SetActive(false);
            EnterRefugeFromIntro();
        }

        private void EnterRefugeFromIntro()
        {
            if (!Application.isBatchMode && !StartFirstPlayTutorial() && _profile.journey.openCabin)
                BeginLodgeVisit();
        }
    }
}
