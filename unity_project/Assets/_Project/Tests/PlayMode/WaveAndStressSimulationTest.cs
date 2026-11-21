using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CapyMergeDefense.Combat;

namespace CapyMergeDefense.Tests.PlayMode
{
    public class WaveAndStressSimulationTest
    {
        [UnityTest]
        public IEnumerator HighEnemyCountCompletesPathAndReportsEachArrival()
        {
            var go = new GameObject("StressSpawner");
            var spawner = go.AddComponent<WaveSpawnerAndPath>();
            spawner.waypoints = new List<Vector3> { Vector3.zero, Vector3.down * 0.25f };

            var enemies = new List<EnemyEntity>(250);
            int arrivals = 0;
            for (int i = 0; i < 250; i++)
            {
                var eGo = new GameObject($"Enemy_{i}");
                eGo.transform.SetParent(go.transform);
                var e = eGo.AddComponent<EnemyEntity>();
                e.Initialize(spawner.waypoints, 100f, 2.0f, false);
                e.OnReachedCrystal += _ => arrivals++;
                enemies.Add(e);
            }

            try
            {
                float deadline = Time.realtimeSinceStartup + 3f;
                while (arrivals < enemies.Count && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.AreEqual(250, arrivals);
                Assert.IsTrue(enemies.TrueForAll(enemy => !enemy.gameObject.activeSelf));
            }
            finally
            {
                Object.Destroy(go);
            }
        }
    }
}
