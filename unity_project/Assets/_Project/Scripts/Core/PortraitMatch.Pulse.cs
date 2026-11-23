using System;
using CapyMergeDefense.Combat;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private const float PulseCooldown = 14f;
        private const float PulseRadius = 1.55f;
        private Texture2D _pulseTexture;
        private RectTransform _pulseEffect;
        private RawImage _pulseArt, _aimRadius;
        private RectTransform _aimInstructions;
        private Button _pulseButton;
        private Text _pulseLabel;
        private GameObject _aimSurface;
        private float _pulseRemaining, _pulseEffectAge;
        private bool _aiming;

        private void CreateAimControls()
        {
            _pulseEffect = Rect("Onda termal", _battleWorld, Vector2.zero, Vector2.one * (PulseRadius * 200));
            _pulseArt = AddArt(_pulseEffect, null, Mint);
            _pulseEffect.gameObject.SetActive(false);
            var aimArea = Rect("Apuntar pulso", _battle, new Vector2(0, 75), new Vector2(1060, 1246));
            aimArea.gameObject.AddComponent<Image>().color = new Color(.10f, .31f, .33f, .14f);
            _aimSurface = aimArea.gameObject;
            _aimSurface.AddComponent<ThermalPulseInput>().Initialize(_battle, CastPulse);
            _aimSurface.SetActive(false);
            _aimRadius = AddArt(Rect("Radio del pulso", aimArea, Vector2.zero, Vector2.one * (PulseRadius * 200)),
                _pulseTexture ?? CreateRingTexture(), new Color(.49f, 1f, .91f, .80f));
            _aimRadius.gameObject.SetActive(false);
            _aimInstructions = HubCard("Ayuda para apuntar", _battle, new Vector2(0, -533), new Vector2(925, 97), HubCoal, HubAmber);
            Label("Objetivo del pulso", _aimInstructions, "Toca un grupo de invasores", new Vector2(0, 18), new Vector2(807, 39), 34, GoldStar, true);
            Label("Efecto del pulso", _aimInstructions, "Daña y frena en un área · Interrumpe el rugido", new Vector2(0, -21), new Vector2(810, 35), 27, Parchment);
            _aimInstructions.gameObject.SetActive(false);
            _pulseButton = MakeCombatButton("Pulso termal", _battle, new Vector2(304, -762), new Vector2(316, 126), Clay,
                TogglePulse, out _pulseLabel);
        }

        private void ResetPulse()
        {
            _pulseRemaining = 0;
            CancelAim();
            _pulseEffect.gameObject.SetActive(false);
        }

        private void CancelAim()
        {
            _aiming = false;
            _aimSurface.SetActive(false);
            _aimInstructions.gameObject.SetActive(false);
        }

        private void TogglePulse()
        {
            if (!_playing || _matchPaused || BattleLessonHoldsWaves || DailyPulseBlocked || _pulseRemaining > 0) return;
            _aiming = !_aiming;
            _aimSurface.SetActive(_aiming);
            _aimInstructions.gameObject.SetActive(_aiming);
            _status.text = _aiming ? "" : "Pulso listo para usar.";
            RefreshAimPreview();
            RefreshPulse();
        }

        internal bool CastPulse(Vector2 center)
        {
            if (!_aiming || !_playing || _matchPaused || _pulseRemaining > 0) return false;
            CancelAim();
            _pulseRemaining = PulseCooldown;
            ClearAllMudSlows();
            int hit = 0;
            foreach (var enemy in _targets)
            {
                if (!enemy.gameObject.activeSelf || ((Vector2)enemy.transform.localPosition - center).sqrMagnitude > PulseRadius * PulseRadius)
                    continue;
                enemy.ApplyStun(enemy.isBoss ? .45f : 1.75f);
                if (enemy.isBoss) InterruptRoar(enemy);
                enemy.TakeDamage(Mathf.Min(enemy.maxHp * (enemy.isBoss ? .09f : .28f), 46 + 6 * _wave.currentWave));
                hit++;
            }
            PlayCue(1);
            ShowPulseEffect(center * 100);
            CheckLessonPulse(hit);
            _status.text = hit switch
            {
                0 => "El pulso cayó lejos de los enemigos.",
                1 => "Pulso termal · 1 enemigo alcanzado",
                _ => $"Pulso termal · {hit} enemigos alcanzados"
            };
            RefreshPulse();
            return true;
        }

        private void ShowPulseEffect(Vector2 center)
        {
            if (_pulseArt.texture == null) _pulseArt.texture = _pulseTexture ?? CreateRingTexture();
            _pulseEffect.anchoredPosition = center;
            _pulseEffectAge = 0;
            _pulseEffect.localScale = Vector3.one * .2f;
            _pulseArt.color = Mint;
            _pulseEffect.gameObject.SetActive(true);
        }

        private Texture2D CreateRingTexture()
        {
            const int size = 96;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * (size / 2f));
                    float strength = Mathf.Max(1 - Mathf.Abs(r - 42) / 3f, .53f * (1 - Mathf.Abs(r - 33) / 4f));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(strength)));
                }
            }
            _pulseTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            _pulseTexture.SetPixels32(pixels);
            _pulseTexture.Apply(false, true);
            return _pulseTexture;
        }

        private void RefreshAimPreview()
        {
            if (!_aiming) return;
            EnemyEntity target = _activeBoss;
            if (target == null || !target.gameObject.activeSelf || _bossTelegraphCountdown <= 0)
                target = _targets.Find(enemy => enemy.gameObject.activeSelf);
            _aimRadius.gameObject.SetActive(target != null);
            if (target == null) return;
            Vector3 local = _aimSurface.transform.InverseTransformPoint(_battleWorld.TransformPoint(target.transform.localPosition * 100));
            _aimRadius.rectTransform.anchoredPosition = local;
        }

        private void AnimatePulse(float delta)
        {
            RefreshAimPreview();
            if (!_pulseEffect.gameObject.activeSelf) return;
            _pulseEffectAge += delta;
            float fade = Mathf.Clamp01(_pulseEffectAge / .47f);
            _pulseEffect.localScale = Vector3.one * Mathf.Lerp(.20f, 1.18f, fade);
            _pulseArt.color = new Color(.51f, .97f, .87f, .86f * (1 - fade));
            if (fade >= 1) _pulseEffect.gameObject.SetActive(false);
        }

        private void RefreshPulse()
        {
            _pulseButton.interactable = _playing && !_matchPaused && !BattleLessonHoldsWaves &&
                !DailyPulseBlocked && _pulseRemaining <= 0;
            _pulseLabel.text = DailyPulseBlocked ? "Pulso bloqueado" : _aiming ? "× Cancelar" :
                _pulseRemaining > 0 ? $"Pulso · {Mathf.CeilToInt(_pulseRemaining)} s" : "Pulso termal";
        }
    }

    internal sealed class ThermalPulseInput : MonoBehaviour, IPointerClickHandler
    {
        private RectTransform _battle;
        private Func<Vector2, bool> _cast;

        internal void Initialize(RectTransform battle, Func<Vector2, bool> cast)
        {
            _battle = battle;
            _cast = cast;
        }

        public void OnPointerClick(PointerEventData pointer)
        {
            if (pointer.button == PointerEventData.InputButton.Left &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_battle, pointer.position, pointer.pressEventCamera, out Vector2 hit))
                _cast(hit / 100);
        }
    }
}
