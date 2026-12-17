using CapyMergeDefense.Data;
using NUnit.Framework;

namespace CapyMergeDefense.Tests.EditMode
{
    public sealed class CampaignPacingTests
    {
        [Test]
        public void CampaignGrantsEveryDefenderEvenWithoutStarsOrGems()
        {
            var profile = new PlayerSavePayload { chapter = 1 };
            var json = UnityEngine.Resources.Load<UnityEngine.TextAsset>("CapyData/units_catalog").text;
            var catalog = UnityEngine.JsonUtility.FromJson<UnitCatalog>(json);
            Assert.AreEqual(catalog.units.Length, JourneyRules.CampaignRoster.Length);
            foreach (var card in catalog.units)
            {
                int stage = JourneyRules.StarterRosterStage(card.unit_id);
                Assert.That(stage, Is.InRange(1, 40), card.unit_id);
                profile.chapter = stage;
                Assert.IsTrue(JourneyRules.Owns(profile, card), card.unit_id);
                if (stage == 1) continue;
                profile.chapter = 1;
                Assert.IsFalse(JourneyRules.Owns(profile, card), card.unit_id);
                int threshold = JourneyRules.AdoptionFragments(card.rarity);
                PlayerProgression.AddFragments(profile, card.unit_id, threshold - 1);
                Assert.IsFalse(JourneyRules.Owns(profile, card), card.unit_id);
                PlayerProgression.AddFragments(profile, card.unit_id, 1);
                Assert.IsTrue(JourneyRules.Owns(profile, card), card.unit_id);
            }
            Assert.AreEqual(1, JourneyRules.GuaranteedRosterSize(1));
        }

        [Test]
        public void EachRarityHasDistinctCostsAndEvolutionSpendsExactlyThePreview()
        {
            long lastGold = 0;
            foreach (string rarity in new[] { "Common", "Rare", "Epic", "Legendary", "Mythic" })
            {
                Assert.Greater(PlayerProgression.GoldCost(10, rarity), lastGold);
                lastGold = PlayerProgression.GoldCost(10, rarity);
                for (int s = 0; s < PlayerProgression.MaxEvolutionStage; s++)
                {
                    var profile = new PlayerSavePayload { gold = PlayerProgression.EvolutionGoldCost(s, rarity) };
                    profile.journey.food = PlayerProgression.EvolutionFruitCost(s, rarity);
                    profile.evolutionEssence = PlayerProgression.EvolutionEssenceCost(s, rarity);
                    profile.commercial ??= new CommercialProgress();
                    profile.commercial.ascensionNectar = PlayerProgression.EvolutionNectarCost(s, rarity);
                    var hero = new UnitProgress { unitId = "fixture", level = PlayerProgression.EvolutionRequiredLevel(s),
                        fragments = PlayerProgression.EvolutionFragmentCost(s, rarity) - 1, evolutionStage = s };
                    profile.units.Add(hero);
                    Assert.IsFalse(PlayerProgression.TryEvolve(profile, hero.unitId, rarity));
                    hero.fragments++;
                    Assert.IsTrue(PlayerProgression.TryEvolve(profile, hero.unitId, rarity));
                    Assert.AreEqual(s + 1, hero.evolutionStage);
                    Assert.AreEqual(0L, profile.gold);
                    Assert.AreEqual(0, hero.fragments);
                    Assert.AreEqual(0, profile.journey.food);
                    Assert.AreEqual(0, profile.evolutionEssence);
                    Assert.AreEqual(0, profile.commercial.ascensionNectar);
                }
            }
        }

        [Test]
        public void EnemyHealthRisesWithoutLateGameSpikes()
        {
            float previous = Combat.WaveSpawnerAndPath.OpeningHp(1);
            for (int stage = 2; stage <= 320; stage++)
            {
                float hp = Combat.WaveSpawnerAndPath.OpeningHp(stage);
                Assert.Greater(hp, previous);
                Assert.LessOrEqual(hp / previous, stage <= 8 ? 1.14f : 1.06f);
                previous = hp;
            }
        }

        [Test]
        public void EvolutionIncreasesPowerWithoutRunawaySupport()
        {
            for (int stage = 1; stage <= PlayerProgression.MaxEvolutionStage; stage++)
            {
                float ratio = PlayerProgression.EvolutionPowerMultiplier(stage) / PlayerProgression.EvolutionPowerMultiplier(stage - 1);
                Assert.That(ratio, Is.InRange(1.10f, 1.18f));
                Assert.Greater(PlayerProgression.DefenderMaxHealthBonus(1, stage), PlayerProgression.DefenderMaxHealthBonus(1, stage - 1));
            }
            Assert.Less(PlayerProgression.SupportAuraMultiplier(100, 4), 2f);
            Assert.Less(PlayerProgression.ManaGenerationMultiplier(100, 4), 2.5f);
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
        [TestCase("Mythic")]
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
