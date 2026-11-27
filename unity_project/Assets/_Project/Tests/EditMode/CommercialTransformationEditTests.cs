using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using CapyMergeDefense.Auth;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using CapyMergeDefense.Economy;
using CapyMergeDefense.Grid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CapyMergeDefense.Tests
{
    public class CommercialTransformationEditTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("CommercialEditTestRoot");

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
        }

        [Test]
        public void PlayCallbackRequiresAnExplicitServerGrantForTheRequestedProduct()
        {
            var billing = _root.AddComponent<GooglePlayBillingService>();
            const string sku = "gems_handful_099";
            const string callback = "gems_handful_099|unit_fixture_receipt|GPA.TEST|false";
            int credited = 0;
            billing.DeliverServerVerifiedPurchase = (id, digest, grant) =>
            {
                credited += grant.grantedGems;
                return true;
            };
            billing.OnPlayBillingPurchaseReceived(callback);
            Assert.AreEqual(0, credited);
            Assert.IsFalse(billing.LastServerVerificationSucceeded);
            var outcome = new ServerBillingVerificationOutcome { Accepted = true, VerifiedByAuthoritativeServer = true };
            billing.ServerReceiptVerifierAsync = (_, _, _) => Task.FromResult(outcome);
            billing.OnPlayBillingPurchaseReceived(callback);
            Assert.AreEqual(0, credited, "Successful transport alone cannot deliver a purchase.");
            outcome.ServerPayload = new NovvinPurchaseVerifyResponseDto
            {
                status = "granted", sku = "gems_bag_199", grantedGems = 300, verifiedByServer = true
            };
            billing.OnPlayBillingPurchaseReceived(callback);
            Assert.AreEqual(0, credited);
            outcome.ServerPayload.sku = sku;
            outcome.ServerPayload.grantedGems = 120;
            billing.OnPlayBillingPurchaseReceived(callback);
            Assert.AreEqual(120, credited);
            Assert.IsTrue(billing.LastServerVerificationSucceeded);
        }

        [Test]
        public void ImportingAReceiptSummaryDoesNotPretendTheWalletHasReceivedTheCredit()
        {
            var profile = new PlayerSavePayload();
            profile.deliveredPlayReceipts.Add("local-credit");
            CloudSaveSyncCoordinator.ReconcileServerEntitlements(profile, new NovvinPurchaseEntitlementsDto
            {
                activeReceiptHashes = new[] { "server-saw-the-order" }, noAdsPassPurchased = true
            });
            CollectionAssert.AreEqual(new[] { "local-credit" }, profile.deliveredPlayReceipts);
            Assert.Zero(profile.gems);
            Assert.IsTrue(profile.noAdsPassPurchased);
        }

        [Test]
        public void CampaignStageCatalogProvidesTenHandcraftedStagesAndTwoDistinctBosses()
        {
            var titles = new HashSet<string>();
            bool hasMudQueen = false;
            bool hasColossus = false;
            bool hasHydra = false;
            bool hasMagma = false;
            bool hasEclipse = false;
            int prevPower = 0;
            for (int stage = 1; stage <= CampaignStageCatalog.HandcraftedStageCount; stage++)
            {
                var spec = CampaignStageCatalog.Get(stage);
                Assert.AreEqual(stage, spec.Stage);
                Assert.IsFalse(string.IsNullOrWhiteSpace(spec.Title));
                Assert.IsFalse(string.IsNullOrWhiteSpace(spec.Modifier));
                if (stage >= 2) Assert.Greater(spec.FirstClearGems, 0);
                Assert.GreaterOrEqual(spec.RecommendedPower, prevPower);
                prevPower = spec.RecommendedPower;
                titles.Add(spec.Title);
                if (spec.Boss == CampaignBossArchetype.MudQueen) hasMudQueen = true;
                if (spec.Boss == CampaignBossArchetype.ObsidianColossus) hasColossus = true;
                if (spec.Boss == CampaignBossArchetype.VenomHydra) hasHydra = true;
                if (spec.Boss == CampaignBossArchetype.MagmaEmperor) hasMagma = true;
                if (spec.Boss == CampaignBossArchetype.EclipseSovereign) hasEclipse = true;
            }
            Assert.AreEqual(40, titles.Count, "All 40 handcrafted Campaign stages (Chapters 1-5) must have distinct titles.");
            Assert.IsTrue(hasMudQueen, "Campaign must include Boss 1 (Reina del Fango).");
            Assert.IsTrue(hasColossus, "Campaign must include Boss 2 (Coloso Obsidiana).");
            Assert.IsTrue(hasHydra, "Campaign must include Boss 3 (Hidra del Manglar).");
            Assert.IsTrue(hasMagma, "Campaign must include Boss 4 (Emperador Magma).");
            Assert.IsTrue(hasEclipse, "Campaign must include Boss 5 (Soberano del Eclipse).");
            Assert.AreEqual(CampaignBossArchetype.ObsidianColossus, CampaignStageCatalog.Get(8).Boss);
            Assert.AreEqual(CampaignBossArchetype.VenomHydra, CampaignStageCatalog.Get(20).Boss);
            Assert.AreEqual(CampaignBossArchetype.MagmaEmperor, CampaignStageCatalog.Get(32).Boss);
            Assert.AreEqual(CampaignBossArchetype.EclipseSovereign, CampaignStageCatalog.Get(40).Boss);
            Assert.IsTrue(CampaignStageCatalog.Get(10).GrantsPantryChest);
            Assert.IsTrue(CampaignStageCatalog.Get(16).GrantsPantryChest);
            Assert.IsTrue(CampaignStageCatalog.Get(24).GrantsPantryChest);
            Assert.IsTrue(CampaignStageCatalog.Get(32).GrantsPantryChest);
            Assert.IsTrue(CampaignStageCatalog.Get(40).GrantsPantryChest);
        }

        [Test]
        public void CombatTargetingPriorityAndElementalCombosAndBossShieldWorkCorrectly()
        {
            var route = new List<Vector3> { new Vector3(-3f, 0f, 0f), new Vector3(3f, 0f, 0f) };
            var enemies = new List<EnemyEntity>();

            EnemyEntity MakeEnemy(Vector3 pos, float hp, bool boss)
            {
                var go = new GameObject("Enemy");
                go.transform.SetParent(_root.transform, false);
                var e = go.AddComponent<EnemyEntity>();
                e.DrivenByMatch = true;
                e.Initialize(route, hp, 1f, boss);
                go.transform.position = pos;
                enemies.Add(e);
                return e;
            }

            var closeWeak = MakeEnemy(new Vector3(0.5f, 0f, 0f), 80f, false);
            var farBoss = MakeEnemy(new Vector3(2.2f, 0f, 0f), 500f, true);
            farBoss.SetShield(100f);
            bool shieldBroken = false;
            farBoss.OnShieldBroken += _ => shieldBroken = true;

            var unitGo = new GameObject("LightningUnit");
            unitGo.transform.SetParent(_root.transform, false);
            unitGo.transform.position = Vector3.zero;
            var ctrl = unitGo.AddComponent<UnitCombatController>();
            var inst = new GridUnitInstance { unitId = "capi_lightning", rank = 2, slotIndex = 0, TargetPriority = (int)TargetPriority.Strongest };
            var stats = new UnitCatalogEntry
            {
                unit_id = "capi_lightning",
                base_damage = 60f,
                attack_interval = 0.5f,
                attack_range = 6f,
                chain_bounces = 2,
                chain_damage_falloff = 0.8f
            };
            ctrl.Configure(inst, stats);
            Assert.AreEqual(TargetPriority.Strongest, ctrl.targetPriority);

            // Apply Frost/Wet to Boss first, then let Lightning trigger ¡ELECTROCUCIÓN! + 1.5x shield shatter!
            farBoss.ApplySlow(0.3f, 2.5f);
            farBoss.ApplyBrittle(0.15f, 2.5f);
            string comboLabel = null;
            ctrl.OnElementalCombo += (_, lbl, __) => comboLabel = lbl;

            ctrl.TickCombat(0.1f, enemies, null);
            Assert.AreEqual("¡ELECTROCUCIÓN!", comboLabel, "Lightning hitting a frosted boss must trigger Electrocución.");
            Assert.IsTrue(shieldBroken, "Lightning (1.5x shield bonus) + Electrocución must shatter 100 HP Obsidian Shield.");
            Assert.AreEqual(0f, farBoss.shieldHp, 0.01f);
            Assert.Less(farBoss.currentHp, 500f, "Overflow damage after shield shatter must hit Boss HP.");

            // Verify Burn DoT ticks smoothly over time
            closeWeak.ApplyBurn(20f, 2.0f);
            closeWeak.Advance(1.0f);
            Assert.Less(closeWeak.currentHp, 80f, "Burn DoT must deal continuous damage in Advance().");
        }

        [Test]
        public void CommercialProgressSaveVersion22RoundTripsWithoutBreakingLegacyGuestFormat()
        {
            var save = _root.AddComponent<SaveAndBackendSyncService>();
            var guest = new PlayerSavePayload { chapter = 1, guestEntered = true };
            string guestJson = save.ExportSignedJson(guest);
            Assert.AreEqual(17, guest.formatVersion, "Empty commercial state must preserve legacy GuestSaveVersion 17.");

            guest.commercial.ownedCosmetics.Add("skin_samurai");
            guest.commercial.equippedHatId = "hat_yuzu_crown";
            guest.commercial.harvestBestScore = 42;
            string v22Json = save.ExportSignedJson(guest);
            Assert.AreEqual(22, guest.formatVersion, "Populated commercial progress must use CommercialSaveVersion 22.");

            var reloaded = save.ImportSignedJson(v22Json);
            Assert.IsNotNull(reloaded);
            Assert.Contains("skin_samurai", reloaded.commercial.ownedCosmetics);
            Assert.AreEqual("hat_yuzu_crown", reloaded.commercial.equippedHatId);
            Assert.AreEqual(42, reloaded.commercial.harvestBestScore);

            // Tampering with commercial JSON must invalidate checksum
            Assert.IsNull(save.ImportSignedJson(v22Json.Replace("hat_yuzu_crown", "hat_lotus_leaf")));
        }

        [Test]
        public void BoutiqueCatalogHas18OriginalFunctionalCosmeticsAcross6CategoriesAndPreventsDuplicatePurchase()
        {
            Assert.AreEqual(18, CosmeticCatalog.Items.Length);
            var ids = new HashSet<string>();
            var categories = new HashSet<CosmeticCategory>();
            int goldItems = 0, gemItems = 0;
            foreach (var item in CosmeticCatalog.Items)
            {
                Assert.IsTrue(ids.Add(item.Id), $"Duplicate cosmetic ID: {item.Id}");
                categories.Add(item.Category);
                Assert.Greater(item.Price, 0);
                Assert.IsFalse(string.IsNullOrWhiteSpace(item.Name));
                Assert.IsFalse(string.IsNullOrWhiteSpace(item.Description));
                Assert.IsFalse(string.IsNullOrWhiteSpace(item.ArtResource));
                if (item.UsesGems) gemItems++; else goldItems++;
            }
            Assert.AreEqual(6, categories.Count, "Boutique must cover all 6 cosmetic categories.");
            Assert.GreaterOrEqual(goldItems, 6, "At least 6 cosmetics must be earnable with free Gold.");
            Assert.GreaterOrEqual(gemItems, 8, "Boutique must include playable Gem cosmetics.");

            var profile = new PlayerSavePayload { gold = 2000, gems = 400 };
            // Buy free-gold Hat
            Assert.IsTrue(CosmeticCatalog.TryPurchase(profile, "hat_lotus_leaf"));
            Assert.AreEqual(1350L, profile.gold);
            Assert.IsTrue(CosmeticCatalog.Owns(profile, "hat_lotus_leaf"));
            Assert.IsTrue(CosmeticCatalog.IsEquipped(profile, "hat_lotus_leaf"));
            // Duplicate purchase must fail without debiting
            Assert.IsFalse(CosmeticCatalog.TryPurchase(profile, "hat_lotus_leaf"));
            Assert.AreEqual(1350L, profile.gold);
            // Buy gem Skin + verify equip toggle
            Assert.IsTrue(CosmeticCatalog.TryPurchase(profile, "skin_samurai"));
            Assert.AreEqual(160, profile.gems);
            Assert.IsTrue(CosmeticCatalog.ToggleEquip(profile, "skin_samurai"));
            Assert.IsFalse(CosmeticCatalog.IsEquipped(profile, "skin_samurai"));
            Assert.IsTrue(CosmeticCatalog.ToggleEquip(profile, "skin_samurai"));
            Assert.IsTrue(CosmeticCatalog.IsEquipped(profile, "skin_samurai"));
        }

        [Test]
        public void MissionsAlbumSetsAchievementsAndUtcEventRollAndPreventDuplicateClaims()
        {
            var profile = new PlayerSavePayload { chapter = 5, bestMergeRank = 4, gold = 0, gems = 0 };
            int day = 20500;
            MissionsAndAlbumCatalog.RollCounters(profile, day);

            // Daily mission 0 (6 merges)
            profile.commercial.dailyMerges = 6;
            Assert.IsTrue(MissionsAndAlbumCatalog.TryClaimDailyMission(profile, day, 0));
            Assert.AreEqual(150L, profile.gold);
            Assert.IsFalse(MissionsAndAlbumCatalog.TryClaimDailyMission(profile, day, 0), "Cannot claim daily mission twice.");

            // Next day resets counters cleanly
            MissionsAndAlbumCatalog.RollCounters(profile, day + 1);
            Assert.AreEqual(0, profile.commercial.dailyMerges);
            Assert.AreEqual(0, profile.commercial.dailyMissionsClaimedMask);

            // Weekly mission 0 (4 wins)
            profile.commercial.weeklyWins = 4;
            Assert.IsTrue(MissionsAndAlbumCatalog.TryClaimWeeklyMission(profile, day + 1, 0));
            Assert.AreEqual(20, profile.gems);
            Assert.IsFalse(MissionsAndAlbumCatalog.TryClaimWeeklyMission(profile, day + 1, 0));

            // Permanent achievements (first win + merge master R4+)
            var catalog = new List<UnitCatalogEntry>
            {
                new UnitCatalogEntry { unit_id = "capi_archer" },
                new UnitCatalogEntry { unit_id = "capi_pyro" },
                new UnitCatalogEntry { unit_id = "capi_frost" },
                new UnitCatalogEntry { unit_id = "capi_wind_totem" }
            };
            Assert.IsTrue(MissionsAndAlbumCatalog.TryClaimAchievement(profile, catalog, "ach_first_win"));
            Assert.IsTrue(MissionsAndAlbumCatalog.TryClaimAchievement(profile, catalog, "ach_merge_master"));
            Assert.AreEqual(55, profile.gems);
            Assert.IsFalse(MissionsAndAlbumCatalog.TryClaimAchievement(profile, catalog, "ach_first_win"));

            // Album set 1 (Guardianes del Manantial — all 4 unlocked by chapter 5!)
            Assert.IsTrue(MissionsAndAlbumCatalog.TryClaimAlbumSet(profile, catalog, "set_sanctuary_core"));
            Assert.AreEqual(90, profile.gems);
            Assert.IsFalse(MissionsAndAlbumCatalog.TryClaimAlbumSet(profile, catalog, "set_sanctuary_core"));

            // Real UTC rotating event always returns valid title & subtitle
            for (int w = 0; w < 3; w++)
            {
                var ev = MissionsAndAlbumCatalog.ActiveSpecialEvent(day + w * 7);
                Assert.IsFalse(string.IsNullOrWhiteSpace(ev.Title));
                Assert.IsFalse(string.IsNullOrWhiteSpace(ev.Subtitle));
            }
        }

        [Test]
        public void Cycle6ProgressionRarityRequirementsFruitSinksAndAntiExploitGuardsWork()
        {
            // 1. Rarity-scaled upgrade costs & fruit requirements (Lv 1->2 accessible with 0 fruits; Lv 2->3+ requires fruits)
            Assert.AreEqual(0, PlayerProgression.FruitCost(1, "Common"));
            Assert.Greater(PlayerProgression.FruitCost(2, "Common"), 0);
            Assert.Greater(PlayerProgression.GoldCost(3, "Legendary"), PlayerProgression.GoldCost(3, "Common"));
            Assert.Greater(PlayerProgression.EvolutionGoldCost(0, "Legendary"), PlayerProgression.EvolutionGoldCost(0, "Common"));
            Assert.Greater(PlayerProgression.EvolutionFruitCost(0, "Common"), 0);

            var p = new PlayerSavePayload { gold = 500, chapter = 4 };
            p.journey.food = 0;
            PlayerProgression.AddFragments(p, "capi_archer", 10);

            // Lv 1 -> 2 works with 0 fruits
            Assert.IsTrue(PlayerProgression.TryUpgrade(p, "capi_archer", "Common"));
            Assert.AreEqual(2, PlayerProgression.Level(p, "capi_archer"));

            // Lv 2 -> 3 MUST fail when food == 0, and succeed once fruits are gathered!
            Assert.IsFalse(PlayerProgression.TryUpgrade(p, "capi_archer", "Common"), "Lv 2->3 must require fruits.");
            p.journey.food = 5;
            Assert.IsTrue(PlayerProgression.TryUpgrade(p, "capi_archer", "Common"));
            Assert.AreEqual(3, PlayerProgression.Level(p, "capi_archer"));
            Assert.Less(p.journey.food, 5, "Lv 2->3 upgrade must consume fruits.");

            // 2. Real perceptible combat stat scaling by Level & Evolution
            Assert.Greater(PlayerProgression.LevelAttackSpeedBonus(5), 0f);
            Assert.Greater(PlayerProgression.DefenderMaxHealthBonus(5, 2), PlayerProgression.DefenderMaxHealthBonus(1, 0));
            Assert.Greater(PlayerProgression.SupportAuraMultiplier(5, 2), 1f);
            Assert.Greater(PlayerProgression.ManaGenerationMultiplier(5, 2), 1f);

            // 3. Anti-Time-Travel Clock Rollback Guard
            int today = 20600;
            MissionsAndAlbumCatalog.RollCounters(p, today);
            p.commercial.dailyMerges = 6;
            Assert.IsTrue(MissionsAndAlbumCatalog.TryClaimDailyMission(p, today, 0));
            // Attempt clock rollback exploit to yesterday (today - 1)
            MissionsAndAlbumCatalog.RollCounters(p, today - 1);
            Assert.AreEqual(1, p.commercial.dailyMissionsClaimedMask, "Clock rollback must NEVER reset claimed daily missions.");
            Assert.IsFalse(MissionsAndAlbumCatalog.TryClaimDailyMission(p, today - 1, 0));

            // 4. Daily Repeatable Minigame Cap & Market Supply Bundle Daily Stock Cap
            Assert.IsTrue(MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(p, today, "viking", 1));
            Assert.IsFalse(MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(p, today, "viking", 1), "2nd Viking win same day must not grant full epic shard allowance.");

            p.gold = 2000;
            p.gems = 300;
            Assert.AreEqual(2, MissionsAndAlbumCatalog.RemainingMarketSupplyStock(p, today, "supply_orchard_basket"));
            Assert.IsTrue(MissionsAndAlbumCatalog.TryPurchaseMarketSupplyBundle(p, today, "supply_orchard_basket", "capi_archer"));
            Assert.IsTrue(MissionsAndAlbumCatalog.TryPurchaseMarketSupplyBundle(p, today, "supply_orchard_basket", "capi_archer"));
            Assert.AreEqual(0, MissionsAndAlbumCatalog.RemainingMarketSupplyStock(p, today, "supply_orchard_basket"));
            Assert.IsFalse(MissionsAndAlbumCatalog.TryPurchaseMarketSupplyBundle(p, today, "supply_orchard_basket", "capi_archer"), "Must enforce daily market supply cap.");

            // 5. Phase 3.4 Deterministic 6-Profile x 6-Horizon Economy Simulation (36 Checkpoints)
            var simReport = DeterministicEconomySimulator.RunFull6x6Simulation();
            Assert.AreEqual(36, simReport.checkpoints.Count);
            foreach (var cp in simReport.checkpoints)
            {
                Assert.Greater(cp.goldObtained, 0L);
                Assert.Greater(cp.fruitsObtained, 0);
                if (cp.simulatedHours <= 24f)
                    Assert.Less(cp.stagesCompleted, 20, $"Profile {cp.profileName} at {cp.horizonLabel} must not exhaust all 20 stages in a single day.");
            }
            string logDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "playtest", "logs"));
            System.IO.Directory.CreateDirectory(logDir);
            System.IO.File.WriteAllText(System.IO.Path.Combine(logDir, "economy_simulation_6x6.json"), JsonUtility.ToJson(simReport, true));

            // 6. Phase 4.3 Deterministic Mana & Board Pacing Simulation at 60s, 120s, and 300s across 4 modes
            var manaReport = DeterministicEconomySimulator.RunManaPacingSimulation60_120_300();
            Assert.AreEqual(12, manaReport.checkpoints.Count);
            foreach (var mp in manaReport.checkpoints)
            {
                Assert.Greater(mp.timeToFillBoardSeconds, 90, $"Mode {mp.modeName} must never allow filling all 9 board slots in under 60 seconds.");
                if (mp.secondsElapsed == 60)
                    Assert.Less(mp.unitsOnBoard, 9, $"At 60s in {mp.modeName}, board must not be completely full (9/9).");
            }
            System.IO.File.WriteAllText(System.IO.Path.Combine(logDir, "mana_pacing_60_120_300.json"), JsonUtility.ToJson(manaReport, true));
        }

        [Test]
        public void Cycle7_8_9_SecondaryObjectives_Achievements10_And_TelemetryDiagnostics_AreVerified()
        {
            // 1. Every one of the 20 campaign stages has a non-empty SecondaryObjective
            for (int s = 1; s <= 20; s++)
            {
                var spec = CampaignStageCatalog.Get(s);
                Assert.IsFalse(string.IsNullOrWhiteSpace(spec.SecondaryObjective), $"Stage {s} must define a tactical secondary objective.");
            }

            // 2. Achievements expanded to 10 permanent milestones including agricultural 50-apple goal & elemental synergy boss kill
            Assert.AreEqual(10, MissionsAndAlbumCatalog.Achievements.Length);
            var profile = new PlayerSavePayload();
            profile.commercial = new CommercialProgress();
            profile.commercial.totalFruitsCollected = 52;
            profile.commercial.tacticalSynergyBossKills = 1;
            var catalog = new List<UnitCatalogEntry> { new UnitCatalogEntry { unit_id = "capi_archer" } };

            Assert.IsTrue(MissionsAndAlbumCatalog.TryClaimAchievement(profile, catalog, "ach_apple_harvester"));
            Assert.IsTrue(MissionsAndAlbumCatalog.TryClaimAchievement(profile, catalog, "ach_synergy_boss"));
            Assert.IsFalse(MissionsAndAlbumCatalog.TryClaimAchievement(profile, catalog, "ach_apple_harvester"));

            // 3. Untouched profile keeps CommercialProgress.HasAnyData == false even if passive telemetry struct exists
            var cleanProfile = new PlayerSavePayload();
            cleanProfile.commercial = new CommercialProgress();
            cleanProfile.commercial.telemetry.levelsStarted = 3;
            Assert.IsFalse(cleanProfile.commercial.HasAnyData, "Passive telemetry counters must not force older save formatVersion migration on untouched profiles.");
        }

        [Test]
        public void Cycle10_LongTermEconomy_OrchardForge_Relics_EvoV_All14Modes_Security_And_Retention_AreVerified()
        {
            // 1. Orchard Nectar Forge & Upgradeable Relics Lv 1..10 + Evolution Stage V (Guardián Ancestral)
            var p = new PlayerSavePayload { gold = 25000, evolutionEssence = 40, chapter = 25 };
            p.journey.food = 180;
            p.commercial = new CommercialProgress();
            Assert.IsTrue(PlayerProgression.TryCraftNectar(p, volcanoForgeEvent: true));
            Assert.AreEqual(1, p.commercial.ascensionNectar);
            Assert.AreEqual(165, p.journey.food);
            Assert.AreEqual(25000 - 96, p.gold);

            // Upgrade Relic #0 (Amuleto de Yuzu, req 12 stars) from Lv 1 -> Lv 4 (requiring Fruits + Nectar + Gold)
            Assert.IsTrue(PlayerProgression.TryUpgradeRelic(p, 0, starsEarned: 20, requiredStars: 12));
            Assert.AreEqual(2, PlayerProgression.RelicLevel(p, 0));
            Assert.IsTrue(PlayerProgression.TryUpgradeRelic(p, 0, starsEarned: 20, requiredStars: 12));
            Assert.AreEqual(3, PlayerProgression.RelicLevel(p, 0));
            Assert.IsTrue(PlayerProgression.TryUpgradeRelic(p, 0, starsEarned: 20, requiredStars: 12));
            Assert.AreEqual(4, PlayerProgression.RelicLevel(p, 0));
            Assert.AreEqual(0, p.commercial.ascensionNectar, "Relic Lv 3->4 must consume 1 Golden Nectar.");

            // Evolution Stage IV -> V (Guardián Ancestral) requires Level 14+, Fruits, Essences, Gold, Fragments AND Nectar!
            p.units.Add(new UnitProgress { unitId = "capi_archer", level = 14, fragments = 150, evolutionStage = 3 });
            Assert.IsFalse(PlayerProgression.CanEvolve(p, "capi_archer", "Common"), "Stage V must require Golden Nectar.");
            p.commercial.ascensionNectar = 3;
            Assert.IsTrue(PlayerProgression.TryEvolve(p, "capi_archer", "Common"));
            Assert.AreEqual(4, PlayerProgression.EvolutionStage(p, "capi_archer"));
            Assert.AreEqual(0, p.commercial.ascensionNectar);
            Assert.Greater(PlayerProgression.EvolutionPowerMultiplier(4), PlayerProgression.EvolutionPowerMultiplier(3));

            // 2. Verify Cycle 10 Fixed 6x6 Deterministic Economy Simulation (addresses all 3 user findings!)
            var sim = DeterministicEconomySimulator.RunFull6x6Simulation();
            Assert.AreEqual(36, sim.checkpoints.Count);
            Assert.AreEqual(TelemetryDataOrigin.DeterministicSimulation, sim.dataOrigin);
            var casual30m = sim.checkpoints.Find(c => c.profileName.Contains("Casual") && c.horizonLabel == "30 minutos");
            var casual30d = sim.checkpoints.Find(c => c.profileName.Contains("Casual") && c.horizonLabel == "30 días");
            Assert.IsNotNull(casual30m);
            Assert.IsNotNull(casual30d);
            Assert.LessOrEqual(casual30m.upgradesCompleted, 6, "Casual 30 min must not perform 13 upgrades.");
            Assert.Less(casual30d.stagesCompleted, 36, "Casual 30 days must leave endgame Chapter 4-5 stages remaining.");
            Assert.Less(casual30d.charactersUnlocked, 25, "Casual 30 days must not finish unlocking all 25 heroes.");
            Assert.GreaterOrEqual(casual30d.fruitAbsorptionPercent, 75f, "Orchard Forge + Relic upgrades + Evo V must absorb >=75% of fruits by Day 30.");
            Assert.Greater(casual30d.nectarCrafted, 0);
            Assert.Greater(casual30d.relicUpgrades, 0);

            // 3. Individual Audit of ALL 15 Combat Modes + Export JSON
            var modesReport = DeterministicEconomySimulator.RunAll14ModesAudit();
            Assert.AreEqual(15, modesReport.modes.Count, "Every one of the 15 DefenseMode combat modes must be audited individually.");
            foreach (var m in modesReport.modes)
            {
                Assert.Greater(m.timeToFillBoardSec, 90, $"Mode {m.modeId} must never fill the 9-slot board in <60s.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(m.exploitStatus));
            }
            string logDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "playtest", "logs"));
            System.IO.Directory.CreateDirectory(logDir);
            System.IO.File.WriteAllText(System.IO.Path.Combine(logDir, "all_14_modes_audit.json"), JsonUtility.ToJson(modesReport, true));

            // 4. Verify new Per-Mode Anti-Exploit Daily Caps (BossRush, TimeTrial, LaneSiege, ArenaDuel) & 5 Rotating Events & 12 Roadmap Goals
            int day = 20700;
            Assert.IsTrue(MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(p, day, "lane_siege", 2));
            Assert.IsTrue(MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(p, day, "lane_siege", 2));
            Assert.IsFalse(MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(p, day, "lane_siege", 2), "3rd LaneSiege win same day must not grant full Essence.");
            Assert.IsTrue(MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(p, day, "boss_rush", 2));
            Assert.IsTrue(MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(p, day, "boss_rush", 2));
            Assert.IsFalse(MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(p, day, "boss_rush", 2));
            Assert.AreEqual(12, MissionsAndAlbumCatalog.RoadmapGoals.Length);
            var eventTitles = new HashSet<string>();
            for (int w = 0; w < 5; w++) eventTitles.Add(MissionsAndAlbumCatalog.ActiveSpecialEvent(day + w * 7).Title);
            Assert.AreEqual(5, eventTitles.Count, "Must have 5 distinct rotating weekly UTC events.");

            // 5. Save Security Hardening (HMAC tag, monotonic revision rollback detection, clock rollback anomaly)
            var saveGo = new GameObject("SaveSecTest");
            var saveSvc = saveGo.AddComponent<SaveAndBackendSyncService>();
            saveSvc.StorageKey = "CAPY_TEST_SEC_C10";
            try
            {
                PlayerPrefs.DeleteKey("CAPY_TEST_SEC_C10");
                PlayerPrefs.DeleteKey("CAPY_TEST_SEC_C10_backup");
                PlayerPrefs.DeleteKey("CAPY_TEST_SEC_C10_rev");
                saveSvc.SaveLocal(p);
                int rev1 = p.commercial.saveRevision;
                string hmac1 = saveSvc.ComputeHmacIntegrityTag(p);
                Assert.IsFalse(string.IsNullOrEmpty(hmac1));
                saveSvc.SaveLocal(p);
                Assert.Greater(p.commercial.saveRevision, rev1);
                var olderClone = new PlayerSavePayload { commercial = new CommercialProgress { saveRevision = rev1 } };
                Assert.IsTrue(saveSvc.IsSaveRollbackSuspected(olderClone), "Replaying an older save revision must be detected.");
                MissionsAndAlbumCatalog.RollCounters(p, day - 3);
                Assert.Greater(p.commercial.clockAnomalyCount, 0, "Backward clock jump must be recorded in clockAnomalyCount.");
                StringAssert.Contains("[Seguridad Guardado]", saveSvc.AuditLocalSaveSecurity(p));
            }
            finally
            {
                PlayerPrefs.DeleteKey("CAPY_TEST_SEC_C10");
                PlayerPrefs.DeleteKey("CAPY_TEST_SEC_C10_backup");
                PlayerPrefs.DeleteKey("CAPY_TEST_SEC_C10_rev");
                Object.DestroyImmediate(saveGo);
            }

            // 6. Retention D1/D7/D30 & Funnel Analytics (strictly tagged dataOrigin)
            var ap = new PlayerSavePayload();
            AnalyticsAndRetentionTracker.RecordSessionStart(ap, 20700, TelemetryDataOrigin.AutomatedTestRun);
            AnalyticsAndRetentionTracker.RecordSessionStart(ap, 20701, TelemetryDataOrigin.AutomatedTestRun);
            AnalyticsAndRetentionTracker.RecordSessionStart(ap, 20707, TelemetryDataOrigin.AutomatedTestRun);
            AnalyticsAndRetentionTracker.RecordTutorialStep(ap, 2, completed: true);
            AnalyticsAndRetentionTracker.RecordStageOutcome(ap, 4, startedOnly: true, won: false, abandoned: false);
            AnalyticsAndRetentionTracker.RecordStageOutcome(ap, 4, startedOnly: false, won: false, abandoned: true);
            Assert.IsTrue(AnalyticsAndRetentionTracker.HasRetentionDay(ap, 1));
            Assert.IsTrue(AnalyticsAndRetentionTracker.HasRetentionDay(ap, 7));
            Assert.IsFalse(AnalyticsAndRetentionTracker.HasRetentionDay(ap, 30));
            StringAssert.Contains("AUTOMATED_TEST_RUN", AnalyticsAndRetentionTracker.BuildRetentionSummaryReport(ap));
        }

        [Test]
        public void Phase5_ConsentAnalytics_PlayIntegrity_AuthoritativeClock_CloudSaveConflictMerge_And_DedicatedArt_AreVerified()
        {
            // 1. Dedicated illustrated art for ALL Cycle 10/Fase 5 bosses, enemies and biomes
            foreach (string resPath in new[]
            {
                "CapyStory/Enemies/ObsidianColossus",
                "CapyStory/Enemies/VenomHydra",
                "CapyStory/Enemies/MagmaEmperor",
                "CapyStory/Enemies/EclipseSovereign",
                "CapyStory/Enemies/AshShaman",
                "CapyStory/Enemies/VoidStalker",
                "CapyStory/Lodge/ArenaVolcano",
                "CapyStory/Lodge/ArenaEclipse"
            })
            {
                var tex = Resources.Load<Texture2D>(resPath);
                Assert.IsNotNull(tex, $"Dedicated art missing: {resPath}");
                Assert.GreaterOrEqual(tex.width, 256, $"Dedicated art resolution too low: {resPath}");
            }

            // 2. Consent-aware remote analytics sink (opt-in default OFF, revoking clears remote queue)
            var prevSink = AnalyticsAndRetentionTracker.ActiveSink;
            var sink = new ConsentAwareRemoteAnalyticsSink();
            AnalyticsAndRetentionTracker.ActiveSink = sink;
            try
            {
                var prof = new PlayerSavePayload();
                Assert.IsFalse(sink.IsRemoteTransmissionConsented);
                Assert.IsFalse(sink.IsExternalBackendConnected);
                AnalyticsAndRetentionTracker.RecordStageOutcome(prof, 1, startedOnly: true, won: false, abandoned: false);
                Assert.AreEqual(0, sink.QueuedRemoteBatchCount, "No event may enter remote queue without explicit user consent.");

                AnalyticsAndRetentionTracker.ApplyConsentPreference(prof, true);
                Assert.IsTrue(prof.commercial.analyticsConsentPrompted);
                Assert.IsTrue(prof.commercial.analyticsConsentGranted);
                Assert.IsTrue(sink.IsRemoteTransmissionConsented);
                Assert.IsFalse(sink.IsExternalBackendConnected, "Without a collector endpoint URL, backend must honestly report disconnected.");
                AnalyticsAndRetentionTracker.RecordStageOutcome(prof, 1, startedOnly: false, won: true, abandoned: false);
                Assert.GreaterOrEqual(sink.QueuedRemoteBatchCount, 1);

                AnalyticsAndRetentionTracker.ApplyConsentPreference(prof, false);
                Assert.IsFalse(sink.IsRemoteTransmissionConsented);
                Assert.AreEqual(0, sink.QueuedRemoteBatchCount, "Revoking consent must clear pending remote queue.");
            }
            finally
            {
                AnalyticsAndRetentionTracker.ActiveSink = prevSink;
            }

            // 3. Google Play Integrity bridge honesty contract (never fakes production attestation)
            var integrity = new PlayIntegrityClientBridge();
            var report = integrity.EvaluateReadiness();
            Assert.AreEqual(PlayIntegrityReadiness.NotConfiguredRequiresCloudProjectAndBackend, report.Readiness);
            Assert.IsFalse(report.IsProductionAttested);

            // 4. Authoritative Server UTC Clock Guard (skew & tamper detection)
            var clock = new AuthoritativeClockGuard();
            Assert.IsFalse(clock.HasAuthoritativeServerTime);
            StringAssert.Contains("SOLO_LOCAL", clock.BuildClockStatusLine());
            long skewedServerUtc = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1800L; // local device +30 min ahead
            clock.SyncServerUtc(skewedServerUtc, 100f);
            Assert.IsTrue(clock.HasAuthoritativeServerTime);
            Assert.IsTrue(clock.IsClockTamperSuspected, "30-minute clock skew must trigger tamper suspicion.");
            Assert.AreEqual(skewedServerUtc + 45L, clock.GetTrustedUnixUtc(145f));

            // 5. Cloud Save Envelope & Conflict Resolution strictly preserves paid entitlements and receipts
            var local = new PlayerSavePayload { playerId = "novvin_u1", chapter = 12, noAdsPassPurchased = true };
            local.deliveredPlayReceipts.Add("GPA.LOCAL.111");
            local.commercial = new CommercialProgress { saveRevision = 5, eclipseTowerBestFloor = 4 };

            var cloud = new PlayerSavePayload { playerId = "novvin_u1", chapter = 18, welcomePackPurchased = true };
            cloud.deliveredPlayReceipts.Add("GPA.CLOUD.222");
            cloud.commercial = new CommercialProgress { saveRevision = 8, eclipseTowerBestFloor = 2 };

            var merged = CloudSaveSyncCoordinator.ResolveConflictPreserveEntitlements(local, cloud);
            Assert.AreEqual(18, merged.chapter, "Higher-progress cloud save must win campaign progress.");
            Assert.IsTrue(merged.noAdsPassPurchased, "Local paid No Ads entitlement MUST survive cloud conflict merge.");
            Assert.IsTrue(merged.welcomePackPurchased, "Cloud paid Welcome Pack entitlement MUST survive conflict merge.");
            CollectionAssert.Contains(merged.deliveredPlayReceipts, "GPA.LOCAL.111");
            CollectionAssert.Contains(merged.deliveredPlayReceipts, "GPA.CLOUD.222");
            Assert.AreEqual(4, merged.commercial.eclipseTowerBestFloor, "Highest Eclipse Tower floor must be preserved.");
            Assert.Greater(merged.commercial.saveRevision, 8);

            var envGo = new GameObject("CloudEnvelopeTest");
            var envSave = envGo.AddComponent<SaveAndBackendSyncService>();
            try
            {
                var env = CloudSaveSyncCoordinator.BuildEnvelope(merged, envSave);
                Assert.IsNotNull(env);
                Assert.AreEqual("capy-cloud-v1", env.schemaVersion);
                Assert.IsFalse(string.IsNullOrEmpty(env.hmacIntegrityTag));
                Assert.IsFalse(string.IsNullOrEmpty(env.signedSaveJson));
            }
            finally
            {
                Object.DestroyImmediate(envGo);
            }
        }

        [Test]
        public void Cycle12_Deep14DomainCloudSaveConflictMerge_ServerEntitlementRevocation_And_AnalyticsPiiSanitizer_AreVerified()
        {
            // Device 1: higher chapter, Eclipse Tower floor 9, No Ads Pass, Samurai skin, Relic #0 Lv 5, Hero Lv 11 + Evo 3
            var dev1 = new PlayerSavePayload
            {
                playerId = "cb_1111222233334444",
                chapter = 24,
                gold = 8400,
                gems = 320,
                evolutionEssence = 14,
                noAdsPassPurchased = true,
                equippedRelic = 0,
                masteryLevels = new[] { 3, 2, 1, 4, 2, 1 },
                deliveredPlayReceipts = new List<string> { "REC_DEV1" },
                units = new List<UnitProgress>
                {
                    new UnitProgress { unitId = "capi_archer", level = 11, fragments = 40, evolutionStage = 3, attackTraining = 3 },
                    new UnitProgress { unitId = "capi_pyro", level = 7, fragments = 18, evolutionStage = 1 }
                },
                journey = new JourneyProgress
                {
                    experience = 5400,
                    food = 95,
                    adopted = new List<string> { "capi_archer", "capi_pyro", "capi_frost" },
                    scores = new List<StageScore> { new StageScore { number = 1, stars = 3 }, new StageScore { number = 24, stars = 2 } }
                },
                commercial = new CommercialProgress
                {
                    saveRevision = 5,
                    ascensionNectar = 4,
                    eclipseTowerBestFloor = 9,
                    relicLevels = new[] { 5, 1, 1, 1 },
                    ownedCosmetics = new List<string> { "skin_samurai" },
                    claimedAlbumSets = new List<string> { "set_marsh" },
                    claimedAchievements = new List<string> { "ach_boss_1" },
                    roadmapClaimedMask = 1 << 0
                }
            };

            // Device 2: played offline, Welcome Pack purchased, Hero Archer Lv 13, new Hero Frost Lv 6, Relic #2 Lv 4, Stage 24 3-star, Astral skin, Achievement #2
            var dev2 = new PlayerSavePayload
            {
                playerId = "cb_1111222233334444",
                chapter = 18,
                gold = 4100,
                gems = 610,
                evolutionEssence = 9,
                welcomePackPurchased = true,
                masteryLevels = new[] { 1, 5, 1, 2, 2, 3 },
                deliveredPlayReceipts = new List<string> { "REC_DEV2" },
                units = new List<UnitProgress>
                {
                    new UnitProgress { unitId = "capi_archer", level = 13, fragments = 25, evolutionStage = 2, guardTraining = 4 },
                    new UnitProgress { unitId = "capi_frost", level = 6, fragments = 30, evolutionStage = 1 }
                },
                journey = new JourneyProgress
                {
                    experience = 6100,
                    food = 120,
                    adopted = new List<string> { "capi_archer", "capi_lightning" },
                    scores = new List<StageScore> { new StageScore { number = 24, stars = 3 }, new StageScore { number = 12, stars = 3 } }
                },
                commercial = new CommercialProgress
                {
                    saveRevision = 4,
                    ascensionNectar = 6,
                    eclipseTowerBestFloor = 4,
                    relicLevels = new[] { 2, 1, 4, 1 },
                    ownedCosmetics = new List<string> { "skin_astral" },
                    claimedAlbumSets = new List<string> { "set_frost" },
                    claimedAchievements = new List<string> { "ach_tower_1" },
                    roadmapClaimedMask = 1 << 3
                }
            };

            var merged = CloudSaveSyncCoordinator.ResolveConflictPreserveEntitlements(dev2, dev1);
            Assert.AreEqual(24, merged.chapter);
            Assert.AreEqual(6100, merged.journey.experience);
            Assert.AreEqual(120, merged.journey.food);
            Assert.AreEqual(6, merged.commercial.ascensionNectar);
            Assert.AreEqual(14, merged.evolutionEssence);
            Assert.AreEqual(9, merged.commercial.eclipseTowerBestFloor);
            Assert.IsTrue(merged.noAdsPassPurchased, "Device 1 No Ads Pass must survive merge.");
            Assert.IsTrue(merged.welcomePackPurchased, "Device 2 Welcome Pack must survive merge.");
            CollectionAssert.Contains(merged.deliveredPlayReceipts, "REC_DEV1");
            CollectionAssert.Contains(merged.deliveredPlayReceipts, "REC_DEV2");
            Assert.AreEqual(13, merged.units.Find(u => u.unitId == "capi_archer").level);
            Assert.AreEqual(40, merged.units.Find(u => u.unitId == "capi_archer").fragments);
            Assert.AreEqual(3, merged.units.Find(u => u.unitId == "capi_archer").evolutionStage);
            Assert.AreEqual(4, merged.units.Find(u => u.unitId == "capi_archer").guardTraining);
            Assert.IsNotNull(merged.units.Find(u => u.unitId == "capi_frost"));
            Assert.AreEqual(5, merged.commercial.relicLevels[0]);
            Assert.AreEqual(4, merged.commercial.relicLevels[2]);
            Assert.AreEqual(5, merged.masteryLevels[1]);
            Assert.AreEqual(3, merged.journey.scores.Find(s => s.number == 24).stars);
            Assert.AreEqual((1 << 0) | (1 << 3), merged.commercial.roadmapClaimedMask);
            CollectionAssert.Contains(merged.commercial.ownedCosmetics, "skin_samurai");
            CollectionAssert.Contains(merged.commercial.ownedCosmetics, "skin_astral");
            CollectionAssert.Contains(merged.commercial.claimedAchievements, "ach_boss_1");
            CollectionAssert.Contains(merged.commercial.claimedAchievements, "ach_tower_1");

            // Server refund revocation cleanly revokes refunded SKU while preserving active one
            CloudSaveSyncCoordinator.ReconcileServerEntitlements(merged, new NovvinPurchaseEntitlementsDto
            {
                noAdsPassPurchased = false,
                welcomePackPurchased = true,
                revokedSkus = new[] { "pass_noads_299" }
            });
            Assert.IsFalse(merged.noAdsPassPurchased, "Refunded pass_noads_299 must be revoked cleanly.");
            Assert.IsTrue(merged.welcomePackPurchased, "Active welcomePackPurchased must remain untouched.");

            // Client PII sanitizer strips sensitive payloads
            Assert.AreEqual("{\"redacted\":true}", ConsentAwareRemoteAnalyticsSink.SanitizeJsonNoPii("{\"email\":\"test@novvinapp.com\"}"));
            Assert.AreEqual("{\"stage\":4}", ConsentAwareRemoteAnalyticsSink.SanitizeJsonNoPii("{\"stage\":4}"));
        }

        [UnityTest]
        public IEnumerator Cycle12_LiveHttpUnityToNovvinBackend_Billing_Integrity_TwoDeviceCloudSave_And_OptInAnalytics_EndToEnd()
        {
            string baseUrl = Environment.GetEnvironmentVariable("CAPY_LIVE_BACKEND_URL");
            string token = Environment.GetEnvironmentVariable("CAPY_LIVE_BACKEND_TOKEN");
            string playerId = Environment.GetEnvironmentVariable("CAPY_LIVE_BACKEND_PLAYER_ID");
            if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(playerId))
                Assert.Ignore("Skipping live HTTP backend test when CAPY_LIVE_BACKEND_URL is not running.");

            var saveGo = new GameObject("LiveBackendSaveSvc");
            var saveSvc = saveGo.AddComponent<SaveAndBackendSyncService>();
            saveSvc.StorageKey = "CAPY_TEST_LIVE_HTTP_C12";
            var billingGo = new GameObject("LiveBackendBillingSvc");
            var billingSvc = billingGo.AddComponent<GooglePlayBillingService>();

            var task = RunLiveHttpE2EAsync(baseUrl, token, playerId, saveSvc, billingSvc);
            float deadline = Time.realtimeSinceStartup + 30f;
            while (!task.IsCompleted && Time.realtimeSinceStartup < deadline)
                yield return null;

            Object.DestroyImmediate(saveGo);
            Object.DestroyImmediate(billingGo);

            Assert.IsTrue(task.IsCompleted, "Live HTTP Unity <-> NOVVIN E2E test timed out after 30s.");
            task.GetAwaiter().GetResult();
        }

        private static async Task RunLiveHttpE2EAsync(
            string baseUrl,
            string token,
            string playerId,
            SaveAndBackendSyncService saveSvc,
            GooglePlayBillingService billingSvc)
        {
            using var client = new NovvinAuthClient(baseUrl);

            // 1. Authoritative Server UTC Clock Sync
            var timeRes = await client.FetchServerTimeAsync();
            Assert.IsTrue(timeRes.Ok, "GET /time must succeed against live NOVVIN backend.");
            var clock = new AuthoritativeClockGuard();
            clock.SyncServerUtc(timeRes.Data.serverUnixUtc, 10f);
            Assert.IsTrue(clock.HasAuthoritativeServerTime);

            // 2. Server-First Google Play Billing Verification (rejects forged, accepts verified, delivers exact server gems!)
            int deliveredGems = 0;
            billingSvc.DeliverServerVerifiedPurchase = (sku, digest, srvResp) =>
            {
                deliveredGems += srvResp.grantedGems;
                return true;
            };
            billingSvc.ServerReceiptVerifierAsync = async (sku, pToken, ordId) =>
            {
                var v = await client.VerifyGooglePlayPurchaseAsync(token, playerId, sku, pToken, ordId);
                return new ServerBillingVerificationOutcome
                {
                    Accepted = v.Ok && v.Data != null && v.Data.verifiedByServer,
                    VerifiedByAuthoritativeServer = v.Ok && v.Data != null && v.Data.verifiedByServer,
                    Reason = v.UserMessage,
                    ServerPayload = v.Data
                };
            };
            Assert.IsTrue(billingSvc.IsServerReceiptVerificationActive);

            bool forgedOk = await billingSvc.VerifyAndDeliverAuthoritativelyAsync("gems_handful_099", "tok_forged_unity_999999", "GPA.BAD");
            Assert.IsFalse(forgedOk, "Forged receipt must be rejected by live backend BEFORE delivering gems.");
            Assert.AreEqual(0, deliveredGems);

            bool realOk = await billingSvc.VerifyAndDeliverAuthoritativelyAsync("gems_handful_099", "tok_unity_valid_first_001", "GPA.OK.1");
            Assert.IsTrue(realOk, "Valid receipt must be verified by live backend and delivered.");
            Assert.AreEqual(120, deliveredGems, "First-purchase 2x bonus (120 gems) must come authoritatively from server.");

            // 3. Google Play Integrity API Challenge + Risk Verdict Flow
            var integrity = new PlayIntegrityClientBridge();
            var intReport = await integrity.AttestWithBackendAsync(
                client, token, playerId, "purchase",
                nonce => Task.FromResult("jwe_unity_live_token_" + nonce));
            Assert.AreEqual(PlayIntegrityReadiness.AttestedByBackend, intReport.Readiness);
            Assert.IsTrue(intReport.IsProductionAttested);
            Assert.AreEqual("ALLOW", integrity.LastDecision);

            // 4. Two-Device Cloud Save Sync + 409 Conflict Auto-Merge Preserving Purchases
            var dev1 = new PlayerSavePayload
            {
                playerId = playerId,
                chapter = 22,
                gold = 7500,
                gems = 440,
                noAdsPassPurchased = true,
                deliveredPlayReceipts = new List<string> { "UNITY_REC_D1" },
                commercial = new CommercialProgress { eclipseTowerBestFloor = 8, ownedCosmetics = new List<string> { "skin_samurai" } }
            };
            var syncD1 = new CloudSaveRetryCoordinator();
            var push1 = await syncD1.PushWithConflictRecoveryAsync(client, token, dev1, saveSvc, 10f);
            Assert.IsTrue(push1.Ok, "Device 1 initial cloud push must succeed: " + push1.Status);
            Assert.AreEqual(1, syncD1.LastSyncedServerRevision);

            // Device 2 starts stale (rev=0) with Welcome Pack + new skin -> hits real HTTP 409 -> auto-merges -> saves rev=2!
            var dev2 = new PlayerSavePayload
            {
                playerId = playerId,
                chapter = 15,
                gold = 2200,
                gems = 150,
                welcomePackPurchased = true,
                deliveredPlayReceipts = new List<string> { "UNITY_REC_D2" },
                commercial = new CommercialProgress { eclipseTowerBestFloor = 3, ownedCosmetics = new List<string> { "skin_pirate" } }
            };
            var syncD2 = new CloudSaveRetryCoordinator();
            var push2 = await syncD2.PushWithConflictRecoveryAsync(client, token, dev2, saveSvc, 12f);
            Assert.IsTrue(push2.Ok, "Device 2 must recover cleanly from 409 conflict: " + push2.Status);
            Assert.AreEqual(2, syncD2.LastSyncedServerRevision);
            Assert.IsTrue(push2.MergedProfile.noAdsPassPurchased, "Device 1 No Ads Pass must survive Device 2 conflict merge.");
            Assert.IsTrue(push2.MergedProfile.welcomePackPurchased, "Device 2 Welcome Pack must survive conflict merge.");
            Assert.AreEqual(8, push2.MergedProfile.commercial.eclipseTowerBestFloor);
            CollectionAssert.Contains(push2.MergedProfile.commercial.ownedCosmetics, "skin_samurai");
            CollectionAssert.Contains(push2.MergedProfile.commercial.ownedCosmetics, "skin_pirate");

            // 5. Opt-In Remote Analytics HTTP Batch Upload
            var sink = new ConsentAwareRemoteAnalyticsSink
            {
                ConfiguredCollectorEndpoint = baseUrl.TrimEnd('/') + "/v1/games/capy-battle/analytics/events"
            };
            sink.SetUserConsent(true);
            sink.TrackEvent("session_start", "{\"platform\":\"unity_editmode\"}");
            sink.TrackEvent("hero_deployed", "{\"unitId\":\"capi_pyro\"}");
            sink.TrackEvent("match_completed", "{\"mode\":\"Campaña\",\"durationSec\":142.5,\"won\":true}");
            string installHash = ConsentAwareRemoteAnalyticsSink.ComputeAnonymousInstallHash(playerId);
            var flushRes = await sink.FlushBatchAsync(client.SharedHttpClient, installHash, TelemetryDataOrigin.AutomatedTestRun);
            Assert.IsTrue(flushRes.Ok, "Opt-in remote analytics batch upload must succeed: " + flushRes.Status);
            Assert.AreEqual(3, flushRes.SentCount);
            Assert.AreEqual(0, sink.QueuedRemoteBatchCount);
        }
    }
}
