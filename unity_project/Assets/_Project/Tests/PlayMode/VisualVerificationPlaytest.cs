using System;
using System.Collections;
using System.IO;
using System.Linq;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CapyMergeDefense.Tests.PlayMode
{
    /// <summary>
    /// Live GPU visual verification test that boots the real game, renders the actual
    /// Unity Canvas + shaders (CapyWater2D, CapyFoliageWind, RefugeMotion) to an exact
    /// 1080x1920 RenderTexture (works deterministically in batchmode with GPU!), and saves
    /// real screenshots of every transformed screen when CAPY_CAPTURE_DIR is set.
    /// </summary>
    public sealed class VisualVerificationPlaytest
    {
        [UnityTest]
        public IEnumerator CaptureAllTransformedScreensWhenRequested()
        {
            string outDir = Environment.GetEnvironmentVariable("CAPY_CAPTURE_DIR");
            if (string.IsNullOrEmpty(outDir))
                yield break;

            Directory.CreateDirectory(outDir);

            var camObj = new GameObject("QA_Camera", typeof(Camera), typeof(AudioListener));
            var cam = camObj.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(25, 18, 42, 255);
            cam.orthographic = true;
            cam.orthographicSize = 9.6f;
            cam.transform.position = new Vector3(0, 0, -10f);

            var rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            cam.targetTexture = rt;

            var root = new GameObject("QA_Game");
            root.SetActive(false);
            var save = root.AddComponent<CapyMergeDefense.Data.SaveAndBackendSyncService>();
            save.StorageKey = "CAPY_VIS_QA_" + Guid.NewGuid().ToString("N");
            var game = root.AddComponent<PortraitMatch>();
            root.SetActive(true);

            // Bind the game's Canvas to our 1080x1920 GPU render camera so ScreenSpaceCamera renders every shader & sprite cleanly!
            Canvas canvas = root.GetComponentInChildren<Canvas>(true);
            Assert.IsNotNull(canvas);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            yield return null;

            // 1. Novvin Brand Intro
            for (int f = 0; f < 10; f++) { game.AdvanceIntro(0.09f); yield return null; }
            Snap(cam, rt, outDir, "01_novvin_intro.png");

            // Advance past intro + loading into Living Lobby
            for (int f = 0; f < 40; f++) { game.AdvanceIntro(0.10f); yield return null; }
            yield return new WaitForSecondsRealtime(.3f);
            Assert.IsTrue(root.GetComponentsInChildren<Button>().Any(button => button.name == "Continuar como invitado"));
            Snap(cam, rt, outDir, "73_acceso_invitado.png");
            Press(root, "Continuar como invitado");
            yield return null;
            Snap(cam, rt, outDir, "02_lobby_living_t0.png");

            // Advance ~1.2s of real frames so living capybaras walk/play/sleep & grass/water move!
            for (int f = 0; f < 35; f++) yield return null;
            Snap(cam, rt, outDir, "03_lobby_living_t2.png");
            Press(root, "Saludar en refugio");
            yield return new WaitForSecondsRealtime(.3f);
            Snap(cam, rt, outDir, "75_saludo.png");
            Press(root, "Misiones desde inicio");
            yield return null;
            Snap(cam, rt, outDir, "76_misiones.png");
            Press(root, "TabMisiones_2");
            yield return null;
            Snap(cam, rt, outDir, "77_logros.png");
            Press(root, "TabMisiones_3");
            yield return null;
            Snap(cam, rt, outDir, "78_objetivos.png");
            Press(root, "Cerrar misiones");
            Press(root, "Boutique desde inicio");
            yield return null;
            Snap(cam, rt, outDir, "79_boutique.png");
            Press(root, "Cerrar boutique");


            Press(root, "Eventos");
            yield return new WaitForSecondsRealtime(.25f);
            Snap(cam, rt, outDir, "71_temporada_cosecha.png");
            Press(root, "Jugar cosecha");
            Press(root, "Iniciar ronda de cosecha");
            game.AdvanceHarvest(2.35f);
            yield return new WaitForSecondsRealtime(.22f);
            Snap(cam, rt, outDir, "72_cosecha_jugable.png");
            Press(root, "Cerrar cosecha");

            Press(root, "Perfil");
            Press(root, "Abrir galería de avatares");
            Press(root, "Elegir avatar capi_archer");
            yield return new WaitForSecondsRealtime(.25f);
            Snap(cam, rt, outDir, "74_galeria_de_avatares.png");
            Press(root, "Cerrar galería de avatares");

            // 4. Batallas / Modes Selector (Defensa tab)
            Press(root, "Batallas");
            for (int f = 0; f < 18; f++) yield return null;
            Snap(cam, rt, outDir, "04_modos_selector.png");
            Press(root, "Elegir desafíos");
            yield return null;
            Snap(cam, rt, outDir, "23_desafios.png");
            Press(root, "Elegir defensa");

            // 5. NEW Modo Oleada (Frontline Card-Deck + Direct AI Commander!)
            Press(root, "Jugar oleada");
            yield return null;
            game.SelectHandCard(0);
            game.TryDeploySelectedCardAt(4);
            game.SelectHandCard(1);
            game.TryDeploySelectedCardAt(3);
            game.SelectHandCard(2);
            game.TryDeploySelectedCardAt(5);
            Press(root, "Comandante IA");
            for (int s = 0; s < 155; s++) game.AdvanceMatch(0.05f);
            yield return null;
            Snap(cam, rt, outDir, "05_modo_oleada_cartas_ia.png");

            // Return to lobby
            Press(root, "Pausa");
            Press(root, "Volver al refugio");
            Press(root, "Cerrar resultado");
            yield return null;

            // 6. Campaign Battle with real frame-by-frame Archer & VFX
            Press(root, "Batallas");
            Press(root, "Empezar defensa");
            Press(root, "Invocar");
            Press(root, "Invocar");
            for (int s = 0; s < 150; s++) game.AdvanceMatch(0.05f);
            yield return null;
            Snap(cam, rt, outDir, "06_campana_batalla_vfx.png");
            Press(root, "Pausa");
            yield return new WaitForSecondsRealtime(.26f);
            Snap(cam, rt, outDir, "57_pausa.png");
            Press(root, "Cerrar pausa");
            Press(root, "Pausa");
            Press(root, "Volver al refugio");
            Press(root, "Cerrar resultado");
            yield return null;

            Assert.IsTrue(game.StartFirstPlayTutorial());
            yield return new WaitForSecondsRealtime(.5f);
            Assert.IsTrue(root.GetComponentsInChildren<RawImage>().Any(image => image.name == "Arquero de bienvenida"));
            Snap(cam, rt, outDir, "60_primera_defensa.png");
            Press(root, "Jugar primera defensa");
            yield return null;
            Snap(cam, rt, outDir, "61_guia_invocar.png");
            Press(root, "Invocar");
            yield return null;
            Snap(cam, rt, outDir, "62_guia_fusionar.png");
            Press(root, "Pausa");
            Press(root, "Volver al refugio");
            Press(root, "Cerrar resultado");

            // Team grid and collection use the same navigational context.
            Press(root, "Equipo");
            for (int f = 0; f < 12; f++) yield return null;
            Snap(cam, rt, outDir, "11_equipo.png");
            Press(root, "Coleccion");
            for (int f = 0; f < 18; f++) yield return null;
            Snap(cam, rt, outDir, "07_coleccion_bestiario.png");
            Press(root, "Santuario");
            yield return null;
            Snap(cam, rt, outDir, "24_santuario.png");

            // 8. Mercado (Commercial Shop + Gem-to-Gold exchange)
            Press(root, "Mercado");
            for (int f = 0; f < 18; f++) yield return null;
            Snap(cam, rt, outDir, "08_tienda_comercial.png");
            Press(root, "Ver pack_welcome_099");
            yield return null;
            Snap(cam, rt, outDir, "66_paquete_bienvenida.png");
            Press(root, "Cerrar paquete");
            Press(root, "Ver pass_noads_299");
            yield return null;
            Snap(cam, rt, outDir, "67_pase_sin_anuncios.png");
            Press(root, "Cerrar paquete");

            // 9. Settings (Interactive Sliders + 60/30 FPS + Official Novvin Studio Badge)
            Press(root, "Inicio");
            Press(root, "Ajustes");
            for (int f = 0; f < 18; f++) yield return null;
            Snap(cam, rt, outDir, "09_ajustes_novvin.png");

            // 10. Eventos (Festival + Crecida)
            Press(root, "Cerrar ajustes");
            Press(root, "Eventos");
            for (int f = 0; f < 18; f++) yield return null;
            Snap(cam, rt, outDir, "10_eventos_festival.png");

            Press(root, "Jugar valle nevado");
            game.SelectHandCard(0);
            game.TryDeploySelectedCardAt(0);
            for (int i = 0; i < 150; i++) game.AdvanceMatch(.05f);
            yield return null;
            Snap(cam, rt, outDir, "12_valle_nevado.png");
            Press(root, "Pausa");
            Press(root, "Volver al refugio");
            Press(root, "Cerrar resultado");

            Press(root, "Oro disponible");
            for (int f = 0; f < 18; f++) yield return null;
            Snap(cam, rt, outDir, "13_oro_cero.png");
            Press(root, "Cerrar monedas");
            Press(root, "Cofre");
            for (int f = 0; f < 18; f++) yield return null;
            Snap(cam, rt, outDir, "14_cofre.png");
            Press(root, "Cerrar cofre");

            root.GetComponent<CapyMergeDefense.Economy.EconomyAndOfflineManager>().currentChapter = 2;
            Press(root, "Entrar a la casa");
            for (int i = 0; i < 28; i++) game.AnimateLodge(.1f, i * .1f);
            yield return null;
            Snap(cam, rt, outDir, "15_casa_y_panda.png");
            Press(root, "Salir de la casa");
            Press(root, "Ajustes");
            Press(root, "Ver ajustes de pantalla");
            for (int f = 0; f < 18; f++) yield return null;
            Snap(cam, rt, outDir, "16_pantalla_y_efectos.png");

            Press(root, "Cerrar ajustes");
            Press(root, "Gemas disponible");
            for (int i = 0; i < 10; i++) yield return null;
            Snap(cam, rt, outDir, "17_recarga.png");
            Press(root, "Cerrar recarga");

            Press(root, "Perfil");
            yield return null;
            Snap(cam, rt, outDir, "36_perfil_guardian.png");
            Press(root, "Abrir galería de avatares");
            Press(root, "Elegir avatar mascot");
            Press(root, "Forma de avatar 2");
            yield return null;
            Snap(cam, rt, outDir, "81_avatar.png");
            Press(root, "Cerrar galería de avatares");
            Press(root, "Mascota capi_archer");
            for (int f = 0; f < 9; f++) yield return null;
            Snap(cam, rt, outDir, "37_ficha_mascota.png");
            Press(root, "Cerrar ficha de mascota");
            Press(root, "Batallas");
            Press(root, "Ver ruta de campaña");
            for (int f = 0; f < 9; f++) yield return null;
            Snap(cam, rt, outDir, "38_ruta_campaign.png");
            Press(root, "Cerrar mapa");
            Press(root, "Elegir juegos del huerto");
            yield return null;
            Snap(cam, rt, outDir, "82_huerto.png");
            Press(root, "Jugar taller frutal");
            Press(root, "Empezar receta");
            for (int f = 0; f < 9; f++) yield return null;
            Snap(cam, rt, outDir, "39_taller_frutal.png");
            Press(root, "Pestaña tómbola");
            yield return null;
            Snap(cam, rt, outDir, "40_tombola.png");
            Press(root, "Giro diario de tómbola");
            game.SendMessage("AnimateJourneyGames", Time.unscaledTime + 3f);
            yield return new WaitForSecondsRealtime(.23f);
            Snap(cam, rt, outDir, "56_premio_tombola.png");
            Press(root, "Aceptar premio de tómbola");
            Press(root, "Cerrar huerto de juegos");
            Press(root, "Eventos");
            Press(root, "Ver evento semanal");
            for (int f = 0; f < 9; f++) yield return null;
            Snap(cam, rt, outDir, "41_expedicion_semanal.png");
            Press(root, "Cerrar expedición");
            Press(root, "Ver ruta de guardianes");
            for (int f = 0; f < 9; f++) yield return null;
            Snap(cam, rt, outDir, "42_ruta_guardianes.png");
            Press(root, "Cerrar ruta semanal");
            Press(root, "Batallas");
            Press(root, "Elegir juegos del huerto");
            Press(root, "Jugar rescate de luciérnagas");
            Press(root, "Empezar rescate");
            for (int f = 0; f < 14; f++) yield return null;
            Snap(cam, rt, outDir, "43_rescate_luciernagas.png");
            Press(root, "Cerrar rescate");
            Press(root, "Inicio");
            Press(root, "Ver niveles desde inicio");
            yield return new WaitForSecondsRealtime(.26f);
            Snap(cam, rt, outDir, "46_niveles_inicio.png");
            Press(root, "Región siguiente");
            yield return null;
            Snap(cam, rt, outDir, "58_region_siguiente.png");
            Press(root, "Cerrar mapa");
            Press(root, "Perfil");
            Press(root, "Inventario desde perfil");
            yield return new WaitForSecondsRealtime(.26f);
            Snap(cam, rt, outDir, "47_inventario.png");
            Press(root, "Cerrar inventario");
            Press(root, "Jardín desde perfil");
            yield return new WaitForSecondsRealtime(.26f);
            Snap(cam, rt, outDir, "48_jardin.png");
            Press(root, "Jugar paseo de huellas");
            yield return new WaitForSecondsRealtime(.26f);
            Snap(cam, rt, outDir, "51_paseo_de_huellas.png");
            Press(root, "Piedra del paseo 1");
            yield return new WaitForSecondsRealtime(.38f);
            Snap(cam, rt, outDir, "52_paseo_en_marcha.png");
            Press(root, "Cerrar paseo");
            Press(root, "Cerrar jardín");
            Press(root, "Cerrar perfil");
            Press(root, "Mercado");
            Press(root, "Abrir vestidor del mercado");
            yield return new WaitForSecondsRealtime(.26f);
            Snap(cam, rt, outDir, "49_vestidor.png");
            Press(root, "Cerrar vestidor");
            Press(root, "Eventos");
            Press(root, "Desafío diario desde eventos");
            yield return new WaitForSecondsRealtime(.26f);
            Snap(cam, rt, outDir, "50_desafio_diario.png");
            Press(root, "Cerrar desafío diario");
            Press(root, "Inicio");

            Press(root, "Entrar a la casa");
            for (int i = 0; i < 28; i++) game.AnimateLodge(.1f, i * .1f);
            Press(root, "Pestaña decoración");
            Press(root, "Cambiar tapete");
            Press(root, "Cambiar ventana");
            Press(root, "Cambiar adorno");
            for (int i = 0; i < 15; i++) yield return null;
            Snap(cam, rt, outDir, "18_decorar.png");
            for (int i = 0; i < 18; i++) yield return null;
            Snap(cam, rt, outDir, "19_casa_animada.png");
            Press(root, "Pestaña mascotas");
            Press(root, "Memoria de mascotas");
            for (int i = 0; i < 10; i++) yield return null;
            Snap(cam, rt, outDir, "20_memoria.png");
            Press(root, "Cerrar memoria");
            Press(root, "Salir de la casa");
            Press(root, "Eventos");
            Press(root, "Elegir biomas");
            Snap(cam, rt, outDir, "21_biomas.png");

            // 23. Jungle Biome battle (fireflies + emerald rune pads)
            Press(root, "Jugar Jungle");
            game.SelectHandCard(0);
            game.TryDeploySelectedCardAt(4);
            for (int i = 0; i < 120; i++) game.AdvanceMatch(.05f);
            yield return null;
            Assert.IsTrue(root.GetComponentsInChildren<RawImage>()
                .Any(image => image.texture?.name == "enemy_FernGecko_walk"));
            Snap(cam, rt, outDir, "23_selva_bioma.png");
            Press(root, "Pausa");
            Press(root, "Volver al refugio");
            Press(root, "Cerrar resultado");

            // 24. Desert Canyon Biome battle (sandstone pads + golden desert dust)
            Press(root, "Eventos");
            Press(root, "Elegir biomas");
            Press(root, "Jugar Desert");
            Press(root, "Invocar");
            for (int i = 0; i < 120; i++) game.AdvanceMatch(.05f);
            yield return null;
            Assert.IsTrue(root.GetComponentsInChildren<RawImage>()
                .Any(image => image.texture?.name == "enemy_DuneArmadillo_walk"));
            Snap(cam, rt, outDir, "24_desierto_bioma.png");
            Press(root, "Pausa");
            Press(root, "Volver al refugio");
            Press(root, "Cerrar resultado");

            Press(root, "Inicio");
            // 25. Card Evolution showcase (Capi-Frost evolved to Stage II!)
            var eco = root.GetComponent<CapyMergeDefense.Economy.EconomyAndOfflineManager>();
            var prof = save.LoadLocal();
            CapyMergeDefense.Data.PlayerProgression.AddFragments(prof, "capi_frost", 20);
            CapyMergeDefense.Data.PlayerProgression.Find(prof, "capi_frost").level = 3;
            prof.gold = 900;
            prof.evolutionEssence = 4;
            prof.arenaTrophies = 180;
            prof.seasonXp = 240;
            save.SaveLocal(prof);
            game.SendMessage("LoadProfile");

            Press(root, "Equipo");
            Press(root, "Coleccion");
            Press(root, "Tarjeta_capi_frost");
            Press(root, "Evolucionar carta");
            for (int f = 0; f < 10; f++) yield return null;
            Snap(cam, rt, outDir, "25_evolucion_cartas.png");

            const string alchemist = "capi_alchemist";
            prof = save.LoadLocal();
            prof.journey.adopted.Add(alchemist);
            CapyMergeDefense.Data.PlayerProgression.AddFragments(prof, alchemist, 30);
            var alchemistProgress = CapyMergeDefense.Data.PlayerProgression.Find(prof, alchemist);
            for (int stage = 1; stage <= 3; stage++)
            {
                alchemistProgress.evolutionStage = stage;
                save.SaveLocal(prof);
                game.SendMessage("LoadProfile");
                Press(root, "Tarjeta_" + alchemist);
                string atlas = $"{alchemist}_evo{stage + 1}";
                game.SendMessage("AnimateCollectionPreview", .01f);
                var actor = root.GetComponentsInChildren<RawImage>()
                    .Single(image => image.texture != null && image.texture.name == atlas);
                Rect initialCel = actor.uvRect;
                game.SendMessage("AnimateCollectionPreview", .25f);
                Assert.AreNotEqual(initialCel, actor.uvRect, $"Alquimista etapa {stage + 1} quedó estático.");
                Snap(cam, rt, outDir, $"{52 + stage}_alquimista_{stage + 1}.png");
            }

            // 30. Sanctuary Mastery Talents & Star Relics tab
            var mProf = save.LoadLocal();
            for (int st = 1; st <= 5; st++)
                CapyMergeDefense.Data.JourneyRules.RecordStage(mProf.journey, st, 10, 10, 42, true);
            mProf.gold = 1200;
            save.SaveLocal(mProf);
            game.SendMessage("LoadProfile");
            Press(root, "Maestria");
            Press(root, "Subir talento 0");
            Press(root, "Equipar reliquia 0");
            for (int f = 0; f < 10; f++) yield return null;
            Snap(cam, rt, outDir, "30_maestria_reliquias.png");

            // 26. Competitive League, Season Pass & Skins tab
            Press(root, "Eventos");
            Press(root, "Elegir liga");
            for (int f = 0; f < 10; f++) yield return null;
            Snap(cam, rt, outDir, "26_liga_pase_skins.png");

            // 27. Live Competitive Arena Duel battle (Rival Duel Bar + Merge Pressure!)
            Press(root, "Jugar duelo desde liga");
            Press(root, "Invocar");
            Press(root, "Invocar");
            for (int i = 0; i < 90; i++) game.AdvanceMatch(0.05f);
            yield return null;
            Snap(cam, rt, outDir, "27_duelo_de_liga.png");
            Press(root, "Pausa");
            Press(root, "Volver al refugio");
            Press(root, "Cerrar resultado");

            // 28. Live Solar Lane Siege battle (3 Barricades + Tappable Solar Mana Orb!)
            root.GetComponent<CapyMergeDefense.Economy.EconomyAndOfflineManager>().currentChapter = 3;
            Press(root, "Batallas");
            Press(root, "Jugar asedio solar");
            game.SelectHandCard(0);
            game.TryDeploySelectedCardAt(4);
            for (int i = 0; i < 100; i++) game.AdvanceMatch(0.05f);
            yield return null;
            Snap(cam, rt, outDir, "28_asedio_solar.png");
            Press(root, "Pausa");
            Press(root, "Volver al refugio");
            Press(root, "Cerrar resultado");

            // 29. Progressive 6-Tier Gem Recharge screen (60 handful -> 5,500 chest)
            Press(root, "Gemas disponible");
            for (int f = 0; f < 10; f++) yield return null;
            Snap(cam, rt, outDir, "29_recarga_6_niveles.png");
            Press(root, "Cerrar recarga");


            int originalDestination = PlayerPrefs.GetInt("CAPY_REFUGE_DESTINATION", 0);
            Press(root, "Elegir paisaje");
            for (int f = 0; f < 12; f++) yield return null;
            Snap(cam, rt, outDir, "25_paisajes.png");
            Press(root, "Ir a Aldea nevada");
            for (int f = 0; f < 18; f++) yield return null;
            Snap(cam, rt, outDir, "26_aldea_nevada.png");
            Press(root, "Elegir paisaje");
            Press(root, "Ir a Playa del Sol");
            for (int f = 0; f < 18; f++) yield return null;
            Snap(cam, rt, outDir, "27_playa.png");
            PlayerPrefs.SetInt("CAPY_REFUGE_DESTINATION", originalDestination);
            PlayerPrefs.Save();

            var chapterTwo = save.LoadLocal();
            chapterTwo.chapter = 12;
            save.SaveLocal(chapterTwo);
            game.SendMessage("LoadProfile");
            Press(root, "Ver niveles desde inicio");
            yield return new WaitForSecondsRealtime(.26f);
            Snap(cam, rt, outDir, "64_ruta_dos_torres.png");
            Press(root, "Jugar nivel del mapa");
            Press(root, "Invocar");
            for (int s = 0; s < 100; s++) game.AdvanceMatch(.05f);
            yield return null;
            Snap(cam, rt, outDir, "65_valle_dos_torres.png");

            var fox = root.GetComponentsInChildren<RawImage>()
                .FirstOrDefault(image => image.texture?.name == "enemy_GlacierFox_walk");
            Assert.IsNotNull(fox, "Valle Nevado should spawn the arctic fox.");
            Press(root, "Pulso termal");
            yield return null;
            Snap(cam, rt, outDir, "68_pulso_apuntado.png");

            Press(root, "Pausa");
            Press(root, "Volver al refugio");
            Press(root, "Cerrar resultado");
            var openingProfile = save.LoadLocal();
            openingProfile.chapter = 1;
            openingProfile.starterPending = false;
            save.SaveLocal(openingProfile);
            game.SendMessage("LoadProfile");
            Press(root, "Ver niveles desde inicio");
            Press(root, "Jugar nivel del mapa");
            var waves = root.GetComponent<WaveSpawnerAndPath>();
            bool capturedMarch = false;
            bool capturedRoar = false;
            for (int i = 0; i < 2600 && game.IsPlaying; i++)
            {
                var active = root.GetComponentsInChildren<EnemyEntity>();
                if (waves.currentWave < 3)
                    foreach (var enemy in active) enemy.TakeDamage(enemy.maxHp);
                var images = root.GetComponentsInChildren<RawImage>();
                if (!capturedMarch && active.Count(enemy => !enemy.isBoss) >= 2 &&
                    images.Any(image => image.texture?.name == "enemy_QueenStride_walk"))
                {
                    game.SendMessage("RefreshHud");
                    Snap(cam, rt, outDir, "69_reina_con_escolta.png");
                    capturedMarch = true;
                }
                if (capturedMarch && images.Any(image => image.texture?.name == "enemy_QueenStride_roar"))
                {
                    game.SendMessage("RefreshHud");
                    Snap(cam, rt, outDir, "70_reina_rugido.png");
                    capturedRoar = true;
                    break;
                }
                game.AdvanceMatch(.05f);
            }
            Assert.IsTrue(capturedMarch && capturedRoar, "Queen and escorts should be visible before the roar.");

            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(camObj);
            PlayerPrefs.DeleteKey(save.StorageKey);
            PlayerPrefs.DeleteKey(save.StorageKey + "_backup");
        }

        [UnityTest]
        public IEnumerator CaptureCycle13AfterScreensWhenRequested()
        {
            string outDir = Environment.GetEnvironmentVariable("CAPY_CYCLE13_CAPTURE_DIR");
            if (string.IsNullOrEmpty(outDir))
                yield break;

            Directory.CreateDirectory(outDir);

            var camObj = new GameObject("QA_C13_Camera", typeof(Camera), typeof(AudioListener));
            var cam = camObj.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(25, 18, 42, 255);
            cam.orthographic = true;
            cam.orthographicSize = 9.6f;
            cam.transform.position = new Vector3(0, 0, -10f);

            var rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            cam.targetTexture = rt;

            var root = new GameObject("QA_C13_Game");
            root.SetActive(false);
            var save = root.AddComponent<CapyMergeDefense.Data.SaveAndBackendSyncService>();
            save.StorageKey = "CAPY_VIS_C13_" + Guid.NewGuid().ToString("N");
            var game = root.AddComponent<PortraitMatch>();
            root.SetActive(true);

            Canvas canvas = root.GetComponentInChildren<Canvas>(true);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            yield return null;

            // 1. Redesigned Login / Trust Card
            for (int f = 0; f < 40; f++) { game.AdvanceIntro(0.10f); yield return null; }
            yield return new WaitForSecondsRealtime(0.32f);
            Snap(cam, rt, outDir, "after_01_login_trust.png");

            // 2. Redesigned Living Lobby (zero Cabaña overlap, dominant ¡JUGAR! CTA)
            Press(root, "Continuar como invitado");
            for (int f = 0; f < 16; f++) yield return null;
            Snap(cam, rt, outDir, "after_02_lobby_redesigned.png");

            // 3. Redesigned Profile (4 KPI tiles, currencies+achievements, NO empty dark bar!)
            Press(root, "Perfil");
            for (int f = 0; f < 8; f++) yield return null;
            Snap(cam, rt, outDir, "after_03_profile_redesigned.png");

            // 4. Unified Shop / Market (ONE combined Boutique + Skins/Armas showcase!)
            Press(root, "Mercado");
            for (int f = 0; f < 8; f++) yield return null;
            Snap(cam, rt, outDir, "after_04_shop_unified.png");

            // 5. LIVE ¡FELICIDADES! Celebration Modal on Google Play Gem Recharge (x2 first purchase -> 120 gems!)
            game.HandlePlayBillingPurchaseGranted("gems_handful_099", "vis_c13_gems_1");
            for (int f = 0; f < 18; f++) yield return null;
            Snap(cam, rt, outDir, "after_05_celebration_gems.png");
            game.ClosePurchaseCelebration();
            yield return null;

            // 6. LIVE ¡FELICIDADES! Celebration Modal on Boutique Samurai Skin Purchase!
            var econ = root.GetComponent<CapyMergeDefense.Economy.EconomyAndOfflineManager>();
            econ.AddGems(500);
            game.OpenBoutique();
            game.OpenBoutiquePreview("skin_samurai");
            Press(root, "Acción cosmético previa");
            Press(root, "Confirmar acción del refugio");
            for (int f = 0; f < 18; f++) yield return null;
            Snap(cam, rt, outDir, "after_06_celebration_skin.png");
            game.TriggerPurchaseCelebrationPrimaryAction();
            yield return null;

            // 7. Battle Start: Empty Board (0 auto-deployed units!), Preparation Phase ¡Oleada ya! (+5), Mana 30/180 Bar!
            Press(root, "Batallas");
            Press(root, "Empezar defensa");
            for (int f = 0; f < 6; f++) yield return null;
            Snap(cam, rt, outDir, "after_07_battle_empty_prep.png");

            // 8. Battle Active: Player deploys 2 Archers, calls wave early, enemies visibly emerge onto lane!
            Press(root, "Invocar");
            Press(root, "Invocar");
            game.CallNextWaveEarly();
            for (int s = 0; s < 55; s++) game.AdvanceMatch(0.05f);
            yield return null;
            Snap(cam, rt, outDir, "after_08_battle_active_emerge.png");

            // Return to lobby & capture 9. Redesigned Results Modal + 10. Production QA Diagnostics Modal
            Press(root, "Pausa");
            Press(root, "Volver al refugio");
            for (int f = 0; f < 8; f++) yield return null;
            Snap(cam, rt, outDir, "after_09_results_redesigned.png");
            Press(root, "Cerrar resultado");
            yield return null;

            game.OpenQaDiagnosticsModal();
            for (int f = 0; f < 8; f++) yield return null;
            Snap(cam, rt, outDir, "after_10_qa_diagnostics_native.png");

            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(camObj);
            PlayerPrefs.DeleteKey(save.StorageKey);
            PlayerPrefs.DeleteKey(save.StorageKey + "_backup");
        }

        [UnityTest]
        public IEnumerator FlightReel()
        {
            string dir = Environment.GetEnvironmentVariable("CAPY_REEL_DIR");
            if (string.IsNullOrEmpty(dir)) yield break;
            Directory.CreateDirectory(dir);
            int oldRate = Time.captureFramerate;
            var cameraRoot = new GameObject("Flight QA", typeof(Camera), typeof(AudioListener));
            var cam = cameraRoot.GetComponent<Camera>();
            cam.orthographic = true;
            cam.transform.position = new Vector3(0,0,-10);
            var target = new RenderTexture(540,960,24,RenderTextureFormat.ARGB32);
            cam.targetTexture = target;
            var root = new GameObject("Flight QA Session");
            root.SetActive(false);
            var save = root.AddComponent<CapyMergeDefense.Data.SaveAndBackendSyncService>();
            string id = "CAPY_REEL_" + Guid.NewGuid().ToString("N");
            save.StorageKey = id;
            var game = root.AddComponent<PortraitMatch>();
            var frame = new Texture2D(540,960,TextureFormat.RGB24,false);
            try
            {
                Time.captureFramerate = 24;
                root.SetActive(true);
                var canvas = root.GetComponentInChildren<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5;
                for(int i=0;i<36;i++) { game.AdvanceIntro(.10f); yield return null; }
                bool tour=Environment.GetEnvironmentVariable("CAPY_HUB_TOUR")=="1";
                for(int f=0;f<(tour ? 996 : 720);f++)
                {
                    if(tour) TourStep(root, f);
                    else
                    {
                    if(f==34) Press(root,"Continuar como invitado");
                    if(f==127) Press(root,"Ver niveles desde inicio");
                    if(f==158) Press(root,"Contrato de vuelo");
                    if(f==179) Press(root,"Jugar nivel del mapa");
                    if(f==191 || f==201) Press(root,"Invocar");
                    if(f==205) game.CallNextWaveEarly();
                    if(f==246) root.GetComponent<CapyMergeDefense.Grid.MergeGridManager>().TryMoveOrMerge(0,2);
                    if(f==270) root.GetComponent<CapyMergeDefense.Grid.MergeGridManager>().TryMoveOrMerge(1,2);
                    if(f==319) Press(root,"Invocar");
                    if(f==360)
                    {
                        Press(root,"Pausa");
                        Press(root,"Volver al refugio");
                        Press(root,"Cerrar resultado");
                        Press(root,"Iniciar partida");
                    }
                    if(f==411)
                    {
                        cam.targetTexture=null;
                        target.Release();
                        Object.DestroyImmediate(target);
                        Object.DestroyImmediate(frame);
                        target=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);
                        cam.targetTexture=target;
                        frame=new Texture2D(1280,720,TextureFormat.RGB24,false);
                        Canvas.ForceUpdateCanvases();
                        game.PreviewSeed=0;
                        Press(root,"Jugar con Escarcha");
                    }
                    if(f>=412)
                    {
                        var cup = game.CurrentCup;
                        var me = cup.Fighters[0];
                        if (f==458 || f==568) Press(root,"Saltar en la copa");
                        if (f==521) Press(root,"Gesto");
                        if (f>596 && f<680) root.GetComponentInChildren<SkyWorld>().Orbit(1.1f,0);
                        var targetPos = f<451 ? cup.Loot[0].Pos : me.Pos.y>1420 ? new Vector2(-1300,1340)
                            : me.Pos.y>640 ? new Vector2(-1300,590) : cup.Center;
                        Vector2 drive=(targetPos-me.Pos).normalized;
                        game.AdvanceCup(.025f,drive,Vector2.zero,true,f==502);
                    }
                    }
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    cam.Render();
                    var prev = RenderTexture.active;
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                    RenderTexture.active = prev;
                    File.WriteAllBytes(Path.Combine(dir,$"frame{f:D4}.jpg"),frame.EncodeToJPG(94));
                }
            }
            finally
            {
                Time.captureFramerate = oldRate;
                cam.targetTexture = null;
                target.Release();
                Object.DestroyImmediate(frame);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(cameraRoot);
                PlayerPrefs.DeleteKey(id);
                PlayerPrefs.DeleteKey(id+"_backup");
            }
        }

        private static void TourStep(GameObject root, int frame)
        {
            switch(frame)
            {
                case 8: Press(root,"Continuar como invitado"); break;
                case 39: Press(root,"Saludar en refugio"); break;
                case 81: Press(root,"Elegir paisaje"); break;
                case 122: Press(root,"Cerrar paisajes"); Press(root,"Cofre"); break;
                case 143: Press(root,"Recoger regalo diario"); break;
                case 174: Press(root,"Misiones del cofre"); break;
                case 215: Press(root,"TabMisiones_1"); break;
                case 249: Press(root,"Ir a CobrarSemanal_1"); break;
                case 281: Press(root,"Perfil"); break;
                case 318: Press(root,"Mercado"); break;
                case 351: Press(root,"Recargas del mercado"); break;
                case 399: Press(root,"Cerrar recarga"); Press(root,"Abrir boutique comercial"); break;
                case 433: Press(root,"Cerrar boutique"); Press(root,"Eventos"); break;
                case 474: Press(root,"Batallas"); break;
                case 504: Press(root,"Elegir desafíos"); break;
                case 533: Press(root,"Elegir juegos del huerto"); break;
                case 570: Press(root,"Ver ruta de campaña"); break;
                case 605: Press(root,"Región siguiente"); break;
                case 647: Press(root,"Región anterior"); break;
                case 672: Press(root,"Jugar nivel del mapa"); break;
                case 686: case 704: Press(root,"Invocar"); break;
                case 730: root.GetComponent<CapyMergeDefense.Grid.MergeGridManager>().TryMoveOrMerge(0,2); break;
                case 752: root.GetComponent<CapyMergeDefense.Grid.MergeGridManager>().TryMoveOrMerge(1,2); break;
                case 837: Press(root,"Correo de maná"); break;
                case 905: Press(root,"Pausa"); break;
                case 945: Press(root,"Continuar"); break;
            }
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

        private static void Press(GameObject root, string name)
        {
            var btn = root.GetComponentsInChildren<Button>(true).Single(b => b.name == name);
            btn.onClick.Invoke();
        }
    }
}
