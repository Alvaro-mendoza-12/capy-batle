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
        public void LateWaveReplacementsRemainPurchasableWithAFullManaReserve()
        {
            var economy = _root.AddComponent<EconomyAndOfflineManager>();
            economy.ResetMatchEconomy();
            for (int paid = 0; paid < 18; paid++)
            {
                economy.AddMana(EconomyAndOfflineManager.MaxMatchMana);
                float expected = Mathf.Min(10f + paid * 10 + Mathf.Max(0, paid - 3) * 5,
                    EconomyAndOfflineManager.MaxMatchMana);
                Assert.AreEqual(expected, economy.GetNextSummonManaCost());
                Assert.IsTrue(economy.TrySpendManaForSummon(), $"Replacement {paid + 1} was unreachable at full mana.");
                Assert.AreEqual(EconomyAndOfflineManager.MaxMatchMana - expected, economy.currentMana);
            }
            Assert.AreEqual(18, economy.summonsInMatch);
            Assert.IsFalse(economy.TrySpendManaForSummon(), "The next replacement still costs a full reserve.");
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
        public void DropPreviewMatchesMoveAndMergeWithoutMutatingBoard()
        {
            var grid = _root.AddComponent<MergeGridManager>();
            Assert.IsTrue(grid.TrySpawnUnitAt(0, "capi_archer", 1, out var source));
            Assert.IsTrue(grid.TrySpawnUnitAt(2, "capi_archer", 2, out _));
            Assert.IsTrue(grid.TrySpawnUnitAt(3, "capi_frost", 1, out _));
            Assert.IsTrue(grid.TrySpawnUnitAt(4, "capi_archer", 1, out var compatible));

            Assert.AreEqual(GridDropKind.Invalid, grid.GetDropKind(0, 0));
            Assert.AreEqual(GridDropKind.Invalid, grid.GetDropKind(0, -1));
            Assert.AreEqual(GridDropKind.Invalid, grid.GetDropKind(1, 0));
            Assert.AreEqual(GridDropKind.Move, grid.GetDropKind(0, 1));
            Assert.AreEqual(GridDropKind.Invalid, grid.GetDropKind(0, 2));
            Assert.AreEqual(GridDropKind.Invalid, grid.GetDropKind(0, 3));
            Assert.AreEqual(GridDropKind.Merge, grid.GetDropKind(0, 4));
            Assert.AreSame(source, grid.GetUnitAt(0));
            Assert.AreSame(compatible, grid.GetUnitAt(4));
            Assert.IsNull(grid.GetUnitAt(1));

            Assert.IsFalse(grid.TryMoveOrMerge(0, 2));
            Assert.IsTrue(grid.TryMoveOrMerge(0, 1));
            Assert.AreSame(source, grid.GetUnitAt(1));
            Assert.IsTrue(grid.TryMoveOrMerge(1, 4));
            Assert.AreEqual(2, grid.GetUnitAt(4).rank);
        }

        [Test]
        public void DropPreviewRejectsFullBoardOfMaxRankUnits()
        {
            var grid = _root.AddComponent<MergeGridManager>();
            for (int i = 0; i < MergeGridManager.TotalSlots; i++)
                Assert.IsTrue(grid.TrySpawnUnitAt(i, "capi_archer", MergeGridManager.MaxRank, out _));

            for (int i = 0; i < MergeGridManager.TotalSlots; i++)
                Assert.AreEqual(GridDropKind.Invalid, grid.GetDropKind(0, i));
            Assert.IsFalse(grid.TryMoveOrMerge(0, 1));
        }

        [Test]
        public void DropPreviewChecksWhetherAttackerMergeHasValidResult()
        {
            var grid = _root.AddComponent<MergeGridManager>();
            grid.ConfigureSummons(new[] { "capi_wind_totem" }, id => id == "capi_archer");
            Assert.IsTrue(grid.TrySpawnUnitAt(0, "capi_archer", 1, out _));
            Assert.IsTrue(grid.TrySpawnUnitAt(1, "capi_archer", 1, out _));

            Assert.IsTrue(grid.CanMerge(0, 1));
            Assert.AreEqual(GridDropKind.Invalid, grid.GetDropKind(0, 1));
            Assert.IsFalse(grid.TryMoveOrMerge(0, 1));

            grid.ConfigureSummons(new[] { "capi_wind_totem", "capi_archer" }, id => id == "capi_archer");
            Assert.AreEqual(GridDropKind.Merge, grid.GetDropKind(0, 1));
            Assert.IsTrue(grid.TryMoveOrMerge(0, 1));
            Assert.AreEqual("capi_archer", grid.GetUnitAt(1).unitId);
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
