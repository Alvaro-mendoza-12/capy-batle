using System;
using System.Collections.Generic;
using UnityEngine;

namespace CapyMergeDefense.Grid
{
    [Serializable]
    public class GridUnitInstance
    {
        public string instanceId;
        public string unitId;
        public int rank;
        public int slotIndex;
        internal float AttackCooldown;
        internal float SupportReadyAt;
        // Battle state follows the existing unit when it moves; new and fused units start at zero.
        internal float ManaGenerationElapsed;
        internal int Hits;
        internal int StaggerProtection = -1;
        internal float LastAttackTime = float.NegativeInfinity;
        internal float BattleHealth;
        internal float BattleMaxHealth;
        internal float NextEnemyHit;
        internal int TargetPriority;
        internal float MudSlowUntil;
    }

    internal enum GridDropKind { Invalid, Move, Merge }

    public class MergeGridManager : MonoBehaviour
    {
        public const int Rows = 4;
        public const int Cols = 3;
        public const int TotalSlots = Rows * Cols;
        public const int MaxRank = 6;

        [SerializeField] private List<string> allUnitIds = new List<string>
        {
            "capi_archer", "capi_pyro", "capi_frost",
            "capi_wind_totem", "capi_alchemist", "capi_lightning",
            "capi_seismic_golem", "capi_solar_valkyrie"
        };

        private Predicate<string> _canAttack;

        public void ConfigureSummons(IReadOnlyList<string> units, Predicate<string> canAttack)
        {
            allUnitIds.Clear();
            for (int i = 0; i < units.Count; i++) allUnitIds.Add(units[i]);
            _canAttack = canAttack;
        }

        private readonly GridUnitInstance[] _slots = new GridUnitInstance[TotalSlots];

        public event Action<int, GridUnitInstance> OnSlotUpdated;
        public event Action<int, int, GridUnitInstance> OnUnitsMerged;
        public event Action OnGridChanged;

        public void ClearGrid()
        {
            for (int i = 0; i < TotalSlots; i++)
            {
                _slots[i] = null;
                OnSlotUpdated?.Invoke(i, null);
            }
            OnGridChanged?.Invoke();
        }

