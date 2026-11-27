using System;
using System.Collections;
using System.IO;
using System.Linq;
using CapyMergeDefense.Core;
using CapyMergeDefense.Data;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CapyMergeDefense.Tests.PlayMode
{
    public sealed class HubRenderingPlaytest
    {
        private GameObject _root;
        private string _storage;
        private Camera _camera;
        private RenderTexture _target;
        private Canvas _canvas;
        private string _captureDir;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Prueba de navegación");
            _root.SetActive(false);
            _storage = "CAPY_HUB_QA_" + Guid.NewGuid().ToString("N");
            _root.AddComponent<SaveAndBackendSyncService>().StorageKey = _storage;
            var game = _root.AddComponent<PortraitMatch>();
            _root.SetActive(true);
            for (int i = 0; i < 45; i++) game.AdvanceIntro(.1f);
            Press("Continuar como invitado");
            _canvas = _root.GetComponentInChildren<Canvas>();
            _captureDir = Environment.GetEnvironmentVariable("CAPY_MARKET_CAPTURE_DIR");
            if (string.IsNullOrWhiteSpace(_captureDir)) return;
            Directory.CreateDirectory(_captureDir);
            var cameraObject = new GameObject("Cámara de la prueba", typeof(Camera));
            _camera = cameraObject.GetComponent<Camera>();
            _camera.transform.position = new Vector3(0, 0, -10);
            _camera.orthographic = true;
            _camera.orthographicSize = 9.6f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color32(20, 16, 38, 255);
            _target = new RenderTexture(720, 1612, 24, RenderTextureFormat.ARGB32);
            _target.Create();
            _camera.targetTexture = _target;
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = _camera;
            _canvas.planeDistance = 5;
        }

        [TearDown]
        public void TearDown()
        {
            if (_camera != null)
            {
                _camera.targetTexture = null;
                Object.DestroyImmediate(_camera.gameObject);
            }
            if (_target != null) { _target.Release(); Object.DestroyImmediate(_target); }
            Object.DestroyImmediate(_root);
            PlayerPrefs.DeleteKey(_storage);
            PlayerPrefs.DeleteKey(_storage + "_backup");
            PlayerPrefs.DeleteKey(_storage + "_rev");
        }

        // Measures the same journey on release and candidate, independently of purchased items.
        [UnityTest]
        public IEnumerator MarketWardrobeAndExchangeOpenAndReturn()
        {
            Press("Mercado");
            yield return Observe("01-mercado", "Catálogo de la tienda");
            Press("Abrir vestidor del mercado");
            yield return Observe("02-vestidor", "Vestidor de combate");
            Press("Cerrar vestidor");
            Press("Canjes del mercado");
            yield return Observe("03-canjes", "Canjes");
            Press("Cerrar mercado");
            yield return Observe("04-inicio", "Campamento de las termas");
        }

        [UnityTest]
        public IEnumerator ClosingAFullPageRestoresItsParentAndTheSelectedTab()
        {
            // Input lives on the Game View display, while the comparison photographs use a render texture.
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.worldCamera = null;
            yield return null;
            var home = FindPage("Campamento de las termas");
            var store = FindPage("Catálogo de la tienda");
            var boutique = FindPage("Boutique del Santuario");
            var preview = FindPage("Vista previa cosmético");
            var game = _root.GetComponent<PortraitMatch>();

            foreach (string tab in new[] { "Equipo", "Eventos", "Perfil", "Batallas", "Mercado" })
            {
                Press(tab);
                Canvas.ForceUpdateCanvases();
                var nav = FindPage("Navegación principal");
                var arch = (RectTransform)nav.Find("Arco Activo Nav V4");
                var selected = (RectTransform)nav.Find(tab);
                Assert.That(arch.gameObject.activeInHierarchy);
                Assert.AreEqual(selected.anchoredPosition.x, arch.anchoredPosition.x, .1f, tab);
                AssertLayer(home, covered: true);
            }
            AssertLayer(store, covered: false);
            Press("Abrir boutique comercial");
            Press("VerCosmetico_skin_samurai");
            Canvas.ForceUpdateCanvases();
            AssertLayer(store, covered: true);
            AssertLayer(boutique, covered: true);
            AssertLayer(preview, covered: false);
            Press("Acción cosmético previa");
            Canvas.ForceUpdateCanvases();
            Assert.IsTrue(FindPage("Confirmación").gameObject.activeInHierarchy);
            AssertLayer(preview, covered: false);
            game.SendMessage("HandleBack");
            Canvas.ForceUpdateCanvases();
            Assert.IsFalse(FindPage("Confirmación").gameObject.activeSelf);
            AssertLayer(preview, covered: false);
            yield return null;
            TapVisibleControl("Cerrar vista previa", preview, store);
            Canvas.ForceUpdateCanvases();
            Assert.IsFalse(preview.gameObject.activeSelf);
            AssertLayer(boutique, covered: false);
            Press("Cerrar boutique");
            Canvas.ForceUpdateCanvases();
            AssertLayer(store, covered: false);
            Press("Cerrar mercado");
            Canvas.ForceUpdateCanvases();
            AssertLayer(home, covered: false);
            Assert.IsNotNull(FindPage("Continuación del paisaje").GetComponent<CanvasRenderer>());
        }

        private void TapVisibleControl(string buttonName, Transform front, Transform covered)
        {
            var button = front.GetComponentsInChildren<Button>().Single(b => b.name == buttonName);
            var rect = (RectTransform)button.transform;
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
            pointer.position = RectTransformUtility.WorldToScreenPoint(_canvas.worldCamera, rect.TransformPoint(rect.rect.center));
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            _canvas.GetComponent<GraphicRaycaster>().Raycast(pointer, hits);
            Assert.IsNotEmpty(hits, $"No UI at {pointer.position} on {Screen.width}×{Screen.height} for {buttonName}.");
            var target = hits[0].gameObject.GetComponentInParent<Button>();
            Assert.AreSame(button, target, $"{buttonName} was covered by {hits[0].gameObject.name}.");
            UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            Assert.IsFalse(hits.Any(h => h.gameObject.transform.IsChildOf(covered)), covered.name);
        }

        private RectTransform FindPage(string name) =>
            _root.GetComponentsInChildren<RectTransform>(true).First(t => t.name == name);

        private static void AssertLayer(RectTransform page, bool covered)
        {
            Assert.IsTrue(page.gameObject.activeInHierarchy, page.name);
            var group = page.GetComponent<CanvasGroup>();
            float alpha = group == null ? 1f : group.alpha;
            bool acceptsInput = group == null || (group.blocksRaycasts && group.interactable);
            Assert.AreEqual(covered ? 0f : 1f, alpha, page.name);
            Assert.AreEqual(!covered, acceptsInput, page.name);
        }

        private void Press(string name)
        {
            Canvas.ForceUpdateCanvases();
            var button = _root.GetComponentsInChildren<Button>(false).FirstOrDefault(b => b.name == name);
            Assert.IsNotNull(button, name);
            Assert.IsTrue(button.IsInteractable(), name);
            button.onClick.Invoke();
        }

        private IEnumerator Observe(string filename, string visible)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.IsTrue(_root.GetComponentsInChildren<RectTransform>(false).Any(r => r.name == visible), visible);
            if (_camera == null) yield break;
            for (int i = 0; i < 8; i++) yield return null;
            var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", 1);
            var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1);
            try
            {
                long[] batchSamples = new long[24], drawSamples = new long[24];
                for (int i = 0; i < batchSamples.Length; i++)
                {
                    yield return null;
                    if (batches.Valid) batchSamples[i] = batches.LastValue;
                    if (draws.Valid) drawSamples[i] = draws.LastValue;
                }
                var graphics = _canvas.GetComponentsInChildren<Graphic>(false);
                _camera.Render();
                var old = RenderTexture.active;
                RenderTexture.active = _target;
                var texture = new Texture2D(_target.width, _target.height, TextureFormat.RGB24, false);
                try
                {
                    texture.ReadPixels(new Rect(0, 0, _target.width, _target.height), 0, 0);
                    texture.Apply();
                    File.WriteAllBytes(Path.Combine(_captureDir, filename + ".jpg"), texture.EncodeToJPG(89));
                }
                finally { RenderTexture.active = old; Object.DestroyImmediate(texture); }
                int visibleGraphics = graphics.Count(g => g.isActiveAndEnabled && g.TryGetComponent<CanvasRenderer>(out var renderer) && !renderer.cull &&
                    renderer.GetInheritedAlpha() * g.color.a > .002f);
                Array.Sort(batchSamples);
                Array.Sort(drawSamples);
                Debug.Log($"[HUB_RENDER] {filename} active={graphics.Length} visible={visibleGraphics} " +
                    $"batches={(batches.Valid ? batchSamples[12] : -1)} draws={(draws.Valid ? drawSamples[12] : -1)}");
            }
            finally { batches.Dispose(); draws.Dispose(); }
        }
    }
}