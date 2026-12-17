using CapyMergeDefense.Data;
using NUnit.Framework;

namespace CapyMergeDefense.Tests.EditMode
{
    public sealed class CampaignPacingTests
    {
        [Test]
        public void TrainingPoolIsSharedAndRejectsEarlyLevelsAndReversedClocks()
        {
            var p = new PlayerSavePayload { chapter = 1, gold = 80000 };
            p.journey.food = 80;
            var a = new UnitCatalogEntry { unit_id = "capi_archer", rarity = "Common" };
            var n = new UnitCatalogEntry { unit_id = "nutria_marina", rarity = "Rare", unlock_chapter = 2 };
            p.journey.puzzleWins = 1;
            PlayerProgression.AddFragments(p, a.unit_id, 60);
            PlayerProgression.AddFragments(p, n.unit_id, 60);
            Assert.IsTrue(JourneyRules.TryTrainHero(p, a, 100));
            Assert.IsTrue(JourneyRules.TryTrainHero(p, a, 100));
            long gold = p.gold;
            Assert.IsFalse(JourneyRules.TryTrainHero(p, a, 100));
            Assert.AreEqual(gold, p.gold);
            Assert.AreEqual(2, JourneyRules.TrainingLeft(p, 100));
            Assert.IsTrue(JourneyRules.TryTrainAttribute(p, n, 1, 100));
            Assert.IsFalse(JourneyRules.TryTrainAttribute(p, n, 1, 100));
            Assert.IsTrue(JourneyRules.TryTrainHero(p, n, 100));
            Assert.IsFalse(JourneyRules.TryTrainAttribute(p, a, 0, 99));
            Assert.IsFalse(JourneyRules.TryTrainHero(p, n, 100));
            Assert.AreEqual(0, JourneyRules.TrainingLeft(p, 100));
            p.chapter = 2;
            Assert.IsTrue(JourneyRules.TryTrainHero(p, a, 101));
            Assert.AreEqual(3, JourneyRules.TrainingLeft(p, 101));
            Assert.AreEqual(8,JourneyRules.TrainingBudget(41));
            Assert.AreEqual(PlayerProgression.MaxLevel,JourneyRules.HeroCeiling(41));
        }

        [Test]
        public void UnopenedSpeciesKeepTheirShardsAndVeteransKeepTheirHeroes()
        {
            var p = new PlayerSavePayload { chapter = 1, gems = 9000 };
            var golem = new UnitCatalogEntry { unit_id = "capi_seismic_golem", rarity = "Epic" };
            var lynx = new UnitCatalogEntry { unit_id = "lince", rarity = "Legendary", unlock_chapter = 5 };
            PlayerProgression.AddFragments(p, golem.unit_id, 20);
            PlayerProgression.AddFragments(p, lynx.unit_id, 20);
            Assert.IsFalse(JourneyRules.Owns(p, golem));
            Assert.IsFalse(JourneyRules.Owns(p, lynx));
            Assert.IsFalse(JourneyRules.TryAdopt(p, lynx));
            Assert.AreEqual(9000, p.gems);
            Assert.IsTrue(JourneyRules.TakeDefenseReward(p, 123));
            var owner = new UnityEngine.GameObject("Training Save Test");
            try
            {
                var service = owner.AddComponent<SaveAndBackendSyncService>();
                var json = service.ExportSignedJson(p);
                var copy = service.ImportSignedJson(json);
                Assert.IsNotNull(copy);
                Assert.AreEqual(23, copy.formatVersion);
                Assert.IsFalse(JourneyRules.Owns(copy, golem));
                Assert.AreEqual(3, JourneyRules.RemainingDefenses(copy, 123));
                Assert.IsNull(service.ImportSignedJson(json.Replace("\"defenseRewardRuns\":1", "\"defenseRewardRuns\":0")));
                copy.chapter = 13;
                Assert.IsTrue(JourneyRules.Owns(copy, golem));
                Assert.IsFalse(JourneyRules.Owns(copy, lynx));
                copy.journey.adopted.Add(lynx.unit_id);
                Assert.IsTrue(JourneyRules.Owns(copy, lynx));
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); }
        }

