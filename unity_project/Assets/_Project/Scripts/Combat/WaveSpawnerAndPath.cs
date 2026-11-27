using System;
using System.Collections.Generic;
using UnityEngine;

namespace CapyMergeDefense.Combat
{
    public class EnemyEntity : MonoBehaviour
    {
        public float maxHp;
        public float currentHp;
        public float maxShieldHp;
        public float shieldHp;
        public float baseSpeed;
        public float slowFactor;
        public float slowTimer;
        public float stunTimer;
        public float burnDps;
        public float burnTimer;
        public float brittleTimer;
        public float brittleBonus;
        public float armorShredTimer;
        public float armorShredBonus;
        public float vulnerableTimer;
        public float vulnerableBonus;
        public float damageReduction;
        public float critVulnerabilityMultiplier = 1f;
        public bool isBoss;
        public bool isFlying;
        public bool isSplitter;
        public bool isMiniSplit;
        public bool IsProtectedByTether { get; set; }
        public int bossArchetype; // 0 = Reina del Fango, 1 = Coloso Obsidiana, 2 = Hidra, 3 = Magma, 4 = Eclipse
        public int bossPhase;     // 0 = P1, 1 = P2, 2 = P3
        public int crystalDamage;
        public float stunResistance;
        public int Lane { get; set; } = -1;
        internal BattleElement Element { get; set; }
        internal int LifeVersion { get; private set; }
        public int manaReward = 3;
        public bool DrivenByMatch { get; set; }
        public int goldReward = 10;
        public float SpawnAge { get; private set; }
        public const float PortalGraceSeconds = 0.65f;
        public const float PortalGraceProgress = 0.08f;
        public bool IsTargetable => gameObject.activeSelf && (!DrivenByMatch || isMiniSplit || SpawnAge >= PortalGraceSeconds || PathProgress >= PortalGraceProgress);

        public bool IsWetOrFrosted => slowTimer > 0f || brittleTimer > 0f;
        public bool IsBurning => burnTimer > 0f && burnDps > 0f;
        public float PathProgress
        {
            get
            {
                if (_waypoints == null || _waypoints.Count <= 1) return 0f;
                int seg = Mathf.Clamp(_waypointIndex - 1, 0, _waypoints.Count - 2);
                Vector3 a = _waypoints[seg];
                Vector3 b = _waypoints[seg + 1];
                float len = Vector3.Distance(a, b);
                float frac = len > 0.001f ? 1f - Mathf.Clamp01(Vector3.Distance(transform.position, b) / len) : 1f;
                return (seg + frac) / (_waypoints.Count - 1);
            }
        }

        private List<Vector3> _waypoints;
        private int _waypointIndex;

        public event Action<EnemyEntity> OnReachedCrystal;
        public event Action<EnemyEntity> OnDied;
        public event Action<EnemyEntity> OnShieldBroken;

        public void Initialize(List<Vector3> waypoints, float hp, float speed, bool boss)
        {
            LifeVersion++;
            SpawnAge = 0f;
            _waypoints = waypoints;
            _waypointIndex = 0;
            maxHp = hp;
            currentHp = hp;
            maxShieldHp = 0f;
            shieldHp = 0f;
            baseSpeed = speed;
            slowFactor = 0f;
            slowTimer = 0f;
            stunTimer = 0f;
            burnDps = 0f;
            burnTimer = 0f;
            brittleTimer = 0f;
            brittleBonus = 0f;
            armorShredTimer = 0f;
            armorShredBonus = 0f;
            vulnerableTimer = 0f;
            vulnerableBonus = 0f;
            damageReduction = 0f;
            critVulnerabilityMultiplier = 1f;
            isBoss = boss;
            isFlying = false;
            isSplitter = false;
            isMiniSplit = false;
            IsProtectedByTether = false;
            bossArchetype = 0;
            bossPhase = 0;
            Lane = -1;
            Element = BattleElement.Neutral;
            crystalDamage = boss ? 3 : 1;
            stunResistance = 0;
            gameObject.SetActive(true);
            if (_waypoints != null && _waypoints.Count > 0)
            {
                transform.position = _waypoints[0];
            }
        }

        public void SetShield(float amount)
        {
            maxShieldHp = Mathf.Max(0f, amount);
            shieldHp = maxShieldHp;
        }

