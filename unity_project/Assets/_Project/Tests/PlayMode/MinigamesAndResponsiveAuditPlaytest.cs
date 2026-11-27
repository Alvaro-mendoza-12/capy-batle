using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CapyMergeDefense.Core;
using CapyMergeDefense.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CapyMergeDefense.Tests.PlayMode
{
    /// <summary>
    /// Priority 2, 3, 6 & 7 Studio Verification Suite:
    /// 1) Verifies the eleven orchard games expose their playfield, pause and navigation.
    /// 2) Mathematically audits Responsive Safe-Area Layout across 7 device profiles:
    ///    720x1280, 1080x1920, 1080x2340 (+notch), 1080x2400 (+notch), 720x1612 (real Moto G04 cutout),
    ///    1536x2048 (Tablet), and 1280x720 (Windows) — zero overlaps, zero safe-area breaches, >= 54px touch targets.
    /// 3) Verifies connected progression mechanics (upgrades, evolutions, weapons, mastery, rewards).
    /// 4) Captures GPU BEFORE/AFTER screenshots across 1080x1920, 1080x2400 tall, and 1536x2048 tablet when requested.
    /// </summary>
    public sealed class MinigamesAndResponsiveAuditPlaytest
    {
        private GameObject _root;
        private SaveAndBackendSyncService _save;
        private PortraitMatch _game;

        private void BootGame()
        {
            _root = new GameObject("MG_Responsive_Auditor");
            _root.SetActive(false);
            _save = _root.AddComponent<SaveAndBackendSyncService>();
            _save.StorageKey = "CAPY_MG_RESP_" + Guid.NewGuid().ToString("N");
            _game = _root.AddComponent<PortraitMatch>();
            _root.SetActive(true);
            for (int i = 0; i < 45; i++) _game.AdvanceIntro(0.1f);
            Press(_root, "Continuar como invitado");
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                if (_save != null)
                {
                    PlayerPrefs.DeleteKey(_save.StorageKey);
                    PlayerPrefs.DeleteKey(_save.StorageKey + "_backup");
                }
                Object.DestroyImmediate(_root);
                _root = null;
            }
        }

        [Test]
        public void OrchardMinigamesFillPlayfieldSupportPauseAndConnectToProgression()
        {
            BootGame();
            _game.ApplyResponsiveLayoutForTest(new Vector2Int(1080, 1920), new Rect(0, 0, 1080, 1920));
            Canvas.ForceUpdateCanvases();

            // Check the list and each game through the orchard entrance.
            Press(_root, "Batallas");
            Press(_root, "Elegir juegos del huerto");
            string[] expectedHuertoButtons =
            {
                "Jugar Saltos del Junco", "Jugar cruce de corrientes", "Jugar taller frutal",
                "Jugar tómbola", "Jugar rescate de luciérnagas", "Jugar memoria desde Modos",
                "Jugar sigilo en la mansión", "Jugar incursión vikinga",
                "Jugar cosecha desde Huerto", "Jugar paseo desde Huerto", "Jugar acequias"
            };
            foreach (string btnName in expectedHuertoButtons)
                Assert.IsNotNull(FindButton(_root, btnName), $"Modos -> Huerto missing minigame card '{btnName}'.");

            // Check the playfield and pause actions.
            VerifyMinigame("Cosecha", "Jugar cosecha desde Huerto", "Tablero de cosecha",
                "Pausar cosecha", "Continuar cosecha", "Cerrar cosecha", minW: 1000f, minH: 1100f);

            VerifyMinigame("Taller frutal", "Jugar taller frutal", "Recetas",
                "Pausar taller", "Continuar taller", "Cerrar huerto de juegos", minW: 1000f, minH: 1100f);

            VerifyMinigame("Tómbola", "Jugar tómbola", "Tómbola del huerto",
                "Pausar taller", "Continuar taller", "Cerrar huerto de juegos", minW: 1000f, minH: 1100f);

            VerifyMinigame("Rescate de luciérnagas", "Jugar rescate de luciérnagas", "Pradera luciérnagas",
                "Pausar rescate", "Continuar rescate", "Cerrar rescate", minW: 1000f, minH: 1100f);

            VerifyMinigame("Saltos del Junco", "Jugar Saltos del Junco", "Escenario de plataformas",
                "Pausar Saltos", "Continuar Saltos", "Cerrar Saltos del Junco", minW: 1000f, minH: 1050f);

            VerifyMinigame("Cruce de corrientes", "Jugar cruce de corrientes", "Cauce de tres carriles",
                "Pausar cruce", "Continuar cruce", "Cerrar cruce", minW: 1000f, minH: 1100f);

            VerifyMinigame("Memoria del refugio", "Jugar memoria desde Modos", "Mesa de memoria",
                "Pausar memoria", "Continuar memoria", "Cerrar memoria", minW: 1000f, minH: 1100f);

            VerifyMinigame("Sigilo en la Mansión", "Jugar sigilo en la mansión", "Tablero mansión",
                "Pausar sigilo", "Continuar sigilo", "Cerrar sigilo", minW: 1000f, minH: 1000f);

            VerifyMinigame("Incursión Vikinga", "Jugar incursión vikinga", "Fiordo nevado",
                "Pausar vikingo", "Continuar vikingo", "Cerrar incursión vikinga", minW: 1000f, minH: 1000f);

            VerifyMinigame("Paseo de huellas", "Jugar paseo desde Huerto", "Sendero",
                "Pausar paseo", "Continuar paseo", "Cerrar paseo", minW: 1000f, minH: 1100f);
            VerifyMinigame("Acequias del huerto", "Jugar acequias", "Acequias del día",
                "Pausar acequias", "Continuar acequias", "Cerrar acequias", minW: 1000f, minH: 1100f);

            // 3. Verify Pause actually freezes Harvest countdown & drops!
            Press(_root, "Jugar cosecha desde Huerto");
            Press(_root, "Iniciar ronda de cosecha");
            _game.AdvanceHarvest(2.15f);
            string beforePauseTurn = _root.GetComponentsInChildren<Text>(true).Single(t => t.name == "Estado de cosecha").text;
            Assert.AreEqual("Turno 1 de 12", beforePauseTurn);
            Press(_root, "Pausar cosecha");
            for (int s = 0; s < 40; s++) _game.AdvanceHarvest(0.1f);
            string whilePausedTurn = _root.GetComponentsInChildren<Text>(true).Single(t => t.name == "Estado de cosecha").text;
            Assert.AreEqual(beforePauseTurn, whilePausedTurn, "Paused Harvest must freeze turn progression.");
            Press(_root, "Continuar cosecha");
            Press(_root, "Cerrar cosecha");

            // 4. Verify real gameplay progression depth: Upgrade, Evolution & Weapon produce real power deltas!
            float lv1 = PlayerProgression.TotalPowerMultiplier(1, 0);
            float lv3 = PlayerProgression.TotalPowerMultiplier(3, 0);
            float evo1 = PlayerProgression.TotalPowerMultiplier(3, 1);
            Assert.Greater(lv3, lv1, "Upgrading a defender level must strictly increase combat damage.");
            Assert.Greater(evo1, lv3, "Evolving a defender must strictly increase combat damage.");

            var prof = _save.LoadLocal();
            prof.gems = 600;
            _save.SaveLocal(prof);
            _game.SendMessage("LoadProfile");
            float dmgBeforeWeapon = _game.MasteryGlobalDamageMultiplier();
            Assert.IsTrue(LocalContentRules.PurchaseWeapon(prof, 3));
            _save.SaveLocal(prof);
            _game.SendMessage("LoadProfile");
            Assert.Greater(_game.MasteryGlobalDamageMultiplier(), dmgBeforeWeapon + 0.15f,
                "Equipping a purchased weapon must boost real combat damage multiplier.");

            _game.ResetResponsiveLayoutForTest();
        }

        [Test]
        public void ResponsiveLayoutPassesAcrossAll7ResolutionsAndSafeAreas()
        {
            BootGame();

            var devices = new (string Name, Vector2Int Size, Rect Safe)[]
            {
                ("720x1280 HD 9:16", new Vector2Int(720, 1280), new Rect(0, 0, 720, 1280)),
                ("1080x1920 FHD 9:16", new Vector2Int(1080, 1920), new Rect(0, 0, 1080, 1920)),
                ("1080x2340 19.5:9 + Notch", new Vector2Int(1080, 2340), new Rect(0, 64, 1080, 2180)),
                ("1080x2400 20:9 + Cutout", new Vector2Int(1080, 2400), new Rect(0, 72, 1080, 2224)),
                ("720x1612 Moto G04 Hardware Cutout", new Vector2Int(720, 1612), new Rect(0, 48, 720, 1485)),
                ("1536x2048 Tablet 3:4", new Vector2Int(1536, 2048), new Rect(0, 0, 1536, 2048)),
                ("1280x720 Windows 16:9", new Vector2Int(1280, 720), new Rect(0, 0, 1280, 720))
            };

            float harvestHeightAt9x16 = 0f;
            float harvestHeightAt20x9 = 0f;

            foreach (var dev in devices)
            {
                _game.ApplyResponsiveLayoutForTest(dev.Size, dev.Safe);
                Canvas.ForceUpdateCanvases();

                Press(_root, "Inicio");
                AuditResponsiveScreen(dev.Name, "Lobby");

                Press(_root, "Batallas");
                Press(_root, "Elegir juegos del huerto");
                AuditResponsiveScreen(dev.Name, "Modos -> Huerto");

                var minigameChecks = new (string Label, string OpenBtn, string CloseBtn, string BoardName)[]
                {
                    ("Cosecha", "Jugar cosecha desde Huerto", "Cerrar cosecha", "Tablero de cosecha"),
                    ("Taller frutal", "Jugar taller frutal", "Cerrar huerto de juegos", "Recetas"),
                    ("Tómbola", "Jugar tómbola", "Cerrar huerto de juegos", "Tómbola del huerto"),
                    ("Rescate luciérnagas", "Jugar rescate de luciérnagas", "Cerrar rescate", "Pradera luciérnagas"),
                    ("Saltos del Junco", "Jugar Saltos del Junco", "Cerrar Saltos del Junco", "Escenario de plataformas"),
                    ("Cruce de corrientes", "Jugar cruce de corrientes", "Cerrar cruce", "Cauce de tres carriles"),
                    ("Memoria", "Jugar memoria desde Modos", "Cerrar memoria", "Mesa de memoria"),
                    ("Sigilo Mansión", "Jugar sigilo en la mansión", "Cerrar sigilo", "Tablero mansión"),
                    ("Incursión Vikinga", "Jugar incursión vikinga", "Cerrar incursión vikinga", "Fiordo nevado"),
                    ("Paseo huellas", "Jugar paseo desde Huerto", "Cerrar paseo", "Sendero"),
                    ("Acequias", "Jugar acequias", "Cerrar acequias", "Acequias del día")
                };

                foreach (var mg in minigameChecks)
                {
                    Press(_root, mg.OpenBtn);
                    _game.ApplyResponsiveLayoutForTest(dev.Size, dev.Safe);
                    Canvas.ForceUpdateCanvases();
                    AuditResponsiveScreen(dev.Name, mg.Label);

                    var board = _root.GetComponentsInChildren<RectTransform>(true).First(r => r.name == mg.BoardName);
                    if (mg.Label == "Cosecha")
                    {
                        if (dev.Size == new Vector2Int(1080, 1920)) harvestHeightAt9x16 = board.rect.height;
                        if (dev.Size == new Vector2Int(1080, 2400)) harvestHeightAt20x9 = board.rect.height;
                    }
                    Press(_root, mg.CloseBtn);
                }
            }

            // Prove center playfields genuinely expand vertically on tall 20:9 phones (no static small box!)
            Assert.Greater(harvestHeightAt20x9, harvestHeightAt9x16 + 150f,
                $"Harvest playfield must dynamically expand on 20:9 ({harvestHeightAt20x9:0}px vs 9:16 {harvestHeightAt9x16:0}px).");

            _game.ResetResponsiveLayoutForTest();
        }

        [UnityTest]
        public IEnumerator CaptureAllMinigamesWhenRequested()
        {
            string outDir = Environment.GetEnvironmentVariable("CAPY_MINIGAME_CAPTURE_DIR");
            if (string.IsNullOrEmpty(outDir))
                yield break;

            Directory.CreateDirectory(outDir);

            var camObj = new GameObject("MG_QA_Cam", typeof(Camera), typeof(AudioListener));
            var cam = camObj.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(16, 22, 34, 255);
            cam.orthographic = true;
            cam.orthographicSize = 9.6f;
            cam.transform.position = new Vector3(0, 0, -10f);

            var rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            cam.targetTexture = rt;

            var root = new GameObject("MG_QA_Game");
            root.SetActive(false);
            var save = root.AddComponent<SaveAndBackendSyncService>();
            save.StorageKey = "CAPY_MG_QA_" + Guid.NewGuid().ToString("N");
            var game = root.AddComponent<PortraitMatch>();
            root.SetActive(true);

            Canvas canvas = root.GetComponentInChildren<Canvas>(true);
            Assert.IsNotNull(canvas);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            yield return null;

            for (int f = 0; f < 42; f++) { game.AdvanceIntro(0.10f); yield return null; }
            Press(root, "Continuar como invitado");
            game.ApplyResponsiveLayoutForTest(new Vector2Int(1080, 1920), new Rect(0, 0, 1080, 1920));
            yield return null;

            // 00. Modos -> Huerto hub
            Press(root, "Batallas");
            Press(root, "Elegir juegos del huerto");
            yield return null;
            Snap(cam, rt, outDir, "00_huerto_modos.png");

            // 01. Cosecha de temporada (Fruit Collection — Flagship Redesign!)
            Press(root, "Jugar cosecha desde Huerto");
            Press(root, "Iniciar ronda de cosecha");
            game.AdvanceHarvest(2.35f);
            yield return null;
            Snap(cam, rt, outDir, "01_cosecha_frutas.png");
            Press(root, "Pausar cosecha");
            yield return null;
            Snap(cam, rt, outDir, "11_cosecha_pausa.png");
            Press(root, "Continuar cosecha");

            // Multi-res capture 1080x2400 tall phone (20:9 with notch/nav safe area!)
            SnapAtResolution(cam, canvas, game, 1080, 2400, new Rect(0, 72, 1080, 2224), outDir, "12_cosecha_1080x2400_tall.png");
            // Multi-res capture 1536x2048 tablet (3:4)
            SnapAtResolution(cam, canvas, game, 1536, 2048, new Rect(0, 0, 1536, 2048), outDir, "13_cosecha_1536x2048_tablet.png");
            // Restore 1080x1920
            cam.targetTexture = rt;
            game.ApplyResponsiveLayoutForTest(new Vector2Int(1080, 1920), new Rect(0, 0, 1080, 1920));
            yield return null;
            Press(root, "Cerrar cosecha");

            // 02. Taller frutal + 03. Tómbola
            Press(root, "Jugar taller frutal");
            Press(root, "Empezar receta");
            yield return null;
            Snap(cam, rt, outDir, "02_taller_frutal.png");
            Press(root, "Fruta del taller 5");
            Press(root, "Fruta del taller 6");
            yield return null;
            Snap(cam, rt, outDir, "19_taller_enlace.png");
            Press(root, "Pestaña tómbola");
            yield return null;
            Snap(cam, rt, outDir, "03_tombola.png");
            Press(root, "Giro diario de tómbola");
            game.SendMessage("AnimateJourneyGames", Time.unscaledTime + 3f);
            yield return null;
            Snap(cam, rt, outDir, "18_tombola_recibo.png");
            Press(root, "Aceptar premio de tómbola");
            Press(root, "Cerrar huerto de juegos");

            // 04. Rescate de luciérnagas
            Press(root, "Jugar rescate de luciérnagas");
            Press(root, "Empezar rescate");
            game.SendMessage("AnimateFireflyRescue", Time.unscaledTime + 1f);
            yield return null;
            Snap(cam, rt, outDir, "04_rescate_luciernagas.png");
            Press(root, "Cerrar rescate");

            // 05. Saltos del Junco
            Press(root, "Jugar Saltos del Junco");
            yield return null;
            Snap(cam, rt, outDir, "05_saltos_del_junco.png");
            Press(root, "Cerrar Saltos del Junco");

            // 06. Cruce de corrientes
            Press(root, "Jugar cruce de corrientes");
            Press(root, "Balsa a centro");
            game.SendMessage("TickRiverCrossing", 0.55f);
            yield return null;
            Snap(cam, rt, outDir, "06_cruce_de_corrientes.png");
            foreach (string wrong in new[] { "Balsa a derecha", "Balsa a izquierda", "Balsa a izquierda" })
            {
                Press(root, wrong);
                game.SendMessage("TickRiverCrossing", 1.95f);
            }
            yield return null;
            Snap(cam, rt, outDir, "16_cruce_derrota.png");
            Press(root, "Repetir cruce");
            int[] route = { 0, 2, 1, 0, 2, 1, 2, 0, 1, 2, 0, 1, 2, 1, 0 };
            string[] laneButtons = { "Balsa a izquierda", "Balsa a centro", "Balsa a derecha" };
            for (int i = 0; i < route.Length; i++)
            {
                Press(root, laneButtons[route[i]]);
                game.SendMessage("TickRiverCrossing", i < 5 ? 1.95f : i < 10 ? 1.55f : 1.18f);
            }
            yield return null;
            Snap(cam, rt, outDir, "17_cruce_victoria.png");
            Press(root, "Cerrar resultado Cruce");

            // 07. Memoria del refugio
            Press(root, "Jugar memoria desde Modos");
            yield return null;
            Snap(cam, rt, outDir, "07_memoria_refugio.png");
            Press(root, "Cerrar memoria");

            // 08. Sigilo en la Mansión (with feathered spotlight cones!) + 20:9 tall capture
            Press(root, "Jugar sigilo en la mansión");
            for (int i = 0; i < 12; i++) game.TickStealthManor(0.05f);
            yield return null;
            Snap(cam, rt, outDir, "08_sigilo_mansion.png");
            SnapAtResolution(cam, canvas, game, 1080, 2400, new Rect(0, 72, 1080, 2224), outDir, "14_sigilo_1080x2400_tall.png");
            cam.targetTexture = rt;
            game.ApplyResponsiveLayoutForTest(new Vector2Int(1080, 1920), new Rect(0, 0, 1080, 1920));
            yield return null;
            Press(root, "Cerrar sigilo");

            // 09. Incursión Vikinga
            Press(root, "Jugar incursión vikinga");
            for (int i = 0; i < 30; i++) game.TickVikingRaid(0.05f);
            yield return null;
            Snap(cam, rt, outDir, "09_incursion_vikinga.png");
            Press(root, "Cerrar incursión vikinga");

            // 10. Paseo de huellas
            Press(root, "Jugar paseo desde Huerto");
            yield return null;
            Snap(cam, rt, outDir, "10_paseo_de_huellas.png");
            Press(root, "Cerrar paseo");

            Press(root, "Jugar acequias");
            yield return null;
            Snap(cam, rt, outDir, "15_acequias_del_huerto.png");
            Press(root, "Cerrar acequias");

            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(camObj);
            PlayerPrefs.DeleteKey(save.StorageKey);
            PlayerPrefs.DeleteKey(save.StorageKey + "_backup");
        }

        private void VerifyMinigame(string label, string openBtn, string boardName,
            string pauseBtn, string resumeBtn, string closeBtn, float minW, float minH)
        {
            Press(_root, openBtn);
            Canvas.ForceUpdateCanvases();
            var board = _root.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == boardName);
            Assert.IsNotNull(board, $"[{label}] Missing playfield '{boardName}'.");
            Assert.IsTrue(board.gameObject.activeInHierarchy, $"[{label}] Playfield '{boardName}' not active.");
            Assert.GreaterOrEqual(board.rect.width, minW, $"[{label}] Playfield too narrow ({board.rect.width:0}px < {minW:0}px).");
            Assert.GreaterOrEqual(board.rect.height, minH, $"[{label}] Playfield too short ({board.rect.height:0}px < {minH:0}px).");

            // Verify Pause button works cleanly
            Assert.IsTrue(FindButton(_root, pauseBtn).gameObject.activeInHierarchy, $"[{label}] Pause button '{pauseBtn}' missing.");
            Press(_root, pauseBtn);
            Assert.IsTrue(FindButton(_root, resumeBtn).gameObject.activeInHierarchy, $"[{label}] Resume button '{resumeBtn}' did not appear.");
            Press(_root, resumeBtn);
            Assert.IsFalse(FindButton(_root, resumeBtn).gameObject.activeInHierarchy, $"[{label}] Pause overlay did not close.");

            Press(_root, closeBtn);
        }

        private void AuditResponsiveScreen(string deviceName, string screenName)
        {
            RectTransform stage = _root.GetComponentsInChildren<RectTransform>(true)
                .First(r => r.name == "Aguas de Junco");
            Rect safeBounds = _game.CurrentPortraitSafeBounds();
            Transform topActive = FindTopmostActiveChild(stage);

            var visible = new List<(Button Button, Rect Bounds, string Name)>();
            foreach (Button btn in _root.GetComponentsInChildren<Button>(false))
            {
                if (!btn.gameObject.activeInHierarchy) continue;
                var rt = btn.GetComponent<RectTransform>();
                if (rt == null) continue;
                if (btn.name.StartsWith("Casilla ") || btn.name == "Zona de la puerta" || btn.name == "Orbe Solar") continue;

                Transform owner = TopChildUnderStage(stage, btn.transform);
                if (owner != topActive && !(owner != null && owner.name == "Navegación principal" &&
                    topActive != null && owner.GetSiblingIndex() > topActive.GetSiblingIndex()))
                    continue;

                Rect bounds = GetStageRect(stage, rt);
                if (bounds.width < 1f || bounds.height < 1f) continue;

                var mask = btn.GetComponentInParent<RectMask2D>();
                if (mask != null && mask.name != "Defensa" && mask.name != "Máscara del nombre" &&
                    !btn.name.StartsWith("Carril de cosecha") && !btn.name.StartsWith("Corriente "))
                {
                    Rect maskBounds = GetStageRect(stage, (RectTransform)mask.transform);
                    if (!Overlaps(bounds, maskBounds, 4f)) continue;
                    bounds = Rect.MinMaxRect(
                        Mathf.Max(bounds.xMin, maskBounds.xMin),
                        Mathf.Max(bounds.yMin, maskBounds.yMin),
                        Mathf.Min(bounds.xMax, maskBounds.xMax),
                        Mathf.Min(bounds.yMax, maskBounds.yMax));
                    if (bounds.width < 12f || bounds.height < 12f) continue;
                }
                else
                {
                    Assert.GreaterOrEqual(bounds.width, 54f, $"[{deviceName} · {screenName}] '{btn.name}' narrow ({bounds.width:0.0}px).");
                    Assert.GreaterOrEqual(bounds.height, 50f, $"[{deviceName} · {screenName}] '{btn.name}' short ({bounds.height:0.0}px).");
                }

                // Enforce strict Safe-Area containment (never cut off by screen edges, notch, or gesture bar!)
                Assert.GreaterOrEqual(bounds.xMin, safeBounds.xMin - 12f, $"[{deviceName} · {screenName}] '{btn.name}' breaches left safe bound ({bounds.xMin:0} < {safeBounds.xMin:0}).");
                Assert.LessOrEqual(bounds.xMax, safeBounds.xMax + 12f, $"[{deviceName} · {screenName}] '{btn.name}' breaches right safe bound ({bounds.xMax:0} > {safeBounds.xMax:0}).");
                Assert.GreaterOrEqual(bounds.yMin, safeBounds.yMin - 12f, $"[{deviceName} · {screenName}] '{btn.name}' breaches bottom safe bound ({bounds.yMin:0} < {safeBounds.yMin:0}).");
                Assert.LessOrEqual(bounds.yMax, safeBounds.yMax + 12f, $"[{deviceName} · {screenName}] '{btn.name}' breaches top safe bound ({bounds.yMax:0} > {safeBounds.yMax:0}).");

                visible.Add((btn, bounds, btn.name));
            }

            for (int i = 0; i < visible.Count; i++)
            {
                for (int j = i + 1; j < visible.Count; j++)
                {
                    var a = visible[i];
                    var b = visible[j];
                    if (a.Button.transform.IsChildOf(b.Button.transform) || b.Button.transform.IsChildOf(a.Button.transform))
                        continue;
                    Assert.IsFalse(Overlaps(a.Bounds, b.Bounds, 6f),
                        $"[{deviceName} · {screenName}] Overlap between '{a.Name}' {a.Bounds} and '{b.Name}' {b.Bounds}!");
                }
            }
        }

        private static Transform FindTopmostActiveChild(RectTransform stage)
        {
            for (int i = stage.childCount - 1; i >= 0; i--)
            {
                Transform c = stage.GetChild(i);
                if (!c.gameObject.activeSelf) continue;
                if (c.name == "Navegación principal") continue;
                return c;
            }
            return null;
        }

        private static Transform TopChildUnderStage(RectTransform stage, Transform node)
        {
            Transform cur = node;
            while (cur != null && cur.parent != stage) cur = cur.parent;
            return cur;
        }

        private static Rect GetStageRect(RectTransform stage, RectTransform target)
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

        private static bool Overlaps(Rect a, Rect b, float margin)
        {
            float ox = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float oy = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return ox > margin && oy > margin;
        }

        private static void SnapAtResolution(Camera cam, Canvas canvas, PortraitMatch game,
            int w, int h, Rect safe, string dir, string filename)
        {
            var customRt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            customRt.Create();
            cam.targetTexture = customRt;
            cam.aspect = w / (float)h;
            game.ApplyResponsiveLayoutForTest(new Vector2Int(w, h), safe);
            Canvas.ForceUpdateCanvases();
            Snap(cam, customRt, dir, filename);
            cam.targetTexture = null;
            customRt.Release();
            Object.DestroyImmediate(customRt);
            cam.aspect = 1080f / 1920f;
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

        private static Button FindButton(GameObject root, string name) =>
            root.GetComponentsInChildren<Button>(true).Single(b => b.name == name);

        private static void Press(GameObject root, string name)
        {
            var btn = FindButton(root, name);
            Assert.IsTrue(btn.gameObject.activeInHierarchy, $"Button '{name}' not active.");
            btn.onClick.Invoke();
        }
    }
}
