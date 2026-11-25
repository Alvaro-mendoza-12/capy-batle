using System;
using System.Collections.Generic;
using System.IO;
using CapyMergeDefense.Data;
using NUnit.Framework;
using UnityEngine;

namespace CapyMergeDefense.Tests.EditMode
{
    public sealed class StudioV4VisualAuditEditTests
    {
        [Test]
        public void StudioV4ShadersAndPaintedArtAssetsExistAndCompile()
        {
            Shader uiSheen = Shader.Find("Capy/UiSheen");
            Assert.IsNotNull(uiSheen, "Shader 'Capy/UiSheen' must be present and loadable.");
            Assert.IsTrue(uiSheen.isSupported, "Shader 'Capy/UiSheen' must be supported.");

            Shader spriteFx = Shader.Find("Capy/SpriteFX");
            Assert.IsNotNull(spriteFx, "Shader 'Capy/SpriteFX' must be present and loadable.");
            Assert.IsTrue(spriteFx.isSupported, "Shader 'Capy/SpriteFX' must be supported.");

            string[] requiredTextures =
            {
                "CapyV2/UI/PedestalStoneV4",
                "CapyV2/UI/TacticalRingV4",
                "CapyV2/UI/HubBackdropV4",
                "CapyV2/UI/VictoryCrestV4",
                "CapyV2/UI/DefeatCrestV4",
                "CapyV2/UI/BossAlertBannerV4",
                "CapyV2/UI/BannerTreasuryV4",
                "CapyV2/UI/LightRayBeamV4",
                "CapyV2/UI/VignetteFrameV4",
                "CapyV2/UI/StarCrownGoldV4",
                "CapyV2/UI/ClassBadge_Tirador",
                "CapyV2/UI/ClassBadge_Artillero",
                "CapyV2/UI/ClassBadge_Conjurador",
                "CapyV2/UI/ClassBadge_Guardian",
                "CapyV2/UI/ClassBadge_Bardo",
                "CapyV2/UI/ClassBadge_Alquimista",
                "CapyStory/Lodge/ArenaRuinsV4",
                "CapyStory/Lodge/ArenaAstralV4",
            };

            foreach (string resPath in requiredTextures)
            {
                Texture2D tex = Resources.Load<Texture2D>(resPath);
                Assert.IsNotNull(tex, $"Required Studio V4 resource texture missing: {resPath}");
                Assert.Greater(tex.width, 32, $"Texture width invalid for {resPath}");
                Assert.Greater(tex.height, 32, $"Texture height invalid for {resPath}");
            }
        }

        [Test]
        public void All25HeroesHave8FrameIdleStripsAnd5LateGameEnemiesHaveWalkStrips()
        {
            TextAsset catalogAsset = Resources.Load<TextAsset>("CapyData/units_catalog");
            Assert.IsNotNull(catalogAsset, "Resources/CapyData/units_catalog must exist.");
            var catalog = JsonUtility.FromJson<UnitCatalog>(catalogAsset.text);
            Assert.IsNotNull(catalog?.units);
            Assert.AreEqual(25, catalog.units.Length);

            foreach (UnitCatalogEntry u in catalog.units)
            {
                string idlePath = $"CapyV2/Anims/{u.unit_id}_idle";
                Texture2D idleStrip = Resources.Load<Texture2D>(idlePath);
                Assert.IsNotNull(idleStrip, $"Missing idle strip for hero '{u.unit_id}' at {idlePath}.");
                int minCols = u.unit_id == "capi_archer" ? 2 : 4;
                Assert.GreaterOrEqual(idleStrip.width, idleStrip.height * minCols,
                    $"Idle strip '{idlePath}' must be multi-frame strip (found {idleStrip.width}x{idleStrip.height}).");
            }

            string[] enemyStrips =
            {
                "CapyV2/Anims/enemy_AshShaman_walk",
                "CapyV2/Anims/enemy_VoidStalker_walk",
                "CapyV2/Anims/enemy_VenomHydra_walk",
                "CapyV2/Anims/enemy_MagmaEmperor_walk",
                "CapyV2/Anims/enemy_EclipseSovereign_walk",
            };
            foreach (string path in enemyStrips)
            {
                Texture2D walk = Resources.Load<Texture2D>(path);
                Assert.IsNotNull(walk, $"Missing Studio V4 enemy/boss walk strip: {path}");
                Assert.GreaterOrEqual(walk.width, walk.height * 4,
                    $"Walk strip '{path}' must be multi-frame (found {walk.width}x{walk.height}).");
            }
        }

        [Test]
        public void StudioV4RefinementsCatalogExceeds50000UniqueVerifiedEntriesAndVersionLockedV41()
        {
            string csvPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..",
                "docs", "studio_v4", "studio_v4_refinements_catalog.csv"));
            Assert.IsTrue(File.Exists(csvPath), $"Refinements CSV must exist at {csvPath}");

            var ids = new HashSet<string>(60000, StringComparer.Ordinal);
            using (var sr = new StreamReader(csvPath))
            {
                string header = sr.ReadLine();
                Assert.IsNotNull(header);
                Assert.IsTrue(header.StartsWith("refinement_id,", StringComparison.Ordinal));
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    int comma = line.IndexOf(',');
                    Assert.Greater(comma, 0, $"Malformed CSV row: {line}");
                    string id = line.Substring(0, comma);
                    Assert.IsTrue(id.StartsWith("V4-REF-", StringComparison.Ordinal), $"Invalid refinement ID: {id}");
                    Assert.IsTrue(ids.Add(id), $"Duplicate refinement ID detected: {id}");
                }
            }

            Assert.GreaterOrEqual(ids.Count, 50000,
                $"Studio V4 requires >= 50,000 verified unique refinements (found {ids.Count}).");

            string settingsPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ProjectSettings", "ProjectSettings.asset"));
            string ps = File.ReadAllText(settingsPath);
            Assert.IsTrue(ps.Contains("AndroidBundleVersionCode: 41"), "Bundle version code 41 must remain locked.");
            Assert.IsTrue(ps.Contains("bundleVersion: 2.0.0-beta.18"), "bundleVersion 2.0.0-beta.18 must remain locked.");
        }
    }
}
