using System;
using CapyMergeDefense.Animation;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RawImage _creekWater;
        private FrameStripLibrary.Strip _creekWaterStrip;
        private RectTransform _expeditionTrack, _fireflyPanel, _fireflyPausePanel, _fireflyProgressFill;
        private Text _expeditionSummary, _fireflyInfo, _fireflyStartText;
        private Button _expeditionCollect, _fireflyStart;
        private readonly RawImage[] _dayMarkers = new RawImage[7];
        private readonly Text[] _dayCaptions = new Text[7];
        private readonly RawImage[] _weekMarkers = new RawImage[JourneyRules.WeeklyTarget];
        private Text _dayReward;
        private readonly Button[] _fireflyTargets = new Button[9];
        private readonly RawImage[] _fireflyArt = new RawImage[9];
        private readonly RawImage[] _defeatLights = new RawImage[20];
        private readonly float[] _defeatSince = new float[20];
        private FrameStripLibrary.Strip _defeatStrip;
        private int _nextDefeatLight, _matchDefeated;
        private bool _deployedFennec, _rescuePlaying, _rescuePaused;
        private int _rescueScore, _lastFly = -1;
        private RawImage _fireflyBeacon;
        private float _activeFlySince, _rescuePausedAt;
        private int CurrentRescueGoal => 8 + Mathf.Min(8, _profile.localContent.rescueLevel);
        private int RescueLevel => _profile.localContent.rescueLevel + 1;
        private float _rescueEnd, _nextFly;

        private const int ExpeditionDays = 4;

        private static string FennecPowerDescription(int stage) => stage switch
        {
            1 => "Sus brasas cubren un área mayor.",
            2 => "La segunda cola quema a otro enemigo cercano.",
            >= 3 => "La segunda cola quema y aturde brevemente a otro enemigo.",
            _ => "Lanza brasas rápidas que alcanzan a grupos pequeños."
        };

        private void CreateExpeditionTrack()
        {
            _expeditionTrack = HubDestination("Ruta de siete días", out var pane);
            var dock = VoyageHeader(pane,"Ruta de los guardianes","Cerrar ruta semanal",
                () => _expeditionTrack.gameObject.SetActive(false),5);
            var way = HubCard("Bitácora",pane,Vector2.up * 22,new Vector2(961,695),HubSlate,HubAccent);
            _expeditionSummary = Label("Actividad",way,"",new Vector2(0,236),new Vector2(898,155),38,Cream,true);
            string[] days = { "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom" };
            for (int i = 0; i < _dayMarkers.Length; i++)
            {
                var at = new Vector2(i < 4 ? (i - 1.5f) * 216 : (i - 5) * 216, i < 4 ? 67 : -168);
                if (i != 0 && i != 4)
                    for (int j = -1; j <= 1; j++) CompassMark(way,at + Vector2.left * (108 + j * 19),10);
                _dayMarkers[i] = Medal(way, i == 6 ? 9 : i == 3 ? 8 : 4, at, 145);
                _dayCaptions[i] = Label("Día " + (i+1),way,days[i],at+Vector2.down*105,new Vector2(196,54),33,Cream,true);
            }
            Label("Premio",dock,"Cofre del viajero\n24 frutas y 2 esencias",new Vector2(97,129),new Vector2(605,144),46,FlightSun,true);
            _expeditionCollect = MakeButton("Cobrar ruta de guardianes",dock,new Vector2(0,-19),new Vector2(856,99),
                Saffron, ClaimExpedition, out _dayReward);
            VoyagePlay(dock,_expeditionTrack,"Jugar desde ruta semanal");
            MakeButton("Ver ruta de guardianes", _seasonEvents, new Vector2(233, -700), new Vector2(423, 92),
                Moss, OpenExpeditionTrack, out var open);
            open.text = "Ruta de 7 días";
        }

        private void OpenExpeditionTrack()
        {
            RefreshExpeditionTrack();
            _expeditionTrack.SetAsLastSibling();
            _expeditionTrack.gameObject.SetActive(true);
        }

        private void RegisterExpeditionActivity()
        {
            var journey = _profile.journey;
            int today = UtcDay();
            JourneyRules.MarkExpeditionDay(journey, today);
        }

        private int ExpeditionCount() => JourneyRules.ExpeditionDayCount(_profile.journey, UtcDay());

        private void RefreshExpeditionTrack()
        {
            var journey = _profile.journey;
            int day = UtcDay();
            bool current = journey.expeditionCycle == JourneyRules.Week(day);
            int days = ExpeditionCount();
            bool paid = current && journey.expeditionPaid;
            int today = (day + 3) % 7;
            for (int i = 0; i < _dayMarkers.Length; i++)
            {
                bool done = current && (journey.expeditionMask & (1 << i)) != 0;
                _dayMarkers[i].color = done ? Color.white : i == today ? new Color(.98f,.86f,.63f) : new Color(.42f,.53f,.68f);
                _dayCaptions[i].color = done ? Mint : i == today ? FlightSun : Cream;
                _dayCaptions[i].text = done ? "✓ Activo" : i == today ? "Hoy" : new[] { "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom" }[i];
            }
            int missing = Mathf.Max(0, ExpeditionDays - days);
            _expeditionSummary.text = $"{days} días activos   ·   Quedan {JourneyRules.DaysLeft(day)} d\nGana una batalla o termina un juego en 4 días distintos.";
            _expeditionCollect.interactable = missing == 0 && !paid;
            _dayReward.text = paid ? "Premio recogido" : missing == 0 ? "Abrir cofre" : $"Faltan {missing} días de actividad";
        }

        private void ClaimExpedition()
        {
            var journey = _profile.journey;
            if (ExpeditionCount() < ExpeditionDays || journey.expeditionPaid) return;
            journey.expeditionPaid = true;
            journey.food += 24;
            _profile.evolutionEssence += 2;
            SaveProfile();
            RefreshExpeditionTrack();
            PlayCue(2);
        }

        private void CreateFireflyRescue()
        {
            _fireflyPanel = CreateMinigameChrome(
                "Rescate de luciérnagas",
                "Rescate de luciérnagas",
                GoldStar,
                "Cerrar rescate",
                "Pausar rescate",
                CloseFireflyRescue,
                ToggleFireflyPause,
                out var topHud,
                out var bottomDock,
                out _,
                topHeight: 206f,
                bottomHeight: 224f);

            // Top HUD live level / lights / timer pill + progress rail
            CreateHudPill(topHud, "Progreso del rescate", new Vector2(0f, -34f), new Vector2(968f, 68f),
                "UI/IconFestival", GoldStar, out _fireflyInfo);
            _fireflyInfo.resizeTextMaxSize = 31;

            var progressTrack = Rect("Carril rescate", topHud, new Vector2(0f, -84f), new Vector2(948f, 12f));
            Surface(progressTrack, new Color32(12, 16, 36, 225));
            _fireflyProgressFill = Rect("Avance rescate", progressTrack, Vector2.zero, Vector2.zero);
            _fireflyProgressFill.anchorMin = Vector2.zero;
            _fireflyProgressFill.anchorMax = Vector2.up;
            _fireflyProgressFill.pivot = new Vector2(0f, 0.5f);
            AddArt(_fireflyProgressFill, null, GoldStar);

            // Stretched full-screen twilight willow sanctuary meadow!
            var meadow = CreateFramedPlayfield(_fireflyPanel, "Pradera luciérnagas", 1044f, 1410f,
                new Color(.62f, .82f, .76f), StoryImage("JourneyMap") ?? StoryImage("Refuge"));
            var shrineGrid = Rect("Santuarios luciérnagas", meadow, Vector2.zero, new Vector2(980f, 1020f));
            StretchPortraitBand(meadow, topReserved: 236f, bottomReserved: 252f, minHeight: 960f, maxHeight: 1700f,
                scaledChild: shrineGrid, designChildSize: new Vector2(980f, 1020f));

            for (int i = 0; i < _fireflyTargets.Length; i++)
            {
                int index = i;
                var at = new Vector2(-318f + (i % 3) * 318f, 326f - (i / 3) * 326f);
                var button = MakeButton("Refugio de luciérnaga " + i, shrineGrid, at, Vector2.one * 272f, DeepTeal,
                    () => RescueFirefly(index), out _);
                _fireflyTargets[i] = button;
                _fireflyArt[i] = AddArt(Rect("Luz", button.transform, Vector2.zero, Vector2.one * 224f), null, Color.clear);
            }
            _fireflyBeacon = AddArt(Rect("Luciérnaga visible", shrineGrid, Vector2.zero, Vector2.one * 116f),
                V2Tex("UI/IconFestival"), Color.clear);

            // Bottom Thumb-Zone Dock: clear reward badge + huge Start CTA
            var rewardHint = Label("Premio rescate", bottomDock, "Toca cada farol iluminado · Premio por nivel: +6 frutas y +20 EXP",
                new Vector2(0f, 62f), new Vector2(968f, 52f), 27, Mint, true);
            rewardHint.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(rewardHint, PlumInk, 2);

            _fireflyStart = MakeButton("Empezar rescate", bottomDock, new Vector2(0f, -34f), new Vector2(900f, 106f), Saffron,
                StartRescue, out _fireflyStartText);
            _fireflyStartText.resizeTextMaxSize = 36;

            _fireflyPausePanel = CreateMinigamePauseOverlay(
                _fireflyPanel,
                "Rescate",
                "Continuar rescate",
                "Reiniciar rescate pausa",
                "Salir rescate",
                ResumeFireflyPause,
                () => { _rescuePaused = false; OpenFireflyRescue(); StartRescue(); },
                CloseFireflyRescue);

            AddOrchardGame(4, "Rescate de luciérnagas", "Toca el farol encendido", "Jugar rescate de luciérnagas",
                OpenFireflyRescue);
        }

        private void ToggleFireflyPause()
        {
            if (_fireflyPanel == null || !_fireflyPanel.gameObject.activeSelf) return;
            if (_rescuePaused) { ResumeFireflyPause(); return; }
            _rescuePaused = true;
            _rescuePausedAt = Time.unscaledTime;
            if (_fireflyPausePanel != null)
            {
                _fireflyPausePanel.SetAsLastSibling();
                _fireflyPausePanel.gameObject.SetActive(true);
            }
        }

        private void ResumeFireflyPause()
        {
            if (!_rescuePaused) return;
            float delta = Mathf.Max(0f, Time.unscaledTime - _rescuePausedAt);
            if (_rescuePlaying) { _rescueEnd += delta; _nextFly += delta; }
            _rescuePaused = false;
            if (_fireflyPausePanel != null) _fireflyPausePanel.gameObject.SetActive(false);
        }

        private void CloseFireflyRescue()
        {
            _rescuePlaying = false;
            _rescuePaused = false;
            if (_fireflyPausePanel != null) _fireflyPausePanel.gameObject.SetActive(false);
            _fireflyPanel.gameObject.SetActive(false);
        }

        private void OpenFireflyRescue()
        {
            _rescuePlaying = false;
            _rescuePaused = false;
            if (_fireflyPausePanel != null) _fireflyPausePanel.gameObject.SetActive(false);
            SetFirefly(-1);
            _fireflyStart.interactable = true;
            _fireflyStartText.text = "Salir a buscar · 35 s";
            _fireflyInfo.text = $"Nivel {RescueLevel:00} · Meta {CurrentRescueGoal} luces · Toca el farol encendido";
            if (_fireflyProgressFill != null) _fireflyProgressFill.sizeDelta = Vector2.zero;
            _fireflyPanel.SetAsLastSibling();
            _fireflyPanel.gameObject.SetActive(true);
        }

        private void StartRescue()
        {
            _rescuePlaying = true;
            _rescuePaused = false;
            _rescueScore = 0;
            _rescueEnd = Time.unscaledTime + 35;
            _nextFly = 0;
            _fireflyStart.interactable = false;
            if (_fireflyProgressFill != null) _fireflyProgressFill.sizeDelta = Vector2.zero;
        }

        private void RescueFirefly(int index)
        {
            if (!_rescuePlaying || _rescuePaused || !_fireflyPanel.gameObject.activeInHierarchy || index != _lastFly ||
                Time.unscaledTime >= _rescueEnd) return;
            _rescueScore++;
            if (_fireflyProgressFill != null)
                _fireflyProgressFill.sizeDelta = new Vector2(948f * Mathf.Clamp01(_rescueScore / (float)CurrentRescueGoal), 0f);
            _audioManager?.PlaySfx("sfx_firefly_catch", 0.90f, 0.08f);
            if (_rescueScore >= CurrentRescueGoal) EndRescue(true);
            else
            {
                SetFirefly(-1);
                _nextFly = Time.unscaledTime + .29f;
            }
        }

        private void EndRescue(bool won)
        {
            _rescuePlaying = false;
            SetFirefly(-1);
            _fireflyStart.interactable = true;
            _fireflyStartText.text = "Jugar otra vez";
            if (won)
            {
                bool fullReward = MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(_profile, UtcDay(), "firefly", 2);
                int fruitGain = fullReward ? 6 : 1;
                _profile.journey.food += fruitGain;
                _profile.journey.experience += fullReward ? 20 : 8;
                _profile.localContent.rescueLevel = Mathf.Min(999, _profile.localContent.rescueLevel + 1);
                RegisterExpeditionActivity();
                AddWeeklyPoint();
                int elapsedSec = Mathf.Max(1, Mathf.RoundToInt(35f - Mathf.Max(0f, _rescueEnd - Time.unscaledTime)));
                bool best = _profile?.commercial != null && (_profile.commercial.fireflyBestSeconds == 0 || elapsedSec < _profile.commercial.fireflyBestSeconds);
                if (best) _profile.commercial.fireflyBestSeconds = elapsedSec;
                RecordMissionMinigameWin(3);
                SaveProfile();
                _fireflyInfo.text = $"{_rescueScore} luces en {elapsedSec}s{(best ? " ¡Récord!" : "")} · +{fruitGain} frutas · Nv.{RescueLevel:00} abierto";
                _audioManager?.PlaySfx("sfx_victory", 0.88f, 0f);
                PlayCue(2);
                return;
            }
            _fireflyInfo.text = $"Rescataste {_rescueScore}/{CurrentRescueGoal} luciérnagas.";
        }

        private void SetFirefly(int index)
        {
            _lastFly = index;
            _activeFlySince = Time.unscaledTime;
            if (_fireflyBeacon != null)
            {
                _fireflyBeacon.color = index >= 0 ? Color.white : Color.clear;
                if (index >= 0) _fireflyBeacon.rectTransform.anchoredPosition = ((RectTransform)_fireflyTargets[index].transform).anchoredPosition;
            }
            for (int i = 0; i < _fireflyTargets.Length; i++)
            {
                bool lit = i == index;
                _fireflyTargets[i].interactable = lit;
                _fireflyTargets[i].transition = Selectable.Transition.None;
                ApplyButtonSkin(_fireflyTargets[i], lit ? "BtnGold" : "TabInactive",
                    lit ? Color.white : new Color32(155, 165, 198, 225), darkText: false);
                _fireflyArt[i].color = lit ? Color.white : Color.clear;
            }
        }

        private void AnimateFireflyRescue(float now)
        {
            if (!_fireflyPanel.gameObject.activeInHierarchy || !_rescuePlaying || _rescuePaused) return;
            if (now >= _rescueEnd) { EndRescue(false); return; }
            if (now >= _nextFly)
            {
                int next = _visualRandom.Next(_fireflyTargets.Length);
                if (next == _lastFly) next = (next + 1) % _fireflyTargets.Length;
                SetFirefly(next);
                _nextFly = now + Mathf.Lerp(2.15f, .93f, Mathf.Clamp01((_rescueScore + _profile.localContent.rescueLevel) / 14f));
            }
            _fireflyInfo.text = $"Nivel {RescueLevel:00} · {_rescueScore}/{CurrentRescueGoal} luces · {Mathf.CeilToInt(_rescueEnd - now)} s";
            var strip = _stripLib.Get("defeat_firefly");
            if (strip != null && _lastFly >= 0) FrameStripLibrary.ApplyLoop(_fireflyArt[_lastFly], strip, now - _activeFlySince, 13f);
            else if (_lastFly >= 0) _fireflyArt[_lastFly].texture = V2Tex("UI/IconFestival");
        }

        private void CreateCreek()
        {
            _creekWaterStrip = _stripLib.Get("junco_creek_cels");
            if (_creekWaterStrip != null)
                _creekWater = AddArt(Rect("Acequia dibujada", _juncoScenery, new Vector2(427, 196),
                    new Vector2(122, 224)), null, new Color(.82f, .92f, 1f, .61f));
        }

        private void AnimateCreek(float now)
        {
            if (!_juncoScenery.gameObject.activeInHierarchy) return;
            FrameStripLibrary.ApplyLoop(_creekWater, _creekWaterStrip, now, 10);
        }

        private void CreateDefeatLights()
        {
            _defeatStrip = _stripLib.Get("defeat_firefly");
            if (_defeatStrip == null) return;
            for (int i = 0; i < _defeatLights.Length; i++)
            {
                _defeatLights[i] = AddArt(Rect("Luz de derrota", _battleWorld, Vector2.zero, Vector2.one * 94), null, Color.white);
                _defeatLights[i].gameObject.SetActive(false);
            }
        }

        private void ResetDefeatLights()
        {
            _nextDefeatLight = 0;
            foreach (var light in _defeatLights)
                if (light != null) light.gameObject.SetActive(false);
        }

        private void FlashDefeatLight(Vector2 point, bool boss)
        {
            if (_defeatStrip == null) return;
            int index = _nextDefeatLight++ % _defeatLights.Length;
            var light = _defeatLights[index];
            _defeatSince[index] = _matchClock;
            light.rectTransform.anchoredPosition = point + Vector2.up * 13;
            light.rectTransform.sizeDelta = Vector2.one * (boss ? 176 : 104);
            light.gameObject.SetActive(true);
            FrameStripLibrary.ApplyFrame(light, _defeatStrip, 0);
        }

        private void AnimateDefeatLights()
        {
            if (!_playing || _defeatStrip == null) return;
            for (int i = 0; i < _defeatLights.Length; i++)
            {
                var light = _defeatLights[i];
                if (!light.gameObject.activeSelf) continue;
                float elapsed = _matchClock - _defeatSince[i];
                if (elapsed >= .72f) light.gameObject.SetActive(false);
                else FrameStripLibrary.ApplyNormalized(light, _defeatStrip, elapsed / .72f);
            }
        }
    }
}
