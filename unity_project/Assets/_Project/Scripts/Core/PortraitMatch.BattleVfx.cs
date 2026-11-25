using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Commercial Battle VFX system: illustrated projectiles, jagged chain-lightning arcs,
    /// floating damage/crit/mana callouts, AoE rings, boss attack telegraphing, and screen shake.
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private sealed class FloatingText
        {
            public Text Label;
            public Vector2 Origin;
            public float Started;
            public float Duration;
            public float PeakScale;
        }

        private sealed class ChainSegment
        {
            public RawImage Line;
            public float Started;
        }

        private sealed class RingBurst
        {
            public RawImage Image;
            public float Started;
            public float Duration;
            public float TargetSize;
            public Color Tint;
        }

        private readonly List<FloatingText> _floaters = new List<FloatingText>(28);
        private readonly List<ChainSegment> _chains = new List<ChainSegment>(24);
        private readonly List<RingBurst> _rings = new List<RingBurst>(16);
        private readonly List<(RawImage Image, Vector2 From, Vector2 To, float Started)> _mergeArcs = new List<(RawImage, Vector2, Vector2, float)>(4);
        private readonly System.Random _visualRandom = new System.Random();

        internal void SpawnMergeConvergenceGhost(int fromSlot, int toSlot, Texture2D portrait)
        {
            if (_battle == null || portrait == null) return;
            EnsureVfxLayers();
            Vector2 fromPos = SlotCenter(fromSlot);
            Vector2 toPos = SlotCenter(toSlot);
            var ghost = AddArt(Rect("EstelaFusion", _vfxFrontLayer, fromPos, Vector2.one * 124f), portrait, new Color(1f, 0.94f, 0.72f, 0.92f));
            ghost.preserveAspect = true;
            _mergeArcs.Add((ghost, fromPos, toPos, Time.time));
        }

        private float VisualRange(float min, float max) => min + (max - min) * (float)_visualRandom.NextDouble();

        private int _floaterCursor, _chainCursor, _ringCursor;
        private RectTransform _vfxFrontLayer;
        private float _shakeRemaining;
        private float _shakeMagnitude;

        private void EnsureVfxLayers()
        {
            if (_vfxFrontLayer != null) return;
            _vfxFrontLayer = Rect("VFX de combate", _battleWorld, Vector2.zero, Vector2.zero);
        }

        private void TriggerScreenShake(float duration, float pixels)
        {
            if (_effectsQuality == 0) return;
            if (_effectsQuality == 1) pixels *= .5f;
            _shakeRemaining = Mathf.Max(_shakeRemaining, duration);
            _shakeMagnitude = Mathf.Max(_shakeMagnitude, pixels);
        }

        private void SpawnFloatingText(Vector2 at, string message, Color color, int size = 34, float duration = 0.65f, float peakScale = 1.25f)
        {
            if (_battle == null) return;
            EnsureVfxLayers();
            FloatingText item;
            if (_floaters.Count < 28)
            {
                Text lbl = Label("PopText", _vfxFrontLayer, message, at, new Vector2(220, 56), size, color, true);
                AddLabelOutline(lbl, PlumInk, 2);
                item = new FloatingText { Label = lbl };
                _floaters.Add(item);
            }
            else
            {
                item = _floaters[_floaterCursor++ % _floaters.Count];
            }

            item.Origin = at + new Vector2(VisualRange(-28f, 28f), VisualRange(8f, 28f));
            item.Started = Time.time;
            item.Duration = duration;
            item.PeakScale = peakScale;
            item.Label.text = message;
            item.Label.fontSize = item.Label.resizeTextMaxSize = size;
            item.Label.color = color;
            item.Label.rectTransform.anchoredPosition = item.Origin;
            item.Label.gameObject.SetActive(true);
        }

        private void SpawnRingBurst(Vector2 at, Color tint, float targetSize = 180f, float duration = 0.36f)
        {
            if (_battle == null) return;
            EnsureVfxLayers();
            RingBurst burst;
            if (_rings.Count < 16)
            {
                var img = AddArt(Rect("OndaVFX", _vfxFrontLayer, at, Vector2.one * 32), _pulseTexture ?? CreateRingTexture(), tint);
                burst = new RingBurst { Image = img };
                _rings.Add(burst);
            }
            else
            {
                burst = _rings[_ringCursor++ % _rings.Count];
            }
            if (burst.Image.texture == null) burst.Image.texture = _pulseTexture ?? CreateRingTexture();
            burst.Started = Time.time;
            burst.Duration = duration;
            burst.TargetSize = targetSize;
            burst.Tint = tint;
            burst.Image.rectTransform.anchoredPosition = at;
            burst.Image.rectTransform.sizeDelta = Vector2.one * 32f;
            burst.Image.color = tint;
            burst.Image.gameObject.SetActive(true);
        }

        private void SpawnChainLightning(Vector3 fromWorld, Vector3 toWorld)
        {
            if (_battle == null) return;
            EnsureVfxLayers();
            Vector2 a = (Vector2)fromWorld * 100f;
            Vector2 b = (Vector2)toWorld * 100f;
            Vector2 mid = (a + b) * 0.5f + Vector2.Perpendicular((b - a).normalized) * VisualRange(-22f, 22f);
            DrawBoltSegment(a, mid);
            DrawBoltSegment(mid, b);
        }

        private void DrawBoltSegment(Vector2 start, Vector2 end)
        {
            ChainSegment seg;
            if (_chains.Count < 24)
            {
                var img = AddArt(Rect("Rayo", _vfxFrontLayer, Vector2.zero, new Vector2(40, 10)), null, NovvinAqua);
                var outline = img.gameObject.AddComponent<Outline>();
                outline.effectColor = Color.white;
                outline.effectDistance = new Vector2(1.5f, -1.5f);
                seg = new ChainSegment { Line = img };
                _chains.Add(seg);
            }
            else
            {
                seg = _chains[_chainCursor++ % _chains.Count];
            }
            Vector2 delta = end - start;
            float dist = delta.magnitude;
            RectTransform rt = seg.Line.rectTransform;
            rt.anchoredPosition = (start + end) * 0.5f;
            rt.sizeDelta = new Vector2(Mathf.Max(14f, dist), 8f);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            seg.Line.color = NovvinAqua;
            seg.Started = Time.time;
            rt.gameObject.SetActive(true);
        }

        private void OnUnitHitDetail(Vector3 from, Vector3 to, string unitId, float damage, bool isCrit, bool isStunWave)
        {
            Vector2 impactPos = (Vector2)to * 100f;
            int dmgInt = Mathf.Max(1, Mathf.RoundToInt(damage));
            _audioManager?.PlaySfx("sfx_enemy_hit", isCrit ? 0.60f : 0.34f, 0.12f, minCooldown: 0.065f);
            if (isCrit)
            {
                SpawnFloatingText(impactPos, $"¡CRIT {dmgInt}!", GoldStar, 42, 0.80f, 1.42f);
                SpawnRingBurst(impactPos, GoldStar, 200f, 0.34f);
                TriggerScreenShake(0.14f, 8f);
            }
            else
            {
                Color c = unitId switch
                {
                    "capi_pyro" => Clay,
                    "capi_frost" => NovvinAqua,
                    "capi_lightning" => GoldStar,
                    "capi_solar_valkyrie" => Saffron,
                    _ => Cream
                };
                SpawnFloatingText(impactPos, "-" + dmgInt, c, 28, 0.52f, 1.12f);
            }

            if (unitId == "capi_pyro")
                SpawnRingBurst(impactPos, new Color(1f, 0.54f, 0.24f, 0.85f), 255f, 0.30f);
            else if (unitId == "capi_frost")
                SpawnRingBurst(impactPos, new Color(0.42f, 0.94f, 1f, 0.78f), 140f, 0.28f);
            else if (unitId == "capi_wind_totem")
                SpawnRingBurst(impactPos, new Color(0.44f, 0.96f, 0.90f, 0.82f), 150f, 0.26f);
            else if (unitId == "capi_alchemist")
                SpawnRingBurst(impactPos, new Color(0.55f, 0.96f, 0.58f, 0.80f), 145f, 0.26f);
            else if (isStunWave)
            {
                SpawnRingBurst(impactPos, Saffron, 310f, 0.42f);
                SpawnFloatingText(impactPos + Vector2.up * 24, "¡ATURDIDO!", GoldStar, 36, 0.75f, 1.3f);
                TriggerScreenShake(0.18f, 11f);
            }
        }

        private void StyleProjectileVisual(AttackEffect effect, string role)
        {
            Texture2D tex = role switch
            {
                "capi_archer" => V2Tex("VFX/ProjArrow"),
                "capi_pyro" => V2Tex("VFX/ProjFire"),
                "capi_frost" => V2Tex("VFX/ProjFrost"),
                "capi_wind_totem" => V2Tex("VFX/ProjFrost"),
                "capi_alchemist" => V2Tex("VFX/ProjFire"),
                "capi_solar_valkyrie" => V2Tex("VFX/ProjSolar"),
                "capi_lightning" => V2Tex("VFX/ProjLightning"),
                _ => null
            };
            effect.Image.texture = tex;
            if (tex != null)
            {
                effect.Image.color = role switch
                {
                    "capi_wind_totem" => NovvinAqua,
                    "capi_alchemist" => Mint,
                    _ => Color.white
                };
                effect.Image.rectTransform.sizeDelta = role == "capi_archer"
                    ? new Vector2(76, 30)
                    : role == "capi_solar_valkyrie"
                        ? new Vector2(88, 72)
                        : new Vector2(68, 44);
            }
            else
            {
                effect.Image.rectTransform.sizeDelta = new Vector2(36, 10);
                effect.Image.color = role switch
                {
                    "capi_pyro" => Copper,
                    "capi_frost" => NovvinAqua,
                    "capi_wind_totem" => NovvinAqua,
                    "capi_alchemist" => Mint,
                    "capi_lightning" => GoldStar,
                    "marsh_slinger" => Lilac,
                    _ => Cream
                };
            }
        }

        private void AnimateBattleVfx(float now)
        {
            if (_shakeRemaining > 0f)
            {
                _shakeRemaining = Mathf.Max(0f, _shakeRemaining - Time.deltaTime);
                float mag = _shakeMagnitude * (_shakeRemaining > 0 ? 1f : 0f);
                Vector2 shake = mag > 0f
                    ? new Vector2(VisualRange(-mag, mag), VisualRange(-mag, mag)) : Vector2.zero;
                _battleWorld.anchoredPosition = ArenaCenter + shake;
                if (_shakeRemaining <= 0f)
                {
                    _shakeMagnitude = 0f;
                    _battleWorld.anchoredPosition = ArenaCenter;
                }
            }

            foreach (FloatingText item in _floaters)
            {
                if (!item.Label.gameObject.activeSelf) continue;
                float t = (now - item.Started) / item.Duration;
                if (t >= 1f) { item.Label.gameObject.SetActive(false); continue; }
                item.Label.rectTransform.anchoredPosition = item.Origin + Vector2.up * (t * 82f);
                float pop = t < 0.22f ? Mathf.Lerp(0.75f, item.PeakScale, t / 0.22f) : Mathf.Lerp(item.PeakScale, 0.92f, (t - 0.22f) / 0.78f);
                item.Label.rectTransform.localScale = Vector3.one * pop;
                Color c = item.Label.color;
                c.a = t > 0.65f ? 1f - (t - 0.65f) / 0.35f : 1f;
                item.Label.color = c;
            }

            foreach (ChainSegment seg in _chains)
            {
                if (!seg.Line.gameObject.activeSelf) continue;
                float t = (now - seg.Started) / 0.16f;
                if (t >= 1f) { seg.Line.gameObject.SetActive(false); continue; }
                Color c = Color.Lerp(Color.white, NovvinAqua, t);
                c.a = 1f - t;
                seg.Line.color = c;
            }

            foreach (RingBurst ring in _rings)
            {
                if (!ring.Image.gameObject.activeSelf) continue;
                float t = (now - ring.Started) / ring.Duration;
                if (t >= 1f) { ring.Image.gameObject.SetActive(false); continue; }
                float sz = Mathf.Lerp(34f, ring.TargetSize, Mathf.SmoothStep(0, 1, t));
                ring.Image.rectTransform.sizeDelta = Vector2.one * sz;
                Color c = ring.Tint;
                c.a *= (1f - t);
                ring.Image.color = c;
            }

            for (int i = _mergeArcs.Count - 1; i >= 0; i--)
            {
                var arc = _mergeArcs[i];
                if (arc.Image == null) { _mergeArcs.RemoveAt(i); continue; }
                float t = (now - arc.Started) / 0.14f;
                if (t >= 1f)
                {
                    Destroy(arc.Image.gameObject);
                    _mergeArcs.RemoveAt(i);
                    continue;
                }
                Vector2 pos = Vector2.Lerp(arc.From, arc.To, Mathf.SmoothStep(0f, 1f, t)) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 34f);
                arc.Image.rectTransform.anchoredPosition = pos;
                arc.Image.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.25f, t);
            }
        }

        private void ClearBattleVfx()
        {
            _shakeRemaining = 0f;
            _shakeMagnitude = 0f;
            if (_battle != null) _battleWorld.anchoredPosition = ArenaCenter;
            foreach (FloatingText item in _floaters) item.Label.gameObject.SetActive(false);
            foreach (ChainSegment seg in _chains) seg.Line.gameObject.SetActive(false);
            foreach (RingBurst ring in _rings) ring.Image.gameObject.SetActive(false);
            for (int i = _mergeArcs.Count - 1; i >= 0; i--)
                if (_mergeArcs[i].Image != null) Destroy(_mergeArcs[i].Image.gameObject);
            _mergeArcs.Clear();
        }
    }
}
