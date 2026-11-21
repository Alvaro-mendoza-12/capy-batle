using NUnit.Framework;
using CapyMergeDefense.Grid;
using CapyMergeDefense.Economy;
using CapyMergeDefense.Gacha;
using UnityEngine;

namespace CapyMergeDefense.Tests.EditMode
{
    public class MergeAndEconomyTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("Capy edit-mode test");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void SummonCostFollowsFormula()
        {
            var econ = _root.AddComponent<EconomyAndOfflineManager>();
            econ.ResetMatchEconomy();
            Assert.AreEqual(10f, econ.GetNextSummonManaCost());
            Assert.IsTrue(econ.TrySpendManaForSummon()); // consumes 10 -> 20 left, summons=1
            Assert.AreEqual(20f, econ.GetNextSummonManaCost());
        }

        [Test]
        public void OfflineGoldClampsAtEightHours()
        {
            var econ = _root.AddComponent<EconomyAndOfflineManager>();
            econ.currentChapter = 1;
            long eightHours = 8 * 3600;
            long twentyFourHours = 24 * 3600;
            Assert.AreEqual(econ.CalculateOfflineGold(eightHours), econ.CalculateOfflineGold(twentyFourHours));
        }

        [Test]
        public void GachaGuaranteesLegendaryAtThirtyPulls()
        {
            var gacha = _root.AddComponent<GachaSystem>();
            gacha.pullsWithoutLegendary = GachaSystem.PityLimit - 1;
            Assert.AreEqual(UnitRarity.Legendary, gacha.RollSingle());
            Assert.Zero(gacha.pullsWithoutLegendary);
        }

        [Test]
        public void MergeGridCanSpawnAndMergeSameRank()
        {
            var grid = _root.AddComponent<MergeGridManager>();
            Assert.IsTrue(grid.TrySpawnUnit(1, out var u1));
            Assert.IsTrue(grid.TrySpawnUnit(1, out var u2));
            // Force identical unitId to test deterministic merge
            u2.unitId = u1.unitId;
            bool merged = grid.TryMoveOrMerge(u1.slotIndex, u2.slotIndex);
            Assert.IsTrue(merged);
            var resulting = grid.GetUnitAt(u2.slotIndex);
            Assert.IsNotNull(resulting);
            Assert.AreEqual(2, resulting.rank);
        }
    }
}
