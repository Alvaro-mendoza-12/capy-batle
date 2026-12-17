using System;
using System.Collections.Generic;
using CapyMergeDefense.Data;
using CapyMergeDefense.Grid;
using UnityEngine;

namespace CapyMergeDefense.Combat
{
    public enum TargetPriority
    {
        Closest = 0,
        First = 1,
        Strongest = 2,
        Weakest = 3
    }

    public class UnitCombatController : MonoBehaviour
    {
        public string unitId;
        internal Vector3? PriorityZone;
        public int rank = 1;
        public int slotIndex;
        public int unitLevel = 1;
        public int evolutionStage;
        public float baseDamage = 20f;
        public float attackInterval = 0.8f;
        public float attackRange = 4.0f;
        public float attackSpeedBonusFromSynergy;
        public float synergyDamageBonus;
        public float synergyAoeBonus;
        public float synergySlowDurationBonus;
        public TargetPriority targetPriority = TargetPriority.Closest;
        public float LastAttackTime => _unit?.LastAttackTime ?? float.NegativeInfinity;
        public event Action<Vector3, Vector3, string> OnAttack;
        public event Action<Vector3, Vector3, string, float, bool, bool> OnHitDetail;
        public event Action<Vector3, Vector3> OnChainBounce;
        public event Action<Vector3, string, Color> OnElementalCombo;

        private GridUnitInstance _unit;
        private UnitCatalogEntry _stats;
        private float _trainingPower = 1f;
        private string Ability => _stats?.CombatAbility ?? unitId;
        private EnemyEntity _drawingTarget;
        private float _drawRemaining;
        private float _drawDuration;
        private float _bowRecoveryLeft, _recoveryDuration;
        internal float BowRecoveryProgress => Mathf.Clamp01(1f - _bowRecoveryLeft / Mathf.Max(.001f, _recoveryDuration));
        internal bool RecoveringBow => _bowRecoveryLeft > 0;
        public event Action<Vector3, EnemyEntity, float, bool, bool> OnArrowLaunched;
        internal const float BowDrawSeconds = .26f;
        internal const float BowRecoverSeconds = .24f;
        internal bool AnimateBow { get; set; }
        internal bool DrawingBow => _drawRemaining > 0;
        internal float BowDrawFraction => _drawDuration > 0 ? Mathf.Clamp01(1 - _drawRemaining / _drawDuration) : 0;
        private readonly EnemyEntity[] _chain = new EnemyEntity[16];
        private Action<float> _lastManaCallback;

        public float EffectiveAttackInterval
        {
            get
            {
                float mudPenalty = _unit != null && _unit.MudSlowUntil > Time.time ? -0.30f : 0f;
                return Mathf.Max(.20f, attackInterval / Mathf.Max(0.25f, 1f + attackSpeedBonusFromSynergy + mudPenalty));
            }
        }
        internal float SquadDamageMultiplier { get; set; } = 1f;
        internal float AttackPower => baseDamage * (1f + (rank - 1) * .65f) * SquadDamageMultiplier * (1f + synergyDamageBonus);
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

        public void Configure(GridUnitInstance unit, UnitCatalogEntry stats, float damageMultiplier = 1f, int evoStage = 0, float trainingPower = 1f, int level = 1)
        {
            unitId = unit.unitId;
            rank = unit.rank;
            slotIndex = unit.slotIndex;
            unitLevel = Mathf.Max(1, level);
            evolutionStage = Mathf.Clamp(evoStage, 0, PlayerProgression.MaxEvolutionStage);
            _stats = stats;
            _trainingPower = trainingPower;
            baseDamage = (stats?.base_damage ?? 20) * damageMultiplier * _trainingPower;
            float evoSpeedBonus = PlayerProgression.EvolutionSpeedBonus(evolutionStage);
            float levelSpeedBonus = PlayerProgression.LevelAttackSpeedBonus(unitLevel);
            float rawInterval = stats != null && stats.attack_interval > 0f ? stats.attack_interval : 1.0f;
            attackInterval = rawInterval / (1f + evoSpeedBonus + levelSpeedBonus);
            float rawRange = stats != null && stats.attack_range > 0f ? stats.attack_range : 5.2f;
            attackRange = rawRange + PlayerProgression.EvolutionReachBonus(evolutionStage);
            _unit = unit;
            targetPriority = (TargetPriority)Mathf.Clamp(unit.TargetPriority, 0, 3);
            _bowRecoveryLeft = 0;
            _drawRemaining = 0;
            _drawingTarget = null;
        }

        public void CycleTargetPriority()
        {
            targetPriority = (TargetPriority)(((int)targetPriority + 1) % 4);
            if (_unit != null) _unit.TargetPriority = (int)targetPriority;
        }

        public static string TargetPriorityLabel(TargetPriority mode) => mode switch
        {
            TargetPriority.First => "Avanzado",
            TargetPriority.Strongest => "Fuerte/Jefe",
            TargetPriority.Weakest => "Débil",
            _ => "Cercano"
        };

