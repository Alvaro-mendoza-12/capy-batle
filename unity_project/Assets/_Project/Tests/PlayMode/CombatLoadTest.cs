using System.Collections.Generic;
using System.Diagnostics;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Grid;
using NUnit.Framework;
using UnityEngine;

namespace CapyMergeDefense.Tests.PlayMode
{
    public sealed class CombatLoadTest
    {
        [Test]
        public void TwelveUnitsProcessThreeHundredEnemiesForTenSimulatedMinutes()
        {
            const int capacity = 300;
            var root = new GameObject("Densidad de campaña");
            var watch = Stopwatch.StartNew();
            try
            {
                var path = new List<Vector3> { Vector3.left * 3, Vector3.right * 3 };
                var enemies = new List<EnemyEntity>(capacity);
                var units = new List<UnitCombatController>(12);
                string[] roles = { "capi_archer", "capi_pyro", "capi_frost", "capi_lightning", "capi_seismic_golem", "capi_solar_valkyrie" };
                int resolved = 0;
                for (int i = 0; i < capacity; i++)
                {
                    var model = new GameObject("Enemigo " + i);
                    model.transform.SetParent(root.transform);
                    var enemy = model.AddComponent<EnemyEntity>();
                    enemy.DrivenByMatch = true;
                    enemy.OnDied += _ => resolved++;
                    enemy.OnReachedCrystal += _ => resolved++;
                    enemy.Initialize(path, 100f + i, 1f + (i % 5) * 0.18f, i % 30 == 0);
                    enemies.Add(enemy);
                }
                for (int i = 0; i < 12; i++)
                {
                    var model = new GameObject("Unidad " + i);
                    model.transform.SetParent(root.transform);
                    model.transform.localPosition = new Vector3(i / 3 - 1.5f, i % 3 - 1f);
                    var unit = model.AddComponent<UnitCombatController>();
                    unit.Configure(new GridUnitInstance { unitId = roles[i % roles.Length], rank = 3 }, null);
                    units.Add(unit);
                }
                for (int step = 0; step < 6000; step++)
                {
                    foreach (EnemyEntity enemy in enemies)
                    {
                        if (!enemy.gameObject.activeSelf)
                            enemy.Initialize(path, enemy.maxHp, enemy.baseSpeed, enemy.isBoss);
                        enemy.Advance(0.1f);
                    }
                    foreach (UnitCombatController unit in units)
                        unit.TickCombat(0.1f, enemies, null);
                }
                Assert.Greater(resolved, capacity);
                Assert.AreEqual(capacity, root.GetComponentsInChildren<EnemyEntity>(true).Length);
                UnityEngine.Debug.Log($"[CapyQA] 600 simulated seconds, {capacity} pooled enemies, 12 units, {resolved} resolutions in {watch.ElapsedMilliseconds} ms.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
