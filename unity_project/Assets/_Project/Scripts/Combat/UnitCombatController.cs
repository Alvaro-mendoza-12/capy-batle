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
        public float classDamageBonus;
        public float classCritChance;
        public float classComboPotencyBonus;
        public float tileAttackSpeedBonus;
        public float tileDamageBonus;
        public float tileRangeBonus;
        public float momentumSpeedBonus;
        public float blizzardSelfSlowUntil = -1f;
        public TargetPriority targetPriority = TargetPriority.Closest;
        public float LastAttackTime => _unit?.LastAttackTime ?? float.NegativeInfinity;
        public event Action<Vector3, Vector3, string> OnAttack;
        public event Action<Vector3, Vector3, string, float, bool, bool> OnHitDetail;
        public event Action<Vector3, Vector3> OnChainBounce;
        public event Action<Vector3, string, Color> OnElementalCombo;
        public event Action<int, float, bool> OnRequestAllyHeal;
        public event Action<string, float> OnDamageAttributed;

        private GridUnitInstance _unit;
        private UnitCatalogEntry _stats;
        private float _trainingPower = 1f;
        private string Ability => _stats?.CombatAbility ?? unitId;
        private string HeroClass => _stats?.ResolvedHeroClass() ?? "Tirador";
        private EnemyEntity _drawingTarget;
        private float _drawRemaining;
        private float _drawDuration;
        private float _bowRecoveryLeft;
        private int _humStacks;
        private float _lastKnockbackAt = -10f;
        internal float BowRecoveryProgress => Mathf.Clamp01(1f - _bowRecoveryLeft / BowRecoverSeconds);
        internal bool RecoveringBow => _bowRecoveryLeft > 0;
        public event Action<Vector3, EnemyEntity, float, bool> OnArrowLaunched;
        internal const float BowDrawSeconds = .26f;
        internal const float BowRecoverSeconds = .24f;
        internal bool AnimateBow { get; set; }
        internal bool DrawingBow => _drawRemaining > 0;
        internal float BowDrawFraction => _drawDuration > 0 ? Mathf.Clamp01(1 - _drawRemaining / _drawDuration) : 0;
        internal float EffectiveAttackRange => attackRange * (1f + tileRangeBonus);
        private readonly EnemyEntity[] _chain = new EnemyEntity[16];
        private Action<float> _lastManaCallback;

        public float EffectiveAttackInterval
        {
            get
            {
                float mudPenalty = _unit != null && _unit.MudSlowUntil > Time.time ? -0.30f : 0f;
                float frostPenalty = blizzardSelfSlowUntil > Time.time ? -0.22f : 0f;
                float humBonus = unitId == "colibri" ? _humStacks * 0.05f : 0f;
                return attackInterval / Mathf.Max(0.25f, 1f + attackSpeedBonusFromSynergy + tileAttackSpeedBonus + momentumSpeedBonus + humBonus + mudPenalty + frostPenalty);
            }
        }
        internal float SquadDamageMultiplier { get; set; } = 1f;
        internal float AttackPower => baseDamage * (1f + (rank - 1) * .65f) * SquadDamageMultiplier * (1f + synergyDamageBonus + classDamageBonus + tileDamageBonus);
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
            float evoSpeedBonus = evolutionStage >= 2 ? 0.08f * (evolutionStage - 1) : 0f;
            float levelSpeedBonus = PlayerProgression.LevelAttackSpeedBonus(unitLevel);
            float rawInterval = stats != null && stats.attack_interval > 0f ? stats.attack_interval : 1.0f;
            attackInterval = rawInterval / (1f + evoSpeedBonus + levelSpeedBonus);
            float rawRange = stats != null && stats.attack_range > 0f ? stats.attack_range : 5.2f;
            attackRange = rawRange + (evolutionStage >= 3 ? 0.45f : 0f);
            _unit = unit;
            targetPriority = (TargetPriority)Mathf.Clamp(unit.TargetPriority, 0, 3);
            _bowRecoveryLeft = 0;
            _drawRemaining = 0;
            _drawingTarget = null;
            _humStacks = 0;
            _lastKnockbackAt = -10f;
            blizzardSelfSlowUntil = -1f;
            classDamageBonus = 0f;
            classCritChance = 0f;
            classComboPotencyBonus = 0f;
            tileAttackSpeedBonus = 0f;
            tileDamageBonus = 0f;
            tileRangeBonus = 0f;
            momentumSpeedBonus = 0f;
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
                    if (unitId == "tortuga")
                        OnRequestAllyHeal?.Invoke(slotIndex, 0.05f, true);
                }
            }
            if (baseDamage <= 0f || EffectiveAttackRange <= 0f) return;

            float radius = EffectiveAttackRange;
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
                        (targetInReach.transform.position - transform.position).sqrMagnitude > radius * radius)
                        targetInReach = SelectTarget(activeEnemies, transform.position, radius);
                    if (targetInReach != null) Strike(targetInReach, activeEnemies);
                    return;
                }
                if (_unit.AttackCooldown > 0) return;
                _drawingTarget = SelectTarget(activeEnemies, transform.position, radius);
                if (_drawingTarget != null)
                {
                    _drawDuration = Mathf.Clamp(EffectiveAttackInterval * .41f, .17f, BowDrawSeconds);
                    _drawRemaining = _drawDuration;
                }
                return;
            }
            if (_unit.AttackCooldown > 0) return;
            EnemyEntity target = SelectTarget(activeEnemies, transform.position, radius);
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

            if (unitId == "colibri")
            {
                if (_humStacks < 6) _humStacks++;
                if (_unit.Hits % 12 == 0)
                {
                    _lastManaCallback?.Invoke(1f);
                    OnElementalCombo?.Invoke(transform.position, "¡ZUMBIDO +1 MANÁ!", new Color(0.24f, 0.96f, 0.88f, 1f));
                }
            }

            float damage = AttackPower * BattleElements.Multiplier(Element, target.Element);
            bool isCrit = false;
            bool bonusVsShield = Element is BattleElement.Lightning or BattleElement.Stone;
            string heroCls = HeroClass;

            // Class Innate Bonuses
            if (heroCls == "Tirador" && target.isFlying)
                damage *= 1.20f;
            if (heroCls == "Artillero" && (target.shieldHp > 0f || target.isSplitter || target.isMiniSplit))
            {
                damage *= 1.30f;
                bonusVsShield = true;
            }
            if (classCritChance > 0f && (((_unit.Hits * 37 + slotIndex * 13) % 100) < Mathf.RoundToInt(classCritChance * 100f)))
            {
                damage *= 1.45f;
                isCrit = true;
            }

            // Hero Unique Signature Damage Pre-Modifiers
            if (unitId == "fenec" && CountNearbyEnemies(activeEnemies, target, target.transform.position, 1.65f) == 0)
                damage *= 1.28f;
            if (unitId == "liebre_artica" && target.IsWetOrFrosted)
                damage *= 1.22f;
            if (unitId == "armadillo")
                bonusVsShield = true;

            // Evolution Stage Passives
            if (evolutionStage >= 1 && (target.isBoss || target.crystalDamage >= 2))
                damage *= 1.10f;
            if (evolutionStage >= 2 && _unit.Hits % 4 == 0)
            {
                damage *= 1.25f;
                isCrit = true;
            }
            if (evolutionStage >= 3 && target.maxHp > 0f && target.currentHp <= target.maxHp * 0.40f)
            {
                damage *= 1.15f;
                isCrit = true;
            }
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
                OnArrowLaunched.Invoke(transform.position, target, damage, isCrit);
                OnDamageAttributed?.Invoke(unitId, damage);
                if (unitId == "capi_archer" && _unit.Hits % 3 == 0)
                {
                    EnemyEntity second = ClosestOther(activeEnemies, target, transform.position, EffectiveAttackRange);
                    if (second != null)
                    {
                        OnArrowLaunched.Invoke(transform.position, second, damage * 0.55f, false);
                        OnDamageAttributed?.Invoke(unitId, damage * 0.55f);
                    }
                }
                return;
            }

            bool wasWet = target.IsWetOrFrosted;
            bool wasBurning = target.IsBurning;
            float comboScale = (heroCls == "Conjurador" ? 1.25f : 1f) * (1f + classComboPotencyBonus);

            if (Ability == "capi_lightning" && wasWet)
            {
                damage *= 1.28f * Mathf.Lerp(1f, comboScale, 0.45f);
                isCrit = true;
                target.ApplyStun(0.35f);
                OnElementalCombo?.Invoke(impact, "¡ELECTROCUCIÓN!", new Color(0.32f, 0.96f, 1f, 1f));
            }

            // Unique Post-Crit / Debuff Signatures
            if (unitId == "lince" && isCrit && target.isActiveAndEnabled)
            {
                target.ApplyVulnerable(0.20f, 3.0f);
                OnElementalCombo?.Invoke(impact, "¡MARCA TORMENTA!", new Color(1f, 0.85f, 0.32f, 1f));
            }
            if (unitId == "iguana" && target.isActiveAndEnabled)
                target.ApplyVulnerable(0.15f, 2.5f);
            if (unitId == "mapache" && target.isActiveAndEnabled)
                target.ApplyVulnerable(0.12f, 2.2f);
            if (unitId == "tejon" && target.isActiveAndEnabled)
                target.ApplyArmorShred(0.20f, 2.6f);

            target.TakeDamage(damage, isCrit, bonusVsShield);
            OnDamageAttributed?.Invoke(unitId, damage);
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
                            AffectAround(activeEnemies, null, impact, radius + 0.55f, AttackPower * 0.35f * comboScale, 0);
                            OnElementalCombo?.Invoke(impact, "¡VAPOR TERMAL!", new Color(1f, 0.78f, 0.36f, 1f));
                        }
                    }
                    if (unitId == "fenec" && evolutionStage >= 2)
                        StrikeWithSecondTail(target, impact, damage, activeEnemies);
                    if (unitId == "armadillo")
                        RicochetHit(target, impact, damage * 0.55f, activeEnemies, bonusVsShield: true);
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
                            AffectAround(activeEnemies, null, impact, 1.75f, AttackPower * 0.35f * comboScale, 0);
                            OnElementalCombo?.Invoke(impact, "¡VAPOR TERMAL!", new Color(0.55f, 0.96f, 1f, 1f));
                        }
                    }
                    if (unitId == "nutria_marina")
                        WetSplash(activeEnemies, target, impact, 1.65f, 2);
                    if (unitId == "buho_nival" && _unit.Hits % 4 == 0)
                    {
                        stunnedWave = true;
                        AffectAround(activeEnemies, null, impact, 1.6f, AttackPower * 0.45f, 0.45f);
                        OnElementalCombo?.Invoke(impact, "¡NOVA INVERNAL!", new Color(0.45f, 0.92f, 1f, 1f));
                    }
                    if (unitId == "ajolote" && _unit.Hits % 3 == 0)
                        OnRequestAllyHeal?.Invoke(slotIndex, 0.06f, false);
                    break;
                case "capi_seismic_golem":
                    if (target.isActiveAndEnabled)
                    {
                        bool firstShred = target.armorShredTimer <= 0f;
                        target.ApplyArmorShred(0.20f, 3.5f);
                        if (firstShred) OnElementalCombo?.Invoke(impact, "¡GRIETA -20%!", new Color(0.95f, 0.72f, 0.38f, 1f));
                    }
                    if (unitId == "armadillo")
                        RicochetHit(target, impact, damage * 0.50f, activeEnemies, bonusVsShield: true);
                    int frequency = Mathf.Max(1, _stats?.stun_every_n_hits ?? 5);
                    if (_unit.Hits % frequency == 0)
                    {
                        stunnedWave = true;
                        float stunRadius = Stat(_stats?.stun_radius, 1.8f);
                        float stunDur = Stat(_stats?.stun_duration, 1.5f);
                        AffectAround(activeEnemies, null, impact, stunRadius, 0, stunDur);
                        if (unitId == "bisonte" && _matchLastKnockbackReady())
                        {
                            _lastKnockbackAt = Time.time;
                            KnockbackAround(activeEnemies, impact, stunRadius, 0.08f);
                            OnElementalCombo?.Invoke(impact, "¡ESTAMPIDA!", new Color(1f, 0.76f, 0.34f, 1f));
                        }
                        if (unitId == "panda_gigante")
                            OnRequestAllyHeal?.Invoke(slotIndex, 0.06f, false);
                    }
                    break;
                case "capi_lightning":
                    Chain(activeEnemies, target, damage);
                    break;
                case "capi_wind_totem":
                    if (unitId == "panda_rojo")
                        RicochetHit(target, impact, damage * 0.45f, activeEnemies, bonusVsShield: false);
                    break;
            }
            OnHitDetail?.Invoke(transform.position, impact, Ability, damage, isCrit, stunnedWave);
        }

        private bool _matchLastKnockbackReady() => Time.time - _lastKnockbackAt >= 2.5f;

        private static int CountNearbyEnemies(List<EnemyEntity> enemies, EnemyEntity excluded, Vector3 origin, float radius)
        {
            float rSq = radius * radius;
            int count = 0;
            foreach (var e in enemies)
            {
                if (e == null || e == excluded || !e.IsTargetable) continue;
                if ((e.transform.position - origin).sqrMagnitude <= rSq) count++;
            }
            return count;
        }

        private static void WetSplash(List<EnemyEntity> enemies, EnemyEntity excluded, Vector3 impact, float radius, int maxCount)
        {
            float rSq = radius * radius;
            int hit = 0;
            foreach (var e in enemies)
            {
                if (e == null || e == excluded || !e.IsTargetable) continue;
                if ((e.transform.position - impact).sqrMagnitude <= rSq)
                {
                    e.ApplySlow(0.30f, 1.4f);
                    hit++;
                    if (hit >= maxCount) break;
                }
            }
        }

        private static void KnockbackAround(List<EnemyEntity> enemies, Vector3 center, float radius, float fraction)
        {
            float rSq = radius * radius;
            foreach (var e in enemies)
            {
                if (e == null || e.isBoss || !e.IsTargetable) continue;
                if ((e.transform.position - center).sqrMagnitude <= rSq)
                    e.KnockbackProgress(fraction);
            }
        }

        private void RicochetHit(EnemyEntity first, Vector3 impact, float damage, List<EnemyEntity> enemies, bool bonusVsShield)
        {
            EnemyEntity second = ClosestOther(enemies, first, impact, 2.3f);
            if (second == null) return;
            OnChainBounce?.Invoke(impact, second.transform.position);
            second.TakeDamage(damage, isCrit: false, bonusVsShield: bonusVsShield);
            OnDamageAttributed?.Invoke(unitId, damage);
        }

        private void StrikeWithSecondTail(EnemyEntity first, Vector3 impact, float damage, List<EnemyEntity> enemies)
        {
            EnemyEntity second = ClosestOther(enemies, first, impact, 2.3f);
            if (second == null) return;
            OnChainBounce?.Invoke(impact, second.transform.position);
            second.TakeDamage(damage * .55f);
            OnDamageAttributed?.Invoke(unitId, damage * .55f);
            if (evolutionStage >= 3) second.ApplyStun(.6f);
        }

        private static float Stat(float? value, float fallback) => value.HasValue && value.Value > 0 ? value.Value : fallback;

        private void AffectAround(List<EnemyEntity> enemies, EnemyEntity excluded, Vector3 center, float radius,
            float damage, float stun)
        {
            float radiusSquared = radius * radius;
            foreach (EnemyEntity enemy in enemies)
            {
                if (enemy == null || !enemy.IsTargetable || enemy == excluded ||
                    (enemy.transform.position - center).sqrMagnitude > radiusSquared) continue;
                if (stun > 0) enemy.ApplyStun(stun);
                if (damage > 0)
                {
                    enemy.TakeDamage(damage);
                    OnDamageAttributed?.Invoke(unitId, damage);
                }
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
                next.TakeDamage(damage, isCrit: false, bonusVsShield: Element == BattleElement.Lightning);
                OnDamageAttributed?.Invoke(unitId, damage);
                last = next;
            }
        }

        private EnemyEntity ClosestOther(List<EnemyEntity> enemies, EnemyEntity excluded, Vector3 origin, float radius)
        {
            EnemyEntity closest = null;
            float best = radius * radius;
            foreach (EnemyEntity enemy in enemies)
            {
                if (enemy == null || enemy == excluded || !enemy.IsTargetable) continue;
                float distance = (enemy.transform.position - origin).sqrMagnitude;
                if (distance >= best) continue;
                closest = enemy;
                best = distance;
            }
            return closest;
        }

        private EnemyEntity SelectTarget(List<EnemyEntity> enemies, Vector3 origin, float radius)
        {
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
