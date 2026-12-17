using System;
using System.Collections.Generic;
using System.Reflection;
using CapyMergeDefense.Data;
using CapyMergeDefense.Gacha;
using CapyMergeDefense.Grid;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CapyMergeDefense.Tests.EditMode
{
    public sealed class ProgressionTests
    {
        private GameObject _root;
        [SetUp] public void SetUp() => _root = new GameObject("Progression QA");
        [TearDown] public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void RejectsMergeOfIdenticalUnitsWithDifferentRanks()
        {
            var grid = _root.AddComponent<MergeGridManager>();
            Assert.IsTrue(grid.TrySpawnUnit(1, out var first, preferredId: "capi_archer"));
            Assert.IsTrue(grid.TrySpawnUnit(2, out var second, preferredId: "capi_archer"));
            Assert.IsFalse(grid.TryMoveOrMerge(first.slotIndex, second.slotIndex));
            Assert.AreSame(first, grid.GetUnitAt(0));
            Assert.AreSame(second, grid.GetUnitAt(1));
        }

        [Test]
        public void MergingTheOpeningPairAlwaysLeavesAnAttacker()
        {
            var grid = _root.AddComponent<MergeGridManager>();
            var seed = UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.InitState(61);
                for (int attempt = 0; attempt < 64; attempt++)
                {
                    grid.ClearGrid();
                    Assert.IsTrue(grid.TrySpawnUnit(1, out _, preferredId: "capi_archer"));
                    Assert.IsTrue(grid.TrySpawnUnit(1, out _, preferredId: "capi_archer"));
                    Assert.IsTrue(grid.TryMoveOrMerge(0, 1));
                    Assert.That(grid.GetUnitAt(1).unitId, Is.Not.EqualTo("capi_wind_totem").And.Not.EqualTo("capi_alchemist"));
                }
            }
            finally
            {
                UnityEngine.Random.state = seed;
            }
        }

        [Test]
        public void DrawAndUpgradeSpendOnlyAvailableCurrency()
        {
            var gacha = _root.AddComponent<GachaSystem>();
            gacha.pullsWithoutLegendary = 29;
            var profile = new PlayerSavePayload { gold = 50, gems = 100, chapter = 1 };
            var data = Resources.Load<TextAsset>("CapyData/units_catalog");
            var catalog = JsonUtility.FromJson<UnitCatalog>(data.text).units;
            var rewards = new List<UnitCatalogEntry>();
            Assert.IsFalse(PlayerProgression.TryDraw(profile, gacha, catalog, 10, rewards));
            Assert.AreEqual(29, gacha.pullsWithoutLegendary);
            Assert.AreEqual(100, profile.gems);
            Assert.IsTrue(PlayerProgression.TryDraw(profile, gacha, catalog, 1, rewards));
            Assert.AreEqual("Legendary", rewards[0].rarity);
            Assert.AreEqual(0, profile.gems);
            Assert.IsTrue(PlayerProgression.TryUpgrade(profile, rewards[0].unit_id));
            var unit = PlayerProgression.Find(profile, rewards[0].unit_id);
            Assert.AreEqual(2, unit.level);
            Assert.AreEqual(1, unit.fragments);
            Assert.AreEqual(0L, profile.gold);
            Assert.IsFalse(PlayerProgression.TryUpgrade(profile, rewards[0].unit_id));
        }

        [Test]
        public void PetsCanBeAdoptedInAnyOrderWithoutLosingTheirTraining()
        {
            var profile = new PlayerSavePayload { chapter = 1, gems = 700 };
            var latePet = new UnitCatalogEntry { unit_id = "ajolote", unlock_chapter = 4, rarity = "Legendary" };
            var earlyPet = new UnitCatalogEntry { unit_id = "nutria_marina", unlock_chapter = 2, rarity = "Rare" };
            Assert.IsFalse(JourneyRules.Owns(profile, latePet));
            Assert.IsFalse(JourneyRules.TryAdopt(profile, latePet));
            Assert.AreEqual(700, profile.gems);
            profile.chapter = JourneyRules.DiscoveryStage(latePet.unit_id);
            Assert.IsTrue(JourneyRules.TryAdopt(profile, latePet));
            Assert.IsFalse(JourneyRules.TryAdopt(profile, latePet));
            Assert.AreEqual(100, profile.gems);
            Assert.IsFalse(JourneyRules.Owns(profile, earlyPet));
            Assert.IsTrue(JourneyRules.TryFeed(profile, latePet, 2));
            Assert.AreEqual(1, PlayerProgression.Find(profile, latePet.unit_id).heartTraining);
            Assert.AreEqual(9, profile.journey.food);
            profile.journey.puzzleWins = 1;
            Assert.IsTrue(JourneyRules.Owns(profile, earlyPet));
        }

        [Test]
        public void LocalPurchasesAndRewardsCannotBeDuplicated()
        {
            var profile = new PlayerSavePayload { gems = 200 };
            Assert.IsTrue(LocalContentRules.PurchaseMoonArcher(profile));
            Assert.IsFalse(LocalContentRules.PurchaseMoonArcher(profile));
            Assert.AreEqual(20, profile.gems);
            Assert.IsTrue(LocalContentRules.EquipMoonArcher(profile.localContent));
            Assert.IsTrue(profile.localContent.equipsMoonArcher);
            Assert.IsTrue(LocalContentRules.ClaimDailyChallenge(profile.localContent, 25000));
            Assert.IsFalse(LocalContentRules.ClaimDailyChallenge(profile.localContent, 25000));
            Assert.IsTrue(LocalContentRules.OpenPantryChest(profile));
            Assert.IsFalse(LocalContentRules.OpenPantryChest(profile));
            Assert.AreEqual(24, profile.journey.food);
            Assert.AreEqual(3, profile.localContent.history.Count);
        }

        [Test]
        public void ArcherAttackTextureRetainsSixSquareFrames()
        {
            var strip = new CapyMergeDefense.Animation.FrameStripLibrary().Get("capi_archer_attack");
            Assert.IsNotNull(strip);
            Assert.AreEqual(6, strip.FrameCount);
            Assert.AreEqual(strip.Texture.height * 6, strip.Texture.width);
            const string asset = "Assets/_Project/Resources/CapyV2/Anims/capi_archer_attack.png";
            var settings = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(asset);
            Assert.AreEqual(UnityEditor.TextureImporterNPOTScale.None, settings.npotScale);
        }

        [Test]
        public void ExpeditionCountsDistinctDaysAndResetsNextWeek()
        {
            var journey = new JourneyProgress();
            const int monday = 20003;
            JourneyRules.MarkExpeditionDay(journey, monday);
            JourneyRules.MarkExpeditionDay(journey, monday);
            JourneyRules.MarkExpeditionDay(journey, monday + 2);
            Assert.AreEqual(2, JourneyRules.ExpeditionDayCount(journey, monday + 2));
            journey.expeditionPaid = true;
            JourneyRules.MarkExpeditionDay(journey, monday + 7);
            Assert.AreEqual(1, JourneyRules.ExpeditionDayCount(journey, monday + 7));
            Assert.IsFalse(journey.expeditionPaid);
        }

        [Test]
        public void VisitorCodeValidatesInputAcrossProfiles()
        {
            string code = JourneyRules.Share(new VisitorCard { name = "Luz de Junco", level = 8, stage = 15, stars = 31, setting = 3 });
            Assert.IsTrue(JourneyRules.TryVisit(code, out var card));
            Assert.AreEqual("Luz de Junco", card.name);
            Assert.AreEqual(15, card.stage);
            Assert.IsFalse(JourneyRules.TryVisit("JUNCO-!!!!", out _));
        }

        [Test]
        public void PreservesFormat13InventoryAndChecksumsTheGardenReward()
        {
            var save = _root.AddComponent<SaveAndBackendSyncService>();
            save.StorageKey = "CAPY_QA_TRAIL_" + Guid.NewGuid().ToString("N");
            try
            {
                var profile = new PlayerSavePayload { formatVersion = 13, chapter = 1, gems = 240 };
                Assert.IsTrue(LocalContentRules.PurchaseMoonArcher(profile));
                Assert.IsTrue(LocalContentRules.EquipMoonArcher(profile.localContent));
                profile.checksum = save.ComputeChecksum(profile);
                PlayerPrefs.SetString(save.StorageKey, JsonUtility.ToJson(profile));
                var migrated = save.LoadLocal();
                Assert.AreEqual(60, migrated.gems);
                Assert.IsFalse(migrated.journey.adopted.Contains("capi_pyro"));
                Assert.IsTrue(migrated.localContent.equipsMoonArcher);
                Assert.AreEqual(0, migrated.gardenTrailRewardDay);

                migrated.gardenTrailRewardDay = 20000;
                migrated.harvestRewardDay = 20001;
                save.SaveLocal(migrated);
                var saved = save.LoadLocal();
                Assert.AreEqual(17, saved.formatVersion);
                Assert.AreEqual(20000, saved.gardenTrailRewardDay);
                Assert.AreEqual(20001, saved.harvestRewardDay);
                saved.harvestRewardDay--;
                Assert.AreNotEqual(saved.checksum, save.ComputeChecksum(saved));
            }
            finally
            {
                PlayerPrefs.DeleteKey(save.StorageKey);
                PlayerPrefs.DeleteKey(save.StorageKey + "_backup");
            }
        }

        [Test]
        public void ImportsWindowsLegacyBackupOnceAndPreservesGuestIdAndAvatar()
        {
            var save = _root.AddComponent<SaveAndBackendSyncService>();
            save.StorageKey = "CAPY_WINDOWS_MIGRATION_QA_" + Guid.NewGuid().ToString("N");
            try
            {
                var previous = new PlayerSavePayload { formatVersion = 16, chapter = 12, gold = 109,
                    gems = 30, harvestRewardDay = 20025, gardenTrailRewardDay = 20024 };
                previous.checksum = save.ComputeChecksum(previous);
                string stored = JsonUtility.ToJson(previous);
                var migrated = save.LoadLocal(key => key.EndsWith("_backup", StringComparison.Ordinal) ? stored : "{damaged");
                Assert.IsTrue(migrated.guestEntered);
                Assert.IsTrue(CapyPlayerIdentity.IsPlayerId(migrated.playerId));
                Assert.AreEqual(12, migrated.chapter);
                Assert.AreEqual(20025, migrated.harvestRewardDay);
                Assert.AreEqual(30, migrated.gems);
                migrated.journey.displayName = "Otro nombre";
                migrated.avatarUnitId = "capi_archer";
                save.SaveLocal(migrated);
                var reopened = save.LoadLocal(_ => throw new InvalidOperationException("Migration must not read the old store again."));
                Assert.AreEqual(migrated.playerId, reopened.playerId);
                Assert.AreEqual("Otro nombre", reopened.journey.displayName);
                Assert.AreEqual("capi_archer", reopened.avatarUnitId);
                reopened.avatarStage++;
                Assert.AreNotEqual(reopened.checksum, save.ComputeChecksum(reopened));
            }
            finally
            {
                PlayerPrefs.DeleteKey(save.StorageKey);
                PlayerPrefs.DeleteKey(save.StorageKey + "_backup");
            }
        }


        [Test]
        public void ChecksumsLinkedIdentityWithoutChangingGuestSaveFormat()
        {
            var save = _root.AddComponent<SaveAndBackendSyncService>();
            var guest = new PlayerSavePayload { chapter = 2, guestEntered = true, harvestRewardDay = 20025 };
            string guestJson = save.ExportSignedJson(guest);
            Assert.AreEqual(17, guest.formatVersion);
            Assert.AreEqual(guest.playerId, save.ImportSignedJson(guestJson).identity.playerId);

            guest.identity.accountMode = "novvin";
            guest.identity.novvinAccountId = "example-account";
            var linkedFromGuest = save.ImportSignedJson(JsonUtility.ToJson(guest));
            Assert.IsTrue(linkedFromGuest.identity.IsGuest);

            string linkedJson = save.ExportSignedJson(guest);
            var linked = save.ImportSignedJson(linkedJson);
            Assert.AreEqual(18, linked.formatVersion);
            Assert.AreEqual(guest.playerId, linked.playerId);
            Assert.AreEqual(guest.playerId, linked.identity.playerId);
            Assert.AreEqual(20025, linked.harvestRewardDay);
            Assert.IsTrue(linked.identity.IsNovvinLinked);

            linked.identity.novvinAccountId = "different-account";
            Assert.IsNull(save.ImportSignedJson(JsonUtility.ToJson(linked)));
        }

        [Test]
        public void ReadsProfilesSavedBeforeBillingFieldsExisted()
        {
            var save = _root.AddComponent<SaveAndBackendSyncService>();
            var profile = new PlayerSavePayload
            {
                formatVersion = 17, chapter = 4, gold = 574,
                playerId = CapyPlayerIdentity.NewPlayerId(), guestEntered = true, avatarUnitId = "capi_archer",
                harvestRewardDay = 20200
            };
            var legacyChecksum = typeof(SaveAndBackendSyncService).GetMethod("ComputeChecksum", BindingFlags.NonPublic | BindingFlags.Static);
            profile.checksum = (string)legacyChecksum.Invoke(null, new object[] { profile, true });
            string legacy = JsonUtility.ToJson(profile)
                .Replace(",\"ownedWeaponsMask\":0", "")
                .Replace(",\"equippedWeapon\":-1", "")
                .Replace(",\"firstRechargeMask\":0", "");

            var loaded = save.ImportSignedJson(legacy);
            Assert.IsNotNull(loaded);
            Assert.AreEqual(profile.gold, loaded.gold);
            Assert.AreEqual(profile.playerId, loaded.playerId);
            Assert.AreEqual(20200, loaded.harvestRewardDay);
            Assert.IsNull(save.ImportSignedJson(legacy.Replace("\"pantryChests\":0", "\"pantryChests\":0,\"ownedWeaponsMask\":2")));
        }

        [Test]
        public void MigratesPreviousProfileAndRecoversFromCorruptSave()
        {
            const string unitId = "capi_frost";
            var save = _root.AddComponent<SaveAndBackendSyncService>();
            save.StorageKey = "CAPY_QA_" + Guid.NewGuid().ToString("N");
            try
            {
                var legacy = new PlayerSavePayload { chapter = 3, gold = 420, gems = 19 };
                legacy.checksum = save.ComputeChecksum(legacy);
                PlayerPrefs.SetString(save.StorageKey, JsonUtility.ToJson(legacy));
                PlayerSavePayload upgraded = save.LoadLocal();
                Assert.AreEqual(3, upgraded.chapter);
                PlayerProgression.AddFragments(upgraded, unitId, 4);
                Assert.IsTrue(PlayerProgression.TryUpgrade(upgraded, unitId));
                save.SaveLocal(upgraded);
                Assert.AreEqual(2, PlayerProgression.Level(save.LoadLocal(), unitId));
                PlayerPrefs.SetString(save.StorageKey, "{broken");
                PlayerSavePayload backup = save.LoadLocal();
                Assert.AreEqual(420L, backup.gold);
                Assert.AreEqual(19, backup.gems);
                Assert.AreEqual(3, backup.chapter);
            }
            finally
            {
                PlayerPrefs.DeleteKey(save.StorageKey);
                PlayerPrefs.DeleteKey(save.StorageKey + "_backup");
            }
        }
    }
}
