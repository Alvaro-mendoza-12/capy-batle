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
        private float _bossRecovery;
        public float burnDps;
        public float burnTimer;
        public float brittleTimer;
        public float brittleBonus;
        public float armorShredTimer;
        public float armorShredBonus;
        public float damageReduction;
        public float critVulnerabilityMultiplier = 1f;
        public bool isBoss;
        public int bossArchetype; // 0 = Reina del Fango, 1 = Coloso Obsidiana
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
        public bool IsTargetable => gameObject.activeSelf && (!DrivenByMatch || SpawnAge >= PortalGraceSeconds || PathProgress >= PortalGraceProgress);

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

        internal bool HoldPosition;
        internal float RallySeconds;
        internal bool CancelJump;

        // Both tower lanes have the same two endpoints in Y.
        internal void CrossToTower(List<Vector3> route, int lane)
        {
            float progress = PathProgress;
            _waypoints = route;
            Lane = lane;
            _waypointIndex = 1;
            transform.position = Vector3.Lerp(route[0], route[1], progress);
        }

        private List<Vector3> _waypoints;
        private int _waypointIndex;

        public event Action<EnemyEntity> OnReachedCrystal;
        public event Action<EnemyEntity> OnDied;
        public event Action<EnemyEntity> OnShieldBroken;

        public void Initialize(List<Vector3> waypoints, float hp, float speed, bool boss)
        {
            LifeVersion++;
            HoldPosition = CancelJump = false;
            RallySeconds = 0;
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
            _bossRecovery = 0;
            burnDps = 0f;
            burnTimer = 0f;
            brittleTimer = 0f;
            brittleBonus = 0f;
            armorShredTimer = 0f;
            armorShredBonus = 0f;
            damageReduction = 0f;
            critVulnerabilityMultiplier = 1f;
            isBoss = boss;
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
            slowFactor = Mathf.Max(slowFactor, isBoss ? Mathf.Min(.38f, factor) : factor);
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

        // Repeated hero hits cannot immobilize a boss indefinitely.
        // Player pulses and shield breaks still interrupt during recovery.
        internal void ApplyHeroStun(float duration)
        {
            if (isBoss && (stunTimer > 0 || _bossRecovery > 0)) return;
            ApplyStun(duration);
            if (isBoss && stunTimer > 0) _bossRecovery = .7f;
        }

        public void ApplyStun(float duration)
        {
            stunTimer = Mathf.Max(stunTimer, duration * (1f - Mathf.Clamp01(stunResistance)));
            if (HoldPosition && stunTimer > 0) CancelJump = true;
        }

        public void TakeDamage(float amount) => TakeDamage(amount, isCrit: false, bonusVsShield: false);

        public void TakeDamage(float amount, bool isCrit, bool bonusVsShield)
        {
            if (!gameObject.activeSelf || amount <= 0f) return;
            float dmg = amount;
            if (isCrit && critVulnerabilityMultiplier > 1f) dmg *= critVulnerabilityMultiplier;
            float amp = 1f + (brittleTimer > 0f ? brittleBonus : 0f) + (armorShredTimer > 0f ? armorShredBonus : 0f);
            dmg *= amp;
            if (damageReduction > 0f && armorShredTimer <= 0f)
                dmg *= (1f - Mathf.Clamp(damageReduction, 0f, 0.5f));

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
            RallySeconds = Mathf.Max(0, RallySeconds - delta);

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

            _bossRecovery = Mathf.Max(0f, _bossRecovery - delta);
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

            if (HoldPosition) return;
            float moveSpeed = baseSpeed * (RallySeconds > 0 ? 1.25f : 1f) * Mathf.Max(0.1f, 1f - activeSlow);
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
        public int crystalLives = 10;
        public int currentWave = 1;
        public int chapter = 1;

        public event Action<int> OnLivesChanged;
        public event Action OnGameOver;
        public event Action<EnemyEntity> OnEnemyKilled;

        // First-wave HP before weather, biome, lane and enemy modifiers.
        // Linear interpolation keeps the late game within reach of level-capped teams.
        private static readonly (int stage, float hp)[] HpCurve =
        {
            (1, 65f), (4, 90f), (8, 116f), (16, 164f), (24, 218f), (40, 320f),
            (64, 460f), (100, 680f), (150, 940f), (240, 1360f), (320, 1640f), (360, 1750f)
        };

        internal static float OpeningHp(int stage)
        {
            for (int i = 1; i < HpCurve.Length; i++)
            {
                var end = HpCurve[i];
                if (stage > end.stage) continue;
                var start = HpCurve[i - 1];
                return Mathf.Lerp(start.hp, end.hp, (stage - start.stage) / (float)(end.stage - start.stage));
            }
            return HpCurve[HpCurve.Length - 1].hp;
        }

        public float ComputeEnemyHp(int wave, bool isBoss)
        {
            int w = Mathf.Max(0, wave - 1);
            // Non-campaign modes use chapter 1 and retain their own survival curve.
            float growth = chapter <= 1 ? Mathf.Pow(1.18f, w)
                : Mathf.Pow(1.18f, Mathf.Min(w, 3)) * Mathf.Pow(1.085f, Mathf.Max(0, w - 3));
            float hp = Mathf.Min(2500000f, OpeningHp(chapter) * growth);
            return isBoss ? hp * 4f : hp;
        }

        public void HandleEnemyReachedCrystal(EnemyEntity enemy) =>
            HandleEnemyReachedCrystal(enemy, enemy.crystalDamage > 0 ? enemy.crystalDamage : enemy.isBoss ? 3 : 1);

        internal void HandleEnemyReachedCrystal(EnemyEntity enemy, int dmg)
        {
            if (crystalLives <= 0) return;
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