        public void ApplySlow(float factor, float duration)
        {
            slowFactor = Mathf.Max(slowFactor, factor);
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        public void ApplyBurn(float dps, float duration)
        {
            burnDps = Mathf.Max(burnDps, dps);
            burnTimer = Mathf.Max(burnTimer, duration);
        }

        public void ApplyBrittle(float bonusFraction, float duration)
        {
            brittleBonus = Mathf.Max(brittleBonus, bonusFraction);
            brittleTimer = Mathf.Max(brittleTimer, duration);
        }

        public void ApplyArmorShred(float bonusFraction, float duration)
        {
            armorShredBonus = Mathf.Max(armorShredBonus, bonusFraction);
            armorShredTimer = Mathf.Max(armorShredTimer, duration);
        }

        public void ApplyVulnerable(float bonusFraction, float duration)
        {
            vulnerableBonus = Mathf.Max(vulnerableBonus, bonusFraction);
            vulnerableTimer = Mathf.Max(vulnerableTimer, duration);
        }

        public void KnockbackProgress(float stepBackFraction)
        {
            if (isBoss || !gameObject.activeSelf || _waypoints == null || _waypoints.Count <= 1 || stepBackFraction <= 0f) return;
            int prevIdx = Mathf.Clamp(_waypointIndex - 1, 0, _waypoints.Count - 2);
            Vector3 segStart = _waypoints[prevIdx];
            Vector3 segEnd = _waypoints[prevIdx + 1];
            float totalWorld = 0f;
            for (int i = 0; i < _waypoints.Count - 1; i++)
                totalWorld += Vector3.Distance(_waypoints[i], _waypoints[i + 1]);
            float pushDist = Mathf.Clamp(totalWorld * stepBackFraction, 0.15f, 1.35f);
            float distToPrev = Vector3.Distance(transform.position, segStart);
            if (distToPrev >= pushDist)
            {
                transform.position = Vector3.MoveTowards(transform.position, segStart, pushDist);
            }
            else if (prevIdx > 0)
            {
                float rem = pushDist - distToPrev;
                _waypointIndex = prevIdx;
                transform.position = Vector3.MoveTowards(segStart, _waypoints[prevIdx - 1], rem);
            }
            else
            {
                transform.position = segStart;
            }
        }

        public void SyncWaypointAt(int waypointIndex, Vector3 worldPos)
        {
            if (_waypoints == null || _waypoints.Count == 0) return;
            _waypointIndex = Mathf.Clamp(waypointIndex, 0, _waypoints.Count - 1);
            transform.position = worldPos;
            SpawnAge = PortalGraceSeconds;
        }

        public int CurrentWaypointIndex => _waypointIndex;

        public void ApplyStun(float duration)
        {
            stunTimer = Mathf.Max(stunTimer, duration * (1f - Mathf.Clamp01(stunResistance)));
        }

        public void TakeDamage(float amount) => TakeDamage(amount, isCrit: false, bonusVsShield: false);

        public void TakeDamage(float amount, bool isCrit, bool bonusVsShield)
        {
            if (!gameObject.activeSelf || amount <= 0f) return;
            float dmg = amount;
            if (isCrit && critVulnerabilityMultiplier > 1f) dmg *= critVulnerabilityMultiplier;
            float amp = 1f + (brittleTimer > 0f ? brittleBonus : 0f)
                           + (armorShredTimer > 0f ? armorShredBonus : 0f)
                           + (vulnerableTimer > 0f ? vulnerableBonus : 0f);
            dmg *= amp;
            float effectiveMitigation = Mathf.Clamp(damageReduction + (IsProtectedByTether ? 0.22f : 0f), 0f, 0.52f);
            if (effectiveMitigation > 0f && armorShredTimer <= 0f && !bonusVsShield)
                dmg *= (1f - effectiveMitigation);

            if (shieldHp > 0f)
            {
                float shieldDmg = bonusVsShield ? dmg * 1.5f : dmg;
                if (shieldDmg >= shieldHp)
                {
                    float overflow = bonusVsShield ? (shieldDmg - shieldHp) / 1.5f : (shieldDmg - shieldHp);
                    shieldHp = 0f;
                    OnShieldBroken?.Invoke(this);
                    dmg = overflow;
                }
                else
                {
                    shieldHp -= shieldDmg;
                    return;
                }
            }

            if (dmg <= 0f) return;
            currentHp -= dmg;
            if (currentHp <= 0f)
            {
                currentHp = 0f;
                gameObject.SetActive(false);
                OnDied?.Invoke(this);
            }
        }

        private void Update()
        {
            if (!DrivenByMatch) Advance(Time.deltaTime);
        }

        public void Advance(float delta)
        {
            if (!gameObject.activeSelf || _waypoints == null || _waypointIndex >= _waypoints.Count) return;
            SpawnAge += delta;

            if (brittleTimer > 0f)
            {
                brittleTimer = Mathf.Max(0f, brittleTimer - delta);
                if (brittleTimer <= 0f) brittleBonus = 0f;
            }
            if (armorShredTimer > 0f)
            {
                armorShredTimer = Mathf.Max(0f, armorShredTimer - delta);
                if (armorShredTimer <= 0f) armorShredBonus = 0f;
            }
            if (vulnerableTimer > 0f)
            {
                vulnerableTimer = Mathf.Max(0f, vulnerableTimer - delta);
                if (vulnerableTimer <= 0f) vulnerableBonus = 0f;
            }
            if (burnTimer > 0f)
            {
                float tick = Mathf.Min(delta, burnTimer);
                burnTimer = Mathf.Max(0f, burnTimer - delta);
                float dps = burnDps;
                if (burnTimer <= 0f) burnDps = 0f;
                TakeDamage(dps * tick, isCrit: false, bonusVsShield: false);
                if (!gameObject.activeSelf) return;
            }

            if (stunTimer > 0f)
            {
                stunTimer -= delta;
                return;
            }

            float activeSlow = 0f;
            if (slowTimer > 0f)
            {
                slowTimer -= delta;
                activeSlow = slowFactor;
            }
            else
            {
                slowFactor = 0f;
            }

            float moveSpeed = baseSpeed * Mathf.Max(0.1f, 1f - activeSlow);
            Vector3 target = _waypoints[_waypointIndex];
            transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * delta);

            if (Vector3.Distance(transform.position, target) <= 0.05f)
            {
                _waypointIndex++;
                if (_waypointIndex >= _waypoints.Count)
                {
                    gameObject.SetActive(false);
                    OnReachedCrystal?.Invoke(this);
                }
            }
        }
    }