        [Test]
        public void CampaignPreviewIncludesWavesAndAppliesEachBonusOnce()
        {
            int day = 20000;
            while (JourneyRules.Week(day) % 5 == 0) day++;
            long previous = 0;
            for (int i = 1; i <= 8; ++i)
            {
                long reward = JourneyRules.CampaignGold(i,true,true,false,day,1);
                Assert.Greater(reward, previous);
                previous = reward;
            }
            Assert.AreEqual(226L, JourneyRules.CampaignGold(1, true, true, false, day, 1));
            Assert.AreEqual(46L, JourneyRules.CampaignGold(1, false, true, false, day, 1));
            Assert.AreEqual(17L, JourneyRules.CampaignGold(1, false, false, false, day, 1));
            Assert.AreEqual(294L, JourneyRules.CampaignGold(1, true, true, true, day, 1));
            for (int stage = 1; stage <= 40; ++stage)
            {
                long clear = JourneyRules.CampaignGold(stage,true,true,false,day,1);
                long replay = JourneyRules.CampaignGold(stage,false,true,false,day,1);
                Assert.AreEqual(JourneyRules.FirstClearGold(stage) + (stage % 8 == 0 ? 350 : 0), clear-replay);
                Assert.Less(JourneyRules.CampaignGold(stage,false,false,false,day,1), replay);
                Assert.AreEqual(stage % 8 == 0 ? 22 : 4, JourneyRules.VictoryFruit(true,true,stage % 8 == 0));
            }
            var p = new PlayerSavePayload();
            for (int i=0; i < 4; ++i) Assert.IsTrue(JourneyRules.TakeDefenseReward(p,100));
            Assert.IsFalse(JourneyRules.TakeDefenseReward(p,99));
            Assert.IsFalse(JourneyRules.TakeDefenseReward(p,100));
            Assert.IsTrue(JourneyRules.TakeDefenseReward(p,101));
            Assert.Less(JourneyRules.WaveGold(500),60);
        }

        [Test]
        public void RegionsTeachTheirBiomeBeforeTheFinale()
        {
            int previousPower = 0;
            for (int stage = 1; stage <= CampaignStageCatalog.HandcraftedStageCount; stage++)
            {
                int waves = JourneyRules.StageWaves(stage);
                int local = JourneyRules.LocalStage(stage);
                if (stage <= 8) Assert.AreEqual(2 + stage, waves);
                if (local == 1 && stage > 1) Assert.AreEqual(5, waves);
                if (local == 8) Assert.AreEqual(10, waves);
                int power = CampaignStageCatalog.Get(stage).RecommendedPower;
                Assert.GreaterOrEqual(power, previousPower);
                if (stage > 1) Assert.LessOrEqual(power - previousPower, 70, $"Stage {stage}");
                previousPower = power;
            }
            Assert.AreEqual(5, JourneyRules.StageWaves(12));
            Assert.Greater(CampaignStageCatalog.Get(41).RecommendedPower, previousPower);
        }

        [Test]
        public void ShorterBiomeOpenersKeepEarnedStarsAndOldScoresUntilTheNextWin()
        {
            var journey = new JourneyProgress();
            journey.scores.Add(new StageScore { number = 9, waves = 10, stars = 3, bestSeconds = 250 });
            JourneyRules.RecordStage(journey, 9, 3, 0, 84, false);
            var score = JourneyRules.Score(journey, 9);
            Assert.AreEqual(10, score.waves);
            Assert.AreEqual(250, score.bestSeconds);
            JourneyRules.RecordStage(journey, 9, 5, 5, 130, true);
            Assert.AreEqual(5, score.waves);
            Assert.AreEqual(130, score.bestSeconds);
            Assert.AreEqual(3, score.stars);
        }