        public void TickCombat(float deltaTime, List<EnemyEntity> activeEnemies, Action<float> onGenerateMana)
        {
            if (_unit == null) return;
            _lastManaCallback = onGenerateMana;
            if (Ability == "capi_alchemist")
            {
                _unit.ManaGenerationElapsed += deltaTime;
                float interval = Stat(_stats?.mana_generation_interval, 4);
                if (_unit.ManaGenerationElapsed >= interval)
                {
                    _unit.ManaGenerationElapsed -= interval;
                    float manaMult = PlayerProgression.ManaGenerationMultiplier(unitLevel, evolutionStage);
                    onGenerateMana?.Invoke(Stat(_stats?.mana_generation_amount, 6) * rank * _trainingPower * manaMult);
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
                    if (targetInReach == null || !targetInReach.isActiveAndEnabled || !targetInReach.IsTargetable ||
                        (targetInReach.transform.position - transform.position).sqrMagnitude > attackRange * attackRange)
                        targetInReach = SelectTarget(activeEnemies, transform.position, attackRange);
                    if (targetInReach != null) Strike(targetInReach, activeEnemies);
                    return;
                }
                if (_unit.AttackCooldown > 0) return;
                _drawingTarget = SelectTarget(activeEnemies, transform.position, attackRange);
                if (_drawingTarget != null)
                {
                    _drawDuration = Mathf.Min(EffectiveAttackInterval * .41f, BowDrawSeconds);
                    _drawRemaining = _drawDuration;
                }
                return;
            }
            if (_unit.AttackCooldown > 0) return;
            EnemyEntity target = SelectTarget(activeEnemies, transform.position, attackRange);
            if (target == null) return;
            Strike(target, activeEnemies);
        }

        private void Strike(EnemyEntity target, List<EnemyEntity> activeEnemies)
        {
            bool bow = AnimateBow && unitId == "capi_archer";
            _unit.AttackCooldown = bow ? Mathf.Max(.10f, EffectiveAttackInterval - _drawDuration) : EffectiveAttackInterval;
            if (bow)
            {
                _recoveryDuration = Mathf.Min(BowRecoverSeconds, _unit.AttackCooldown);
                _bowRecoveryLeft = _recoveryDuration;
            }
            _unit.Hits++;
            _unit.LastAttackTime = Time.time;
            float damage = AttackPower * BattleElements.Multiplier(Element, target.Element);
            bool isCrit = false;
            bool bonusVsShield = Element is BattleElement.Lightning or BattleElement.Stone;
            // Evolution Stage II+ Passive: +10% damage against Elites & Bosses
            if (evolutionStage >= 1 && (target.isBoss || target.crystalDamage >= 2))
                damage *= 1.10f;
            // Evolution Stage III+ Passive: Every 4th strike triggers an Elemental Mastery Crit (+25%)
            if (evolutionStage >= 2 && _unit.Hits % 4 == 0)
            {
                damage *= 1.25f;
                isCrit = true;
            }
            // Evolution Stage IV Passive: Ascended Execution (+15% damage against enemies below 40% HP)
            if (evolutionStage >= 3 && target.maxHp > 0f && target.currentHp <= target.maxHp * 0.40f)
            {
                damage *= 1.15f;
                isCrit = true;
            }
            // Evolution Stage V Passive (Vínculo Ancestral): Every 5th hit triggers Destello Astral (+30% true shield breaker & +1 Mana)
            if (evolutionStage >= 4 && _unit.Hits % 5 == 0)
            {
                damage *= 1.30f;
                bonusVsShield = true;
                isCrit = true;
                _lastManaCallback?.Invoke(1f);
                OnElementalCombo?.Invoke(target.transform.position, "¡DESTELLO ASTRAL! +1 Maná", new Color(0.95f, 0.72f, 1f, 1f));
            }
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
                OnArrowLaunched.Invoke(transform.position, target, damage, isCrit, bonusVsShield);
                return;
            }

            bool wasWet = target.IsWetOrFrosted;
            bool wasBurning = target.IsBurning;

            if (Ability == "capi_lightning" && wasWet)
            {
                damage *= 1.28f;
                isCrit = true;
                target.ApplyHeroStun(0.35f);
                OnElementalCombo?.Invoke(impact, "¡ELECTROCUCIÓN!", new Color(0.32f, 0.96f, 1f, 1f));
            }

