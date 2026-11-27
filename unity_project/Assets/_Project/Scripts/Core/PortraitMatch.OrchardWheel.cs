using CapyMergeDefense.Animation;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class WheelSliceGraphic : MaskableGraphic
    {
        internal float CenterAngle;
        internal float Sweep = 58;
        internal float InnerRatio = .16f;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = GetPixelAdjustedRect();
            float radius = Mathf.Min(bounds.width, bounds.height) * .5f;
            const int subdivisions = 32;
            for (int step = 0; step <= subdivisions; step++)
            {
                float angle = (CenterAngle + Sweep * (step / (float)subdivisions - .5f)) * Mathf.Deg2Rad;
                Vector2 axis = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
                mesh.AddVert(bounds.center + axis * InnerRatio, color, Vector2.zero);
                mesh.AddVert(bounds.center + axis, color, Vector2.zero);
                if (step == subdivisions) continue;
                int i = step * 2;
                mesh.AddTriangle(i, i + 1, i + 2);
                mesh.AddTriangle(i + 1, i + 3, i + 2);
            }
        }
    }

    public sealed partial class PortraitMatch
    {
        private static readonly Color32[] WheelPalette =
        {
            new Color32(153, 87, 31, 255), new Color32(47, 102, 67, 255),
            new Color32(49, 88, 119, 255), new Color32(132, 64, 67, 255),
            new Color32(89, 55, 130, 255), new Color32(34, 105, 104, 255)
        };
        private static readonly string[] WheelIcons =
        {
            "UI/IconCoin", "UI/IconHeart", "UI/IconCards", "Props/PropChest", "UI/IconMana", "UI/IconStar"
        };
        private enum WheelPhase { Ready, Spinning, Settling }
        private RectTransform _wheelRotor, _wheelRewardPanel;
        private RawImage _wheelSpark;
        private Text _dailyWheelLabel, _wheelRewardTitle;
        private readonly RawImage[] _wheelRotorIcons = new RawImage[6];
        private RawImage _wheelRewardIcon;
        private WheelPhase _wheelPhase;
        private bool _dailyWheel;
        private int _wheelPrize, _wheelTick;
        private float _wheelStart, _wheelAngle, _wheelFrom, _wheelTo, _wheelDuration, _wheelRewardStart;

        private WheelSliceGraphic AddWheelSlice(Transform parent, string name, float diameter, Color tint, int sector)
        {
            var slice = Rect(name, parent, Vector2.zero, Vector2.one * diameter).gameObject.AddComponent<WheelSliceGraphic>();
            slice.color = tint;
            slice.raycastTarget = false;
            slice.CenterAngle = sector * 60;
            return slice;
        }

        private void CreateWheel(RectTransform wheelInner, RectTransform bottomDock)
        {
            // Enlarged commercial centerpiece wheel occupying the center playfield generously
            var wheelCard = HubCard("Tómbola", wheelInner, new Vector2(0f, 112f), new Vector2(964f, 944f), HubCoal, HubAmber);
            var baseDisc = AddWheelSlice(wheelCard, "Aro tallado", 832f, new Color32(214, 164, 94, 255), 0);
            baseDisc.Sweep = 360;
            baseDisc.InnerRatio = 0;
            _wheelRotor = Rect("Rueda giratoria", wheelCard, Vector2.zero, Vector2.one * 782f);
            for (int i = 0; i < WheelPrizes.Length; i++)
            {
                AddWheelSlice(_wheelRotor, WheelPrizes[i], 780f, WheelPalette[i], i);
                float radians = i * 60 * Mathf.Deg2Rad;
                Vector2 position = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * 268f;
                _wheelRotorIcons[i] = AddArt(Rect("Icono de sector", _wheelRotor, position, Vector2.one * 108f),
                    WheelArtwork(i), Color.white);
            }
            var hub = AddWheelSlice(wheelCard, "Eje de la rueda", 148f, new Color32(99, 55, 37, 255), 0);
            hub.Sweep = 360;
            hub.InnerRatio = 0;
            AddV2Icon(wheelCard, "UI/IconFestival", Vector2.zero, Vector2.one * 96f);
            var needle = V2Tex("UI/WheelNeedle");
            if (needle != null)
            {
                var marker = AddArt(Rect("Indicador fijo", wheelCard, new Vector2(0f, 412f), new Vector2(72f, 138f)),
                    needle, Color.white);
                marker.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
            }
            else
            {
                var pointer = AddWheelSlice(wheelCard, "Indicador fijo", 142f, new Color32(247, 220, 126, 255), 3);
                pointer.Sweep = 44;
                pointer.InnerRatio = 0;
                pointer.rectTransform.anchoredPosition = new Vector2(0f, 405f);
            }

            // Framed 6-prize legend bar cleanly beneath the centerpiece wheel
            var legendCard = HubCard("Leyenda premios", wheelInner, new Vector2(0f, -492f), new Vector2(964f, 198f), HubSlate, HubAccent);
            for (int i = 0; i < WheelPrizes.Length; i++)
            {
                Vector2 position = new Vector2(-304f + (i % 3) * 304f, 42f - (i / 3) * 82f);
                var badge = Label("Premio posible", legendCard, WheelPrizes[i], position + new Vector2(28f, 0f),
                    new Vector2(220f, 52f), 30, Cream, true);
                badge.alignment = TextAnchor.MiddleLeft;
                AddLabelOutline(badge, PlumInk, 2);
                var sample = AddArt(Rect("Icono de premio", legendCard, position - new Vector2(114f, 0f), Vector2.one * 48f),
                    WheelArtwork(i), Color.white);
                sample.color = Color.Lerp(WheelPalette[i], Color.white, .80f);
            }

            // Bottom Thumb-Zone Controls: seed info + huge Daily & Seed Spin buttons!
            _wheelStatus = Label("Saldo de semillas", bottomDock, "", new Vector2(0f, 68f), new Vector2(968f, 76f), 27, Cream, true);
            _wheelStatus.resizeTextMinSize = 18;
            _wheelStatus.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(_wheelStatus, PlumInk, 2);

            _dailyWheelButton = MakeButton("Giro diario de tómbola", bottomDock, new Vector2(-246f, -38f), new Vector2(468f, 108f),
                Saffron, StartDailyWheel, out _dailyWheelLabel);
            _dailyWheelLabel.resizeTextMaxSize = 35;
            _wheelButton = MakeButton("Girar o parar tómbola", bottomDock, new Vector2(246f, -38f), new Vector2(468f, 108f),
                Moss, PlayWheel, out _wheelButtonLabel);
            _wheelButtonLabel.resizeTextMaxSize = 35;

            _wheelRewardPanel = HubDestination("Premio de la tómbola", out var panel);
            AddClose("Cerrar premio de tómbola", panel, 438, 803, CloseWheelReward);
            Label("Resultado", panel, "¡Ganaste!", new Vector2(0, 300), new Vector2(780, 107), 73, Cream, true);
            _wheelSpark = AddArt(Rect("Destello cuadro por cuadro", panel, new Vector2(0, 95), Vector2.one * 565), null, Color.white);
            _wheelRewardIcon = AddArt(Rect("Ilustración del premio", panel, new Vector2(0, 97), Vector2.one * 218), null, Color.white);
            _wheelRewardTitle = Label("Premio", panel, "", new Vector2(0, -118), new Vector2(810, 101), 59, HubAmber, true);
            Label("Destino del premio", panel, "Premio añadido al inventario", new Vector2(0, -216), new Vector2(788, 70), 32, Cream);
            MakeButton("Aceptar premio de tómbola", panel, new Vector2(0, -342), new Vector2(732, 104),
                Saffron, CloseWheelReward, out var done);
            done.text = "Continuar";
        }

        private Texture2D WheelArtwork(int prize) => prize == 1
            ? StoryImage("Lodge/OrchardFruit0") ?? V2Tex(WheelIcons[prize])
            : V2Tex(WheelIcons[prize]);

        private void ResetWheel()
        {
            _wheelPhase = WheelPhase.Ready;
            _dailyWheel = false;
            _wheelRewardPanel.gameObject.SetActive(false);
            DrawWheel(0, false);
            RefreshWheel();
        }

        private void CloseWheelReward()
        {
            if (_wheelRewardPanel.gameObject.activeSelf && _profile.orchardWheel?.state == OrchardSpinState.Awarded)
            {
                _profile.orchardWheel.state = OrchardSpinState.Seen;
                SaveProfile();
            }
            _wheelRewardPanel.gameObject.SetActive(false);
            RefreshWheel();
        }

        private void RestoreWheelReceipt()
        {
            var receipt = _profile.orchardWheel;
            if (receipt?.Unseen != true) return;
            if (receipt.state == OrchardSpinState.Aiming) AwardWheelPrize(receipt.sector);
            DrawWheel(receipt.sector * 60f, false);
            FinishWheel();
        }

        private void RefreshWheel()
        {
            var progress = _profile.journey;
            bool canPlayDaily = _profile.localContent.wheelFreeDay < UtcDay();
            bool ready = _wheelPhase == WheelPhase.Ready && _profile.orchardWheel?.Unseen != true;
            _dailyWheelButton.interactable = canPlayDaily && ready;
            _dailyWheelLabel.text = canPlayDaily ? "Giro gratis" : "Giro diario usado";
            _wheelButton.interactable = !_dailyWheel && (_wheelPhase == WheelPhase.Spinning ||
                (ready && progress.tickets > 0));
            _wheelButtonLabel.text = _wheelPhase == WheelPhase.Spinning ? "Detener rueda" : "Girar · 1 semilla";
            _wheelStatus.text = _wheelPhase switch
            {
                WheelPhase.Spinning => "Toca Detener rueda para elegir el sector.",
                WheelPhase.Settling => "La rueda está frenando…",
                _ => $"{progress.tickets} semillas · Giro gratis: 1 de 6 por premio · Con semilla, detén cuando quieras."
            };
        }

        private void PlayWheel()
        {
            if (_dailyWheel || _wheelPhase == WheelPhase.Settling) return;
            if (_wheelPhase == WheelPhase.Spinning)
            {
                float sectorAngle = Mathf.Round(_wheelAngle / 60) * 60;
                _wheelPrize = SectorAt(sectorAngle);
                if (!AwardWheelPrize(_wheelPrize)) return;
                StartWheelSettlement(sectorAngle + (sectorAngle - _wheelAngle < 45 ? 360 : 0), 1.15f);
                return;
            }
            int automaticSector = SectorAt(_wheelAngle + SeedWheelTravel(7f));
            if (!OrchardWheelReceipt.Reserve(_profile, 0, automaticSector)) return;
            SaveProfile();
            _wheelPhase = WheelPhase.Spinning;
            _wheelFrom = _wheelAngle;
            _wheelStart = Time.unscaledTime;
            RefreshWheel();
        }

        private void StartDailyWheel()
        {
            if (_wheelPhase != WheelPhase.Ready) return;
            int day = UtcDay();
            string owner = _profile.identity?.IsNovvinLinked == true ? _profile.identity.novvinAccountId : _profile.playerId;
            _wheelPrize = OrchardWheelReceipt.DailySector(owner, day);
            if (!OrchardWheelReceipt.Reserve(_profile, day, _wheelPrize)) return;
            if (!AwardWheelPrize(_wheelPrize)) return;
            _dailyWheel = true;
            float next = _wheelAngle + 1080 + Mathf.Repeat(_wheelPrize * 60 - _wheelAngle, 360);
            StartWheelSettlement(next, 2.7f);
        }

        private void StartWheelSettlement(float angle, float time)
        {
            _wheelPhase = WheelPhase.Settling;
            _wheelFrom = _wheelAngle;
            _wheelTo = angle;
            _wheelDuration = time;
            _wheelStart = Time.unscaledTime;
            RefreshWheel();
        }

        private void DrawWheel(float angle, bool sound)
        {
            _wheelAngle = angle;
            _wheelRotor.localRotation = Quaternion.Euler(0, 0, angle);
            for (int i = 0; i < _wheelRotorIcons.Length; i++)
                _wheelRotorIcons[i].rectTransform.localRotation = Quaternion.Euler(0, 0, -angle);
            int step = Mathf.FloorToInt(angle / 60 + .5f);
            if (sound && step != _wheelTick) _audioManager?.PlaySfx("sfx_wheel_tick", .7f, .03f);
            _wheelTick = step;
        }

        private void FinishWheel()
        {
            _wheelPhase = WheelPhase.Ready;
            _dailyWheel = false;
            if (_profile.orchardWheel?.state != OrchardSpinState.Awarded) return;
            _wheelPrize = _profile.orchardWheel.sector;
            RefreshWheel();
            _audioManager?.PlaySfx("sfx_wheel_win", .92f, .04f);
            _wheelRewardTitle.text = WheelPrizes[_wheelPrize];
            _wheelRewardIcon.texture = WheelArtwork(_wheelPrize);
            _wheelRewardStart = Time.unscaledTime;
            var spark = _stripLib.Get("defeat_firefly");
            FrameStripLibrary.ApplyFrame(_wheelSpark, spark, 0);
            _wheelSpark.gameObject.SetActive(spark != null);
            _wheelRewardPanel.SetAsLastSibling();
            _wheelRewardPanel.gameObject.SetActive(true);
        }

        private static int SectorAt(float angle) => Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 60f) % WheelPrizes.Length;

        private static float SeedWheelTravel(float age)
        {
            float ramp = Mathf.Min(age, .36f);
            return 430f * ramp * ramp + Mathf.Max(0f, age - ramp) * 310f;
        }

        private bool AwardWheelPrize(int sector)
        {
            _profile.gold = _economy.permanentGold;
            if (!OrchardWheelReceipt.Award(_profile, sector)) return false;
            _economy.permanentGold = _profile.gold;
            SaveProfile();
            RefreshHud();
            return true;
        }

        private void AnimateOrchardWheel(float now)
        {
            if (_wheelRewardPanel.gameObject.activeSelf && _wheelSpark.gameObject.activeSelf)
            {
                float reveal = (now - _wheelRewardStart) / .8f;
                FrameStripLibrary.ApplyNormalized(_wheelSpark, _stripLib.Get("defeat_firefly"), reveal);
                if (reveal >= 1f) _wheelSpark.gameObject.SetActive(false);
            }
            if (_wheelPhase == WheelPhase.Ready) return;
            float age = Mathf.Max(0, now - _wheelStart);
            if (_wheelPhase == WheelPhase.Spinning)
            {
                DrawWheel(_wheelFrom + SeedWheelTravel(Mathf.Min(age, 7f)), true);
                if (age >= 7) PlayWheel();
                return;
            }
            float t = Mathf.Clamp01(age / _wheelDuration);
            float ease = _dailyWheel ? Mathf.SmoothStep(0, 1, t) : 1 - (1 - t) * (1 - t);
            DrawWheel(Mathf.Lerp(_wheelFrom, _wheelTo, ease), true);
            if (t >= 1) FinishWheel();
        }
    }
}
