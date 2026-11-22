using System;
using System.Collections.Generic;
using CapyMergeDefense.Data;
using CapyMergeDefense.Grid;
using UnityEngine;

namespace CapyMergeDefense.Combat
{
    public class UnitCombatController : MonoBehaviour
    {
        public string unitId;
        public int rank = 1;
        public int slotIndex;
        public int evolutionStage;
        public float baseDamage = 20f;
        public float attackInterval = 0.8f;
        public float attackRange = 4.0f;
        public float attackSpeedBonusFromSynergy;
        public float LastAttackTime => _unit?.LastAttackTime ?? float.NegativeInfinity;
        public event Action<Vector3, Vector3, string> OnAttack;
        public event Action<Vector3, Vector3, string, float, bool, bool> OnHitDetail;
        public event Action<Vector3, Vector3> OnChainBounce;

        private GridUnitInstance _unit;
        private UnitCatalogEntry _stats;
        private float _trainingPower = 1f;
        private float _manaElapsed;
        private string Ability => _stats?.CombatAbility ?? unitId;
        private EnemyEntity _drawingTarget;
        private float _drawRemaining;
        private float _drawDuration;
        private float _bowRecoveryLeft;
        internal float BowRecoveryProgress => Mathf.Clamp01(1f - _bowRecoveryLeft / BowRecoverSeconds);
        internal bool RecoveringBow => _bowRecoveryLeft > 0;
        public event Action<Vector3, EnemyEntity, float, bool> OnArrowLaunched;
        internal const float BowDrawSeconds = .26f;
        internal const float BowRecoverSeconds = .24f;
        internal bool AnimateBow { get; set; }
        internal bool DrawingBow => _drawRemaining > 0;
        internal float BowDrawFraction => _drawDuration > 0 ? Mathf.Clamp01(1 - _drawRemaining / _drawDuration) : 0;
        private readonly EnemyEntity[] _chain = new EnemyEntity[16];

        public float EffectiveAttackInterval => attackInterval / Mathf.Max(0.25f, 1f + attackSpeedBonusFromSynergy);
        internal float SquadDamageMultiplier { get; set; } = 1f;
        internal float AttackPower => baseDamage * (1f + (rank - 1) * .65f) * SquadDamageMultiplier;
        internal BattleElement Element => BattleElements.ForAbility(Ability);

        public bool DelayAttack(float duration)
        {
            if (_unit == null || Ability == "capi_wind_totem" || Ability == "capi_alchemist") return false;
            _unit.AttackCooldown = Mathf.Max(_unit.AttackCooldown, duration);
            if (DrawingBow && duration >= _drawRemaining)
            {
                _drawRemaining = 0;
                _drawingTarget = null;
            }
            return true;
        }

        public void Configure(GridUnitInstance unit, UnitCatalogEntry stats, float damageMultiplier = 1f, int evoStage = 0, float trainingPower = 1f)
        {
            unitId = unit.unitId;
            rank = unit.rank;
            slotIndex = unit.slotIndex;
            evolutionStage = Mathf.Clamp(evoStage, 0, PlayerProgression.MaxEvolutionStage);
            _stats = stats;
            _trainingPower = trainingPower;
            baseDamage = (stats?.base_damage ?? 20) * damageMultiplier * _trainingPower;
            float evoSpeedBonus = evolutionStage >= 2 ? 0.08f * (evolutionStage - 1) : 0f;
            float rawInterval = stats != null && stats.attack_interval > 0f ? stats.attack_interval : 1.0f;
            attackInterval = rawInterval / (1f + evoSpeedBonus);
            float rawRange = stats != null && stats.attack_range > 0f ? stats.attack_range : 5.2f;
            attackRange = rawRange + (evolutionStage >= 3 ? 0.45f : 0f);
            _unit = unit;
            _manaElapsed = 0f;
            _bowRecoveryLeft = 0;
            _drawRemaining = 0;
            _drawingTarget = null;
        }

        public void TickCombat(float deltaTime, List<EnemyEntity> activeEnemies, Action<float> onGenerateMana)
        {
            if (_unit == null) return;
            if (Ability == "capi_alchemist")
            {
                _manaElapsed += deltaTime;
                float interval = Stat(_stats?.mana_generation_interval, 4);
                if (_manaElapsed >= interval)
                {
                    _manaElapsed -= interval;
                    onGenerateMana?.Invoke(Stat(_stats?.mana_generation_amount, 6) * rank * _trainingPower);
                }
            }
            if (baseDamage <= 0f || attackRange <= 0f) return;

            _unit.AttackCooldown -= deltaTime;
            _bowRecoveryLeft = Mathf.Max(0, _bowRecoveryLeft - deltaTime);
            if (AnimateBow && unitId == "capi_archer")
            {
                if (DrawingBow)
                {
                    _drawRemaining = Mathf.Max(0, _drawRemaining - deltaTime);
                    if (DrawingBow) return;
                    EnemyEntity targetInReach = _drawingTarget;
                    _drawingTarget = null;
                    if (targetInReach == null || !targetInReach.isActiveAndEnabled ||
                        (targetInReach.transform.position - transform.position).sqrMagnitude > attackRange * attackRange)
                        targetInReach = Closest(activeEnemies, transform.position, attackRange, 0);
                    if (targetInReach != null) Strike(targetInReach, activeEnemies);
                    return;
                }
                if (_unit.AttackCooldown > 0) return;
                _drawingTarget = Closest(activeEnemies, transform.position, attackRange, 0);
                if (_drawingTarget != null)
                {
                    _drawDuration = Mathf.Clamp(EffectiveAttackInterval * .41f, .17f, BowDrawSeconds);
                    _drawRemaining = _drawDuration;
                }
                return;
            }
            if (_unit.AttackCooldown > 0) return;
            EnemyEntity target = Closest(activeEnemies, transform.position, attackRange, 0);
            if (target == null) return;
            Strike(target, activeEnemies);
        }