            target.TakeDamage(damage, isCrit, bonusVsShield);
            OnAttack?.Invoke(transform.position, impact, Ability);
            bool stunnedWave = false;
            switch (Ability)
            {
                case "capi_pyro":
                    float radius = Stat(_stats?.aoe_radius, 1.4f) + synergyAoeBonus;
                    if (unitId == "fenec" && evolutionStage >= 1) radius += .32f;
                    AffectAround(activeEnemies, target, impact, radius, damage, 0);
                    if (target.isActiveAndEnabled)
                    {
                        target.ApplyBurn(AttackPower * 0.22f, 3.0f);
                        if (wasWet)
                        {
                            target.slowTimer = Mathf.Min(target.slowTimer, 0.3f);
                            AffectAround(activeEnemies, null, impact, radius + 0.55f, AttackPower * 0.35f, 0);
                            OnElementalCombo?.Invoke(impact, "¡VAPOR TERMAL!", new Color(1f, 0.78f, 0.36f, 1f));
                        }
                    }
                    if (unitId == "fenec" && evolutionStage >= 2)
                        StrikeWithSecondTail(target, impact, damage, activeEnemies);
                    break;
                case "capi_frost":
                    if (target.isActiveAndEnabled)
                    {
                        float slowDur = Stat(_stats?.slow_duration, 2f) * (1f + synergySlowDurationBonus);
                        target.ApplySlow(Stat(_stats?.slow_factor, 0.3f), slowDur);
                        target.ApplyBrittle(0.15f, slowDur);
                        if (wasBurning)
                        {
                            target.burnTimer = 0f;
                            AffectAround(activeEnemies, null, impact, 1.75f, AttackPower * 0.35f, 0);
                            OnElementalCombo?.Invoke(impact, "¡VAPOR TERMAL!", new Color(0.55f, 0.96f, 1f, 1f));
                        }
                    }
                    break;
                case "capi_seismic_golem":
                    if (target.isActiveAndEnabled)
                    {
                        bool firstShred = target.armorShredTimer <= 0f;
                        target.ApplyArmorShred(0.20f, 3.5f);
                        if (firstShred) OnElementalCombo?.Invoke(impact, "¡GRIETA -20%!", new Color(0.95f, 0.72f, 0.38f, 1f));
                    }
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
                if (candidate == null || candidate == first || !candidate.IsTargetable) continue;
                float distance = (candidate.transform.position - impact).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                second = candidate;
            }
            if (second == null) return;
            OnChainBounce?.Invoke(impact, second.transform.position);
            second.TakeDamage(damage * .55f);
            if (evolutionStage >= 3) second.ApplyHeroStun(.6f);
        }

        private static float Stat(float? value, float fallback) => value.HasValue && value.Value > 0 ? value.Value : fallback;

        private static void AffectAround(List<EnemyEntity> enemies, EnemyEntity excluded, Vector3 center, float radius,
            float damage, float stun)
        {
            float radiusSquared = radius * radius;
            foreach (EnemyEntity enemy in enemies)
            {
                if (enemy == null || !enemy.IsTargetable || enemy == excluded ||
                    (enemy.transform.position - center).sqrMagnitude > radiusSquared) continue;
                if (stun > 0) enemy.ApplyHeroStun(stun);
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
                next.TakeDamage(damage, false, true);
                last = next;
            }
        }

        private EnemyEntity SelectTarget(List<EnemyEntity> enemies, Vector3 origin, float radius)
        {
            if (PriorityZone is Vector3 zone)
            {
                EnemyEntity marked = null;
                foreach (var enemy in enemies)
                {
                    if (enemy == null || !enemy.IsTargetable ||
                        (enemy.transform.position - origin).sqrMagnitude > radius * radius ||
                        (enemy.transform.position - zone).sqrMagnitude > 1.5f * 1.5f) continue;
                    if (marked == null || enemy.PathProgress > marked.PathProgress) marked = enemy;
                }
                if (marked != null) return marked;
            }
            if (targetPriority == TargetPriority.Closest) return Closest(enemies, origin, radius, 0);
            EnemyEntity chosen = null;
            float maxDistSq = radius * radius;
            float bestScore = float.NegativeInfinity;
            foreach (EnemyEntity enemy in enemies)
            {
                if (enemy == null || !enemy.IsTargetable) continue;
                float distSq = (enemy.transform.position - origin).sqrMagnitude;
                if (distSq > maxDistSq) continue;
                float score = targetPriority switch
                {
                    TargetPriority.First => enemy.PathProgress,
                    TargetPriority.Strongest => (enemy.isBoss ? 1000000f : 0f) + enemy.currentHp + enemy.shieldHp,
                    TargetPriority.Weakest => -(enemy.maxHp > 0f ? enemy.currentHp / enemy.maxHp : 1f),
                    _ => -distSq
                };
                if (score <= bestScore) continue;
                bestScore = score;
                chosen = enemy;
            }
            return chosen;
        }

        private EnemyEntity Closest(List<EnemyEntity> enemies, Vector3 origin, float radius, int visited)
        {
            EnemyEntity closest = null;
            float best = radius * radius;
            foreach (EnemyEntity enemy in enemies)
            {
                if (enemy == null || !enemy.IsTargetable ||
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
