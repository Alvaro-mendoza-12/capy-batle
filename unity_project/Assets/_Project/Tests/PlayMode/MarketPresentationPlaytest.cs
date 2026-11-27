using System;
using System.Globalization;
using System.IO;
using System.Linq;
using CapyMergeDefense.Auth;
using CapyMergeDefense.Core;
using CapyMergeDefense.Data;
using CapyMergeDefense.Economy;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CapyMergeDefense.Tests.PlayMode
{
    public sealed class MarketPresentationPlaytest
    {
        private GameObject _root;
        private PortraitMatch _game;
        private SaveAndBackendSyncService _save;
        private Camera _camera;
        private RenderTexture _screen;

        [SetUp]
        public void EnterMarket()
        {
            _root = new GameObject("Recorrido del mercado");
            _root.SetActive(false);
            _save = _root.AddComponent<SaveAndBackendSyncService>();
            _save.StorageKey = "CAPY_QA_MARKET_" + Guid.NewGuid().ToString("N");
            _game = _root.AddComponent<PortraitMatch>();
            _root.SetActive(true);
            _screen = new RenderTexture(480, 1040, 24);
            _screen.Create();
            var lens = new GameObject("Pantalla del mercado", typeof(Camera));
            lens.transform.SetParent(_root.transform, false);
            _camera = lens.GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.transform.position = new Vector3(0, 0, -10);
            _camera.targetTexture = _screen;
            var canvas = _root.GetComponentInChildren<Canvas>(true).rootCanvas;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 5;
            _game.ApplyResponsiveLayoutForTest(new Vector2Int(480, 1040), new Rect(0, 0, 480, 1040));
            for (int i = 0; i < 45; i++) _game.AdvanceIntro(.1f);
            Press("Continuar como invitado");
            Press("Mercado");
        }

        [TearDown]
        public void DisposeMarket()
        {
            if (_save != null)
            {
                PlayerPrefs.DeleteKey(_save.StorageKey);
                PlayerPrefs.DeleteKey(_save.StorageKey + "_backup");
                PlayerPrefs.DeleteKey(_save.StorageKey + "_rev");
            }
            if (_root != null) Object.DestroyImmediate(_root);
            if (_screen == null) return;
            _screen.Release();
            Object.DestroyImmediate(_screen);
        }

        private Button Button(string name) =>
            _root.GetComponentsInChildren<Button>().Single(b => b.name == name);

        private void Press(string name)
        {
            var button = Button(name);
            Assert.IsTrue(button.interactable, name);
            button.onClick.Invoke();
        }

        private Text[] Labels() => _root.GetComponentsInChildren<Text>();

        private void Capture(string name)
        {
            string dir = Environment.GetEnvironmentVariable("CAPY_MARKET_CAPTURE_DIR");
            if (string.IsNullOrWhiteSpace(dir)) return;
            Directory.CreateDirectory(dir);
            Canvas.ForceUpdateCanvases();
            _camera.Render();
            var saved = RenderTexture.active;
            var image = new Texture2D(_screen.width, _screen.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = _screen;
                image.ReadPixels(new Rect(0, 0, _screen.width, _screen.height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = saved;
                Object.DestroyImmediate(image);
            }
        }

        [Test]
        public void WardrobeOpensRegionalPacksWithoutAdvertisingAFixedPrice()
        {
            Press("Abrir vestidor del mercado");
            var entry = Button("Recargar gemas vestidor");
            Assert.AreEqual("Ver recargas de gemas", entry.GetComponentInChildren<Text>().text);
            entry.onClick.Invoke();
            var pack = Button("Recarga gems_handful_099");
            Assert.IsTrue(pack.gameObject.activeInHierarchy);
            Assert.AreEqual("", pack.transform.parent.GetComponentsInChildren<Text>()
                .Single(label => label.name == "Precio de Google Play").text);
        }

        [Test]
        public void CompareSixTiersThenLinkGuestWithoutChargingOrDuplicatingFirstBonus()
        {
            Capture("01-mercado");
            Press("Recargas del mercado");
            var products = JsonUtility.FromJson<PlayStoreCatalog>(Resources.Load<TextAsset>("CapyData/shop_and_gacha").text)
                .shop_products.Where(p => p.base_gems > 0).ToArray();
            Assert.AreEqual(6, products.Length);
            var grid = Button("Recarga " + products[0].sku).transform.parent.parent;
            var rects = products.Select(p => (RectTransform)Button("Recarga " + p.sku).transform.parent).ToArray();
            Assert.AreEqual(2, rects.Select(r => r.anchoredPosition.x).Distinct().Count());
            Assert.AreEqual(3, rects.Select(r => r.anchoredPosition.y).Distinct().Count());
            foreach (var p in products)
            {
                var button = Button("Recarga " + p.sku);
                Assert.IsFalse(button.interactable);
                var labels = button.transform.parent.GetComponentsInChildren<Text>();
                Assert.AreEqual("", labels.Single(t => t.name == "Precio de Google Play").text);
                Assert.That(labels.Single(t => t.name == "Primera recarga").text,
                    Does.Contain((p.base_gems * 2).ToString("N0", CultureInfo.CurrentCulture)));
            }
            Assert.AreEqual(4, grid.GetComponentsInChildren<RawImage>().Count(a => a.name == "Reflejo en la gema"));
            var billing = _root.GetComponent<GooglePlayBillingService>();
            billing.OnPlayBillingState("READY");
            billing.OnPlayBillingProductsJson("{\"items\":[{\"sku\":\"gems_handful_099\",\"price\":\"S/ 4,90\"}]}");
            var first = Button("Recarga gems_handful_099");
            Assert.AreEqual("Vincular NOVVIN", first.GetComponentInChildren<Text>().text);
            Assert.AreEqual("S/ 4,90", first.transform.parent.GetComponentsInChildren<Text>().Single(t => t.name == "Precio de Google Play").text);
            Assert.IsFalse(Button("Recarga gems_bag_199").interactable);
            Assert.AreNotSame(((Image)first.targetGraphic).sprite, ((Image)Button("Recarga gems_bag_199").targetGraphic).sprite);
            Capture("02-recargas");
            Press(first.name);
            Assert.That(Button("Confirmar acción del refugio").GetComponentInChildren<Text>().text, Does.Contain("NOVVIN"));
            Assert.AreEqual(0, _save.LoadLocal().gems);
            Press("Cancelar acción del refugio");
            _game.ApplyServerPurchaseEntitlements(new NovvinPurchaseEntitlementsDto { claimedFirstRechargeSkus = new[] { products[0].sku } });
            Assert.AreEqual("Bono ya utilizado", first.transform.parent.GetComponentsInChildren<Text>().Single(t => t.name == "Primera recarga").text);
            Assert.That(Button("Recarga " + products[1].sku).transform.parent.GetComponentsInChildren<Text>().Single(t => t.name == "Primera recarga").text, Does.Contain("300"));
            Press("Cerrar recarga");
            Assert.IsTrue(Button("Canjes del mercado").gameObject.activeInHierarchy);
        }

        [Test]
        public void OfferDetailsShowFixedContentsPermanentBenefitsAndInventoryCosts()
        {
            Press("Ver pack_welcome_099");
            Assert.IsTrue(Labels().Any(t => t.name == "Título del beneficio" && t.text == "300 gemas"));
            Assert.IsTrue(Labels().Any(t => t.name == "Título del beneficio" && t.text.Contains("de oro")));
            Assert.IsTrue(Labels().Any(t => t.name == "Título del beneficio" && t.text.Contains("Caballero Rayo")));
            Assert.IsFalse(Button("Comprar paquete tienda").interactable);
            Capture("03-bienvenida");
            Press("Cerrar paquete");
            Press("Ver pass_noads_299");
            Assert.IsTrue(Labels().Any(t => t.text == "Cofre de ausencia"));
            Assert.IsTrue(Labels().Any(t => t.text == "Reanimación"));
            Assert.IsTrue(Labels().Any(t => t.text.Contains("permanentes")));
            Capture("04-pase");
            Press("Cerrar paquete");
            Press("Canjes del mercado");
            Assert.IsTrue(Labels().Any(t => t.text.Contains("MATERIALES DE EVOLUCIÓN")));
            Assert.IsFalse(Labels().Any(t => t.text.Contains("% VALOR")));
            Capture("05-canjes");
        }
    }
}
