using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Biome-aware atmosphere engine (Antigravity + Codex v1.2+ joint polish):
    /// Adapts arena modular props, rune stone pads, and pooled GPU-clipped weather particles
    /// (snowflakes in Valle Nevado, golden canyon dust in Desierto, fireflies in Selva,
    /// spring motes in Aguas de Junco) so every biome feels authentically alive and cohesive.
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private enum BiomeWeatherKind { SpringMotes, Snow, DesertDust, JungleFireflies, VolcanicEmbers, EclipseStardust }

        private sealed class WeatherMote
        {
            public RawImage Image;
            public Vector2 Anchor;
            public float SpeedY;
            public float DriftX;
            public float Phase;
            public float BaseSize;
        }

        private readonly List<RawImage> _seatStones = new List<RawImage>(12);
        private readonly List<RawImage> _arenaWaterStreams = new List<RawImage>(4);
        private readonly List<RawImage> _arenaWillows = new List<RawImage>(4);
        private readonly List<RawImage> _arenaSummerFlora = new List<RawImage>(8);
        private readonly List<WeatherMote> _weatherMotes = new List<WeatherMote>(18);
        private RectTransform _biomeWeatherLayer;
        private Texture2D _weatherDotTex;
        private BiomeWeatherKind _activeWeather = BiomeWeatherKind.SpringMotes;

        private void EnsureBiomeWeatherLayer()
        {
            if (_biomeWeatherLayer != null || _battleWorld == null) return;
            _biomeWeatherLayer = Rect("Clima de bioma", _battleWorld, Vector2.zero, Vector2.zero);
            if (_weatherDotTex == null)
            {
                const int size = 32;
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * (size * 0.5f)) / (size * 0.5f);
                        byte a = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(1f - Mathf.SmoothStep(0.15f, 1f, d)));
                        px[y * size + x] = new Color32(255, 255, 255, a);
                    }
                }
                _weatherDotTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                _weatherDotTex.SetPixels32(px);
                _weatherDotTex.Apply(false, true);
            }

            for (int i = 0; i < 18; i++)
            {
                float x = VisualRange(-485f, 485f);
                float y = VisualRange(-440f, 520f);
                float sz = VisualRange(12f, 24f);
                var img = AddArt(Rect("ParticulaClima_" + i, _biomeWeatherLayer, new Vector2(x, y), Vector2.one * sz),
                    _weatherDotTex, Color.clear);
                _weatherMotes.Add(new WeatherMote
                {
                    Image = img,
                    Anchor = new Vector2(x, y),
                    SpeedY = VisualRange(0.06f, 0.14f),
                    DriftX = VisualRange(28f, 74f),
                    Phase = VisualRange(0f, 6.28f),
                    BaseSize = sz
                });
            }
        }

        private void ApplyBiomeAtmosphere(DefenseMode mode)
        {
            EnsureBiomeWeatherLayer();

            bool isFrost = mode == DefenseMode.Frost;
            bool isVolcano = _mode == DefenseMode.Campaign && Data.JourneyRules.Region(_routeLevel) == 4;
            bool isEclipse = (_mode == DefenseMode.Campaign && Data.JourneyRules.Region(_routeLevel) >= 5) || _mode == DefenseMode.EclipseTower;
            bool isDesert = mode == DefenseMode.Desert && !isVolcano && !isEclipse;
            bool isJungle = mode == DefenseMode.Jungle;

            // 1. Tint rune stone placement pads to harmonize with each biome's ground
            Color stoneTint = isEclipse
                ? new Color(0.70f, 0.56f, 0.96f, 0.92f)
                : isVolcano
                    ? new Color(0.95f, 0.58f, 0.42f, 0.92f)
                    : isFrost
                        ? new Color(0.68f, 0.87f, 0.99f, 0.88f)
                        : isDesert
                            ? new Color(0.96f, 0.77f, 0.54f, 0.88f)
                            : isJungle
                                ? new Color(0.76f, 0.93f, 0.78f, 0.90f)
                                : new Color(1f, 1f, 1f, 0.92f);

            foreach (RawImage stone in _seatStones)
                if (stone != null) stone.color = stoneTint;

            // 2. Match the animated border props to the terrain.
            bool showWater = !isFrost && !isDesert && !isJungle && !isVolcano && !isEclipse;
            bool showWillows = !isDesert && !isVolcano;
            bool showFlora = !isFrost && !isDesert && !isVolcano && !isEclipse;

            Color willowTint = isEclipse
                ? new Color(0.68f, 0.52f, 0.96f, 0.86f)
                : isFrost
                    ? new Color(0.74f, 0.92f, 1f, 0.86f)
                    : isJungle
                        ? new Color(0.68f, 0.96f, 0.76f, 0.95f)
                        : Color.white;

            Color floraTint = isJungle
                ? new Color(0.74f, 0.94f, 0.80f, 0.95f)
                : Color.white;

            foreach (RawImage stream in _arenaWaterStreams)
                if (stream != null) stream.gameObject.SetActive(showWater);

            foreach (RawImage willow in _arenaWillows)
            {
                if (willow == null) continue;
                willow.gameObject.SetActive(showWillows);
                willow.color = willowTint;
            }

            foreach (RawImage flora in _arenaSummerFlora)
            {
                if (flora == null) continue;
                flora.gameObject.SetActive(showFlora && (!isJungle || flora.name != "PropMushrooms"));
                flora.color = floraTint;
            }

            // 3. Configure pooled biome weather particle style
            _activeWeather = isEclipse ? BiomeWeatherKind.EclipseStardust
                : isVolcano ? BiomeWeatherKind.VolcanicEmbers
                : isFrost ? BiomeWeatherKind.Snow
                : isDesert ? BiomeWeatherKind.DesertDust
                : isJungle ? BiomeWeatherKind.JungleFireflies
                : BiomeWeatherKind.SpringMotes;

            if (_biomeWeatherLayer != null)
            {
                _biomeWeatherLayer.SetAsLastSibling();
                AnimateBiomeWeather(Time.unscaledTime);
            }
        }

        private void AnimateBiomeWeather(float now)
        {
            if (_battle == null || !_battle.gameObject.activeSelf || _weatherMotes.Count == 0) return;

            for (int i = 0; i < _weatherMotes.Count; i++)
            {
                WeatherMote m = _weatherMotes[i];
                if (m.Image == null) continue;

                if (_activeWeather == BiomeWeatherKind.Snow)
                {
                    float cycle = Mathf.Repeat(now * m.SpeedY + m.Phase * 0.16f, 1f);
                    float x = m.Anchor.x + Mathf.Sin(now * 1.5f + m.Phase) * m.DriftX;
                    float y = 520f - cycle * 960f;
                    m.Image.rectTransform.anchoredPosition = new Vector2(x, y);
                    m.Image.rectTransform.sizeDelta = Vector2.one * (m.BaseSize * 0.95f);
                    m.Image.color = new Color(0.90f, 0.97f, 1f, Mathf.Sin(cycle * Mathf.PI) * 0.82f);
                }
                else if (_activeWeather == BiomeWeatherKind.DesertDust)
                {
                    float cycle = Mathf.Repeat(now * (m.SpeedY * 1.25f) + m.Phase * 0.16f, 1f);
                    float x = -500f + cycle * 1000f;
                    float y = m.Anchor.y + Mathf.Sin(now * 1.8f + m.Phase) * 34f;
                    m.Image.rectTransform.anchoredPosition = new Vector2(x, y);
                    m.Image.rectTransform.sizeDelta = Vector2.one * (m.BaseSize * 0.85f);
                    m.Image.color = new Color(1f, 0.85f, 0.52f, Mathf.Sin(cycle * Mathf.PI) * 0.52f);
                }
                else if (_activeWeather == BiomeWeatherKind.JungleFireflies)
                {
                    bool active = i < 14;
                    m.Image.gameObject.SetActive(active);
                    if (!active) continue;
                    float x = m.Anchor.x + Mathf.Sin(now * 0.9f + m.Phase) * (m.DriftX * 0.9f);
                    float y = m.Anchor.y + Mathf.Cos(now * 1.25f + m.Phase * 1.3f) * 44f;
                    float pulse = 0.25f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(now * 2.8f + m.Phase), 2f);
                    m.Image.rectTransform.anchoredPosition = new Vector2(x, y);
                    m.Image.rectTransform.sizeDelta = Vector2.one * (m.BaseSize * (0.9f + 0.3f * pulse));
                    m.Image.color = i % 3 == 0
                        ? new Color(0.24f, 0.96f, 0.86f, pulse)
                        : new Color(1f, 0.92f, 0.44f, pulse);
                }
                else if (_activeWeather == BiomeWeatherKind.VolcanicEmbers)
                {
                    m.Image.gameObject.SetActive(true);
                    float cycle = Mathf.Repeat(now * (m.SpeedY * 1.45f) + m.Phase * 0.16f, 1f);
                    float x = m.Anchor.x + Mathf.Sin(now * 2.2f + m.Phase) * (m.DriftX * 0.8f);
                    float y = -440f + cycle * 980f;
                    m.Image.rectTransform.anchoredPosition = new Vector2(x, y);
                    m.Image.rectTransform.sizeDelta = Vector2.one * (m.BaseSize * 0.88f);
                    m.Image.color = i % 2 == 0
                        ? new Color(1f, 0.44f, 0.14f, Mathf.Sin(cycle * Mathf.PI) * 0.86f)
                        : new Color(1f, 0.78f, 0.22f, Mathf.Sin(cycle * Mathf.PI) * 0.76f);
                }
                else if (_activeWeather == BiomeWeatherKind.EclipseStardust)
                {
                    m.Image.gameObject.SetActive(true);
                    float x = m.Anchor.x + Mathf.Cos(now * 0.8f + m.Phase) * (m.DriftX * 0.95f);
                    float y = m.Anchor.y + Mathf.Sin(now * 1.1f + m.Phase * 1.4f) * 52f;
                    float twinkle = 0.25f + 0.72f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(now * 3.2f + m.Phase), 2f);
                    m.Image.rectTransform.anchoredPosition = new Vector2(x, y);
                    m.Image.rectTransform.sizeDelta = Vector2.one * (m.BaseSize * (0.75f + 0.4f * twinkle));
                    m.Image.color = i % 3 == 0
                        ? new Color(0.86f, 0.46f, 1f, twinkle)
                        : new Color(0.45f, 0.92f, 1f, twinkle);
                }
                else // Subtle warm spring motes in Aguas de Junco
                {
                    bool active = i < 10;
                    m.Image.gameObject.SetActive(active);
                    if (!active) continue;
                    float cycle = Mathf.Repeat(now * (m.SpeedY * 0.7f) + m.Phase * 0.16f, 1f);
                    float x = m.Anchor.x + Mathf.Sin(now * 1.1f + m.Phase) * 38f;
                    float y = -420f + cycle * 900f;
                    m.Image.rectTransform.anchoredPosition = new Vector2(x, y);
                    m.Image.rectTransform.sizeDelta = Vector2.one * (m.BaseSize * 0.72f);
                    m.Image.color = new Color(0.75f, 0.98f, 0.92f, Mathf.Sin(cycle * Mathf.PI) * 0.34f);
                }

                if (_activeWeather == BiomeWeatherKind.Snow || _activeWeather == BiomeWeatherKind.DesertDust)
                    m.Image.gameObject.SetActive(true);
            }
        }
    }
}