        [TestCase("Common")]
        [TestCase("Rare")]
        [TestCase("Epic")]
        [TestCase("Legendary")]
        public void HeroCostsStayGradualAndOnlySpendOnSuccessfulUpgrades(string rarity)
        {
            var profile = new PlayerSavePayload { gold = 50 };
            var unit = new UnitProgress { unitId = "capi_archer", fragments = 2 };
            profile.units.Add(unit);
            profile.journey.food = 0;
            Assert.IsTrue(PlayerProgression.TryUpgrade(profile, unit.unitId, rarity));
            Assert.AreEqual(2, unit.level);
            Assert.AreEqual(0, profile.gold);
            Assert.AreEqual(0, unit.fragments);

            long previous = 50L;
            while (unit.level < PlayerProgression.MaxLevel)
            {
                int lv = unit.level;
                long gold = PlayerProgression.GoldCost(lv, rarity);
                Assert.Greater(gold, previous);
                if (lv > 2) Assert.LessOrEqual(gold, previous * 1.16, $"Level {lv}");
                previous = gold;
                profile.gold = gold;
                unit.fragments = PlayerProgression.FragmentCost(lv, rarity);
                profile.journey.food = PlayerProgression.FruitCost(lv, rarity) - 1;
                Assert.IsFalse(PlayerProgression.TryUpgrade(profile, unit.unitId, rarity));
                Assert.AreEqual(gold, profile.gold);
                Assert.AreEqual(lv, unit.level);
                profile.journey.food++;
                Assert.IsTrue(PlayerProgression.TryUpgrade(profile, unit.unitId, rarity));
                Assert.AreEqual(lv + 1, unit.level);
                Assert.AreEqual(0, profile.gold);
                Assert.AreEqual(0, profile.journey.food);
                Assert.AreEqual(0, unit.fragments);
            }
            Assert.Less(previous, 22000L);
            Assert.IsFalse(PlayerProgression.TryUpgrade(profile, unit.unitId, rarity));
        }

        [Test]
        public void SpendingAllFirstDayResourcesOnOneHeroStillLeavesLongTermGoals()
        {
            int checkedProfiles = 0;
            foreach (var day in DeterministicEconomySimulator.RunFull6x6Simulation().checkpoints)
            {
                if (day.simulatedHours != 24f) continue;
                checkedProfiles++;
                Assert.LessOrEqual(day.heroLevelUpgrades + day.trainingUpgrades, JourneyRules.TrainingBudget(day.stagesCompleted+1));
                Assert.Less(day.charactersUnlocked, 25);
                var profile = new PlayerSavePayload { gold = day.goldObtained };
                profile.journey.food = day.fruitsObtained;
                // Best case: every fragment rolled was for a single common hero.
                var unit = new UnitProgress { unitId = "capi_archer", fragments = day.fragmentsObtained };
                profile.units.Add(unit);
                for (int i = 0; i < PlayerProgression.MaxLevel; i++)
                    if (!PlayerProgression.TryUpgrade(profile, unit.unitId)) break;
                Assert.That(unit.level, Is.InRange(3, 24), day.profileName);
            }
            Assert.AreEqual(6, checkedProfiles);
        }

        [Test]
        public void ReplayBudgetSurvivesRollbackAndOnlyResetsOnTheNextDay()
        {
            var profile = new PlayerSavePayload();
            bool Claim(int day) => MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(profile, day, "campaign_replay", 3);
            Assert.IsTrue(Claim(20000));
            Assert.IsTrue(Claim(20000));
            Assert.IsTrue(Claim(20000));
            Assert.IsFalse(Claim(19999));
            Assert.IsFalse(Claim(20000));
            Assert.AreEqual(3, profile.commercial.dailyCampaignReplayRuns);
            Assert.IsFalse(MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(profile, 20000, "unknown", 3));
            profile.commercial.dailyCampaignReplayRuns = int.MaxValue;
            Assert.IsFalse(Claim(20000));
            Assert.IsTrue(Claim(20001));
            Assert.AreEqual(1, profile.commercial.dailyCampaignReplayRuns);
        }
    }
}
