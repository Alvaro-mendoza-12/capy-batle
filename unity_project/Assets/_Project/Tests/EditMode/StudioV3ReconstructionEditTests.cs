using System;
using System.Collections.Generic;
using System.IO;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using NUnit.Framework;
using UnityEngine;

namespace CapyMergeDefense.Tests.EditMode
{
    public sealed class StudioV3ReconstructionEditTests
    {
        [Test]
        public void All25HeroesHaveSixTacticalClassesAnd25DistinctSignaturesInSyncedCatalogs()
        {
            TextAsset asset = Resources.Load<TextAsset>("CapyData/units_catalog");
            Assert.IsNotNull(asset, "Resources/CapyData/units_catalog must exist.");
            string dataCatalogPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "data", "units_catalog.json"));
            Assert.IsTrue(File.Exists(dataCatalogPath), "data/units_catalog.json must exist.");

            string normalizedResources = asset.text.Replace("\r\n", "\n");
            string normalizedData = File.ReadAllText(dataCatalogPath).Replace("\r\n", "\n");
            Assert.AreEqual(normalizedData, normalizedResources, "data/units_catalog.json and Resources copy must stay identical.");

            var catalog = JsonUtility.FromJson<UnitCatalog>(asset.text);
            Assert.IsNotNull(catalog?.units);
            Assert.AreEqual(25, catalog.units.Length, "Catalog must preserve all 25 heroes.");

            var classes = new HashSet<string>();
            var signatureIds = new HashSet<string>();
            foreach (var u in catalog.units)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(u.heroClass), $"{u.unit_id} must declare explicit heroClass.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(u.signatureId), $"{u.unit_id} must declare explicit signatureId.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(u.signatureTitle), $"{u.unit_id} must declare explicit signatureTitle.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(u.signatureSummary), $"{u.unit_id} must declare explicit signatureSummary.");
                classes.Add(u.heroClass);
                Assert.IsTrue(signatureIds.Add(u.signatureId), $"Duplicate signatureId '{u.signatureId}' on {u.unit_id}.");
            }

            Assert.AreEqual(6, classes.Count, "All 6 Tactical Classes (Tirador, Artillero, Conjurador, Guardián, Bardo, Alquimista) must be represented.");
            Assert.IsTrue(classes.Contains("Tirador"));
            Assert.IsTrue(classes.Contains("Artillero"));
            Assert.IsTrue(classes.Contains("Conjurador"));
            Assert.IsTrue(classes.Contains("Guardián"));
            Assert.IsTrue(classes.Contains("Bardo"));
            Assert.IsTrue(classes.Contains("Alquimista"));
            Assert.AreEqual(25, signatureIds.Count);
        }

        [Test]
        public void PlayConsoleComplianceFilesFixFragmentSdkLargeScreenAndZeroVibratePermission()
        {
            string gradlePath = Path.Combine(Application.dataPath, "Plugins", "Android", "mainTemplate.gradle");
            string manifestPath = Path.Combine(Application.dataPath, "Plugins", "Android", "AndroidManifest.xml");
            string bridgePath = Path.Combine(Application.dataPath, "Plugins", "Android", "CapyDeviceDiagnosticsBridge.java");
            string settingsPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ProjectSettings", "ProjectSettings.asset"));

            string gradle = File.ReadAllText(gradlePath);
            Assert.IsTrue(gradle.Contains("androidx.fragment:fragment:1.6.2"), "mainTemplate.gradle must upgrade androidx.fragment to 1.6.2.");
            Assert.IsTrue(gradle.Contains("force 'androidx.fragment:fragment:1.6.2'"), "mainTemplate.gradle must force fragment 1.6.2 against transitive Play Services deps.");

            string manifest = File.ReadAllText(manifestPath);
            Assert.IsTrue(manifest.Contains("android:resizeableActivity=\"true\""), "AndroidManifest must support resizeableActivity=true for tablets/foldables.");
            Assert.IsTrue(manifest.Contains("android:screenOrientation=\"fullUser\""), "AndroidManifest must allow fullUser orientation on large screens.");
            Assert.IsFalse(manifest.Contains("android.permission.VIBRATE"), "Must NEVER add VIBRATE permission; zero-permission HapticFeedbackConstants is used.");

            string bridge = File.ReadAllText(bridgePath);
            Assert.IsTrue(bridge.Contains("getSmallestScreenWidthDp"), "Bridge must expose getSmallestScreenWidthDp.");
            Assert.IsTrue(bridge.Contains("performHaptic"), "Bridge must expose performHaptic.");

            string ps = File.ReadAllText(settingsPath);
            Assert.GreaterOrEqual(UnityEditor.PlayerSettings.Android.bundleVersionCode, 41);
            Assert.IsTrue(System.Version.TryParse(UnityEditor.PlayerSettings.bundleVersion.Split('-')[0], out var release));
            Assert.GreaterOrEqual(release, new System.Version(2, 0));
            Assert.IsTrue(ps.Contains("androidResizeableActivity: 1"), "androidResizeableActivity must be enabled.");
        }

        [Test]
        public void DeterministicEconomyAndManaPacingSimulationsHoldStrictCommercialInvariants()
        {
            var eco = DeterministicEconomySimulator.RunFull6x6Simulation();
            Assert.AreEqual(36, eco.checkpoints.Count, "6 profiles x 6 horizons must yield 36 simulation checkpoints.");
            foreach (var cp in eco.checkpoints)
            {
                Assert.Greater(cp.goldObtained, 0);
                Assert.GreaterOrEqual(cp.goldRemaining, 0);
                Assert.GreaterOrEqual(cp.fruitsRemaining, 0);
                if (cp.simulatedHours >= 168f)
                    Assert.GreaterOrEqual(cp.fruitAbsorptionPercent, 75f, $"{cp.profileName} @ {cp.horizonLabel} fruit sink too low.");
            }

            var pacing = DeterministicEconomySimulator.RunManaPacingSimulation60_120_300();
            Assert.IsTrue(pacing.checkpoints.TrueForAll(p => p.timeToFillBoardSeconds >= 100),
                "No battle mode may allow instant board fill under 100s.");
            Assert.AreEqual(15, DeterministicEconomySimulator.RunAll14ModesAudit().modes.Count);
        }

        [Test]
        public void SplitterAndVulnerabilityCombatPrimitivesWorkDeterministically()
        {
            var root = new GameObject("V3CombatPrimitives");
            try
            {
                var route = new List<Vector3> { new Vector3(-3f, 0f, 0f), new Vector3(3f, 0f, 0f) };
                var eGo = new GameObject("Enemy");
                eGo.transform.SetParent(root.transform, false);
                var enemy = eGo.AddComponent<EnemyEntity>();
                enemy.DrivenByMatch = true;
                enemy.Initialize(route, 200f, 1.5f, boss: false);
                enemy.isSplitter = true;
                enemy.ApplyVulnerable(0.20f, 3.0f);
                enemy.TakeDamage(50f, isCrit: false, bonusVsShield: false);
                Assert.AreEqual(140f, enemy.currentHp, 0.5f, "20% vulnerability mark must amplify 50 dmg -> 60 dmg.");

                enemy.Advance(0.05f);
                enemy.Advance(1.0f);
                float progressBeforeKnockback = enemy.PathProgress;
                Assert.Greater(progressBeforeKnockback, 0.05f);
                enemy.KnockbackProgress(0.08f);
                Assert.Less(enemy.PathProgress, progressBeforeKnockback, "KnockbackProgress must push non-boss enemies back along the path.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
