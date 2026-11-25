using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Core;
using CapyMergeDefense.Data;
using CapyMergeDefense.Economy;
using CapyMergeDefense.Grid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CapyMergeDefense.Tests.PlayMode
{
    public sealed class StudioV3GameplayAndVisualPlaytest
    {
        private GameObject _root;
        private PortraitMatch _game;
        private MergeGridManager _grid;
        private SaveAndBackendSyncService _save;
        private EconomyAndOfflineManager _economy;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            _root = new GameObject("StudioV3_Playtest");
            _root.SetActive(false);
            _save = _root.AddComponent<SaveAndBackendSyncService>();
            _save.StorageKey = "CAPY_V3_QA_" + Guid.NewGuid().ToString("N");
            _game = _root.AddComponent<PortraitMatch>();
            _grid = _root.GetComponent<MergeGridManager>();
            _economy = _root.GetComponent<EconomyAndOfflineManager>();
            _root.SetActive(true);
            for (int i = 0; i < 45; i++) _game.AdvanceIntro(0.1f);
            Press("Continuar como invitado");
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (_root != null) Object.DestroyImmediate(_root);
            if (_save != null)
            {
                PlayerPrefs.DeleteKey(_save.StorageKey);
                PlayerPrefs.DeleteKey(_save.StorageKey + "_backup");
            }
            PlayerPrefs.DeleteKey("CAPY_HAPTICS_OFF");
        }

        [Test]
        public void TerrainRunesInteractiveNodeOverdriveAndSpeedTimeScaleSafetyWorkEndToEnd()
        {
            // Match opens with 0 auto-placed capybaras and 3 distinct tactical Rune Tiles on the 12-slot grid!
            Press("Batallas");
            Press("Empezar defensa");
            Assert.AreEqual(0, _grid.OccupiedCount, "Match must start with 0 pre-placed capybaras.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            int runeCount = 0;
            for (int i = 0; i < MergeGridManager.TotalSlots; i++)
                if (_game.SlotRuneAt(i) != PortraitMatch.TerrainRuneKind.None) runeCount++;
            Assert.AreEqual(3, runeCount, "Arena must spawn 3 Biome Tactical Rune Tiles.");

            // Speed Toggle cycles x1 -> x1.5 -> x2 and strictly resets to 1f on Pause & EndMatch!
            Press("Velocidad combate");
            Assert.AreEqual(1.5f, Time.timeScale, 0.01f);
            Press("Velocidad combate");
            Assert.AreEqual(2.0f, Time.timeScale, 0.01f);

            Press("Pausa");
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Pause must immediately reset Time.timeScale to 1f.");
            Press("Continuar");
            Assert.AreEqual(2.0f, Time.timeScale, 0.01f, "Resume restores selected battle speed.");

            // Summon 2 units, advance match until Biome Environmental Node finishes initial charge, and trigger it!
            Press("Invocar");
            Press("Invocar");
            for (int s = 0; s < 100; s++) _game.AdvanceMatch(0.05f);
            float manaBeforeGeyser = _economy.currentMana;
            Assert.IsTrue(_game.TriggerBiomeInteractiveNode(), "Géiser Termal node must activate once charged.");
            Assert.GreaterOrEqual(_economy.currentMana, manaBeforeGeyser + 6f, "Géiser Termal must grant +6 Mana.");

            // Charge Sobrecarga del Líder up to 100% and fire Ultimate
            _game.AddOverdriveCharge(100f);
            Assert.IsTrue(_game.TriggerHeroOverdrive(), "Sobrecarga del Líder must trigger at 100%.");
            Assert.AreEqual(0f, _game.HeroOverdriveCharge, 0.1f);

            // Returning to lobby/results MUST reset Time.timeScale strictly to 1f
            Press("Pausa");
            Press("Volver al refugio");
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Ending match must strictly reset Time.timeScale to 1f.");
            Press("Cerrar resultado");
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }

        [Test]
        public void MultiResolutionAuditCoversSevenMobileTabletAndFoldableViewports()
        {
            (int w, int h, string label)[] matrix =
            {
                (1080, 1920, "FHD_Portrait"),
                (1080, 2400, "Tall_20_9"),
                (720, 1600, "Budget_Android"),
                (1440, 3120, "Flagship_QHD"),
                (1536, 2048, "Tablet_3_4"),
                (1812, 2176, "Foldable_Inner"),
                (1920, 1080, "Tablet_Landscape")
            };

            Press("Batallas");
            Press("Empezar defensa");
            Press("Invocar");

            try
            {
                foreach (var res in matrix)
                {
                    Rect safe = new Rect(0, 48, res.w, res.h - 96);
                    _game.ApplyResponsiveLayoutForTest(new Vector2Int(res.w, res.h), safe);
                    Canvas.ForceUpdateCanvases();

                    RectTransform stage = _root.GetComponentsInChildren<RectTransform>(true)
                        .First(r => r.name == "Aguas de Junco");
                    Rect safeStageBounds = _game.CurrentPortraitSafeBounds();
                    Assert.Greater(safeStageBounds.width, 900f, $"{res.label} scaled canvas width invalid.");

                    var buttons = _root.GetComponentsInChildren<Button>(false)
                        .Where(b => b.gameObject.activeInHierarchy && b.name != "Zona de la puerta" && !b.name.StartsWith("Casilla "))
                        .ToList();

                    Assert.IsTrue(buttons.Any(b => b.name == "Pausa"), $"Missing Pause button on {res.label}");
                    Assert.IsTrue(buttons.Any(b => b.name == "Velocidad combate"), $"Missing Speed Toggle on {res.label}");
                    Assert.IsTrue(buttons.Any(b => b.name == "Invocar"), $"Missing Invocar button on {res.label}");

                    foreach (var btn in buttons)
                    {
                        Rect r = StageRect(stage, (RectTransform)btn.transform);
                        Assert.GreaterOrEqual(r.xMin, -555f, $"{res.label}: {btn.name} clips left ({r.xMin})");
                        Assert.LessOrEqual(r.xMax, 555f, $"{res.label}: {btn.name} clips right ({r.xMax})");
                    }
                }
            }
            finally
            {
                _game.ResetResponsiveLayoutForTest();
                Press("Pausa");
                Press("Volver al refugio");
                Press("Cerrar resultado");
            }
        }

        [UnityTest]
        public IEnumerator SplitterEnemyChildrenAndStudioV3GpuCapturesRunCleanly()
        {
            string capDir = Environment.GetEnvironmentVariable("CAPY_STUDIO_V3_CAPTURE_DIR");
            bool capture = !string.IsNullOrWhiteSpace(capDir);
            Camera cam = null;
            RenderTexture rt = null;
            GameObject camObj = null;

            if (capture)
            {
                Directory.CreateDirectory(capDir);
                camObj = new GameObject("StudioV3_Cam", typeof(Camera));
                cam = camObj.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color32(23, 20, 42, 255);
                cam.orthographic = true;
                cam.orthographicSize = 9.6f;
                cam.transform.position = new Vector3(0, 0, -10f);
                rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
                rt.Create();
                cam.targetTexture = rt;
                Canvas canvas = _root.GetComponentInChildren<Canvas>(true);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5f;
            }

            try
            {
                // Pre-populate rich account for crisp gallery/hero/shop inspection
                var prof = _save.LoadLocal();
                prof.chapter = 6;
                prof.gold = 2400;
                prof.gems = 650;
                prof.journey.food = 18;
                prof.evolutionEssence = 6;
                PlayerProgression.AddFragments(prof, "capi_archer", 20);
                PlayerProgression.AddFragments(prof, "buho_nival", 15);
                if (!prof.journey.adopted.Contains("buho_nival")) prof.journey.adopted.Add("buho_nival");
                if (!prof.journey.adopted.Contains("capi_pyro")) prof.journey.adopted.Add("capi_pyro");
                _save.SaveLocal(prof);
                _game.SendMessage("LoadProfile");
                yield return null;

                // Capture 1: Living Lobby
                if (capture) Snap(cam, rt, capDir, "01_lobby_studio_v3.png");

                // Capture 2: Categorized Modes
                Press("Batallas");
                yield return null;
                if (capture) Snap(cam, rt, capDir, "02_modes_categorized_v3.png");

                // Capture 3: Hero Upgrade Inspector showing Tactical Class & Unique Signature
                Press("Equipo");
                _game.OpenHeroUpgradePreviewModal("buho_nival");
                for (int f = 0; f < 10; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "03_hero_inspector_classes_signatures_v3.png");
                Press("Cerrar inspector de mejora");

                // Switch back to Inicio -> Batallas -> Stage 1-03 (Splitter + Rune Tiles + Géiser!)
                Press("Batallas");
                Press("Empezar defensa");
                for (int f = 0; f < 6; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "04_battle_prep_rune_tiles_v3.png");

                // Verify Splitter in active Stage 1-03+ match
                Press("Pausa");
                Press("Volver al refugio");
                Press("Cerrar resultado");

                var profSplitter = _save.LoadLocal();
                profSplitter.chapter = 4;
                _save.SaveLocal(profSplitter);
                _game.SendMessage("LoadProfile");

                Press("Batallas");
                Press("Empezar defensa");
                Press("Invocar");
                Press("Invocar");
                // Fast-forward waves to Wave 3 where Splitter spawns, verify splitting into MiniSplit!
                _game.CallNextWaveEarly();
                bool observedSplit = false;
                for (int step = 0; step < 360 && _game.IsPlaying; step++)
                {
                    _game.AdvanceMatch(0.05f);
                    if (_economy.currentMana >= _economy.GetNextSummonManaCost() && _grid.FindFirstEmptySlot() >= 0 && step % 20 == 0)
                        Press("Invocar");
                    if (step == 110)
                    {
                        _game.AddOverdriveCharge(100f);
                        _game.TriggerHeroOverdrive();
                        _game.AdvanceMatch(0.05f);
                        _game.TriggerBiomeInteractiveNode();
                    }
                    // Force a Splitter enemy spawn test check on wave progression or inspect enemies
                    var splitter = _root.GetComponentsInChildren<EnemyEntity>(false).FirstOrDefault(e => e.isSplitter && !e.isMiniSplit);
                    if (splitter != null)
                    {
                        splitter.TakeDamage(splitter.maxHp * 10f, isCrit: true, bonusVsShield: true);
                        _game.AdvanceMatch(0.05f);
                        int minis = _root.GetComponentsInChildren<EnemyEntity>(false).Count(e => e.isMiniSplit);
                        if (minis >= 2) observedSplit = true;
                        break;
                    }
                }
                if (!observedSplit)
                {
                    // Jump directly to wave 3 in active match and test Splitter splitting cleanly
                    _game.JumpToWaveForTest(3);
                    _game.CallNextWaveEarly();
                    for (int s = 0; s < 180; s++)
                    {
                        _game.AdvanceMatch(0.05f);
                        var sp = _root.GetComponentsInChildren<EnemyEntity>(false).FirstOrDefault(e => e.isSplitter && !e.isMiniSplit);
                        if (sp != null)
                        {
                            sp.TakeDamage(sp.maxHp * 10f, isCrit: true, bonusVsShield: true);
                            _game.AdvanceMatch(0.05f);
                            observedSplit = _root.GetComponentsInChildren<EnemyEntity>(false).Count(e => e.isMiniSplit) >= 2;
                            if (observedSplit) break;
                        }
                    }
                }
                Assert.IsTrue(observedSplit, "Splitter enemy MUST spawn 2 MiniSplit children upon death.");

                Press("Velocidad combate"); // Show x1.5 in HUD
                yield return null;
                if (capture) Snap(cam, rt, capDir, "05_battle_active_overdrive_hazards_splitter_v3.png");

                // Capture 6: Tactical Pause Intel + Haptics
                Press("Pausa");
                for (int f = 0; f < 10; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "06_pause_tactical_intel_v3.png");

                // Capture 7: Results MVP Hero Screen
                Press("Volver al refugio");
                for (int f = 0; f < 10; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "07_results_mvp_hero_v3.png");
                Press("Cerrar resultado");

                // Capture 8: Boutique Purchase Celebration + Shop
                _game.OpenBoutique();
                _game.OpenBoutiquePreview("skin_samurai");
                Press("Acción cosmético previa");
                Press("Confirmar acción del refugio");
                for (int f = 0; f < 16; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "08_shop_and_celebration_v3.png");
                _game.ClosePurchaseCelebration();
            }
            finally
            {
                if (cam != null) cam.targetTexture = null;
                if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
                if (camObj != null) Object.DestroyImmediate(camObj);
            }
        }

        private void Press(string buttonName)
        {
            var btn = _root.GetComponentsInChildren<Button>(true).Single(b => b.name == buttonName);
            Assert.IsTrue(btn.gameObject.activeInHierarchy, $"Expected button '{buttonName}' active.");
            btn.onClick.Invoke();
        }

        private static Rect StageRect(RectTransform stage, RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                Vector3 local = stage.InverseTransformPoint(corners[i]);
                if (local.x < minX) minX = local.x;
                if (local.y < minY) minY = local.y;
                if (local.x > maxX) maxX = local.x;
                if (local.y > maxY) maxY = local.y;
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static void Snap(Camera cam, RenderTexture rt, string dir, string filename)
        {
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(dir, filename), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
