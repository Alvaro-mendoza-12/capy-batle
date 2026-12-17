using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private Texture2D _bannerFade;
        private Text _defensePurse;
        private RectTransform _chartHeader, _chartFooter;
        private Rect _chartUv;

        private void ShadeBanner(RectTransform card, Vector2 size)
        {
            if (_bannerFade == null)
            {
                _bannerFade = new Texture2D(128, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < 128; i++)
                {
                    float strength = Mathf.SmoothStep(.96f, 0, Mathf.InverseLerp(.42f, .74f, i / 127f));
                    Color color = new Color(.018f, .079f, .167f, strength);
                    _bannerFade.SetPixel(i, 0, color);
                    _bannerFade.SetPixel(i, 1, color);
                }
                _bannerFade.Apply(false, true);
            }
            AddArt(Rect("Velo de lectura", card, Vector2.zero, size), _bannerFade, Color.white);
        }

        private RawImage Medal(Transform parent, int index, Vector2 at, float size)
        {
            var ring = Rect("Insignia", parent, at, Vector2.one * size);
            var cutout = ring.gameObject.AddComponent<Image>();
            cutout.sprite = HarborSeal();
            cutout.raycastTarget = false;
            ring.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var icon = AddArt(Rect("Esmalte", ring, Vector2.zero, Vector2.one * size), FlightArt("Insignia"), Color.white);
            icon.uvRect = new Rect(index % 4 * .25f + .003f, (3 - index / 4) * .25f + .003f, .244f, .244f);
            return icon;
        }

        // Common chrome remains at the safe edges. Intermediate cards share available space
        // without rescaling text, input targets, or the circular artwork.
        private void BindVoyageLayout()
        {
            foreach (var root in new[] { _routesPanel, _festivalPanel })
                foreach (RectTransform child in root)
                    if (child.anchoredPosition.y > 550 || child.anchoredPosition.y < -680)
                        PinPortraitEdge(child, child.anchoredPosition.y > 0);
            foreach (var root in new[] { _regularBattles, _seasonEvents, _biomeEvents })
                foreach (RectTransform child in root)
                    PlaceBetweenEdges(child, Mathf.Clamp((child.anchoredPosition.y + 68f) / 520f, -1, 1));

            StretchPortraitBand((RectTransform)_orchardList.parent, 424, 312, 1179, 3200);
            StretchPortraitBand((RectTransform)_specialBattles.GetChild(0), 424, 312, 1179, 3200);
            // Our arena stays in world space. Only the readout and input trays follow the safe edges.
            foreach (RectTransform hud in _battle)
            {
                float y = hud.anchoredPosition.y;
                if (y >= 590 || hud == _towerHud || hud == _duelHud || hud == _siegeHud)
                    PinPortraitEdge(hud,true);
                else if (y <= -490 || hud == _classicControlsRoot)
                    PinPortraitEdge(hud,false);
            }
            _defensePurse = Label("Premios de defensa", _routesPanel, "", new Vector2(-46,706),
                new Vector2(890,48), 27, Mint, true);
            AddLabelOutline(_defensePurse, PlumInk, 2);
            PinPortraitEdge(_defensePurse.rectTransform, true);
            FitChartToDevice();
        }

        private int FlightObjectiveProgress => JourneyRules.Objective(_routeLevel) switch
        {
            JourneyRules.Bonus.Guard => TwoTowers ? _towerHealth[0] + _towerHealth[1] : _wave.crystalLives,
            JourneyRules.Bonus.Courier => _precisePickups,
            JourneyRules.Bonus.Wind => _gusts,
            JourneyRules.Bonus.Combo => _matchElementalCombos,
            _ => _matchSupremeMerges
        };

        private void FitChartToDevice()
        {
            if (_chart == null || _mapLandscape == null || _chartHeader == null) return;
            var safe = CurrentPortraitSafeBounds();
            float expansion = Mathf.Max(0, safe.height - 1920);
            _chart.Expand(expansion);
            for (int i = 0; i < _mapNodes.Length; ++i)
                if (_mapNodes[i] != null) ((RectTransform)_mapNodes[i].transform).anchoredPosition = _chart.stops[i];
            if (_chartUv.width <= 0) return;
            var cover = _mapLandscape.rectTransform;
            ResizePortraitCover(cover, null);
            float aspect = cover.sizeDelta.x / cover.sizeDelta.y * (1920f / 1080);
            var crop = _chartUv.size * Vector2.Min(Vector2.one, new Vector2(aspect, 1 / aspect));
            _mapLandscape.uvRect = new Rect(_chartUv.center - crop * .5f, crop);
        }

        private RectTransform VoyageHeader(RectTransform page, string title, string closeName,
            UnityEngine.Events.UnityAction close, int scene)
        {
            page.GetComponent<JuncoScreen>().AlignCloseToTop = false;
            var head = Rect("Cabecera de expedición", page, Vector2.zero, Vector2.zero);
            PinPortraitEdge(head, true);
            AddHeaderRibbon(head, title, new Vector2(-50,810), new Vector2(815,124), 48);
            AddClose(closeName, head, 443, 810, close);
            var view = HubCard("Paisaje de la ruta", head, new Vector2(0,555), new Vector2(975,306), HubSlate, HubAmber);
            Postcard(view,"Horizon",1,6,scene,Vector2.zero,new Vector2(953,283),FlightWeather.Sky.Meadow);
            var dock = HubCard("Tesoro de expedición",page,new Vector2(0,-589),new Vector2(961,489),HubSlate,HubAmber);
            PinPortraitEdge(dock, false);
            Medal(dock,8,new Vector2(-343,127),159);
            return dock;
        }

        private void VoyagePlay(RectTransform dock, RectTransform layer, string key)
        {
            MakeButton(key,dock,new Vector2(0,-142),new Vector2(856,113),Moss,() =>
            {
                layer.gameObject.SetActive(false);
                ShowHubPage(HubPage.Battles);
                SwitchBattleList(false);
            }, out var action);
            SetHubAction(action,"Elegir una aventura");
        }
    }
}
