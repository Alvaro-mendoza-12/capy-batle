using CapyMergeDefense.Animation;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private enum LessonStep { Off, Summon, Merge, Watch, Pulse, Complete }

        private RectTransform _battleLesson, _lessonControlFrame, _lessonSecondFrame;
        private RawImage _battleLessonCapi;
        private Text _battleLessonMessage, _battleLessonHeading, _battleLessonExitLabel;
        private bool _requestBattleLesson;
        private LessonStep _battleLessonStep;
        private float _battleLessonDoneAt;
        private readonly Vector3[] _lessonCorners = new Vector3[4];

        private bool BattleLessonHoldsWaves => _battleLessonStep == LessonStep.Summon || _battleLessonStep == LessonStep.Merge;

        private void CreateBattleLesson()
        {
            _lessonControlFrame = CreateLessonOutline("Acción de la guía");
            _lessonSecondFrame = CreateLessonOutline("Segundo defensor de la guía");

            _battleLesson = HubCard("Guía de combate", _battle, new Vector2(0, -883), new Vector2(982, 98), HubCoal, HubAmber);
            _battleLessonCapi = AddArt(Rect("Acompañante", _battleLesson, new Vector2(-429, -2), Vector2.one * 88), HeroPortrait("mascot"), Color.white);
            _battleLessonHeading = Label("Paso de combate", _battleLesson, "", new Vector2(-69, 21), new Vector2(606, 34), 29, GoldStar, true);
            _battleLessonHeading.alignment = TextAnchor.MiddleLeft;
            _battleLessonMessage = Label("Instrucción", _battleLesson, "", new Vector2(-69, -15), new Vector2(606, 46), 29, Cream);
            _battleLessonMessage.alignment = TextAnchor.MiddleLeft;
            MakeCombatButton("Salir de la guía de combate", _battleLesson, new Vector2(349, 0), new Vector2(204, 67),
                DeepTeal, () => SetBattleLessonStep(LessonStep.Off), out _battleLessonExitLabel);
            _battleLessonExitLabel.resizeTextMaxSize = 29;
            _battleLessonExitLabel.text = "Saltar guía";
            RefreshBattleLessonVisibility();
        }

        private RectTransform CreateLessonOutline(string name)
        {
            var frame = Rect(name, _battle, Vector2.zero, Vector2.zero);
            frame.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            for (int i = 0; i < 4; i++)
                Surface(Rect("Borde", frame, Vector2.zero, Vector2.zero), GoldStar);
            return frame;
        }

        private void StartGuidedDefense()
        {
            if (_playing) return;
            EndFirstPlayTutorial();
            _requestBattleLesson = true;
            StartDefense(DefenseMode.Campaign, 1);
        }

        private bool BeginBattleLesson()
        {
            bool active = _requestBattleLesson && _mode == DefenseMode.Campaign && _routeLevel == 1;
            _requestBattleLesson = false;
            SetBattleLessonStep(active ? LessonStep.Summon : LessonStep.Off);
            if (active)
            {
                _lessonControlFrame.SetAsLastSibling();
                _lessonSecondFrame.SetAsLastSibling();
                _battleLesson.SetAsLastSibling();
            }
            return active;
        }

        private void SetBattleLessonStep(LessonStep step)
        {
            _battleLessonStep = step;
            RefreshPulse();
            if (step == LessonStep.Off)
            {
                RefreshBattleLessonVisibility();
                return;
            }

            _battleLessonHeading.text = step switch
            {
                LessonStep.Summon => "1 de 3 · Invoca",
                LessonStep.Merge => "2 de 3 · Fusiona",
                LessonStep.Watch or LessonStep.Pulse => "3 de 3 · Usa el pulso",
                _ => "¡Ya sabes defender!"
            };
            _battleLessonMessage.text = step switch
            {
                LessonStep.Summon => "Toca Invocar dos veces para desplegar dos Arqueros.",
                LessonStep.Merge => "Toca dos Arqueros iguales o arrastra uno sobre el otro.",
                LessonStep.Watch => "Cuando salga un enemigo, prepara el pulso.",
                LessonStep.Pulse => "Toca Pulso termal y después el camino.",
                _ => "Invoca refuerzos y protege el cristal de la reina."
            };
            _battleLessonExitLabel.text = step == LessonStep.Complete ? "Entendido" : "Saltar guía";
            RefreshBattleLessonVisibility();
        }

        private void RefreshBattleLessonVisibility()
        {
            bool visible = _battleLessonStep != LessonStep.Off && _playing && !_matchPaused;
            _battleLesson.gameObject.SetActive(visible);
            _status.gameObject.SetActive(!visible);
            _lessonControlFrame.gameObject.SetActive(visible && (_battleLessonStep == LessonStep.Summon ||
                _battleLessonStep == LessonStep.Merge || _battleLessonStep == LessonStep.Pulse));
            _lessonSecondFrame.gameObject.SetActive(visible && _battleLessonStep == LessonStep.Merge);
            if (_earlyWaveBtn != null && visible) _earlyWaveBtn.gameObject.SetActive(false);
            RefreshBiomeInteractiveNodeUi();
        }

        private void AnimateBattleLesson(float now)
        {
            if (!_battleLesson.gameObject.activeInHierarchy) return;
            if (_battleLessonStep == LessonStep.Complete && now >= _battleLessonDoneAt)
            {
                SetBattleLessonStep(LessonStep.Off);
                return;
            }
            FrameStripLibrary.ApplyLoop(_battleLessonCapi, _stripLib.Get("mascot_play"), now, 5f);
            if (!_lessonControlFrame.gameObject.activeSelf) return;

            if (_battleLessonStep == LessonStep.Merge)
            {
                for (int i = 0; i < _units.Length; i++)
                    for (int j = i + 1; j < _units.Length; j++)
                        if (_grid.CanMerge(i, j))
                        {
                            PositionLessonOutline(_lessonControlFrame, (RectTransform)_units[i].Art.transform.parent);
                            PositionLessonOutline(_lessonSecondFrame, (RectTransform)_units[j].Art.transform.parent);
                            return;
                        }
                return;
            }

            var target = (RectTransform)(_battleLessonStep == LessonStep.Summon ? _summon.transform : _pulseButton.transform);
            if (_battleLessonStep == LessonStep.Pulse)
            {
                _battleLessonMessage.text = _aiming ? "Toca al invasor que está marcado."
                    : _pulseRemaining > 0 ? "Espera la recarga y vuelve a apuntar."
                    : "Toca Pulso termal para apuntar.";
                if (_aiming)
                {
                    var enemy = _enemies.Find(view => view.Enemy.gameObject.activeSelf);
                    target = enemy != null ? enemy.Art.rectTransform : _portal;
                }
            }
            PositionLessonOutline(_lessonControlFrame, target);
        }

        private void PositionLessonOutline(RectTransform frame, RectTransform target)
        {
            target.GetWorldCorners(_lessonCorners);
            Vector3 min = _battle.InverseTransformPoint(_lessonCorners[0]);
            Vector3 max = _battle.InverseTransformPoint(_lessonCorners[2]);
            SetArea(frame, min.x - 6f, min.y - 6f, max.x + 6f, max.y + 6f);
            float sx = frame.rect.width * .5f;
            float sy = frame.rect.height * .5f;
            SetArea((RectTransform)frame.GetChild(0), -sx, sy - 5, sx, sy);
            SetArea((RectTransform)frame.GetChild(1), -sx, -sy, sx, -sy + 5);
            SetArea((RectTransform)frame.GetChild(2), -sx, -sy, -sx + 5, sy);
            SetArea((RectTransform)frame.GetChild(3), sx - 5, -sy, sx, sy);
        }

        private void CheckLessonPulse(int hits)
        {
            if (_battleLessonStep != LessonStep.Pulse) return;
            if (hits == 0)
            {
                _battleLessonMessage.text = "Apunta a un enemigo cuando se recargue el pulso.";
                return;
            }
            _battleLessonDoneAt = Time.unscaledTime + 6f;
            SetBattleLessonStep(LessonStep.Complete);
        }
    }
}

