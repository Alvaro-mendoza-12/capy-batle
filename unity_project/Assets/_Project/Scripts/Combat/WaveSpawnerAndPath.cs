using System;
using System.Collections.Generic;
using UnityEngine;

namespace CapyMergeDefense.Combat
{
    public class EnemyEntity : MonoBehaviour
    {
        public float maxHp;
        public float currentHp;
        public float baseSpeed;
        public float slowFactor;
        public float slowTimer;
        public float stunTimer;
        public bool isBoss;
        public int crystalDamage;
        public float stunResistance;
        public int Lane { get; set; } = -1;
        internal BattleElement Element { get; set; }
        internal int LifeVersion { get; private set; }
        public int manaReward = 4;
        public bool DrivenByMatch { get; set; }
        public int goldReward = 10;

        private List<Vector3> _waypoints;
        private int _waypointIndex;

        public event Action<EnemyEntity> OnReachedCrystal;
        public event Action<EnemyEntity> OnDied;

        public void Initialize(List<Vector3> waypoints, float hp, float speed, bool boss)
        {
            LifeVersion++;
            _waypoints = waypoints;
            _waypointIndex = 0;
            maxHp = hp;
            currentHp = hp;
            baseSpeed = speed;
            slowFactor = 0f;
            slowTimer = 0f;
            stunTimer = 0f;
            isBoss = boss;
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

        public void ApplySlow(float factor, float duration)
        {
            slowFactor = Mathf.Max(slowFactor, factor);
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        public void ApplyStun(float duration)
        {
            stunTimer = Mathf.Max(stunTimer, duration * (1f - Mathf.Clamp01(stunResistance)));
        }

        public void TakeDamage(float amount)
        {
            if (!gameObject.activeSelf) return;
            currentHp -= amount;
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
        public int crystalLives = 10;
        public int currentWave = 1;
        public int chapter = 1;

        public event Action<int> OnLivesChanged;
        public event Action OnGameOver;
        public event Action<EnemyEntity> OnEnemyKilled;

        public float ComputeEnemyHp(int wave, bool isBoss)
        {
            int w = Mathf.Max(0, wave - 1);
            float baseHp = 55f * Mathf.Pow(1.16f, w);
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
