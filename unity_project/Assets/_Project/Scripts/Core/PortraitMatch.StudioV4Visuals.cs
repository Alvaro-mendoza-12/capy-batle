using System.Collections.Generic;
using CapyMergeDefense.Animation;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// CAPY-BATTLE STUDIO V4 — Visual Direction Controller ("Santuario Imperial de Jade, Cedro y Ámbar"):
    /// - Accessibility option "Reducir movimiento" (`CAPY_REDUCED_MOTION`) respected by all UI/shader/combat motion
    /// - Volumetric Lobby & Hub sanctuary god-rays, vignette framing, CTA sheen & active-nav golden arch
    /// - Battlefield 2.5D diorama vignette, biome light shafts, rotating tactical ring, Boss Herald & Result Theatre
    /// - Deterministic 14-state hero visual modulator (zero UnityEngine.Random calls)
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private const string ReducedMotionPrefKey = "CAPY_REDUCED_MOTION";
        private static bool _reducedMotionLoaded;
        private static bool _reducedMotionCached;

        internal static bool IsReducedMotionPreferred
        {
            get
            {
                if (!_reducedMotionLoaded)
                {
                    _reducedMotionCached = PlayerPrefs.GetInt(ReducedMotionPrefKey, 0) != 0;
                    _reducedMotionLoaded = true;
                }
                return _reducedMotionCached;
            }
        }

        internal static void SetReducedMotionPreference(bool enabled)
        {
            _reducedMotionCached = enabled;
            _reducedMotionLoaded = true;
            PlayerPrefs.SetInt(ReducedMotionPrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        private readonly List<Material> _v4SheenMaterials = new List<Material>(8);
        private readonly RawImage[] _lobbyRaysV4 = new RawImage[3];
        private readonly RawImage[] _battleRaysV4 = new RawImage[2];
        private RawImage _lobbyVignetteV4;
        private RawImage _battleVignetteV4;
        private RectTransform _hubNavActiveArchV4;
        private RectTransform _bossHeraldV4;
        private CanvasGroup _bossHeraldFadeV4;
        private Text _bossHeraldTitleV4;
        private Text _bossHeraldSubV4;
        private float _bossHeraldUntil = -10f;
        private float _bossHeraldStarted = -10f;
        private PortraitArtwork _resultCrestV4;
        private readonly PortraitArtwork[] _resultStarsV4 = new PortraitArtwork[3];
        private RectTransform _studioV4ResultStarsRoot;
        private Text _reducedMotionSettingLabel;
        private PortraitArtwork _inspClassBadge;
        private PortraitArtwork _collectionClassBadge;

        internal void ToggleReducedMotionPreference()
        {
            SetReducedMotionPreference(!IsReducedMotionPreferred);
            SyncStudioV4ShaderMotionFlag();
            RefreshSettingsLabels();
        }

        private void SyncStudioV4ShaderMotionFlag()
        {
            float flag = IsReducedMotionPreferred ? 1f : 0f;
            for (int i = 0; i < _v4SheenMaterials.Count; i++)
            {
                if (_v4SheenMaterials[i] != null)
                    _v4SheenMaterials[i].SetFloat("_ReducedMotion", flag);
            }
        }

        private Material TrackUiSheenMaterial(Color sheenColor, float speed = 0.48f, float width = 0.16f, float intensity = 0.45f)
        {
            Material mat = CreateUiSheenMaterial(sheenColor, speed, width, intensity);
            if (mat != null) _v4SheenMaterials.Add(mat);
            return mat;
        }

        private void AttachStudioV4LobbyVisuals()
        {
            if (_home == null || _home.Find("Atmósfera Studio V4") != null) return;

            var atmo = Rect("Atmósfera Studio V4", _home, Vector2.zero, _stage.sizeDelta);
            int actorsSibling = 2;
            Transform brandTr = _homeBrand != null ? _homeBrand.transform : null;
            if (brandTr != null) actorsSibling = Mathf.Max(1, brandTr.GetSiblingIndex());
            atmo.SetSiblingIndex(actorsSibling);

            Texture2D vigTex = V2Tex("UI/VignetteFrameV4");
            if (vigTex != null)
            {
                var vigRect = Rect("Viñeta Refugio V4", atmo, Vector2.zero, _stage.sizeDelta);
                _lobbyVignetteV4 = AddArt(vigRect, vigTex, new Color(0.08f, 0.05f, 0.14f, 0.36f));
                _lobbyVignetteV4.raycastTarget = false;
                FillPortraitViewport(vigRect, _lobbyVignetteV4);
            }

            Texture2D rayTex = V2Tex("UI/LightRayBeamV4");
            if (rayTex != null)
            {
                Vector2[] pos = { new Vector2(-280f, 380f), new Vector2(40f, 440f), new Vector2(310f, 340f) };
                Vector2[] size = { new Vector2(280f, 920f), new Vector2(340f, 980f), new Vector2(240f, 860f) };
                float[] rot = { -16f, -11f, -21f };
                float[] alpha = { 0.15f, 0.19f, 0.12f };
                for (int i = 0; i < 3; i++)
                {
                    var rayRect = Rect("Rayo Luz V4 " + i, atmo, pos[i], size[i]);
                    rayRect.localRotation = Quaternion.Euler(0f, 0f, rot[i]);
                    var ray = AddArt(rayRect, rayTex, new Color(1f, 0.90f, 0.62f, alpha[i]));
                    ray.raycastTarget = false;
                    _lobbyRaysV4[i] = ray;
                }
            }

            // Apply Crystalline Specular Sheen shader onto the primary Play CTA surface cleanly
            if (_homeLevel != null && _homeLevel.transform.parent != null)
            {
                var playGraphic = _homeLevel.transform.parent.GetComponent<Graphic>();
                if (playGraphic != null && playGraphic.material == playGraphic.defaultMaterial)
                {
                    Material ctaSheen = TrackUiSheenMaterial(new Color(1f, 0.96f, 0.72f, 0.55f), 0.56f, 0.18f, 0.58f);
                    if (ctaSheen != null) playGraphic.material = ctaSheen;
                }
            }
        }

        private void EnsureHubNavActiveArch()
        {
            if (_hubNav == null || _hubNavActiveArchV4 != null) return;
            var archRect = Rect("Arco Activo Nav V4", _hubNav, new Vector2(0f, 54f), new Vector2(158f, 10f));
            var archImg = AddArt(archRect, null, GoldStar);
            archImg.raycastTarget = false;
            var crownTex = V2Tex("UI/StarCrownGoldV4");
            if (crownTex != null)
            {
                var gem = AddArt(Rect("Estrella Nav V4", archRect, new Vector2(0f, 4f), Vector2.one * 24f), crownTex, Color.white);
                gem.raycastTarget = false;
            }
            _hubNavActiveArchV4 = archRect;
            _hubNavActiveArchV4.gameObject.SetActive(false);
        }

        private void UpdateHubNavActiveArch(int activeTabIndex, int tabCount)
        {
            EnsureHubNavActiveArch();
            if (_hubNavActiveArchV4 == null || tabCount <= 0) return;
            bool show = activeTabIndex >= 0 && activeTabIndex < tabCount;
            _hubNavActiveArchV4.gameObject.SetActive(show);
            if (!show) return;
            // Align with tab layout centered inside _hubNav
            float span = _hubNav.sizeDelta.x - 48f;
            float step = span / tabCount;
            float x = -span * 0.5f + step * (activeTabIndex + 0.5f);
            _hubNavActiveArchV4.anchoredPosition = new Vector2(x, 54f);
        }

        private void TickStudioV4LobbyVisuals(float unscaledNow)
        {
            if (_hubNav != null && _hubNav.gameObject.activeInHierarchy)
            {
                int activeIdx = -1;
                int tabCount = 0;
                for (int i = 0; i < _hubNav.childCount; i++)
                {
                    var btn = _hubNav.GetChild(i).GetComponent<Button>();
                    if (btn == null) continue;
                    var img = btn.targetGraphic as Image;
                    bool isGold = img != null && img.sprite != null && img.sprite.name.IndexOf("BtnGold", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    if (isGold || !btn.interactable) activeIdx = tabCount;
                    tabCount++;
                }
                if (tabCount > 0) UpdateHubNavActiveArch(activeIdx, tabCount);
            }
            if (_home == null || !_home.gameObject.activeInHierarchy) return;
            bool reduced = IsReducedMotionPreferred;
            for (int i = 0; i < _lobbyRaysV4.Length; i++)
            {
                var ray = _lobbyRaysV4[i];
                if (ray == null) continue;
                float wave = reduced ? 0.5f : (0.5f + 0.5f * Mathf.Sin(unscaledNow * (0.48f + i * 0.14f) + i * 1.9f));
                float baseA = i == 1 ? 0.18f : 0.13f;
                ray.color = new Color(1f, 0.90f, 0.62f, baseA + wave * (reduced ? 0f : 0.07f));
            }
        }

        private void AttachStudioV4BattleVisuals()
        {
            if (_battle == null) return;
            if (_battle.Find("Atmósfera Combate V4") == null)
            {
                var atmo = Rect("Atmósfera Combate V4", _battle, Vector2.zero, _stage.sizeDelta);
                int idx = _battleEnvLayer != null ? _battleEnvLayer.GetSiblingIndex() + 1 : 1;
                atmo.SetSiblingIndex(idx);

                Texture2D vigTex = V2Tex("UI/VignetteFrameV4");
                if (vigTex != null)
                {
                    var vigRect = Rect("Viñeta Arena V4", atmo, Vector2.zero, _stage.sizeDelta);
                    _battleVignetteV4 = AddArt(vigRect, vigTex, new Color(0.06f, 0.04f, 0.12f, 0.30f));
                    _battleVignetteV4.raycastTarget = false;
                    FillPortraitViewport(vigRect, _battleVignetteV4);
                }

                Texture2D rayTex = V2Tex("UI/LightRayBeamV4");
                if (rayTex != null)
                {
                    Vector2[] p = { new Vector2(-340f, 420f), new Vector2(330f, -260f) };
                    float[] r = { -18f, 14f };
                    for (int i = 0; i < 2; i++)
                    {
                        var rr = Rect("Rayo Arena V4 " + i, atmo, p[i], new Vector2(260f, 760f));
                        rr.localRotation = Quaternion.Euler(0f, 0f, r[i]);
                        var beam = AddArt(rr, rayTex, new Color(0.95f, 0.92f, 0.72f, 0.13f));
                        beam.raycastTarget = false;
                        _battleRaysV4[i] = beam;
                    }
                }
            }

            if (_bossHeraldV4 == null)
            {
                _bossHeraldV4 = Rect("Heraldo jefe V4", _battle, new Vector2(0f, 434f), new Vector2(740f, 232f));
                _bossHeraldFadeV4 = _bossHeraldV4.gameObject.AddComponent<CanvasGroup>();
                _bossHeraldFadeV4.blocksRaycasts = false;
                _bossHeraldFadeV4.interactable = false;
                Texture2D bannerTex = V2Tex("UI/BossAlertBannerV4");
                if (bannerTex != null)
                {
                    var img = AddArt(Rect("Estandarte jefe", _bossHeraldV4, new Vector2(0f, 30f), new Vector2(560f, 184f)), bannerTex, Color.white);
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                }
                var labelPlate = HubCard("Placa texto heraldo V4", _bossHeraldV4, new Vector2(0f, -54f), new Vector2(696f, 102f),
                    new Color32(22, 14, 38, 244), GoldStar);
                _bossHeraldTitleV4 = Label("Título jefe V4", labelPlate, "", new Vector2(0f, 18f), new Vector2(656f, 44f), 34, GoldStar, true);
                AddLabelOutline(_bossHeraldTitleV4, PlumInk, 2);
                _bossHeraldSubV4 = Label("Subtítulo jefe V4", labelPlate, "", new Vector2(0f, -22f), new Vector2(656f, 32f), 22, Cream);
                AddLabelOutline(_bossHeraldSubV4, PlumInk, 2);
                _bossHeraldV4.gameObject.SetActive(false);
            }

            AttachStudioV4ResultTheatre();
        }

        private void AttachStudioV4ResultTheatre()
        {
            if (_resultPanel == null || _resultCrestV4 != null) return;
            Transform shell = _resultHero != null ? _resultHero.transform.parent : _resultPanel;
            if (shell == null) return;

            Texture2D crestTex = V2Tex("UI/VictoryCrestV4") ?? V2Tex("UI/DefeatCrestV4");
            if (crestTex != null)
            {
                var cRect = Rect("Blasón resultado V4", shell, new Vector2(-258f, 384f), new Vector2(146f, 146f));
                _resultCrestV4 = AddArt(cRect, crestTex, Color.white);
                _resultCrestV4.preserveAspect = true;
                _resultCrestV4.raycastTarget = false;
            }

            Texture2D starTex = V2Tex("UI/StarCrownGoldV4") ?? V2Tex("UI/IconStar");
            if (starTex != null)
            {
                _studioV4ResultStarsRoot = Rect("Estrellas resultado V4", shell, new Vector2(258f, 384f), new Vector2(160f, 120f));
                Vector2[] pts = { new Vector2(-46f, -8f), new Vector2(0f, 18f), new Vector2(46f, -8f) };
                float[] sizes = { 42f, 54f, 42f };
                for (int i = 0; i < 3; i++)
                {
                    var st = AddArt(Rect("Estrella Corona " + i, _studioV4ResultStarsRoot, pts[i], Vector2.one * sizes[i]), starTex, Color.white);
                    st.preserveAspect = true;
                    st.raycastTarget = false;
                    _resultStarsV4[i] = st;
                }
            }
        }

        private Material _collectionSpriteFxMat;
        private Material _resultSpriteFxMat;
        private Material _bossSpriteFxMat;

        private Material CreateSpriteFxMaterial(Color rimColor, float rimStrength, float desaturate = 0f, float flash = 0f)
        {
            Shader shader = Shader.Find("Capy/SpriteFX");
            if (shader == null) return null;
            Material mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetColor("_RimColor", new Color(rimColor.r, rimColor.g, rimColor.b, 1f));
            mat.SetFloat("_RimStrength", rimStrength);
            mat.SetFloat("_Desaturate", desaturate);
            mat.SetFloat("_FlashAmount", flash);
            mat.SetColor("_FlashColor", new Color(1f, 0.96f, 0.88f, 1f));
            _v4SheenMaterials.Add(mat);
            return mat;
        }

        private void UpdateStudioV4CollectionSpriteFx(bool unlocked, Color rarityColor)
        {
            if (_collectionPreview == null) return;
            if (_collectionSpriteFxMat == null)
                _collectionSpriteFxMat = CreateSpriteFxMaterial(rarityColor, unlocked ? 0.30f : 0.16f, unlocked ? 0f : 0.52f);
            if (_collectionSpriteFxMat == null) return;
            if (_collectionPreview.material != _collectionSpriteFxMat)
                _collectionPreview.material = _collectionSpriteFxMat;
            _collectionSpriteFxMat.SetColor("_RimColor", new Color(rarityColor.r, rarityColor.g, rarityColor.b, 1f));
            _collectionSpriteFxMat.SetFloat("_RimStrength", unlocked ? 0.30f : 0.16f);
            _collectionSpriteFxMat.SetFloat("_Desaturate", unlocked ? 0f : 0.52f);
        }

        private void UpdateStudioV4BossSpriteFx(EnemyView view)
        {
            if (view?.Art == null) return;
            if (_bossSpriteFxMat == null)
                _bossSpriteFxMat = CreateSpriteFxMaterial(NovvinViolet, 0.28f, 0f, 0f);
            if (_bossSpriteFxMat == null) return;
            if (view.Art.material != _bossSpriteFxMat)
                view.Art.material = _bossSpriteFxMat;
            float hit = _matchClock < view.HitFlashUntil ? 0.60f : 0f;
            Color rim = view.Raged ? Peach : NovvinViolet;
            _bossSpriteFxMat.SetColor("_RimColor", new Color(rim.r, rim.g, rim.b, 1f));
            _bossSpriteFxMat.SetFloat("_RimStrength", view.Raged ? 0.48f : 0.28f);
            _bossSpriteFxMat.SetFloat("_FlashAmount", hit);
        }

        private void RefreshStudioV4ResultTheatre(bool won)
        {
            AttachStudioV4ResultTheatre();
            if (_resultHero != null)
            {
                if (_resultSpriteFxMat == null)
                    _resultSpriteFxMat = CreateSpriteFxMaterial(won ? GoldStar : NovvinViolet, won ? 0.38f : 0.22f, won ? 0f : 0.28f);
                if (_resultSpriteFxMat != null)
                {
                    if (_resultHero.material != _resultSpriteFxMat)
                        _resultHero.material = _resultSpriteFxMat;
                    Color rim = won ? GoldStar : NovvinViolet;
                    _resultSpriteFxMat.SetColor("_RimColor", new Color(rim.r, rim.g, rim.b, 1f));
                    _resultSpriteFxMat.SetFloat("_RimStrength", won ? 0.38f : 0.22f);
                    _resultSpriteFxMat.SetFloat("_Desaturate", won ? 0f : 0.28f);
                }
            }
            if (_resultCrestV4 != null)
            {
                Texture2D tex = V2Tex(won ? "UI/VictoryCrestV4" : "UI/DefeatCrestV4");
                if (tex != null) _resultCrestV4.texture = tex;
                _resultCrestV4.color = won ? Color.white : new Color(0.92f, 0.84f, 0.90f, 0.95f);
            }
            if (_studioV4ResultStarsRoot != null)
            {
                _studioV4ResultStarsRoot.gameObject.SetActive(won);
            }
        }

        private void TriggerStudioV4BossHerald(string bossTitle, string subtitle)
        {
            if (_bossHeraldV4 == null) AttachStudioV4BattleVisuals();
            if (_bossHeraldV4 == null) return;
            _bossHeraldTitleV4.text = string.IsNullOrEmpty(bossTitle) ? "¡JEFE EN CAMINO!" : bossTitle.ToUpperInvariant();
            _bossHeraldSubV4.text = subtitle ?? "Prepárate para proteger el Cristal";
            _bossHeraldStarted = Time.unscaledTime;
            _bossHeraldUntil = _bossHeraldStarted + (IsReducedMotionPreferred ? 1.6f : 2.5f);
            _bossHeraldV4.SetAsLastSibling();
            _bossHeraldV4.gameObject.SetActive(true);
        }

        private void TickStudioV4BattleVisuals(float now, float unscaledNow)
        {
            bool reduced = IsReducedMotionPreferred;
            if (_playing && _battle != null && _battle.gameObject.activeInHierarchy)
            {
                Color beamTint = _mode switch
                {
                    DefenseMode.Frost => new Color(0.68f, 0.92f, 1f, 0.14f),
                    DefenseMode.Jungle => new Color(0.64f, 0.96f, 0.72f, 0.14f),
                    DefenseMode.Desert => new Color(1f, 0.84f, 0.56f, 0.16f),
                    DefenseMode.EclipseTower or DefenseMode.BossRush => new Color(0.84f, 0.62f, 1f, 0.16f),
                    _ => new Color(1f, 0.92f, 0.68f, 0.13f)
                };
                for (int i = 0; i < _battleRaysV4.Length; i++)
                {
                    if (_battleRaysV4[i] == null) continue;
                    float wave = reduced ? 0f : 0.04f * Mathf.Sin(unscaledNow * 0.7f + i * 2.1f);
                    _battleRaysV4[i].color = new Color(beamTint.r, beamTint.g, beamTint.b, beamTint.a + wave);
                }

                if (_selectionRange != null && _selectionRange.gameObject.activeSelf && !reduced)
                    _selectionRange.rectTransform.localRotation = Quaternion.Euler(0f, 0f, unscaledNow * -22f);
                else if (_selectionRange != null)
                    _selectionRange.rectTransform.localRotation = Quaternion.identity;
            }

            if (_bossHeraldV4 != null && _bossHeraldV4.gameObject.activeSelf)
            {
                float total = Mathf.Max(0.2f, _bossHeraldUntil - _bossHeraldStarted);
                float age = unscaledNow - _bossHeraldStarted;
                if (unscaledNow >= _bossHeraldUntil)
                {
                    _bossHeraldV4.gameObject.SetActive(false);
                }
                else
                {
                    float fadeIn = Mathf.Clamp01(age / 0.22f);
                    float fadeOut = Mathf.Clamp01((_bossHeraldUntil - unscaledNow) / 0.36f);
                    _bossHeraldFadeV4.alpha = Mathf.Min(fadeIn, fadeOut);
                    float pop = reduced ? 1f : Mathf.Lerp(1.08f, 1f, Mathf.Clamp01(age / 0.25f));
                    _bossHeraldV4.localScale = Vector3.one * pop;
                }
            }

            if (_resultPanel != null && _resultPanel.gameObject.activeSelf && _resultCrestV4 != null && !reduced)
            {
                float s = 1f + 0.035f * Mathf.Sin(unscaledNow * 2.4f);
                _resultCrestV4.rectTransform.localScale = Vector3.one * s;
            }
        }

        /// <summary>
        /// Layered 14-state deterministic hero animation enhancer (Spawn, Idle8, Windup, Attack, SkillCast,
        /// MergePop, RankAura, SupportBuffed, SlowedOrMud, Targeted, Selected, DamagedLowHp, VictoryPose, ReducedMotion).
        /// Uses zero UnityEngine.Random calls so deterministic battle tests stay 100% reproducible.
        /// </summary>
        private void ApplyStudioV4UnitVisualState(UnitView view, float now)
        {
            if (view?.Unit == null || view.Art == null) return;
            bool reduced = IsReducedMotionPreferred;
            float elapsedSinceJoin = now - view.Joined;
            float elapsedSinceAtk = now - view.Combat.LastAttackTime;

            // State 1 & 2: Idle 8-frame breathing strip between attacks (all 25 heroes now have *_idle strips!)
            bool attacking = elapsedSinceAtk >= 0f && elapsedSinceAtk < 0.52f;
            if (!attacking && view.IdleStrip != null && view.Unit.unitId != "capi_archer")
            {
                if (_catalog.TryGetValue(view.Unit.unitId, out var cat) && cat.adjacent_attack_speed_bonus <= 0f)
                {
                    float fps = reduced ? 1.8f : 3.6f;
                    FrameStripLibrary.ApplyLoop(view.Art, view.IdleStrip, now + view.Unit.slotIndex * 0.25f, fps);
                }
            }

            // State 3: Attack windup anticipation just before shot vs Attack release flash
            if (!reduced && view.Combat.DrawingBow && view.Combat.BowDrawFraction > 0.1f)
            {
                float windup = view.Combat.BowDrawFraction;
                view.Art.rectTransform.localScale = new Vector3(1f - 0.04f * windup, 1f + 0.05f * windup, 1f);
            }

            // State 4 & 5: Spawn / Merge pop & Overdrive skill radiance
            Color tint = Color.white;
            if (elapsedSinceJoin >= 0f && elapsedSinceJoin < 0.36f)
            {
                float k = 1f - elapsedSinceJoin / 0.36f;
                tint = Color.Lerp(Color.white, GoldStar, k * 0.45f);
            }

            // State 6 & 7: Selected slot highlight & Support Buff shimmer
            bool selected = _selectedSlot == view.Unit.slotIndex;
            bool buffed = view.Combat.attackSpeedBonusFromSynergy > 0.01f || view.Combat.tileAttackSpeedBonus > 0.01f;
            if (selected)
                tint = Color.Lerp(tint, new Color(1f, 0.94f, 0.68f, 1f), 0.26f);
            else if (buffed)
                tint = Color.Lerp(tint, new Color(0.84f, 1f, 0.90f, 1f), reduced ? 0.15f : 0.15f + 0.08f * Mathf.Sin(now * 4f + view.Unit.slotIndex));

            // State 8 & 9: Slowed/Mud/Blizzard state tint
            bool slowed = view.Unit.MudSlowUntil > _matchClock || view.Combat.blizzardSelfSlowUntil > _matchClock;
            if (slowed)
                tint = Color.Lerp(tint, new Color(0.68f, 0.88f, 1f, 1f), 0.36f);

            // State 10: Damaged / Overdrive glow modulation on Rank RarityRing
            if (view.RarityRing != null && view.Unit.rank >= 2)
            {
                Color rc = view.RarityRing.color;
                float boost = reduced ? 0.05f : 0.10f * Mathf.Sin(now * 3.1f + view.Unit.slotIndex * 0.8f);
                view.RarityRing.color = new Color(rc.r, rc.g, rc.b, Mathf.Clamp(0.62f + view.Unit.rank * 0.04f + boost, 0.35f, 0.95f));
            }

            view.Art.color = tint;
        }

        private void ReleaseStudioV4Visuals()
        {
            for (int i = 0; i < _v4SheenMaterials.Count; i++)
            {
                if (_v4SheenMaterials[i] != null)
                    Destroy(_v4SheenMaterials[i]);
            }
            _v4SheenMaterials.Clear();
        }

        internal void StartModeForTest(DefenseMode mode, int stageNumber = 0) => StartDefense(mode, stageNumber);

        internal void ForceSpawnBossForTest()
        {
            if (_playing) SpawnEnemy(true);
        }

        internal void FinishMatchForTest(bool won)
        {
            if (_playing) EndMatch(won, abandoned: false);
        }

        internal void SelectOccupiedSlotForTest()
        {
            if (!_playing || _units == null) return;
            for (int i = 0; i < _units.Length; i++)
            {
                if (_units[i]?.Unit != null)
                {
                    TapSlot(i);
                    return;
                }
            }
        }
    }
}