        private void Strike(EnemyEntity target, List<EnemyEntity> activeEnemies)
        {
            bool bow = AnimateBow && unitId == "capi_archer";
            _unit.AttackCooldown = bow ? Mathf.Max(BowRecoverSeconds, EffectiveAttackInterval - _drawDuration) : EffectiveAttackInterval;
            if (bow) _bowRecoveryLeft = BowRecoverSeconds;
            _unit.Hits++;
            _unit.LastAttackTime = Time.time;
            float damage = AttackPower * BattleElements.Multiplier(Element, target.Element);
            bool isCrit = false;
            if (Ability == "capi_archer" && target.isBoss)
            {
                damage *= Stat(_stats?.boss_damage_multiplier, 1.35f);
                isCrit = true;
            }
            if (Ability == "capi_solar_valkyrie" && target.currentHp < target.maxHp * Stat(_stats?.execute_hp_threshold, 0.3f))
            {
                damage *= Stat(_stats?.execute_damage_multiplier, 3f);
                isCrit = true;
            }

            Vector3 impact = target.transform.position;
            if (bow && OnArrowLaunched != null)
            {
                OnArrowLaunched.Invoke(transform.position, target, damage, isCrit);
                return;
            }
            target.TakeDamage(damage);
            OnAttack?.Invoke(transform.position, impact, Ability);
            bool stunnedWave = false;
            switch (Ability)
            {
                case "capi_pyro":
                    float radius = Stat(_stats?.aoe_radius, 1.4f);
                    if (unitId == "fenec" && evolutionStage >= 1) radius += .32f;
                    AffectAround(activeEnemies, target, impact, radius, damage, 0);
                    if (unitId == "fenec" && evolutionStage >= 2)
                        StrikeWithSecondTail(target, impact, damage, activeEnemies);
                    break;
                case "capi_frost":
                    if (target.isActiveAndEnabled)
                        target.ApplySlow(Stat(_stats?.slow_factor, 0.3f), Stat(_stats?.slow_duration, 2f));
                    break;
                case "capi_seismic_golem":
                    int frequency = Mathf.Max(1, _stats?.stun_every_n_hits ?? 5);
                    if (_unit.Hits % frequency == 0)
                    {
                        stunnedWave = true;
                        AffectAround(activeEnemies, null, impact, Stat(_stats?.stun_radius, 1.8f), 0, Stat(_stats?.stun_duration, 1.5f));
                    }
                    break;
                case "capi_lightning":
                    Chain(activeEnemies, target, damage);
                    break;
            }
            OnHitDetail?.Invoke(transform.position, impact, Ability, damage, isCrit, stunnedWave);
        }

        private void StrikeWithSecondTail(EnemyEntity first, Vector3 impact, float damage, List<EnemyEntity> enemies)
        {
            EnemyEntity second = null;
            float closest = 2.3f * 2.3f;
            foreach (EnemyEntity candidate in enemies)
            {
                if (candidate == null || candidate == first || !candidate.isActiveAndEnabled) continue;
                float distance = (candidate.transform.position - impact).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                second = candidate;
            }
            if (second == null) return;
            OnChainBounce?.Invoke(impact, second.transform.position);
            second.TakeDamage(damage * .55f);
            if (evolutionStage >= 3) second.ApplyStun(.6f);
        }

        private static float Stat(float? value, float fallback) => value.HasValue && value.Value > 0 ? value.Value : fallback;

        private static void AffectAround(List<EnemyEntity> enemies, EnemyEntity excluded, Vector3 center, float radius,
            float damage, float stun)
        {
            float radiusSquared = radius * radius;
            foreach (EnemyEntity enemy in enemies)
            {
                if (enemy == null || !enemy.isActiveAndEnabled || enemy == excluded ||
                    (enemy.transform.position - center).sqrMagnitude > radiusSquared) continue;
                if (stun > 0) enemy.ApplyStun(stun);
                if (damage > 0) enemy.TakeDamage(damage);
            }
        }

        private void Chain(List<EnemyEntity> enemies, EnemyEntity first, float damage)
        {
            _chain[0] = first;
            EnemyEntity last = first;
            int bounces = Mathf.Clamp(_stats?.chain_bounces ?? 4, 0, _chain.Length - 1);
            float falloff = Stat(_stats?.chain_damage_falloff, 0.8f);
            for (int i = 1; i <= bounces; i++)
            {
                EnemyEntity next = Closest(enemies, last.transform.position, 2.2f, i);
                if (next == null) break;
                _chain[i] = next;
                damage *= falloff;
                OnChainBounce?.Invoke(last.transform.position, next.transform.position);
                next.TakeDamage(damage);
                last = next;
            }
        }

        private EnemyEntity Closest(List<EnemyEntity> enemies, Vector3 origin, float radius, int visited)
        {
            EnemyEntity closest = null;
            float best = radius * radius;
            foreach (EnemyEntity enemy in enemies)
            {
                if (enemy == null || !enemy.isActiveAndEnabled ||
                    (visited > 0 && Array.IndexOf(_chain, enemy, 0, visited) >= 0)) continue;
                float distance = (enemy.transform.position - origin).sqrMagnitude;
                if (distance >= best) continue;
                closest = enemy;
                best = distance;
            }
            return closest;
        }
    }
}
