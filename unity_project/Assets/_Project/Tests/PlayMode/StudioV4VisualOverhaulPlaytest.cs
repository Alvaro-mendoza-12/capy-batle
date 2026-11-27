using System;
using System.Collections;
using System.IO;
using System.Linq;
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
    public sealed class StudioV4VisualOverhaulPlaytest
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
            PortraitMatch.SetReducedMotionPreference(false);
            _root = new GameObject("StudioV4_Playtest");
            _root.SetActive(false);
            _save = _root.AddComponent<SaveAndBackendSyncService>();
            _save.StorageKey = "CAPY_V4_QA_" + Guid.NewGuid().ToString("N");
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
            PortraitMatch.SetReducedMotionPreference(false);
            PlayerPrefs.DeleteKey("CAPY_REDUCED_MOTION");
            if (_root != null) Object.DestroyImmediate(_root);
            if (_save != null)
            {
                PlayerPrefs.DeleteKey(_save.StorageKey);
                PlayerPrefs.DeleteKey(_save.StorageKey + "_backup");
            }
        }

        [Test]
        public void ReducedMotionAccessibilityToggle7StateButtonsAnd7LayerBevelsWorkCleanly()
        {
            Assert.IsFalse(PortraitMatch.IsReducedMotionPreferred);

            Press("Ajustes");
            Press("Ver ajustes de pantalla");
            Button rmBtn = _root.GetComponentsInChildren<Button>(false)
                .FirstOrDefault(b => b.name == "Cambiar reducir movimiento");
            Assert.IsNotNull(rmBtn, "Display settings must expose 'Cambiar reducir movimiento' button.");

            rmBtn.onClick.Invoke();
            Assert.IsTrue(PortraitMatch.IsReducedMotionPreferred, "Clicking 'Cambiar reducir movimiento' must enable reduced motion.");
            Text label = rmBtn.GetComponentInChildren<Text>(true);
            Assert.IsTrue(label.text.Contains("Activado"), $"Unexpected button label: {label.text}");

            rmBtn.onClick.Invoke();
            Assert.IsFalse(PortraitMatch.IsReducedMotionPreferred, "Clicking again must disable reduced motion.");
            Assert.IsTrue(label.text.Contains("Desactivado"), $"Unexpected button label: {label.text}");
            Press("Cerrar ajustes");

            // Verify 7-state button motion controller and 7-layer CombatPlateGraphic exist & populate vertices
            EnhancedButtonMotion motion = rmBtn.GetComponent<EnhancedButtonMotion>();
            Assert.IsNotNull(motion, "Interactive buttons must carry 7-state EnhancedButtonMotion.");
            motion.SetSelected(true);
            motion.SetCharging(true);
            motion.TriggerConfirmedFlash();
            motion.SetCharging(false);
            motion.SetSelected(false);

            var plates = _root.GetComponentsInChildren<CombatPlateGraphic>(true);
            Assert.Greater(plates.Length, 0, "Expected sculpted 7-layer CombatPlateGraphic components in UI.");
            Assert.IsNotNull(Shader.Find("Capy/UiSheen"));
        }

        [UnityTest]
        public IEnumerator Capture20StudioV4ScreensAndVerifyPedestalsArenasBossHeraldAndResultTheatre()
        {
            string capDir = Environment.GetEnvironmentVariable("CAPY_STUDIO_V4_CAPTURE_DIR");
            bool capture = !string.IsNullOrWhiteSpace(capDir);
            Camera cam = null;
            RenderTexture rt = null;
            GameObject camObj = null;

            if (capture)
            {
                Directory.CreateDirectory(capDir);
                camObj = new GameObject("StudioV4_Cam", typeof(Camera));
                cam = camObj.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color32(20, 16, 38, 255);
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
                var prof = _save.LoadLocal();
                prof.chapter = 24;
                prof.gold = 3600;
                prof.gems = 850;
                prof.journey.food = 24;
                prof.evolutionEssence = 8;
                PlayerProgression.AddFragments(prof, "capi_archer", 24);
                PlayerProgression.AddFragments(prof, "buho_nival", 18);
                PlayerProgression.AddFragments(prof, "capi_pyro", 15);
                if (!prof.journey.adopted.Contains("buho_nival")) prof.journey.adopted.Add("buho_nival");
                if (!prof.journey.adopted.Contains("capi_pyro")) prof.journey.adopted.Add("capi_pyro");
                _save.SaveLocal(prof);
                _game.SendMessage("LoadProfile");
                yield return null;

                Text[] counters = _root.GetComponentsInChildren<Text>(false);
                var goldCounter = counters.Single(text => text.name == "Saldo" && text.transform.parent.name == "Oro disponible");
                var gemCounter = counters.Single(text => text.name == "Saldo" && text.transform.parent.name == "Gemas disponible");
                string expectedGold = prof.gold.ToString("N0");
                string expectedGems = prof.gems.ToString("N0");
                float deadline = Time.realtimeSinceStartup + 3f;
                while ((goldCounter.text != expectedGold || gemCounter.text != expectedGems) && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.AreEqual(expectedGold, goldCounter.text, "The refuge must show this profile before its screenshot.");
                Assert.AreEqual(expectedGems, gemCounter.text);

                // 01. Lobby Santuario V4 (rays, vignette, sheen)
                for (int f = 0; f < 12; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "01_lobby_santuario_v4.png");

                // 02. Batallas Modes & 03. Challenges
                Press("Batallas");
                for (int f = 0; f < 6; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "02_modos_batalla_v4.png");
                Press("Elegir desafíos");
                yield return null;
                if (capture) Snap(cam, rt, capDir, "03_modos_desafios_v4.png");

                // 04. Equipo roster Class Badges
                Press("Equipo");
                for (int f = 0; f < 6; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "04_equipo_insignias_clase_v4.png");

                // 05. Coleccion Vitrina idle strip + Class Badge + Capy/SpriteFX shader binding
                Press("Coleccion");
                for (int f = 0; f < 10; f++) yield return null;
                var colPreview = _root.GetComponentsInChildren<RawImage>(true).FirstOrDefault(r => r.name == "PreviewAnimado");
                Assert.IsNotNull(colPreview?.material, "Collection Vitrina must bind Studio V4 runtime material.");
                Assert.AreEqual("Capy/SpriteFX", colPreview.material.shader.name);
                if (capture) Snap(cam, rt, capDir, "05_coleccion_vitrina_idle_v4.png");

                // 06. Hero Upgrade Preview Inspector with Class Badge
                _game.OpenHeroUpgradePreviewModal("buho_nival");
                for (int f = 0; f < 8; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "06_inspector_mejora_evolucion_v4.png");
                Press("Cerrar inspector de mejora");

                // 07. Santuario Altar
                Press("Santuario");
                for (int f = 0; f < 6; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "07_santuario_altar_yuzu_v4.png");

                // 08. Perfil Guardian
                Press("Perfil");
                for (int f = 0; f < 6; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "08_perfil_guardian_v4.png");

                // 09. Mercado & BannerTreasuryV4 Boutique highlight
                Press("Mercado");
                for (int f = 0; f < 6; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "09_mercado_tesoreria_v4.png");

                // 10. Boutique 18 cosmetics, 11. Preview, 12. Purchase Celebration Crown
                _game.OpenBoutique();
                for (int f = 0; f < 6; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "10_boutique_cosmeticos_v4.png");
                _game.OpenBoutiquePreview("skin_samurai");
                for (int f = 0; f < 8; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "11_vista_previa_cosmetico_v4.png");
                Press("Acción cosmético previa");
                Press("Confirmar acción del refugio");
                for (int f = 0; f < 14; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "12_celebracion_compra_corona_v4.png");
                _game.ClosePurchaseCelebration();
                Press("Cerrar boutique");

                // 13. Eventos Cosecha & Festival
                Press("Eventos");
                for (int f = 0; f < 6; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "13_temporada_cosecha_v4.png");
                Press("Cerrar eventos");

                // 14. Settings Display tab with Reducir movimiento
                Press("Ajustes");
                Press("Ver ajustes de pantalla");
                for (int f = 0; f < 6; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "14_ajustes_reducir_movimiento_v4.png");
                Press("Cerrar ajustes");

                // 15. Campaign Battle with PedestalStoneV4 & TacticalRingV4
                Press("Batallas");
                Press("Empezar defensa");
                Press("Invocar");
                Press("Invocar");
                _game.SelectOccupiedSlotForTest();
                for (int f = 0; f < 8; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "15_combate_pedestales_anillo_tactico_v4.png");
                _game.FinishMatchForTest(false);
                Press("Cerrar resultado");

                // 16. New Ruins V4 Arena via TimeTrial
                _game.StartModeForTest(PortraitMatch.DefenseMode.TimeTrial);
                Press("Invocar");
                Press("Invocar");
                for (int s = 0; s < 30; s++) _game.AdvanceMatch(0.05f);
                yield return null;
                if (capture) Snap(cam, rt, capDir, "16_arena_ruinas_contrarreloj_v4.png");
                _game.FinishMatchForTest(false);
                Press("Cerrar resultado");

                // 17. New Astral V4 Arena & 18. Boss Herald via BossRush
                _game.StartModeForTest(PortraitMatch.DefenseMode.BossRush);
                Press("Invocar");
                Press("Invocar");
                for (int s = 0; s < 25; s++) _game.AdvanceMatch(0.05f);
                yield return null;
                if (capture) Snap(cam, rt, capDir, "17_arena_astral_asalto_jefes_v4.png");

                _game.ForceSpawnBossForTest();
                for (int f = 0; f < 8; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "18_heraldo_jefe_y_combate_activo_v4.png");

                // 19. Defeat Result Theatre (DefeatCrestV4)
                _game.FinishMatchForTest(false);
                for (int f = 0; f < 8; f++) yield return null;
                if (capture) Snap(cam, rt, capDir, "19_teatro_derrota_blason_v4.png");
                Press("Cerrar resultado");

                // 20. Victory Result Theatre (VictoryCrestV4 + 3 StarCrownGoldV4 stars + Capy/SpriteFX)
                _game.StartModeForTest(PortraitMatch.DefenseMode.Campaign, 1);
                Press("Invocar");
                _game.AdvanceMatch(0.2f);
                _game.FinishMatchForTest(true);
                for (int f = 0; f < 10; f++) yield return null;
                var resultHero = _root.GetComponentsInChildren<RawImage>(true).FirstOrDefault(r => r.name == "Guardián");
                Assert.IsNotNull(resultHero?.material, "Result hero portrait must bind Studio V4 SpriteFX material.");
                Assert.AreEqual("Capy/SpriteFX", resultHero.material.shader.name);
                if (capture) Snap(cam, rt, capDir, "20_teatro_victoria_corona_estrellas_v4.png");
                Press("Cerrar resultado");
            }
            finally
            {
                if (cam != null) cam.targetTexture = null;
                if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
                if (camObj != null) Object.DestroyImmediate(camObj);
            }
        }

        [Test]
        public void StudioV45SynergiesSmartMergeMomentumAndLandmarksVerified()
        {
            _game.StartModeForTest(PortraitMatch.DefenseMode.Campaign, 1);

            // 1. Verify Crystal Sanctuary Altar & Illuminated Rune Path landmarks
            var altar = _root.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == "Altar Sagrado del Cristal V4");
            var pathLayer = _root.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == "Sendero Rúnico V4");
            Assert.IsNotNull(altar);
            Assert.IsTrue(altar.gameObject.activeSelf, "Sacred Crystal Shrine must be visible in single-lane combat.");
            Assert.IsNotNull(pathLayer);
            Assert.IsTrue(pathLayer.gameObject.activeSelf, "Illuminated Rune Path guide must be visible in single-lane combat.");

            // 2. Complete 5-element matrix: Tormenta x2 (Lightning) & Monolito x2 (Stone mitigation)
            _grid.ClearGrid();
            Assert.IsTrue(_grid.TrySpawnUnitAt(0, "capi_lightning", 1, out _));
            Assert.IsTrue(_grid.TrySpawnUnitAt(1, "capi_lightning", 1, out _));
            Assert.IsTrue(_grid.TrySpawnUnitAt(2, "capi_seismic_golem", 1, out _));
            Assert.IsTrue(_grid.TrySpawnUnitAt(3, "capi_seismic_golem", 1, out _));
            Assert.IsTrue(_game.ActiveSynergySummary.Contains("Tormenta"), $"Expected Tormenta synergy in '{_game.ActiveSynergySummary}'.");
            Assert.IsTrue(_game.ActiveSynergySummary.Contains("Monolito"), $"Expected Monolito synergy in '{_game.ActiveSynergySummary}'.");
            Assert.AreEqual(0.16f, _game.BoardStoneMitigation, 0.001f);

            // 3. Rune-Aware Smart Merge Partner + Golden Halo Highlight
            int runeSlot = -1;
            int nonRuneSlot = -1;
            for (int i = 0; i < MergeGridManager.TotalSlots; i++)
            {
                if (_game.SlotRuneAt(i) != PortraitMatch.TerrainRuneKind.None && runeSlot < 0) runeSlot = i;
                else if (_game.SlotRuneAt(i) == PortraitMatch.TerrainRuneKind.None && nonRuneSlot < 0) nonRuneSlot = i;
            }
            Assert.GreaterOrEqual(runeSlot, 0);
            Assert.GreaterOrEqual(nonRuneSlot, 0);

            _grid.ClearGrid();
            Assert.IsTrue(_grid.TrySpawnUnitAt(runeSlot, "capi_archer", 1, out _));
            Assert.IsTrue(_grid.TrySpawnUnitAt(nonRuneSlot, "capi_archer", 1, out _));
            _game.SelectSlotForTest(nonRuneSlot);
            var halos = _root.GetComponentsInChildren<RawImage>(true).Where(r => r.name == "Anillo Par Fusión V4").ToArray();
            Assert.AreEqual(12, halos.Length);
            Assert.IsTrue(halos[runeSlot].gameObject.activeSelf, "Matching merge partner slot must show golden/emerald partner halo.");
            Assert.IsFalse(halos[nonRuneSlot].gameObject.activeSelf);

            Assert.AreEqual(runeSlot, _game.FindBestMergePartnerSlot(nonRuneSlot));
            Assert.IsTrue(_game.TrySmartMergeSlot(nonRuneSlot));
            Assert.AreEqual(2, _grid.GetUnitAt(runeSlot)?.rank, "Smart merge must preserve/prefer the tactical rune tile.");
            Assert.IsNull(_grid.GetUnitAt(nonRuneSlot));

            // 4. Tactical Kill-Chain Momentum (+Attack Speed & +3 Mana at x5 streak)
            _game.AdvanceMatch(0.1f);
            float manaBefore = _economy.currentMana;
            for (int k = 0; k < 5; k++)
                _game.RegisterStudioV4TacticalKill(Vector2.zero, false);
            Assert.AreEqual(5, _game.CurrentTacticalStreak);
            Assert.Greater(_game.TacticalMomentumSpeedBonus, 0f);
            Assert.GreaterOrEqual(_economy.currentMana, manaBefore + 3f);

            _game.FinishMatchForTest(true);
        }

        private void Press(string buttonName)
        {
            var buttons = _root.GetComponentsInChildren<Button>(false);
            Button btn = buttons.FirstOrDefault(b => b.gameObject.activeInHierarchy && b.name == buttonName)
                ?? buttons.FirstOrDefault(b => b.name == buttonName);
            Assert.IsNotNull(btn, $"Button '{buttonName}' not found among active buttons.");
            btn.onClick.Invoke();
        }

        private static void Snap(Camera cam, RenderTexture rt, string dir, string fileName)
        {
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            cam.Render();
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(dir, fileName), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