    public class WaveSpawnerAndPath : MonoBehaviour
    {
        public List<Vector3> waypoints = new List<Vector3>();
        private const int BaseCrystalLives = 10;
        public int crystalLives = BaseCrystalLives;
        public int CrystalCapacity { get; private set; } = BaseCrystalLives;
        public int currentWave = 1;
        public int chapter = 1;

        public event Action<int> OnLivesChanged;
        public event Action OnGameOver;
        public event Action<EnemyEntity> OnEnemyKilled;

        public void ResetCrystalLives(int bonus)
        {
            CrystalCapacity = BaseCrystalLives + Mathf.Max(0, bonus);
            crystalLives = CrystalCapacity;
        }

        public float ComputeEnemyHp(int wave, bool isBoss)
        {
            int w = Mathf.Max(0, wave - 1);
            float baseHp = 65f * Mathf.Pow(1.18f, w);
            int c = Mathf.Max(1, chapter);
            // 4-segment commercial curve (320+ levels): Onboarding -> Mid-Game -> Veteran (150+) -> Mythic
            float mult = 1f + 0.13f * Mathf.Min(c - 1, 15);
            if (c > 16) mult += 0.022f * Mathf.Pow(Mathf.Min(c, 64) - 16, 1.48f);
            if (c > 64) mult += 0.055f * Mathf.Pow(Mathf.Min(c, 150) - 64, 1.62f);
            if (c > 150) mult += 0.110f * Mathf.Pow(Mathf.Min(c, 360) - 150, 1.70f);
            baseHp = Mathf.Min(2500000f, baseHp * mult);
            return isBoss ? baseHp * 4.0f : baseHp;
        }

        public void HandleEnemyReachedCrystal(EnemyEntity enemy)
        {
            if (crystalLives <= 0) return;
            int dmg = enemy.crystalDamage > 0 ? enemy.crystalDamage : enemy.isBoss ? 3 : 1;
            crystalLives = Mathf.Max(0, crystalLives - dmg);
            OnLivesChanged?.Invoke(crystalLives);
            if (crystalLives <= 0)
            {
                OnGameOver?.Invoke();
            }
        }

        public void HandleEnemyKilled(EnemyEntity enemy)
        {
            OnEnemyKilled?.Invoke(enemy);
        }
    }
}
