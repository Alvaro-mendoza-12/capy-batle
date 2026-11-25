using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    // Marker on styled hub screens. The illustrated navigation and combat retain their own treatments.
    internal sealed class JuncoScreen : MonoBehaviour
    {
        internal bool AlignCloseToTop;
    }

    public sealed partial class PortraitMatch
    {
        private bool IsUnitUnlocked(Data.UnitCatalogEntry unit) => Data.JourneyRules.Owns(_profile, unit);
        private static bool IsUnitAttacker(Data.UnitCatalogEntry unit) => unit.adjacent_attack_speed_bonus <= 0
            && unit.mana_generation_amount <= 0 && unit.base_damage > 0;

        private Text _matchTimerLabel;
        private int _trialKills;
        private bool _matchTimedOut;
        private const int TrialKillTarget = 16;

        private float MatchTimeLimit => _mode switch
        {
            DefenseMode.Campaign => Data.JourneyRules.StageTimeLimit(_routeLevel),
            DefenseMode.Horde => 360,
            DefenseMode.BossRush => 240,
            DefenseMode.TimeTrial => 90,
            _ => 300
        };

        private void RefreshMatchTimer()
        {
            if (_matchTimerLabel == null) return;
            int seconds = Mathf.Max(0, Mathf.CeilToInt(MatchTimeLimit - _matchClock));
            string minuteClock = $"{seconds / 60}:{seconds % 60:00}";
            _matchTimerLabel.text = _mode == DefenseMode.TimeTrial
                ? $"{minuteClock}  ·  Invasores {_trialKills}/{TrialKillTarget}"
                : $"{minuteClock}  ·  {_matchDefeated} derrotados";
            _matchTimerLabel.color = seconds <= 20 ? Peach : Cream;
        }

        private RectTransform HubThemeRoot(string name)
        {
            var layer = Rect(name, _stage, Vector2.zero, _stage.sizeDelta);
            layer.gameObject.AddComponent<JuncoScreen>();
            return layer;
        }

        private static bool UsesHubTheme(Transform parent) => parent.GetComponentInParent<JuncoScreen>(true) != null;

        private static Color HubButtonColor(Color tint)
        {
            if (tint == Saffron) return new Color32(245, 199, 118, 255);
            if (tint == Clay) return new Color32(242, 160, 122, 255);
            if (tint == Moss) return new Color32(56, 103, 78, 255);
            return new Color32(54, 75, 67, 255);
        }

        private RectTransform VerticalHubList(Transform parent, string name, Vector2 at, Vector2 viewportSize, float height, bool showPosition = false)
        {
            var viewport = Rect(name, parent, at, viewportSize);
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 92;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var content = Rect("Elementos", viewport, Vector2.zero, new Vector2(viewportSize.x, height));
            content.anchorMin = content.anchorMax = new Vector2(.5f, 1);
            content.pivot = new Vector2(.5f, 1);
            content.anchoredPosition = Vector2.zero;
            scroll.content = content;
            if (showPosition && height > viewportSize.y)
            {
                var rail = Rect("Posición de la lista", parent, at + new Vector2(viewportSize.x * .5f + 10f, 0f),
                    new Vector2(6f, viewportSize.y - 22f));
                Surface(rail, new Color32(21, 23, 39, 235));
                float trackHeight = rail.sizeDelta.y;
                float thumbHeight = Mathf.Max(40f, trackHeight * viewportSize.y / height);
                var thumb = Rect("Avance de la lista", rail, Vector2.zero, new Vector2(6f, thumbHeight));
                Surface(thumb, HubAmber);
                void SetPosition(Vector2 position) => thumb.anchoredPosition = Vector2.up *
                    ((Mathf.Clamp01(position.y) - .5f) * (trackHeight - thumbHeight));
                SetPosition(Vector2.up);
                scroll.onValueChanged.AddListener(SetPosition);
            }
            return content;
        }
    }
}
