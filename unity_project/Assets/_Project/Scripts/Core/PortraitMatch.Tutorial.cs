using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _lesson;
        private RawImage _lessonGuide;
        private RectTransform _starterCard;
        private float _starterCardShownAt;
        private bool _lessonShownThisSession;

        private void CreateFirstPlayTutorial()
        {
            _lesson = Rect("Guía inicial", _stage, Vector2.zero, _stage.sizeDelta);
            AddPortraitShade(_lesson, new Color(.022f, .012f, .038f, .68f));
            var panel = Rect("Consejo de Capi", _lesson, new Vector2(0, -335), new Vector2(948, 448));
            if (IllustratedPanel(panel, true) == null) Surface(panel, Parchment);
            _starterCard = HubCard("Carta de bienvenida", panel, new Vector2(-286, 48), new Vector2(228, 240), HubSlate, HubAmber);
            _lessonGuide = AddArt(Rect("Arquero de bienvenida", _starterCard, new Vector2(0, 24), Vector2.one * 171), HeroPortrait("capi_archer"), Color.white);
            Label("Rareza inicial", _starterCard, "Defensor inicial", new Vector2(0, -74), new Vector2(185, 39), 25, GoldStar, true);
            Label("Paso", panel, "Arquero de Bambú", new Vector2(116, 106), new Vector2(582, 83), 53, PlumInk, true);
            Label("Consejo", panel, "Protege el cristal para\ndesbloquear al Piromante.",
                new Vector2(116, 6), new Vector2(565, 125), 36, PlumInk, true);
            MakeButton("Saltar guía", panel, new Vector2(-224, -133), new Vector2(291, 86), DeepTeal, EndFirstPlayTutorial, out var skip);
            skip.text = "Ahora no";
            MakeButton("Jugar primera defensa", panel, new Vector2(153, -133), new Vector2(414, 86), Moss, StartGuidedDefense, out var start);
            start.text = "Jugar nivel 1-01";
            _lesson.gameObject.SetActive(false);
        }

        internal bool StartFirstPlayTutorial()
        {
            if (_lessonShownThisSession || _profile.tutorialSeen || _playing) return false;
            _lessonShownThisSession = true;
            _starterCardShownAt = Time.unscaledTime;
            Data.AnalyticsAndRetentionTracker.RecordTutorialStep(_profile, 1, completed: false);
            _lesson.SetAsLastSibling();
            _lesson.gameObject.SetActive(true);
            return true;
        }

        private static void SetArea(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.sizeDelta = new Vector2(right - left, top - bottom);
            rect.anchoredPosition = new Vector2((left + right) / 2, (bottom + top) / 2);
        }

        private void EndFirstPlayTutorial()
        {
            _lesson.gameObject.SetActive(false);
            if (_profile.tutorialSeen) return;
            _profile.tutorialSeen = true;
            _profile.starterPending = _economy.currentChapter == 1;
            Data.AnalyticsAndRetentionTracker.RecordTutorialStep(_profile, 2, completed: true);
            SaveProfile();
        }

        private void AnimateTutorial(float now)
        {
            if (!_lesson.gameObject.activeSelf) return;
            float reveal = Mathf.Clamp01((now - _starterCardShownAt) / .48f);
            _starterCard.localScale = Vector3.one * Mathf.Lerp(.78f, 1f, 1f - Mathf.Pow(1f - reveal, 3));
            Animation.FrameStripLibrary.ApplyLoop(_lessonGuide, _stripLib.Get("capi_archer_idle"), now, 5);
        }

        private void GiveFirstCampaignArcher(bool guided)
        {
            // Studio GDD Rule (Fase 3): The battlefield ALWAYS starts completely empty (0 auto-deployed units).
            // The player consciously summons and places every defender using their starting mana.
            if (!_profile.starterPending) return;
            _profile.starterPending = false;
            SaveProfile();
        }
    }
}

