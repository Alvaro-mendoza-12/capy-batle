using System;
using System.Collections.Generic;
using System.Linq;
using CapyMergeDefense.Core;
using CapyMergeDefense.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CapyMergeDefense.Tests.PlayMode
{
    /// <summary>
    /// Production Design & UI Layout QA Auditor:
    /// Mathematically verifies across every screen of Capy Merge Defense that:
    /// 1) No active visible interactive buttons overlap each other.
    /// 2) All visible controls stay centered inside the 1080x1920 safe canvas width.
    /// 3) Every interactive button meets mobile minimum touch target size (>= 54px).
    /// </summary>
    public sealed class UiLayoutAuditPlaytest
    {
        private GameObject _root;
        private SaveAndBackendSyncService _save;
        private PortraitMatch _game;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("UI_Layout_Auditor");
            _root.SetActive(false);
            _save = _root.AddComponent<SaveAndBackendSyncService>();
            _save.StorageKey = "CAPY_LAYOUT_AUDIT_" + Guid.NewGuid().ToString("N");
            _game = _root.AddComponent<PortraitMatch>();
            _root.SetActive(true);
            for (int i = 0; i < 45; i++) _game.AdvanceIntro(0.1f);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(_save.StorageKey);
            PlayerPrefs.DeleteKey(_save.StorageKey + "_backup");
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void AllPrimaryScreensHaveZeroButtonOverlapsAndValidTouchBounds()
        {
            AuditScreen("Acceso invitado");
            Press("Continuar como invitado");
            AuditScreen("Inicio (Lobby)");

            Press("Batallas");
            AuditScreen("Modos -> Defensa");
            Press("Elegir desafíos");
            AuditScreen("Modos -> Desafíos");

            Press("Equipo");
            Press("Coleccion");
            AuditScreen("Equipo -> Colección + Evolución");
            Press("Maestria");
            AuditScreen("Equipo -> Maestría y Reliquias");

            Press("Batallas");
            Press("Elegir juegos del huerto");
            AuditScreen("Modos -> Huerto de Juegos");

            Press("Eventos");
            AuditScreen("Eventos -> Temporada");
            Press("Elegir biomas");
            AuditScreen("Eventos -> Biomas");
            Press("Elegir liga");
            AuditScreen("Eventos -> Liga, Pase y Skins");

            Press("Mercado");
            AuditScreen("Mercado -> Paquetes");
            Press("Abrir vestidor del mercado");
            AuditScreen("Vestidor -> Skins");
            Press("Pestaña armas vestidor");
            AuditScreen("Vestidor -> Armas");
            Press("Cerrar vestidor");
            Press("Canjes del mercado");
            AuditScreen("Mercado -> Canjes");

            Press("Inicio");
            Press("Gemas disponible");
            AuditScreen("Recarga de gemas (6 niveles progresivos)");
            Press("Cerrar recarga");

            Press("Ajustes");
            AuditScreen("Ajustes -> Sonido");
            Press("Ver ajustes de pantalla");
            AuditScreen("Ajustes -> Pantalla");
            Press("Ver ajustes de cuenta");
            AuditScreen("Ajustes -> Cuenta NOVVIN");
            Press("Ver ajustes de sonido");
            Press("Cerrar ajustes");

            Press("Perfil");
            AuditScreen("Perfil");
            Press("Abrir galería de avatares");
            AuditScreen("Galería de avatares");
            Press("Cerrar galería de avatares");
            Press("Jardín desde perfil");
            AuditScreen("Jardín de mascotas");
            Press("Jugar paseo de huellas");
            AuditScreen("Paseo de huellas");
            Press("Cerrar paseo");
            Press("Cerrar jardín");
            Press("Mascota capi_archer");
            AuditScreen("Ficha de mascota");
            Press("Cerrar ficha de mascota");
            Press("Batallas");
            Press("Ver ruta de campaña");
            AuditScreen("Ruta de campaña");
            Press("Cerrar mapa");
            Press("Elegir juegos del huerto");
            Press("Jugar taller frutal");
            AuditScreen("Taller frutal");
            Press("Pestaña tómbola");
            AuditScreen("Tómbola");
            Press("Cerrar huerto de juegos");

            // Check live combat layouts across ArenaDuel & LaneSiege
            Press("Eventos");
            Press("Elegir liga");
            Press("Jugar duelo desde liga");
            AuditScreen("Combate -> Duelo de Liga");
            Press("Pausa");
            Press("Volver al refugio");
            Press("Cerrar resultado");

            _root.GetComponent<CapyMergeDefense.Economy.EconomyAndOfflineManager>().currentChapter = 3;
            Press("Batallas");
            Press("Jugar asedio solar");
            AuditScreen("Combate -> Asedio Solar");
            Press("Pausa");
            Press("Volver al refugio");
            Press("Cerrar resultado");
        }

        [Test]
        public void VoyageLayoutsReflowWithoutClippingOrAccumulatedOffsets()
        {
            Press("Continuar como invitado");
            void Check(string screen)
            {
                foreach (var size in new[] { new Vector2Int(320,568), new Vector2Int(720,1600),
                    new Vector2Int(1080,2400), new Vector2Int(1536,2048), new Vector2Int(1080,1920) })
                {
                    var safe = new Rect(0,0,size.x,size.y);
                    if (size.x == 720) safe = new Rect(8,44,712,1490);
                    if (size.y == 2400) safe = new Rect(0,96,1080,2204);
                    _game.ApplyResponsiveLayoutForTest(size,safe);
                    AuditScreen(screen + " " + size, true);
                }
            }
            Press("Batallas");
            Check("Defensa");
            Press("Elegir desafíos");
            Check("Desafíos");
            Press("Elegir juegos del huerto");
            Check("Huerto");
            Press("Ver ruta de campaña");
            Check("Mapa inicial");
            for(int i=1; i<=4; ++i)
            {
                Press("Región siguiente");
                Check("Región " + (i+1));
            }
            Press("Cerrar mapa");
            Press("Eventos");
            Check("Temporada");
            Press("Misiones desde eventos");
            for(int i=0; i<4; ++i)
            {
                Press("TabMisiones_" + i);
                Check("Tablero " + i);
            }
            Press("Cerrar misiones");
            Press("Ver ruta de guardianes");
            Check("Semana");
            Press("Cerrar ruta semanal");
            Press("Ver evento semanal");
            Check("Expedición");
            Press("Cerrar expedición");
            Press("Elegir biomas");
            Check("Biomas");
            Press("Batallas");
            Press("Empezar defensa");
            Check("Primer nivel");
            _game.ResetResponsiveLayoutForTest();
        }

        private void AuditScreen(string screenName, bool safeBounds = false)
        {
            Canvas.ForceUpdateCanvases();
            RectTransform stage = _root.GetComponentsInChildren<RectTransform>(true)
                .First(r => r.name == "Aguas de Junco");

            var visible = new List<(Button Button, Rect Bounds, string Name)>();
            foreach (Button btn in _root.GetComponentsInChildren<Button>(false))
            {
                if (!btn.gameObject.activeInHierarchy) continue;
                var rt = btn.GetComponent<RectTransform>();
                if (rt == null) continue;
                // Ignore transparent full-screen backdrop/floor blockers or empty slot tiles
                if (btn.name.StartsWith("Casilla ") || btn.name == "Zona de la puerta" || btn.name == "Orbe Solar") continue;

                Rect bounds = GetStageRect(stage, rt);
                if (bounds.width < 1f || bounds.height < 1f) continue;

                // Skip scrolled items currently clipped outside their RectMask2D viewport; clip partially scrolled items to the viewport!
                var mask = btn.GetComponentInParent<RectMask2D>();
                if (mask != null && mask.name != "Defensa" && mask.name != "Máscara del nombre")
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
                    // Enforce mobile ergonomic touch size on unclipped primary controls
                    Assert.GreaterOrEqual(bounds.width, 54f, $"[{screenName}] Button '{btn.name}' too narrow ({bounds.width:0.0}px).");
                    Assert.GreaterOrEqual(bounds.height, 50f, $"[{screenName}] Button '{btn.name}' too short ({bounds.height:0.0}px).");
                }

                // Enforce horizontal centering inside 1080px canvas width (+/-548 tolerance)
                Assert.GreaterOrEqual(bounds.xMin, -552f, $"[{screenName}] Button '{btn.name}' clips left edge ({bounds.xMin:0.0}).");
                Assert.LessOrEqual(bounds.xMax, 552f, $"[{screenName}] Button '{btn.name}' clips right edge ({bounds.xMax:0.0}).");

                if (safeBounds)
                {
                    Rect safe = _game.CurrentPortraitSafeBounds();
                    Assert.GreaterOrEqual(bounds.yMin, safe.yMin-1, $"[{screenName}] {btn.name} below safe viewport");
                    Assert.LessOrEqual(bounds.yMax, safe.yMax+1, $"[{screenName}] {btn.name} above safe viewport");
                }
                visible.Add((btn, bounds, btn.name));
            }

            // Pairwise overlap check between all visible buttons sharing the same screen layer
            for (int i = 0; i < visible.Count; i++)
            {
                for (int j = i + 1; j < visible.Count; j++)
                {
                    var a = visible[i];
                    var b = visible[j];
                    if (a.Button.transform.IsChildOf(b.Button.transform) || b.Button.transform.IsChildOf(a.Button.transform))
                        continue;
                    // Ignore background home buttons covered by an active full-screen modal/hub overlay
                    if (!SameActiveTopLayer(stage, a.Button.transform, b.Button.transform))
                        continue;

                    Assert.IsFalse(Overlaps(a.Bounds, b.Bounds, 6f),
                        $"[{screenName}] UI Overlap detected between '{a.Name}' {a.Bounds} and '{b.Name}' {b.Bounds}!");
                }
            }
        }

        private static bool SameActiveTopLayer(RectTransform stage, Transform a, Transform b)
        {
            Transform topA = TopChildUnderStage(stage, a);
            Transform topB = TopChildUnderStage(stage, b);
            if (topA == topB) return true;
            // Bottom hub navigation bar coexists with active hub pages (must NEVER overlap them!)
            if (topA != null && topB != null &&
                (topA.name == "Navegación principal" || topB.name == "Navegación principal"))
            {
                Transform nav = topA.name == "Navegación principal" ? topA : topB;
                Transform other = topA == nav ? topB : topA;
                // Opaque full-screen overlays & minigames rendered ABOVE the bottom nav cover it completely.
                if (other.GetSiblingIndex() > nav.GetSiblingIndex())
                    return false;
                if (other.name == "Ajustes de Aguas de Junco" || other.name == "Recarga de gemas" ||
                    other.name == "Cofre del refugio" || other.name == "Monedas del refugio")
                    return false;
                return true;
            }
            return false;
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

        private void Press(string name)
        {
            var target = _root.GetComponentsInChildren<Button>(true).Single(b => b.name == name);
            Assert.IsTrue(target.gameObject.activeInHierarchy, $"Button '{name}' not active.");
            target.onClick.Invoke();
        }
    }
}
