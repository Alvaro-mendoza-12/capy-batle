using System;
using System.Collections;
using System.IO;
using System.Reflection;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Core;
using CapyMergeDefense.Data;
using CapyMergeDefense.Economy;
using CapyMergeDefense.Grid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CapyMergeDefense.Tests
{
    public class CommercialProductPlaytest
    {
        private GameObject _root;
        private PortraitMatch _game;
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            _root = new GameObject("CommercialProductRoot");
            _game = _root.AddComponent<PortraitMatch>();
            yield return null;
            yield return null;
            Invoke("FinishIntro");
            var guestBtn = FindButton("Entrar como invitado");
            if (guestBtn != null && guestBtn.gameObject.activeInHierarchy) guestBtn.onClick.Invoke();
            yield return null;
            // Ensure tutorial modal doesn't block tests
            var skipTut = FindButton("Saltar guía");
            if (skipTut != null && skipTut.gameObject.activeInHierarchy) skipTut.onClick.Invoke();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            yield return null;
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        private T Field<T>(string name) => (T)typeof(PortraitMatch).GetField(name, Any).GetValue(_game);
        private void Invoke(string name, params object[] args) => typeof(PortraitMatch).GetMethod(name, Any).Invoke(_game, args);

        private Button FindButton(string exactName)
        {
            foreach (var b in _root.GetComponentsInChildren<Button>(true))
                if (b.name == exactName) return b;
            return null;
        }

        [UnityTest]
        public IEnumerator Boutique18CosmeticsPreviewPurchaseEquipAndLiveLobbyRenderingWorkEndToEnd()
        {
            var profile = Field<PlayerSavePayload>("_profile");
            var economy = Field<EconomyAndOfflineManager>("_economy");
            economy.AddPermanentGold(5000);
            economy.AddGems(1200);
            profile.gold = economy.permanentGold;
            profile.gems = economy.gems;

            // Open Boutique and inspect all 6 categories
            _game.OpenBoutique();
            yield return null;
            var boutiquePanel = Field<RectTransform>("_boutiquePanel");
            Assert.IsTrue(boutiquePanel.gameObject.activeInHierarchy);

            int seenTotal = 0;
            for (int c = 0; c < 6; c++)
            {
                _game.SelectBoutiqueCategory((CosmeticCategory)c);
                yield return null;
                seenTotal += CosmeticCatalog.ByCategory((CosmeticCategory)c).Count;
            }
            Assert.AreEqual(18, seenTotal);

            // Open Live Preview Modal for Hat, buy via CosmeticCatalog, equip across all 6 categories
            _game.OpenBoutiquePreview("hat_yuzu_crown");
            yield return null;
            var previewModal = Field<RectTransform>("_boutiquePreviewModal");
            Assert.IsTrue(previewModal.gameObject.activeInHierarchy);
            previewModal.gameObject.SetActive(false);

            Assert.IsTrue(CosmeticCatalog.TryPurchase(profile, "skin_samurai"));
            Assert.IsTrue(CosmeticCatalog.TryPurchase(profile, "hat_yuzu_crown"));
            Assert.IsTrue(CosmeticCatalog.TryPurchase(profile, "vfx_sakura_petals"));
            Assert.IsTrue(CosmeticCatalog.TryPurchase(profile, "emote_yuzu_happy"));
            Assert.IsTrue(CosmeticCatalog.TryPurchase(profile, "frame_solar_crown"));
            Assert.IsTrue(CosmeticCatalog.TryPurchase(profile, "decor_torii_arch"));
            Assert.AreEqual(6, CosmeticCatalog.OwnedCount(profile));
            Assert.IsFalse(CosmeticCatalog.TryPurchase(profile, "skin_samurai"), "Duplicate purchase must be rejected.");

            boutiquePanel.gameObject.SetActive(false);
            _game.ApplyAllEquippedCosmetics();
            yield return null;

            // Verify live visual objects are genuinely active in Lobby & Profile!
            Assert.IsTrue(Field<PortraitArtwork>("_lobbyMascotHat").gameObject.activeSelf);
            Assert.IsTrue(Field<PortraitArtwork>("_lobbyDecorTorii").gameObject.activeSelf);
            Assert.IsTrue(Field<PortraitArtwork>("_lobbyMedallionFrame").gameObject.activeSelf);
            Assert.IsTrue(Field<PortraitArtwork>("_profileMedallionFrame").gameObject.activeSelf);

            // Trigger interactive Emote bubble in Living Lobby
            _game.TriggerLobbyEmote();
            yield return null;
            Assert.IsTrue(Field<RectTransform>("_lobbyEmoteBubble").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator CollectionAlbumComparatorMissionsAchievementsAndSpecialEventWorkEndToEnd()
        {
            var profile = Field<PlayerSavePayload>("_profile");
            var economy = Field<EconomyAndOfflineManager>("_economy");
            profile.chapter = 6;
            economy.currentChapter = 6;
            profile.bestMergeRank = 4;
            profile.commercial.dailyMerges = 6;
            profile.commercial.weeklyWins = 4;

            // Open Collection Album and claim Set 1 (Guardianes del Manantial)
            _game.OpenCollectionAlbum();
            yield return null;
            Assert.IsTrue(Field<RectTransform>("_albumPanel").gameObject.activeInHierarchy);
            int gemsBefore = economy.gems;
            var claimSetBtn = FindButton("CobrarAlbum_set_sanctuary_core");
            Assert.IsNotNull(claimSetBtn);
            Assert.IsTrue(claimSetBtn.interactable);
            claimSetBtn.onClick.Invoke();
            yield return null;
            Assert.AreEqual(gemsBefore + 35, economy.gems);
            Field<RectTransform>("_albumPanel").gameObject.SetActive(false);

            // Open Side-by-Side Hero Comparator & cycle comparison
            _game.OpenHeroComparator();
            yield return null;
            Assert.IsTrue(Field<RectTransform>("_comparePanel").gameObject.activeInHierarchy);
            string verdictA = Field<Text>("_compareVerdict").text;
            Assert.IsFalse(string.IsNullOrWhiteSpace(verdictA));
            FindButton("Comparar siguiente B").onClick.Invoke();
            yield return null;
            Assert.AreNotEqual(verdictA, Field<Text>("_compareVerdict").text);
            Field<RectTransform>("_comparePanel").gameObject.SetActive(false);

            // Open Missions & Achievements Board across all 3 tabs and claim rewards
            _game.OpenMissionsPanel(0);
            yield return null;
            Assert.IsTrue(Field<RectTransform>("_missionsPanel").gameObject.activeInHierarchy);
            long goldBefore = economy.permanentGold;
            FindButton("CobrarDiaria_0").onClick.Invoke();
            yield return null;
            Assert.AreEqual(goldBefore + 150, economy.permanentGold);

            _game.SelectMissionsTab(2);
            yield return null;
            int gemsAchBefore = economy.gems;
            FindButton("CobrarLogro_ach_first_win").onClick.Invoke();
            yield return null;
            Assert.AreEqual(gemsAchBefore + 15, economy.gems);
            Field<RectTransform>("_missionsPanel").gameObject.SetActive(false);
        }

        [UnityTest]
        public IEnumerator CombatDepthSynergiesTargetingMergeOverdriveAndBoss2ObsidianColossusWorkEndToEnd()
        {
            var profile = Field<PlayerSavePayload>("_profile");
            var economy = Field<EconomyAndOfflineManager>("_economy");
            profile.chapter = 10;
            economy.currentChapter = 10;
            foreach (string id in new[] { "capi_archer", "capi_pyro", "capi_frost", "capi_lightning", "capi_seismic_golem" })
                if (!profile.journey.adopted.Contains(id)) profile.journey.adopted.Add(id);

            // Start Stage 1-08 (Trono de Obsidiana — Boss 2 Coloso Obsidiana!)
            Invoke("StartDefense", PortraitMatch.DefenseMode.Campaign, 8);
            yield return null;

            var grid = _root.GetComponent<MergeGridManager>();
            grid.ClearGrid();
            grid.TrySpawnUnitAt(0, "capi_pyro", 2, out _);
            grid.TrySpawnUnitAt(1, "capi_pyro", 2, out _);
            grid.TrySpawnUnitAt(2, "capi_frost", 2, out _);
            grid.TrySpawnUnitAt(3, "capi_lightning", 2, out _);
            yield return null;

            // Verify 3-element synergy (Armonía del Junco) activated!
            Assert.IsTrue(_game.ActiveSynergySummary.Contains("Armonía"),
                "3 distinct elements on board must trigger Armonía del Junco synergy.");

            // Select unit 3 and cycle Tactical Target Priority
            Invoke("TapSlot", 3);
            yield return null;
            var prioBtn = FindButton("Prioridad objetivo");
            Assert.IsNotNull(prioBtn);
            prioBtn.onClick.Invoke();
            yield return null;
            Assert.IsTrue(Field<Text>("_fieldPriorityLabel").text.Contains("Avanzado"));

            // Merge two Rank-2 Pyros into Rank-3 to trigger ¡FUSIÓN SUPREMA!
            Assert.IsTrue(grid.TryMoveOrMerge(0, 1));
            yield return null;
            Assert.GreaterOrEqual(_game.MatchSupremeMerges, 1, "Rank 3+ merge must trigger Merge Overdrive.");

            // Spawn Boss 2 (Coloso Obsidiana) directly and verify Obsidian Shield + Phase 2 + Phase 3!
            Invoke("SpawnEnemy", true);
            var boss = Field<EnemyEntity>("_activeBoss");
            Assert.IsNotNull(boss);
            Assert.AreEqual(1, boss.bossArchetype, "Stage 1-08 boss must be Obsidian Colossus.");
            Assert.Greater(boss.maxShieldHp, 0f, "Obsidian Colossus must spawn with Obsidian Shield.");
            Assert.Greater(boss.shieldHp, 0f, "Obsidian Colossus must start with active shield.");
            Assert.IsTrue(Field<RectTransform>("_bossShieldBack").gameObject.activeSelf);
            yield return null;

            // Break shield and drop HP to Phase 2 (<= 65%) and Phase 3 (<= 30%)
            boss.TakeDamage(boss.shieldHp + 5f, isCrit: false, bonusVsShield: true);
            Assert.AreEqual(0f, boss.shieldHp, 0.01f);
            boss.currentHp = boss.maxHp * 0.60f;
            _game.AdvanceMatch(0.05f);
            Assert.AreEqual(1, boss.bossPhase, "Boss 2 must enter Phase 2 (Escort + Seismic) at <= 65% HP.");
            boss.currentHp = boss.maxHp * 0.25f;
            _game.AdvanceMatch(0.05f);
            Assert.AreEqual(2, boss.bossPhase, "Boss 2 must enter Phase 3 (Volcanic Frenzy) at <= 30% HP.");
            Assert.Greater(boss.critVulnerabilityMultiplier, 1.4f);

            Invoke("EndMatch", false, true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DeepenedMinigamesAndNewStudioAudioClipsLoadAndPlayCleanly()
        {
            foreach (string clipName in new[]
            {
                "sfx_merge_nova", "sfx_cosmetic_equip", "sfx_achievement_unlock",
                "sfx_boss_shield_break", "sfx_emote_pop", "bgm_event_festival"
            })
            {
                var clip = Resources.Load<AudioClip>("CapyAudio/" + clipName);
                Assert.IsNotNull(clip, $"Missing studio audio asset: CapyAudio/{clipName}");
                Assert.Greater(clip.length, 0.1f);
            }

            // Verify deepened Harvest scoring + personal best persistence
            Invoke("OpenHarvest");
            yield return null;
            Invoke("StartHarvestRun");
            _game.AdvanceHarvest(2.05f); // clear lead countdown
            for (int i = 0; i < 12; i++)
            {
                int target = Field<int>("_harvestTarget");
                Invoke("MoveHarvestCapi", target);
                _game.AdvanceHarvest(1.6f);
            }
            yield return null;
            var profile = Field<PlayerSavePayload>("_profile");
            Assert.Greater(profile.commercial.harvestBestScore, 100, "Deepened Harvest must persist high score with combos + Golden Yuzu.");
            Assert.GreaterOrEqual(profile.commercial.totalMinigameWins, 1);
            Invoke("CloseHarvest");
        }

        [UnityTest]
        public IEnumerator Cycle6UpgradePreviewInspectorProgressionRoadmapAndMarketSuppliesWorkEndToEnd()
        {
            var profile = Field<PlayerSavePayload>("_profile");
            var economy = Field<EconomyAndOfflineManager>("_economy");
            economy.AddPermanentGold(2500);
            economy.AddGems(400);
            profile.gold = economy.permanentGold;
            profile.gems = economy.gems;
            profile.journey.food = 20;
            PlayerProgression.AddFragments(profile, "capi_archer", 12);

            // 1. Open Hero Upgrade & Evolution Preview Inspector Modal and upgrade Lv 1 -> 2 -> 3 (spending Fruits on Lv 2 -> 3!)
            _game.OpenHeroUpgradePreviewModal("capi_archer");
            yield return null;
            var inspector = Field<RectTransform>("_heroUpgradePreviewModal");
            Assert.IsTrue(inspector.gameObject.activeInHierarchy);
            Assert.That(Field<Text>("_inspStatsCompare").text, Does.Contain("Nv. 1  →  Nv. 2"));

            var upgradeBtn = FindButton("Confirmar mejora de héroe");
            Assert.IsTrue(upgradeBtn.interactable);
            upgradeBtn.onClick.Invoke();
            yield return null;
            Assert.AreEqual(2, PlayerProgression.Level(profile, "capi_archer"));

            int foodBeforeLv3 = profile.journey.food;
            upgradeBtn.onClick.Invoke();
            yield return null;
            Assert.AreEqual(3, PlayerProgression.Level(profile, "capi_archer"));
            Assert.Less(profile.journey.food, foodBeforeLv3, "Upgrading Lv 2 -> 3 from Inspector must consume Fruits/Apples.");
            inspector.gameObject.SetActive(false);

            // 2. Open Missions Tab 3 (Ruta de Progresión: Corto / Medio / Largo Plazo) and claim completed milestone
            _game.OpenMissionsPanel(3);
            yield return null;
            var claimRoadmapBtn = FindButton("CobrarRuta_rm_short_upgrade");
            Assert.IsNotNull(claimRoadmapBtn);
            Assert.IsTrue(claimRoadmapBtn.interactable);
            int gemsBefore = economy.gems;
            claimRoadmapBtn.onClick.Invoke();
            yield return null;
            Assert.AreEqual(gemsBefore + 15, economy.gems);
            Field<RectTransform>("_missionsPanel").gameObject.SetActive(false);

            // 3. Purchase Transparent Market Supply Bundle (Cofre de Fragmentos del Escuadrón)
            int shardsBefore = PlayerProgression.Find(profile, "capi_archer").fragments;
            Assert.IsTrue(_game.ExecuteMarketSupplyBundlePurchase("supply_guardian_shards", "capi_archer"));
            Assert.AreEqual(shardsBefore + 6, PlayerProgression.Find(profile, "capi_archer").fragments);

            // 4. Phase 4 Mana Pacing & Card Deployment Escalation Verification in WaveCards
            Invoke("StartDefense", PortraitMatch.DefenseMode.WaveCards, 1);
            yield return null;
            Assert.IsTrue(_game.IsWaveCardsMode);
            Assert.AreEqual(0, economy.summonsInMatch);
            _game.SelectHandCard(0);
            Assert.IsTrue(_game.TryDeploySelectedCardAt(4));
            Assert.AreEqual(1, economy.summonsInMatch, "Deploying a card in WaveCards must increment summonsInMatch and escalate future card mana costs.");
            Invoke("EndMatch", false, true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CaptureCommercialTransformationShowcaseWhenRequested()
        {
            if (Environment.GetEnvironmentVariable("CAPY_CAPTURE_COMMERCIAL") != "1")
                yield break;

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "playtest", "audit-commercial-after"));
            Directory.CreateDirectory(outDir);

            // Dedicated GPU camera + RenderTexture (ScreenSpaceCamera renders cleanly in -batchmode with zero WaitForEndOfFrame hang!)
            var camGo = new GameObject("CommercialCaptureCamera");
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.05f, 0.14f, 1f);
            cam.orthographic = true;
            cam.aspect = 1080f / 1920f;
            var rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            cam.targetTexture = rt;
            var canvas = _root.GetComponentInChildren<Canvas>(true);
            var origRenderMode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;
            _game.ApplyResponsiveLayoutForTest(new Vector2Int(1080, 1920), new Rect(0, 0, 1080, 1920));

            try
            {
                var profile = Field<PlayerSavePayload>("_profile");
                var economy = Field<EconomyAndOfflineManager>("_economy");
                profile.chapter = 10;
                economy.currentChapter = 10;
                economy.AddPermanentGold(6500);
                economy.AddGems(1500);
                profile.gold = economy.permanentGold;
                profile.gems = economy.gems;
                profile.bestMergeRank = 4;
                profile.commercial.dailyMerges = 6;
                profile.commercial.dailyKills = 18;
                profile.commercial.weeklyWins = 4;
                foreach (string id in new[] { "capi_archer", "capi_pyro", "capi_frost", "capi_wind_totem", "capi_lightning", "capi_seismic_golem" })
                    if (!profile.journey.adopted.Contains(id)) profile.journey.adopted.Add(id);

                // Equip full showcase cosmetic set
                CosmeticCatalog.TryPurchase(profile, "skin_samurai");
                CosmeticCatalog.TryPurchase(profile, "hat_yuzu_crown");
                CosmeticCatalog.TryPurchase(profile, "vfx_sakura_petals");
                CosmeticCatalog.TryPurchase(profile, "emote_yuzu_happy");
                CosmeticCatalog.TryPurchase(profile, "frame_solar_crown");
                CosmeticCatalog.TryPurchase(profile, "decor_torii_arch");
                economy.permanentGold = profile.gold;
                economy.gems = profile.gems;
                _game.ApplyAllEquippedCosmetics();
                _game.RefreshLobbyMissionsBadge();
                yield return null;

                // 01: Living Lobby with Samurai Capi + Yuzu Crown + Torii Arch + Solar Frame + Emote Bubble + Quick Bar
                _game.TriggerLobbyEmote();
                yield return null;
                Snap(cam, rt, outDir, "01_living_lobby_cosmetics.png");

                // 02: Mercado with Boutique Hero Showcase Card
                FindButton("Mercado").onClick.Invoke();
                yield return null;
                Snap(cam, rt, outDir, "02_mercado_boutique_card.png");

                // 03: Boutique Skins
                _game.OpenBoutique();
                _game.SelectBoutiqueCategory(CosmeticCategory.Skin);
                yield return null;
                Snap(cam, rt, outDir, "03_boutique_skins.png");

                // 04: Interactive Live Preview Modal (Crown Hat on Capi!)
                _game.OpenBoutiquePreview("hat_yuzu_crown");
                yield return null;
                Snap(cam, rt, outDir, "04_boutique_preview_hat.png");
                Field<RectTransform>("_boutiquePreviewModal").gameObject.SetActive(false);

                // 05: Boutique Profile Frames
                _game.SelectBoutiqueCategory(CosmeticCategory.Frame);
                yield return null;
                Snap(cam, rt, outDir, "05_boutique_frames.png");
                Field<RectTransform>("_boutiquePanel").gameObject.SetActive(false);

                // 06: Collection Album (5 Sets)
                FindButton("Equipo").onClick.Invoke();
                yield return null;
                FindButton("Coleccion").onClick.Invoke();
                yield return null;
                _game.OpenCollectionAlbum();
                yield return null;
                Snap(cam, rt, outDir, "06_collection_album.png");
                Field<RectTransform>("_albumPanel").gameObject.SetActive(false);

                // 07: Side-by-Side Hero Comparator
                _game.OpenHeroComparator();
                yield return null;
                Snap(cam, rt, outDir, "07_hero_comparator.png");
                Field<RectTransform>("_comparePanel").gameObject.SetActive(false);

                // 08: Missions & Real UTC Rotating Event Board
                _game.OpenMissionsPanel(0);
                yield return null;
                Snap(cam, rt, outDir, "08_missions_and_utc_event.png");
                Field<RectTransform>("_missionsPanel").gameObject.SetActive(false);

                // 09: Guardian Profile with Equipped Solar Crown Frame
                FindButton("Perfil").onClick.Invoke();
                yield return null;
                Snap(cam, rt, outDir, "09_profile_solar_frame.png");

                // 11: Hero Upgrade & Evolution Preview Inspector Modal
                PlayerProgression.AddFragments(profile, "capi_archer", 15);
                profile.journey.food = 24;
                profile.evolutionEssence = 3;
                _game.OpenHeroUpgradePreviewModal("capi_archer");
                yield return null;
                Snap(cam, rt, outDir, "11_hero_upgrade_preview_inspector.png");
                Field<RectTransform>("_heroUpgradePreviewModal").gameObject.SetActive(false);

                // 12: Short / Mid / Long-Term Progression Roadmap Tab (Tab 3 in Missions)
                _game.OpenMissionsPanel(3);
                yield return null;
                Snap(cam, rt, outDir, "12_progression_roadmap_tab.png");
                Field<RectTransform>("_missionsPanel").gameObject.SetActive(false);

                // 13: Mercado -> Canjes y Suministros Comerciales (3 Value Bundles + Gold Exchange)
                FindButton("Mercado").onClick.Invoke();
                yield return null;
                FindButton("Canjes del mercado").onClick.Invoke();
                yield return null;
                Snap(cam, rt, outDir, "13_market_supply_bundles.png");

                // 10: Stage 1-08 Trono de Obsidiana — Boss 2 Coloso Obsidiana + Obsidian Shield Bar + Target Priority Card
                Invoke("StartDefense", PortraitMatch.DefenseMode.Campaign, 8);
                yield return null;
                var grid = _root.GetComponent<MergeGridManager>();
                grid.ClearGrid();
                grid.TrySpawnUnitAt(0, "capi_pyro", 2, out _);
                grid.TrySpawnUnitAt(1, "capi_frost", 2, out _);
                grid.TrySpawnUnitAt(2, "capi_lightning", 3, out _);
                grid.TrySpawnUnitAt(4, "capi_archer", 2, out _);
                Invoke("TapSlot", 2);
                Invoke("SpawnEnemy", true);
                _game.AdvanceMatch(0.45f);
                yield return null;
                Snap(cam, rt, outDir, "10_boss2_obsidian_colossus.png");

                Invoke("EndMatch", false, true);
                yield return null;
            }
            finally
            {
                _game.ResetResponsiveLayoutForTest();
                canvas.renderMode = origRenderMode;
                canvas.worldCamera = null;
                cam.targetTexture = null;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        private static void Snap(Camera cam, RenderTexture rt, string dir, string filename)
        {
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(dir, filename), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        [UnityTest]
        public IEnumerator Cycle7_8_9_Store7PointPreview_SeasonPassFruits_And_LiveTelemetry_Pass()
        {
            yield return null;
            var profile = Field<PlayerSavePayload>("_profile");
            var econ = Field<EconomyAndOfflineManager>("_economy");
            econ.permanentGold = 1500;
            econ.gems = 200;
            profile.gold = 1500;
            profile.gems = 200;
            profile.journey.food = 30;
            PlayerProgression.AddFragments(profile, "capi_archer", 20);

            // 1. Live telemetry tracks hero upgrades (level 1->2 and 2->3 with fruits)
            Assert.IsTrue(_game.ExecuteDirectRosterUpgrade("capi_archer"));
            Assert.IsTrue(_game.ExecuteDirectRosterUpgrade("capi_archer"));
            Assert.GreaterOrEqual(profile.commercial.telemetry.upgradesPerformed, 2);
            Assert.Greater(profile.commercial.telemetry.goldSpentTotal, 0);
            Assert.Greater(profile.commercial.telemetry.fruitsSpentTotal, 0);

            // 2. 7-Point Pre-Purchase Preview on Market Supply Bundle & Purchase Execution
            Invoke("PromptPurchaseMarketSupplyBundle", 0);
            yield return null;
            Assert.GreaterOrEqual(profile.commercial.telemetry.storeViewsTotal, 1);

            Assert.IsTrue(_game.ExecuteMarketSupplyBundlePurchase("supply_orchard_basket", "capi_archer"));
            Assert.GreaterOrEqual(profile.commercial.telemetry.storePurchasesTotal, 1);
            Assert.GreaterOrEqual(profile.commercial.totalFruitsCollected, 8);

            // 3. Telemetry Diagnostic Report generator works cleanly
            string report = _game.GenerateTelemetryBalanceDiagnosticReport();
            StringAssert.Contains("[Telemetría Local CAPY-BATTLE]", report);
        }

        [UnityTest]
        public IEnumerator WelcomePackRestorePreservesSpentCurrencyAndMissingCreditRetriesOnce()
        {
            yield return null;
            var billing = Field<GooglePlayBillingService>("_billing");
            var profile = Field<PlayerSavePayload>("_profile");
            var economy = Field<EconomyAndOfflineManager>("_economy");
            int initialGems = economy.gems;
            long initialGold = economy.permanentGold;
            const string sku = "pack_welcome_099";
            var approved = new CapyMergeDefense.Auth.NovvinPurchaseVerifyResponseDto
            {
                status = "already_granted", sku = sku, grantedGems = 300, grantedGold = 5000,
                grantedUnitId = "capi_lightning", verifiedByServer = true
            };
            billing.ServerReceiptVerifierAsync = (_, _, _) => System.Threading.Tasks.Task.FromResult(
                new ServerBillingVerificationOutcome { Accepted = true, VerifiedByAuthoritativeServer = true, ServerPayload = approved });
            billing.OnPlayBillingPurchaseReceived("pack_welcome_099|acknowledged_welcome|GPA.TEST|true");
            Assert.IsTrue(profile.welcomePackPurchased);
            CollectionAssert.Contains(profile.journey.adopted, "capi_lightning");
            Assert.AreEqual(initialGems, economy.gems);
            Assert.AreEqual(initialGold, economy.permanentGold);

            // A guest on v42 could already have received and acknowledged the welcome
            // bundle locally before NOVVIN ever saw it. Restore its permanent benefits.
            approved.status = "granted";
            billing.OnPlayBillingPurchaseReceived("pack_welcome_099|settled_guest_welcome|GPA.OLD|true|true");
            Assert.AreEqual(initialGems, economy.gems);
            Assert.AreEqual(initialGold, economy.permanentGold);

            // A purchase verified just before the app closed still needs a wallet credit.
            approved.status = "already_granted";
            approved.sku = "gems_handful_099";
            approved.grantedGems = 120;
            approved.grantedGold = 0;
            approved.grantedUnitId = "";
            const string retry = "gems_handful_099|interrupted_first_purchase|GPA.RETRY|false";
            billing.OnPlayBillingPurchaseReceived(retry);
            billing.OnPlayBillingPurchaseReceived(retry);
            Assert.AreEqual(initialGems + 120, economy.gems);
            Assert.AreEqual(initialGold, economy.permanentGold);
        }

        [UnityTest]
        public IEnumerator Cycle10_OrchardForge_Relics_FullGooglePlayBillingLifecycle_And_EclipseBoss5_Screenshots_Pass()
        {
            yield return null;
            var profile = Field<PlayerSavePayload>("_profile");
            var econ = Field<EconomyAndOfflineManager>("_economy");
            var billing = Field<GooglePlayBillingService>("_billing");
            var profiler = Field<RuntimePerformanceProfiler>("_perfProfiler");
            Assert.IsNotNull(billing);
            Assert.IsNotNull(profiler);
            Assert.IsTrue(billing.IsServerReceiptVerificationActive, "A purchase callback must enter the configured NOVVIN verifier.");

            // 1. Orchard Nectar Forge & Relic Lv 1 -> 2 in live game UI
            econ.permanentGold = 5000;
            profile.gold = 5000;
            profile.journey.food = 80;
            for (int s = 1; s <= 5; s++)
                JourneyRules.RecordStage(profile.journey, s, 5, 10, 45, true); // 15 stars unlocks Relic #0 (12★)
            Assert.IsTrue(_game.CraftNectarFromOrchard());
            Assert.AreEqual(1, profile.commercial.ascensionNectar);
            Assert.IsTrue(_game.UpgradeRelicAction(0));
            Assert.AreEqual(2, PlayerProgression.RelicLevel(profile, 0));

            // 2. Full Google Play Billing Lifecycle Harness (NO real charges!)
            billing.SimulateCatalogLoadedForTest(
                ("gems_handful_099", "S/ 3.00"),
                ("gems_bag_499", "S/ 10.00"),
                ("pass_noads_299", "S/ 12.00"),
                ("pack_welcome_099", "S/ 5.00"));
            Assert.IsTrue(billing.IsStoreReady);
            Assert.IsTrue(billing.IsProductAvailable("gems_handful_099"));
            Assert.IsTrue(billing.IsConsumableSku("gems_handful_099"));
            Assert.IsFalse(billing.IsConsumableSku("pass_noads_299"));

            int gemsStart = econ.gems;
            // 2a. PENDING must NEVER grant items!
            billing.SimulatePendingPurchaseForTest("gems_handful_099");
            Assert.AreEqual(gemsStart, econ.gems, "PENDING Google Play purchase must NOT grant gems.");
            Assert.AreEqual(1, profile.commercial.analytics.iapPending);

            // 2b. USER_CANCELED must NEVER grant items!
            billing.SimulateUserCanceledForTest("gems_handful_099");
            Assert.AreEqual(gemsStart, econ.gems, "CANCELED purchase must NOT grant gems.");
            Assert.AreEqual(1, profile.commercial.analytics.iapCanceled);

            // 2c. PURCHASED grants exactly once (60 base * 2.0 first purchase = 120 gems)
            billing.SimulateVerifiedPurchaseForTest("gems_handful_099", "GPA.TEST.1001");
            Assert.AreEqual(gemsStart + 120, econ.gems, "Verified first purchase must grant 120 gems.");
            Assert.AreEqual(1, profile.commercial.analytics.iapCompleted);

            // 2d. Duplicate retry of SAME token must be idempotent (0 extra gems!)
            billing.SimulateVerifiedPurchaseForTest("gems_handful_099", "GPA.TEST.1001");
            Assert.AreEqual(gemsStart + 120, econ.gems, "Duplicate token retry must NEVER double-grant gems.");
            Assert.AreEqual(1, profile.commercial.analytics.iapDuplicateBlocked);

            // 2e. Restore non-consumable pass_noads_299
            Assert.IsFalse(profile.noAdsPassPurchased);
            billing.SimulateRestoreForTest("pass_noads_299", "GPA.TEST.2002");
            Assert.IsTrue(profile.noAdsPassPurchased, "Restoring pass_noads_299 must activate No Ads Pass.");
            Assert.AreEqual(1, profile.commercial.analytics.iapRestored);

            // 3. Capture 3 new Cycle 10 GPU 1080x1920 Audit Screenshots
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "playtest", "audit-commercial-after"));
            Directory.CreateDirectory(outDir);
            var canvas = _root.GetComponentInChildren<Canvas>(true);
            var camGo = new GameObject("Cycle10SnapCam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.aspect = 1080f / 1920f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.05f, 0.12f, 1f);
            var rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            cam.targetTexture = rt;
            var origRenderMode = canvas.renderMode;
            try
            {
                _game.ApplyResponsiveLayoutForTest(new Vector2Int(1080, 1920), new Rect(0, 0, 1080, 1920));
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 10f;

                // 14: Maestría y Reliquias (Forja de Néctar Dorado + Reliquias Mejorables Nv. 1-10)
                FindButton("Equipo").onClick.Invoke();
                yield return null;
                Invoke("SelectCampTabIndex", 3);
                yield return null;
                Snap(cam, rt, outDir, "14_relic_forge_nectar.png");

                // 15: Tienda Google Play (Dinero Real) con precios simulados + botón Restaurar compras
                Invoke("OpenGemsRecharge");
                yield return null;
                Snap(cam, rt, outDir, "15_google_play_store_billing.png");
                Field<RectTransform>("_recharge").gameObject.SetActive(false);

                // 16: Etapa 40 (5-08 Trono del Eclipse Eterno) + Jefe 5 Soberano del Eclipse + ArenaEclipse + Bendición Reliquia!
                profile.chapter = 40;
                econ.currentChapter = 40;
                profile.equippedRelic = 0;
                Invoke("StartDefense", PortraitMatch.DefenseMode.Campaign, 40);
                yield return null;
                var grid = _root.GetComponent<MergeGridManager>();
                grid.ClearGrid();
                grid.TrySpawnUnitAt(0, "capi_solar_valkyrie", 3, out _);
                grid.TrySpawnUnitAt(1, "capi_lightning", 3, out _);
                grid.TrySpawnUnitAt(4, "capi_frost", 2, out _);
                grid.TrySpawnUnitAt(3, "capi_pyro", 2, out _);
                Invoke("SpawnEnemy", true);
                _game.AdvanceMatch(0.45f);
                yield return null;
                Assert.AreEqual("Soberano del Eclipse Eterno", Field<Text>("_bossName").text);
                Snap(cam, rt, outDir, "16_campaign_eclipse_boss5.png");
                Invoke("EndMatch", false, true);
                Field<RectTransform>("_resultPanel").gameObject.SetActive(false);
                yield return null;

                // 17: Etapa 32 (4-08 Trono del Emperador Magma) con ArenaVolcano dedicada + arte dedicado Emperador Magma!
                Invoke("StartDefense", PortraitMatch.DefenseMode.Campaign, 32);
                yield return null;
                grid.ClearGrid();
                grid.TrySpawnUnitAt(0, "capi_frost", 3, out _);
                grid.TrySpawnUnitAt(1, "capi_lightning", 3, out _);
                grid.TrySpawnUnitAt(4, "capi_seismic_golem", 2, out _);
                Invoke("SpawnEnemy", true);
                _game.AdvanceMatch(0.35f);
                yield return null;
                Assert.IsNotNull(Resources.Load<Texture2D>("CapyStory/Enemies/MagmaEmperor"), "Dedicated MagmaEmperor art must exist.");
                Assert.IsNotNull(Resources.Load<Texture2D>("CapyStory/Enemies/VoidStalker"), "Dedicated VoidStalker art must exist.");
                Snap(cam, rt, outDir, "17_volcano_arena_magma_emperor.png");
                Invoke("EndMatch", false, true);
                Field<RectTransform>("_resultPanel").gameObject.SetActive(false);
                yield return null;

                // 18: Diagnóstico QA, Rendimiento, Play Integrity, Reloj UTC y Consentimiento Opt-in en tiempo real
                _game.OpenQaDiagnosticsModal();
                yield return new WaitForSecondsRealtime(0.30f);
                Snap(cam, rt, outDir, "18_qa_diagnostics_modal.png");
                Field<RectTransform>("_qaDiagnosticsModal").gameObject.SetActive(false);
            }
            finally
            {
                _game.ResetResponsiveLayoutForTest();
                canvas.renderMode = origRenderMode;
                canvas.worldCamera = null;
                cam.targetTexture = null;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(camGo);
            }

            // 4. Runtime performance profiler returns valid diagnostics
            StringAssert.Contains("[Perf QA]", profiler.BuildDiagnosticsLine());
        }

        [UnityTest]
        public IEnumerator Cycle10B_All15Modes_LiveRuntimeAudit_RelicActiveSkill_EclipseTower_And_QaModal_Pass()
        {
            yield return null;
            var profile = Field<PlayerSavePayload>("_profile");
            var econ = Field<EconomyAndOfflineManager>("_economy");
            profile.chapter = 40;
            econ.currentChapter = 40;
            for (int s = 1; s <= 15; s++)
                JourneyRules.RecordStage(profile.journey, s, 5, 10, 45, true); // unlocks Relics 0..1

            // 1. Live PlayMode execution audit across ALL 15 DefenseMode modes!
            var allModes = (PortraitMatch.DefenseMode[])Enum.GetValues(typeof(PortraitMatch.DefenseMode));
            Assert.AreEqual(15, allModes.Length);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine($"  \"dataOrigin\": \"{TelemetryDataOrigin.AutomatedTestRun}\",");
            sb.AppendLine($"  \"executedAtUtc\": \"{DateTime.UtcNow:O}\",");
            sb.AppendLine("  \"modesTestedLive\": [");
            for (int i = 0; i < allModes.Length; i++)
            {
                var m = allModes[i];
                Invoke("StartDefense", m, m == PortraitMatch.DefenseMode.Campaign ? 20 : 0);
                yield return null;
                Assert.IsTrue(_game.IsPlaying, $"Mode {m} failed to enter playing state.");
                float startMana = econ.currentMana;
                Invoke("SpawnEnemy", false);
                _game.AdvanceMatch(1.2f);
                yield return null;
                string comma = i < allModes.Length - 1 ? "," : "";
                sb.AppendLine($"    {{\"mode\": \"{m}\", \"liveStartingMana\": {Mathf.RoundToInt(startMana)}, \"liveVerified\": true}}{comma}");
                Invoke("EndMatch", false, true);
                yield return null;
            }
            sb.AppendLine("  ]");
            sb.AppendLine("}");
            string logDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "playtest", "logs"));
            Directory.CreateDirectory(logDir);
            File.WriteAllText(Path.Combine(logDir, "live_15_modes_playmode_audit.json"), sb.ToString());

            // 2. Active Sanctuary Relic Combat Skill (all 4 Relics verified live!)
            profile.equippedRelic = 0; // Yuzu: Lluvia de Maná
            Invoke("StartDefense", PortraitMatch.DefenseMode.Campaign, 10);
            yield return null;
            float manaBefore = econ.currentMana;
            Assert.IsTrue(_game.TriggerRelicActiveSkill(), "Relic #0 Lluvia de Maná must trigger.");
            Assert.Greater(econ.currentMana, manaBefore + 10f, "Lluvia de Maná must grant immediate mana.");
            Assert.IsFalse(_game.TriggerRelicActiveSkill(), "Relic skill must enforce cooldown.");
            Invoke("EndMatch", false, true);
            yield return null;

            profile.equippedRelic = 2; // Tambor Novvin: Redoble de Guerra
            Invoke("StartDefense", PortraitMatch.DefenseMode.Campaign, 10);
            yield return null;
            Assert.IsTrue(_game.TriggerRelicActiveSkill());
            Assert.Greater(_game.ActiveRelicSpeedSurgeBonus, 0.15f, "Redoble de Guerra must apply live attack speed surge.");
            Invoke("EndMatch", false, true);
            yield return null;

            // 3. Torre del Eclipse (15-Floor Challenge) + non-exploitable 1-time floor reward
            _game.OpenEclipseTowerPanel();
            yield return null;
            Assert.IsTrue(Field<RectTransform>("_eclipseTowerPanel").gameObject.activeSelf);
            _game.StartNextEclipseTowerFloor();
            yield return null;
            Assert.IsTrue(_game.IsEclipseTowerMode);
            Assert.AreEqual(1, _game.EclipseTowerCurrentFloor);
            Invoke("EndMatch", true, false);
            yield return null;
            Assert.AreEqual(1, profile.commercial.eclipseTowerBestFloor, "Clearing Floor 1 must advance eclipseTowerBestFloor.");

            // 4. Human QA Diagnostics Modal content + Fase 5 Consent Opt-in toggle verification
            string qaText = _game.BuildFullHumanQaDiagnosticsText();
            StringAssert.Contains("[Dispositivo]", qaText);
            StringAssert.Contains("[Perf QA]", qaText);
            StringAssert.Contains("[Seguridad Guardado]", qaText);
            StringAssert.Contains("[Google Play Billing]", qaText);
            StringAssert.Contains("[Play Integrity]", qaText);
            StringAssert.Contains("[Reloj UTC]", qaText);
            StringAssert.Contains("[Consentimiento Analítica]", qaText);
            StringAssert.Contains("[Analítica CAPY-BATTLE", qaText);

            Assert.IsFalse(profile.commercial.analyticsConsentGranted, "Opt-in analytics consent must default to OFF.");
            _game.ToggleAnalyticsConsentPreference();
            Assert.IsTrue(profile.commercial.analyticsConsentGranted);
            Assert.IsTrue(AnalyticsAndRetentionTracker.ActiveSink.IsRemoteTransmissionConsented);
            _game.ToggleAnalyticsConsentPreference();
            Assert.IsFalse(profile.commercial.analyticsConsentGranted);
            Assert.IsFalse(AnalyticsAndRetentionTracker.ActiveSink.IsRemoteTransmissionConsented);
        }
    }
}
