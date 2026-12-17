using System;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _dailyChallengePanel;
        private Text _dailyChallengeRules, _dailyChallengeStartLabel;
        private Button _dailyChallengeStart;
        private int _challengeStartedDay;
        private int _dailyChallengeRule;

        private static readonly string[] DailyChallengeRules =
        {
            "Sin Pulso termal · Depende de tus fusiones.",
            "Enemigos rápidos · Avanzan un 18% más deprisa.",
            "Maná restringido · Empiezas con 20 y recibes 15 al superar cada una de las tres primeras oleadas."
        };

        private void CreateDailyChallenge()
        {
            _dailyChallengePanel = HubDestination("Desafío diario del puente", out var page);
            AddClose("Cerrar desafío diario", page, 429, 510, () => _dailyChallengePanel.gameObject.SetActive(false));
            var titleLbl = Label("Título", page, "Desafío del puente", new Vector2(-38, 511), new Vector2(792, 99), 55, GoldStar, true);
            AddLabelOutline(titleLbl, PlumInk, 3);
            ScenePreview(page, StoryImage("Towers"), new Vector2(0, 239), new Vector2(891, 365));
            _dailyChallengeRules = Label("Regla del día", page, "", new Vector2(0, -52), new Vector2(891, 186), 40, Cream, true);
            Label("Premio", page, "1 cofre del huerto · Una vez al día", new Vector2(0, -214), new Vector2(872, 76), 36, GoldStar, true);
            _dailyChallengeStart = MakeButton("Jugar desafío del puente", page, new Vector2(0, -377), new Vector2(792, 105), Saffron,
                () => StartDefense(DefenseMode.DailyChallenge), out _dailyChallengeStartLabel);
            MakeButton("Desafío diario desde modos", _regularBattles, new Vector2(-238, -573), new Vector2(456, 108), Moss,
                OpenDailyChallenge, out var modeLabel);
            modeLabel.text = "Desafío diario";
            modeLabel.resizeTextMaxSize = 31;
            MakeButton("Desafío diario desde eventos", _seasonEvents, new Vector2(-233, -582), new Vector2(423, 88), Moss,
                OpenDailyChallenge, out var eventLabel);
            eventLabel.text = "Desafío diario";
        }

        private void OpenDailyChallenge()
        {
            int today = UtcDay();
            int rule = today % DailyChallengeRules.Length;
            bool claimed = _profile.localContent.dailyChallengeDay >= today;
            DateTimeOffset now = DateTimeOffset.UtcNow;
            int hours = Mathf.CeilToInt((float)(now.UtcDateTime.Date.AddDays(1) - now.UtcDateTime).TotalHours);
            _dailyChallengeRules.text = $"{DailyChallengeRules[rule]}\n4 oleadas · Derrota al jefe · Cambia en {hours} h";
            _dailyChallengeStartLabel.text = claimed ? "Volver a jugar" : "Jugar por el cofre";
            _dailyChallengePanel.SetAsLastSibling();
            _dailyChallengePanel.gameObject.SetActive(true);
        }

        private void SetDailyChallengeRules()
        {
            if (_mode != DefenseMode.DailyChallenge) return;
            _challengeStartedDay = UtcDay();
            _dailyChallengeRule = _challengeStartedDay % DailyChallengeRules.Length;
            if (_dailyChallengeRule == 2) _economy.AddMana(20 - _economy.currentMana);
        }

        private void AwardDailyChallenge(bool won)
        {
            if (!won || _mode != DefenseMode.DailyChallenge ||
                !LocalContentRules.ClaimDailyChallenge(_profile.localContent, _challengeStartedDay)) return;
            _journeyResult += "\n+1 cofre del huerto · Inventario";
        }

        private bool DailyPulseBlocked => _mode == DefenseMode.DailyChallenge && _dailyChallengeRule == 0;
    }
}
