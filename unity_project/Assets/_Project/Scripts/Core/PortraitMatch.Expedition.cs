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
        private RectTransform _expeditionTrack, _fireflyPanel;
        private Text _expeditionSummary, _fireflyInfo, _fireflyStartText;
        private Button _expeditionCollect, _fireflyStart;
        private readonly Image[] _dayMarkers = new Image[7];
        private readonly Button[] _fireflyTargets = new Button[9];
        private readonly RawImage[] _fireflyArt = new RawImage[9];
        private readonly RawImage[] _defeatLights = new RawImage[20];
        private readonly float[] _defeatSince = new float[20];
        private FrameStripLibrary.Strip _defeatStrip;
        private int _nextDefeatLight, _matchDefeated;
        private bool _deployedFennec, _rescuePlaying;
        private int _rescueScore, _lastFly = -1;
        private RawImage _fireflyBeacon;
        private float _activeFlySince;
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
            _expeditionTrack = HubPanel("Ruta de siete días", out var pane, 1230);
            AddClose("Cerrar ruta semanal", pane, 427, 528, () => _expeditionTrack.gameObject.SetActive(false));
            Label("Título", pane, "Ruta de los guardianes", new Vector2(-41, 525), new Vector2(810, 91), 58, Cream, true);
            ScenePreview(pane, StoryImage("JourneyMap"), new Vector2(0, 277), new Vector2(891, 320));
            for (int i = 0; i < _dayMarkers.Length; i++)
            {
                var chip = Rect("Día " + (i + 1), pane, new Vector2((i - 3) * 122, 35), new Vector2(108, 100));
                _dayMarkers[i] = Surface(chip, HubSlate);
                Label("Etiqueta", chip, (i + 1).ToString(), Vector2.zero, new Vector2(95, 84), 43, Cream, true);
            }
            _expeditionSummary = Label("Actividad", pane, "", new Vector2(0, -149), new Vector2(890, 218), 39, Cream, true);
            _expeditionCollect = MakeButton("Cobrar ruta de guardianes", pane, new Vector2(0, -357), new Vector2(850, 103),
                Saffron, ClaimExpedition, out var reward);
            reward.text = "Recoger · 24 frutas y 2 esencias";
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
            for (int i = 0; i < _dayMarkers.Length; i++)
                _dayMarkers[i].color = current && (journey.expeditionMask & (1 << i)) != 0 ? Moss : HubSlate;
            int days = ExpeditionCount();
            _expeditionSummary.text = (current && journey.expeditionPaid ? "Premio recogido" : $"{Mathf.Min(days, ExpeditionDays)}/{ExpeditionDays} días activos")
                + $"\nGana una batalla o termina un juego en {ExpeditionDays} días distintos · Quedan {JourneyRules.DaysLeft(day)} d";
            _expeditionCollect.interactable = days >= ExpeditionDays && !journey.expeditionPaid;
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
            _fireflyPanel = HubPanel("Rescate de luciérnagas", out var pane, 1480);
            AddClose("Cerrar rescate", pane, 431, 647, () => _fireflyPanel.gameObject.SetActive(false));
            Label("Título", pane, "Rescate de luciérnagas", new Vector2(-39, 648), new Vector2(804, 94), 56, Cream, true);
            var forest = ScenePreview(pane, StoryImage("JourneyMap"), new Vector2(0, 74), new Vector2(900, 975));
            forest.color = new Color(.45f, .67f, .63f);
            _fireflyInfo = Label("Progreso del rescate", pane, "", new Vector2(0, 482), new Vector2(891, 119), 37, Cream, true);
            for (int i = 0; i < _fireflyTargets.Length; i++)
            {
                int index = i;
                var at = new Vector2(-269 + i % 3 * 269, 274 - i / 3 * 266);
                var button = MakeButton("Refugio de luciérnaga " + i, pane, at, Vector2.one * 190, DeepTeal,
                    () => RescueFirefly(index), out _);
                _fireflyTargets[i] = button;
                _fireflyArt[i] = AddArt(Rect("Luz", button.transform, Vector2.zero, Vector2.one * 175), null, Color.clear);
            }
            _fireflyBeacon = AddArt(Rect("Luciérnaga visible", pane, Vector2.zero, Vector2.one * 80),
                V2Tex("UI/IconFestival"), Color.clear);
            _fireflyStart = MakeButton("Empezar rescate", pane, new Vector2(0, -546), new Vector2(818, 103), Saffron,
                StartRescue, out _fireflyStartText);

            AddModeCard(_orchardModes, "Rescate de luciérnagas", "Nivel progresivo · Toca el farol encendido · 35 s", -104,
                Clay, OpenFireflyRescue, "UI/IconFestival", "Jugar rescate de luciérnagas");
        }

        private void OpenFireflyRescue()
        {
            _rescuePlaying = false;
            SetFirefly(-1);
            _fireflyStart.interactable = true;
            _fireflyStartText.text = "Empezar · 35 segundos";
            _fireflyInfo.text = $"Nivel {RescueLevel:00} · Meta {CurrentRescueGoal} luces\nToca el farol que se encienda.";
            _fireflyPanel.SetAsLastSibling();
            _fireflyPanel.gameObject.SetActive(true);
        }

        private void StartRescue()
        {
            _rescuePlaying = true;
            _rescueScore = 0;
            _rescueEnd = Time.unscaledTime + 35;
            _nextFly = 0;
            _fireflyStart.interactable = false;
        }

        private void RescueFirefly(int index)
        {
            if (!_rescuePlaying || !_fireflyPanel.gameObject.activeInHierarchy || index != _lastFly ||
                Time.unscaledTime >= _rescueEnd) return;
            _rescueScore++;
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
                _profile.journey.food += 6;
                _profile.journey.experience += 20;
                _profile.localContent.rescueLevel = Mathf.Min(999, _profile.localContent.rescueLevel + 1);
                RegisterExpeditionActivity();
                AddWeeklyPoint();
                SaveProfile();
                _fireflyInfo.text = $"{_rescueScore} luces a salvo · +6 frutas y +20 EXP\nNivel {RescueLevel:00} disponible";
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
            if (!_fireflyPanel.gameObject.activeInHierarchy || !_rescuePlaying) return;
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