        public int OccupiedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < TotalSlots; i++)
                    if (_slots[i] != null) count++;
                return count;
            }
        }

        public int FindFirstEmptySlot()
        {
            for (int i = 0; i < TotalSlots; i++)
            {
                if (_slots[i] == null) return i;
            }
            return -1;
        }

        public bool TrySpawnUnit(int rank, out GridUnitInstance spawned, bool requireAttacker = false, string preferredId = null)
        {
            spawned = null;
            int emptySlot = FindFirstEmptySlot();
            if (emptySlot < 0 || allUnitIds.Count == 0) return false;

            int clampedRank = Mathf.Clamp(rank, 1, MaxRank);
            var candidates = requireAttacker
                ? allUnitIds.FindAll(IsAttacker)
                : allUnitIds;
            if (candidates.Count == 0) return false;
            string randomUnit = candidates.Contains(preferredId)
                ? preferredId : candidates[UnityEngine.Random.Range(0, candidates.Count)];
            spawned = new GridUnitInstance
            {
                instanceId = Guid.NewGuid().ToString("N"),
                unitId = randomUnit,
                rank = clampedRank,
                slotIndex = emptySlot
            };

            _slots[emptySlot] = spawned;
            OnSlotUpdated?.Invoke(emptySlot, spawned);
            OnGridChanged?.Invoke();
            return true;
        }

        public bool TrySpawnUnitAt(int slotIndex, string unitId, int rank, out GridUnitInstance spawned)
        {
            spawned = null;
            if (!IsValidSlot(slotIndex) || _slots[slotIndex] != null || string.IsNullOrEmpty(unitId))
                return false;
            int clampedRank = Mathf.Clamp(rank, 1, MaxRank);
            spawned = new GridUnitInstance
            {
                instanceId = Guid.NewGuid().ToString("N"),
                unitId = unitId,
                rank = clampedRank,
                slotIndex = slotIndex
            };
            _slots[slotIndex] = spawned;
            OnSlotUpdated?.Invoke(slotIndex, spawned);
            OnGridChanged?.Invoke();
            return true;
        }

        public bool TryMergeCardOntoSlot(int slotIndex, string cardUnitId, int cardRank, out GridUnitInstance mergedUnit)
        {
            mergedUnit = null;
            if (!IsValidSlot(slotIndex)) return false;
            var target = _slots[slotIndex];
            if (target == null || target.unitId != cardUnitId || target.rank != cardRank || target.rank >= MaxRank)
                return false;

            mergedUnit = new GridUnitInstance
            {
                instanceId = Guid.NewGuid().ToString("N"),
                unitId = cardUnitId,
                rank = target.rank + 1,
                slotIndex = slotIndex
            };
            _slots[slotIndex] = mergedUnit;
            OnUnitsMerged?.Invoke(slotIndex, slotIndex, mergedUnit);
            OnSlotUpdated?.Invoke(slotIndex, mergedUnit);
            OnGridChanged?.Invoke();
            return true;
        }

        internal GridDropKind GetDropKind(int fromSlot, int toSlot)
        {
            if (fromSlot == toSlot || !IsValidSlot(fromSlot) || !IsValidSlot(toSlot) ||
                _slots[fromSlot] == null) return GridDropKind.Invalid;
            if (_slots[toSlot] == null) return GridDropKind.Move;
            if (!CanMerge(fromSlot, toSlot) || allUnitIds.Count == 0) return GridDropKind.Invalid;
            if (MergeRequiresAttacker(_slots[fromSlot], _slots[toSlot]) && !allUnitIds.Exists(IsAttacker))
                return GridDropKind.Invalid;
            return GridDropKind.Merge;
        }

        public bool TryMoveOrMerge(int fromSlot, int toSlot)
        {
            GridDropKind kind = GetDropKind(fromSlot, toSlot);
            if (kind == GridDropKind.Invalid) return false;
            GridUnitInstance source = _slots[fromSlot];
            GridUnitInstance target = _slots[toSlot];

            if (kind == GridDropKind.Move)
            {
                _slots[toSlot] = source;
                _slots[fromSlot] = null;
                source.slotIndex = toSlot;

                OnSlotUpdated?.Invoke(fromSlot, null);
                OnSlotUpdated?.Invoke(toSlot, source);
                OnGridChanged?.Invoke();
                return true;
            }

            int newRank = source.rank + 1;
            // Without an attacker the board may be unable to earn more mana.
            var mergePool = MergeRequiresAttacker(source, target) ? allUnitIds.FindAll(IsAttacker) : allUnitIds;
            if (mergePool.Count == 0) return false;
            string newRandomUnit = mergePool[UnityEngine.Random.Range(0, mergePool.Count)];

            var mergedUnit = new GridUnitInstance
            {
                instanceId = Guid.NewGuid().ToString("N"),
                unitId = newRandomUnit,
                rank = newRank,
                slotIndex = toSlot
            };

            _slots[fromSlot] = null;
            _slots[toSlot] = mergedUnit;

            OnSlotUpdated?.Invoke(fromSlot, null);
            OnUnitsMerged?.Invoke(fromSlot, toSlot, mergedUnit);
            OnSlotUpdated?.Invoke(toSlot, mergedUnit);
            OnGridChanged?.Invoke();
            return true;
        }

        private bool MergeRequiresAttacker(GridUnitInstance source, GridUnitInstance target)
        {
            if (!IsAttacker(source.unitId)) return false;
            foreach (var unit in _slots)
                if (unit != null && unit != source && unit != target && IsAttacker(unit.unitId)) return false;
            return true;
        }

        public List<int> GetOrthogonalNeighbors(int slotIndex)
        {
            var neighbors = new List<int>(4);
            if (!IsValidSlot(slotIndex)) return neighbors;

            int row = slotIndex / Cols;
            int col = slotIndex % Cols;

            if (row > 0) neighbors.Add((row - 1) * Cols + col);
            if (row < Rows - 1) neighbors.Add((row + 1) * Cols + col);
            if (col > 0) neighbors.Add(row * Cols + (col - 1));
            if (col < Cols - 1) neighbors.Add(row * Cols + (col + 1));

            return neighbors;
        }

        public GridUnitInstance GetUnitAt(int slotIndex) => IsValidSlot(slotIndex) ? _slots[slotIndex] : null;

        internal void RemoveDefeatedUnit(GridUnitInstance defeated)
        {
            if (GetUnitAt(defeated.slotIndex) != defeated) return;
            _slots[defeated.slotIndex] = null;
            OnSlotUpdated?.Invoke(defeated.slotIndex, null);
            OnGridChanged?.Invoke();
        }

        public bool CanMerge(int fromSlot, int toSlot)
        {
            GridUnitInstance from = GetUnitAt(fromSlot);
            GridUnitInstance to = GetUnitAt(toSlot);
            return fromSlot != toSlot && from != null && to != null &&
                from.unitId == to.unitId && from.rank == to.rank && from.rank < MaxRank;
        }

        private bool IsValidSlot(int index) => index >= 0 && index < TotalSlots;

        private bool IsAttacker(string id) => _canAttack?.Invoke(id) ?? (id != "capi_wind_totem" && id != "capi_alchemist");
    }
}
