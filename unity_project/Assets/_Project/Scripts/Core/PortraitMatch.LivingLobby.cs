using System.Collections.Generic;
using CapyMergeDefense.Animation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Modular Living Environment Builder + Autonomous Lobby Capybara Behavior Machine.
    /// Places real independent animated nature props (trees/willows, swaying grass tufts,
    /// flower bushes, mushrooms, flickering lanterns, animated GPU water & waterfalls,
    /// fluttering butterflies, falling petals & thermal steam) in BOTH Lobby and Arenas,
    /// and drives authentic frame-by-frame Walk / Sleep / Play / Interact states for Lobby capybaras.
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private enum LobbyBehavior { Idle, Walk, Sleep, Play }

        private sealed class LivingCamper
        {
            public string Id;
            public RawImage Image;
            public RawImage Shadow;
            public FrameStripLibrary.Strip WalkStrip;
            public FrameStripLibrary.Strip SleepStrip;
            public FrameStripLibrary.Strip PlayStrip;
            public FrameStripLibrary.Strip IdleStrip;
            public Texture2D FallbackPortrait;
            public Texture2D CustomSkinTexture;
            public Vector2 Position;
            public Vector2 Target;
            public Vector2[] Waypoints;
            public LobbyBehavior State;
            public float StateTimer;
            public float StateAge;
            public float Facing = 1f;
            public float Speed;
            public float BaseSize;
            public bool CanSleep;
            public bool CanPlay;
        }

        private sealed class AmbientButterfly
        {
            public RawImage Image;
            public Vector2 Center;
            public float RadiusX, RadiusY, Speed, Phase;
        }

        private sealed class LanternGlow
        {
            public RawImage Halo;
            public float Phase;
        }

        private sealed class FallingPetal
        {
            public RawImage Image;
            public Vector2 Origin;
            public float SpeedY, DriftX, Seed;
        }

        private readonly FrameStripLibrary _stripLib = new FrameStripLibrary();
        private readonly List<LivingCamper> _livingCampers = new List<LivingCamper>(4);
        private readonly List<Material> _envMaterials = new List<Material>(24);
        private readonly List<AmbientButterfly> _butterflies = new List<AmbientButterfly>(4);
        private readonly List<LanternGlow> _lanternGlows = new List<LanternGlow>(8);
        private readonly List<FallingPetal> _petals = new List<FallingPetal>(12);
        private Shader _foliageWindShader;
        private Shader _water2DShader;
        private RectTransform _battleEnvLayer;
        private readonly List<RectTransform> _arenaNatureProps = new List<RectTransform>(16);

        private void InitEnvironmentShaders()
        {
            _foliageWindShader = Resources.Load<Shader>(Story + "Shaders/CapyFoliageWind");
            _water2DShader = Resources.Load<Shader>(Story + "Shaders/CapyWater2D");
        }

        private RawImage SpawnWindProp(Transform parent, string propKey, Vector2 pos, Vector2 size,
            float speed, float strength, float phase, bool anchorTop, bool flipX = false)
        {
            Texture2D tex = V2Tex("Props/" + propKey);
            if (tex == null) return null;
            var img = AddArt(Rect(propKey, parent, pos, size), tex, Color.white);
            img.preserveAspect = true;
            if (flipX) img.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            if (_foliageWindShader != null)
            {
                var mat = new Material(_foliageWindShader);
                mat.SetFloat("_WindSpeed", speed);
                mat.SetFloat("_WindStrength", strength);
                mat.SetFloat("_PhaseOffset", phase);
                mat.SetFloat("_AnchorTop", anchorTop ? 1f : 0f);
                img.material = mat;
                _envMaterials.Add(mat);
            }
            return img;
        }

        private RawImage SpawnWaterOverlay(Transform parent, string name, Vector2 pos, Vector2 size,
            bool isWaterfall, Vector2 flowDir, Color shallow, Color deep)
        {
            if (_water2DShader == null) return null;
            var img = AddArt(Rect(name, parent, pos, size), null, Color.white);
            var mat = new Material(_water2DShader);
            mat.SetColor("_Color", shallow);
            mat.SetColor("_DeepColor", deep);
            mat.SetVector("_FlowDir", new Vector4(flowDir.x, flowDir.y, 0, 0));
            mat.SetFloat("_IsWaterfall", isWaterfall ? 1f : 0f);
            mat.SetFloat("_RippleScale", isWaterfall ? 20f : 13f);
            img.material = mat;
            _envMaterials.Add(mat);
            return img;
        }

        private void BuildModularLobbyEnvironment(Transform lobbyRoot)
        {
            InitEnvironmentShaders();
            RectTransform envLayer = Rect("Entorno modular vivo", lobbyRoot, Vector2.zero, Vector2.zero);

            // 1. Real GPU Animated Waterfalls & Thermal Spring Pool (blended organically with rock cascades)
            SpawnWaterOverlay(envLayer, "Cascada superior", new Vector2(446, 456), new Vector2(76, 138), true,
                new Vector2(0f, -0.95f), new Color(0.24f, 0.94f, 0.88f, 0.34f), new Color(0.12f, 0.56f, 0.72f, 0.38f));
            SpawnWaterOverlay(envLayer, "Cascada media", new Vector2(416, 202), new Vector2(114, 198), true,
                new Vector2(0f, -1.05f), new Color(0.24f, 0.95f, 0.88f, 0.36f), new Color(0.12f, 0.54f, 0.72f, 0.40f));
            SpawnWaterOverlay(envLayer, "Manantial termal", new Vector2(310, -172), new Vector2(352, 134), false,
                new Vector2(-0.22f, -0.08f), new Color(0.18f, 0.92f, 0.86f, 0.36f), new Color(0.08f, 0.48f, 0.64f, 0.42f));

            // Floating Lotus pad on the thermal spring
            SpawnWindProp(envLayer, "PropLotus", new Vector2(215, -168), new Vector2(92, 56), 1.4f, 5f, 0.5f, false);

            // 2. Modular Swaying Trees / Hanging Willow Canopies (anchored at top!)
            SpawnWindProp(envLayer, "PropWillow", new Vector2(-435, 815), new Vector2(240, 320), 1.45f, 14f, 0.0f, true);
            SpawnWindProp(envLayer, "PropWillow", new Vector2(448, 825), new Vector2(230, 310), 1.35f, 13f, 1.8f, true, true);
            SpawnWindProp(envLayer, "PropWillow", new Vector2(-280, 885), new Vector2(190, 250), 1.65f, 11f, 3.1f, true);

            // 3. Modular Ground Foliage: Bushes, Swaying Reed Grass Tufts, Wildflowers, Mushrooms & Novvin Crystal!
            SpawnWindProp(envLayer, "PropBush", new Vector2(-465, -45), new Vector2(210, 160), 1.6f, 7f, 0.4f, false);
            SpawnWindProp(envLayer, "PropBush", new Vector2(465, -365), new Vector2(205, 155), 1.5f, 7f, 2.2f, false, true);
            SpawnWindProp(envLayer, "PropReedGrass", new Vector2(-445, -345), new Vector2(148, 158), 2.15f, 13f, 0.2f, false);
            SpawnWindProp(envLayer, "PropReedGrass", new Vector2(115, -110), new Vector2(112, 118), 2.35f, 10f, 1.7f, false);
            SpawnWindProp(envLayer, "PropReedGrass", new Vector2(450, -105), new Vector2(132, 138), 2.05f, 12f, 2.9f, false, true);
            SpawnWindProp(envLayer, "PropFlowerGrass", new Vector2(-255, -430), new Vector2(145, 115), 2.4f, 9f, 1.1f, false);
            SpawnWindProp(envLayer, "PropFlowerGrass", new Vector2(248, -420), new Vector2(150, 120), 2.2f, 10f, 3.6f, false, true);
            SpawnWindProp(envLayer, "PropFlowerGrass", new Vector2(-415, -195), new Vector2(126, 102), 2.5f, 9f, 4.4f, false);
            SpawnWindProp(envLayer, "PropMushrooms", new Vector2(-435, -425), new Vector2(124, 136), 1.2f, 3f, 0.8f, false);
            SpawnWindProp(envLayer, "PropNovvinCrystal", new Vector2(438, -268), new Vector2(118, 148), 1.1f, 2f, 2.0f, false);

            // 4. Glowing Swaying Hanging Lanterns with Animated Warm Light Halos
            Vector2[] lanternSpots = { new Vector2(148, 195), new Vector2(-362, 540), new Vector2(365, 555) };
            for (int i = 0; i < lanternSpots.Length; i++)
            {
                Vector2 spot = lanternSpots[i];
                if (_mistTexture != null)
                {
                    RawImage halo = AddArt(Rect("Luz farol", envLayer, spot + Vector2.down * 14, Vector2.one * 150),
                        _mistTexture, new Color(1f, 0.78f, 0.35f, 0.36f));
                    _lanternGlows.Add(new LanternGlow { Halo = halo, Phase = i * 2.1f });
                }
                SpawnWindProp(envLayer, "PropLantern", spot, new Vector2(64, 136), 1.55f, 8f, i * 1.4f, true);
            }

            // 5. Fluttering Ambient Butterflies
            Texture2D bflyTex = V2Tex("Props/PropButterfly");
            if (bflyTex != null)
            {
                Vector2[] centers = { new Vector2(-240, -180), new Vector2(210, -290), new Vector2(40, 120) };
                for (int i = 0; i < centers.Length; i++)
                {
                    var img = AddArt(Rect("Mariposa " + i, envLayer, centers[i], new Vector2(46, 52)), bflyTex, Color.white);
                    img.preserveAspect = true;
                    _butterflies.Add(new AmbientButterfly
                    {
                        Image = img,
                        Center = centers[i],
                        RadiusX = 95 + i * 32,
                        RadiusY = 48 + i * 18,
                        Speed = 0.55f + i * 0.14f,
                        Phase = i * 2.1f
                    });
                }
            }

            // 6. Drifting Sakura Petals & Leaves
            Texture2D petalTex = V2Tex("Props/PropPetals");
            if (petalTex != null)
            {
                for (int i = 0; i < 8; i++)
                {
                    Vector2 origin = new Vector2(-460 + i * 130, 740 - (i % 3) * 140);
                    var img = AddArt(Rect("Pétalo " + i, envLayer, origin, Vector2.one * (34 + (i % 3) * 10)),
                        petalTex, new Color(1f, 0.96f, 0.98f, 0.78f));
                    _petals.Add(new FallingPetal
                    {
                        Image = img,
                        Origin = origin,
                        SpeedY = 42f + (i % 4) * 14f,
                        DriftX = 48f + (i % 3) * 18f,
                        Seed = i * 0.77f
                    });
                }
            }
        }

        private void BuildLivingLobbyCampers(Transform lobbyRoot)
        {
            _livingCampers.Clear();
            RectTransform actorsLayer = Rect("Capibaras vivas del refugio", lobbyRoot, Vector2.zero, Vector2.zero);

            actorsLayer.anchoredPosition = new Vector2(-203, -346);
            actorsLayer.localScale = Vector3.one * .68f;
            // 1. Protagonist Mascot — truly WALKS around yard, SLEEPS with Zzz, PLAYS/HOPS, and responds to taps!
            AddLivingCamper(actorsLayer, "mascot", 286f, 88f, true, true,
                new[] { new Vector2(-70, -255), new Vector2(65, -295), new Vector2(-180, -315), new Vector2(10, -220) },
                LobbyBehavior.Walk, 3.8f);

            // 2. Frost Mage Companion — truly walks between the tea house path & left meadow!
            AddLivingCamper(actorsLayer, "capi_frost", 184f, 70f, false, false,
                new[] { new Vector2(-330, -265), new Vector2(-210, -190), new Vector2(-365, -345) },
                LobbyBehavior.Walk, 4.5f);

            // 3. Alchemist Companion — truly walks & brews potions near the hot spring!
            AddLivingCamper(actorsLayer, "capi_alchemist", 184f, 65f, false, false,
                new[] { new Vector2(275, -135), new Vector2(180, -225), new Vector2(335, -245) },
                LobbyBehavior.Play, 3.2f);
        }

        private void AddLivingCamper(Transform parent, string id, float size, float speed, bool canSleep, bool canPlay,
            Vector2[] waypoints, LobbyBehavior startState, float startTimer)
        {
            RawImage shadow = GroundShadow(parent, size * 0.85f);
            shadow.rectTransform.anchoredPosition = waypoints[0] + Vector2.down * (size * 0.34f);

            RectTransform node = Rect("Habitante_" + id, parent, waypoints[0], Vector2.one * size);
            var img = AddArt(node, HeroPortrait(id), Color.white);
            img.raycastTarget = true;

            var camper = new LivingCamper
            {
                Id = id,
                Image = img,
                Shadow = shadow,
                WalkStrip = _stripLib.Get(id + "_walk"),
                SleepStrip = canSleep ? _stripLib.Get(id + "_sleep") : null,
                PlayStrip = _stripLib.Get(canPlay ? id + "_play" : id + "_attack"),
                IdleStrip = _stripLib.Get(id + "_idle"),
                FallbackPortrait = HeroPortrait(id),
                Position = waypoints[0],
                Target = waypoints[waypoints.Length > 1 ? 1 : 0],
                Waypoints = waypoints,
                State = startState,
                StateTimer = startTimer,
                Speed = speed,
                BaseSize = size,
                CanSleep = canSleep,
                CanPlay = canPlay
            };

            // Interactive tap reaction on every lobby capybara!
            var tap = node.gameObject.AddComponent<LobbyActorTap>();
            tap.OnTapped = () => InteractWithCamper(camper);
            _livingCampers.Add(camper);
        }

        private void InteractWithCamper(LivingCamper camper)
        {
            if (_enteringLodge) return;
            camper.State = LobbyBehavior.Play;
            camper.StateAge = 0f;
            camper.StateTimer = 2.6f;
            _audioManager?.PlaySfx("sfx_capy_happy", 0.9f, 0.12f);
            if (camper.Id == "mascot")
            {
                TriggerLobbyEmote();
                return;
            }
            if (_homeNotice != null)
            {
                ShowHomeNotice(camper.Id switch
                {
                    "capi_frost" => "Mago de Hielo: «El agua termal recarga mi cristal».",
                    "capi_alchemist" => "Alquimista: «¡Poción de maná recién preparada!»",
                    _ => "¡Las capibaras disfrutan de Aguas de Junco!"
                });
            }
        }

        private void AnimateLivingLobby(float dt, float now)
        {
            // Lantern warm flickering
            foreach (LanternGlow lg in _lanternGlows)
            {
                if (lg.Halo == null) continue;
                float flicker = 0.28f + 0.14f * Mathf.Sin(now * 4.3f + lg.Phase) + 0.06f * Mathf.Sin(now * 9.1f + lg.Phase);
                lg.Halo.color = new Color(1f, 0.78f, 0.34f, flicker);
                lg.Halo.rectTransform.localScale = Vector3.one * (0.94f + 0.10f * Mathf.Sin(now * 3.1f + lg.Phase));
            }

            // Fluttering ambient butterflies
            foreach (AmbientButterfly bf in _butterflies)
            {
                if (bf.Image == null) continue;
                float a = now * bf.Speed + bf.Phase;
                Vector2 next = bf.Center + new Vector2(Mathf.Cos(a) * bf.RadiusX, Mathf.Sin(a * 2f) * bf.RadiusY);
                float dx = next.x - bf.Image.rectTransform.anchoredPosition.x;
                bf.Image.rectTransform.anchoredPosition = next;
                float flap = 0.72f + 0.28f * Mathf.Abs(Mathf.Sin(now * 14f + bf.Phase));
                bf.Image.rectTransform.localScale = new Vector3((dx >= 0 ? 1f : -1f) * flap, 1f, 1f);
            }

            // Drifting falling sakura petals
            foreach (FallingPetal p in _petals)
            {
                if (p.Image == null) continue;
                float cycle = Mathf.Repeat(now * 0.085f + p.Seed, 1f);
                float x = p.Origin.x + Mathf.Sin(now * 1.4f + p.Seed * 6.28f) * p.DriftX - cycle * 95f;
                float y = p.Origin.y - cycle * 1120f;
                p.Image.rectTransform.anchoredPosition = new Vector2(x, y);
                p.Image.rectTransform.localRotation = Quaternion.Euler(0, 0, now * 38f + p.Seed * 180f);
                Color c = p.Image.color;
                c.a = Mathf.Sin(cycle * Mathf.PI) * 0.78f;
                p.Image.color = c;
            }

            // Autonomous Living Capybara State Machine (Walk / Sleep / Play / Idle)
            foreach (LivingCamper c in _livingCampers)
            {
                if (c.Image == null || (_enteringLodge && c == _lodgeVisitor)) continue;
                c.StateAge += dt;
                c.StateTimer -= dt;

                if (c.State == LobbyBehavior.Walk)
                {
                    Vector2 toTarget = c.Target - c.Position;
                    float dist = toTarget.magnitude;
                    if (dist < 10f || c.StateTimer <= 0f)
                    {
                        PickNextLobbyState(c);
                    }
                    else
                    {
                        Vector2 step = toTarget / dist * (c.Speed * dt);
                        c.Position += step;
                        if (Mathf.Abs(step.x) > 0.05f) c.Facing = step.x > 0 ? 1f : -1f;
                    }
                    if (c.CustomSkinTexture != null)
                    {
                        c.Image.texture = c.CustomSkinTexture;
                        c.Image.uvRect = WholeImage;
                    }
                    else if (c.WalkStrip != null)
                        FrameStripLibrary.ApplyLoop(c.Image, c.WalkStrip, c.StateAge, 6.5f);
                }
                else if (c.State == LobbyBehavior.Sleep)
                {
                    if (c.CustomSkinTexture != null)
                    {
                        c.Image.texture = c.CustomSkinTexture;
                        c.Image.uvRect = WholeImage;
                    }
                    else if (c.SleepStrip != null)
                        FrameStripLibrary.ApplyLoop(c.Image, c.SleepStrip, c.StateAge, 2.2f);
                    if (c.StateTimer <= 0f) PickNextLobbyState(c);
                }
                else if (c.State == LobbyBehavior.Play)
                {
                    if (c.CustomSkinTexture != null)
                    {
                        c.Image.texture = c.CustomSkinTexture;
                        c.Image.uvRect = WholeImage;
                    }
                    else if (c.PlayStrip != null)
                        FrameStripLibrary.ApplyLoop(c.Image, c.PlayStrip, c.StateAge, 5.2f);
                    if (c.StateTimer <= 0f) PickNextLobbyState(c);
                }
                else // Idle
                {
                    if (c.CustomSkinTexture != null)
                    {
                        c.Image.texture = c.CustomSkinTexture;
                        c.Image.uvRect = WholeImage;
                    }
                    else if (c.IdleStrip != null)
                        FrameStripLibrary.ApplyIdle(c.Image, c.IdleStrip, c.WalkStrip, c.StateAge);
                    else if (c.WalkStrip != null)
                        FrameStripLibrary.ApplyFrame(c.Image, c.WalkStrip, 0);
                    if (c.StateTimer <= 0f) PickNextLobbyState(c);
                }

                float hop = c.CustomSkinTexture != null && (c.State == LobbyBehavior.Walk || c.State == LobbyBehavior.Play)
                    ? Mathf.Abs(Mathf.Sin(now * (c.State == LobbyBehavior.Play ? 9f : 6.5f))) * 10f
                    : 0f;
                c.Image.rectTransform.anchoredPosition = c.Position + Vector2.up * hop;
                float breathe = c.CustomSkinTexture != null ? 1f + Mathf.Sin(now * 2.8f) * 0.025f : 1f;
                c.Image.rectTransform.localScale = new Vector3(c.Facing * breathe, breathe, 1f);
                if (c.Shadow != null)
                    c.Shadow.rectTransform.anchoredPosition = c.Position + Vector2.down * (c.BaseSize * 0.36f);
            }
        }

        private void PickNextLobbyState(LivingCamper c)
        {
            c.StateAge = 0f;
            float roll = (float)_visualRandom.NextDouble();
            if (c.State == LobbyBehavior.Walk)
            {
                if (c.CanSleep && roll < 0.42f)
                {
                    c.State = LobbyBehavior.Sleep;
                    c.StateTimer = VisualRange(4.8f, 7.2f);
                }
                else if (roll < 0.80f && c.PlayStrip != null)
                {
                    c.State = LobbyBehavior.Play;
                    c.StateTimer = VisualRange(2.8f, 4.2f);
                }
                else
                {
                    c.State = LobbyBehavior.Idle;
                    c.StateTimer = VisualRange(2.2f, 3.5f);
                }
            }
            else
            {
                c.State = LobbyBehavior.Walk;
                c.StateTimer = VisualRange(4.5f, 7.0f);
                if (c.Waypoints != null && c.Waypoints.Length > 1)
                {
                    Vector2 next = c.Waypoints[_visualRandom.Next(c.Waypoints.Length)];
                    if ((next - c.Position).sqrMagnitude < 1600f)
                        next = c.Waypoints[(System.Array.IndexOf(c.Waypoints, next) + 1) % c.Waypoints.Length];
                    c.Target = next;
                }
            }
        }

        private void BuildModularArenaEnvironment()
        {
            if (_battleEnvLayer != null) return;
            InitEnvironmentShaders();
            _battleEnvLayer = Rect("Naturaleza animada de arena", _battle, Vector2.zero, Vector2.zero);
            // Place right after _battleBackdrop so grass & water sit behind units & enemies!
            _battleEnvLayer.SetSiblingIndex(1);

            // Side animated water streams
            var stL = SpawnWaterOverlay(_battleEnvLayer, "Arroyo izq", new Vector2(-495, -20), new Vector2(120, 420), true,
                new Vector2(0, -0.85f), new Color(0.16f, 0.92f, 0.85f, 0.56f), new Color(0.08f, 0.50f, 0.66f, 0.62f));
            var stR = SpawnWaterOverlay(_battleEnvLayer, "Arroyo der", new Vector2(495, 110), new Vector2(120, 480), true,
                new Vector2(0, -0.92f), new Color(0.16f, 0.92f, 0.85f, 0.56f), new Color(0.08f, 0.50f, 0.66f, 0.62f));
            if (stL != null) _arenaWaterStreams.Add(stL);
            if (stR != null) _arenaWaterStreams.Add(stR);

            // Swaying modular grass tufts, bushes & hanging willows around battlefield borders
            var wL = SpawnWindProp(_battleEnvLayer, "PropWillow", new Vector2(-460, 680), new Vector2(180, 240), 1.4f, 11f, 0.2f, true);
            var wR = SpawnWindProp(_battleEnvLayer, "PropWillow", new Vector2(465, 680), new Vector2(180, 240), 1.3f, 11f, 1.9f, true, true);
            if (wL != null) _arenaWillows.Add(wL);
            if (wR != null) _arenaWillows.Add(wR);

            RawImage[] flora =
            {
                SpawnWindProp(_battleEnvLayer, "PropReedGrass", new Vector2(-478, -365), new Vector2(118, 128), 2.2f, 11f, 0.6f, false),
                SpawnWindProp(_battleEnvLayer, "PropReedGrass", new Vector2(478, -355), new Vector2(118, 128), 2.0f, 11f, 2.3f, false, true),
                SpawnWindProp(_battleEnvLayer, "PropFlowerGrass", new Vector2(-470, 290), new Vector2(112, 92), 2.3f, 8f, 1.2f, false),
                SpawnWindProp(_battleEnvLayer, "PropFlowerGrass", new Vector2(472, -110), new Vector2(112, 92), 2.4f, 8f, 3.1f, false, true),
                SpawnWindProp(_battleEnvLayer, "PropMushrooms", new Vector2(-468, -445), new Vector2(106, 116), 1.1f, 3f, 0.4f, false),
                SpawnWindProp(_battleEnvLayer, "PropMushrooms", new Vector2(468, -445), new Vector2(106, 116), 1.2f, 3f, 2.6f, false, true)
            };
            foreach (RawImage f in flora)
                if (f != null) _arenaSummerFlora.Add(f);
        }

        private void ReleaseLivingEnvironment()
        {
            foreach (Material m in _envMaterials)
                if (m != null) Destroy(m);
            _envMaterials.Clear();
            if (_weatherDotTex != null) { Destroy(_weatherDotTex); _weatherDotTex = null; }
        }
    }

    internal sealed class LobbyActorTap : MonoBehaviour, IPointerClickHandler
    {
        internal System.Action OnTapped;
        public void OnPointerClick(PointerEventData eventData) => OnTapped?.Invoke();
    }
}
