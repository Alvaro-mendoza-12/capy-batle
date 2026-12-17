using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RawImage _flightIsland, _airMailBird;
        private RectTransform _airMail, _mailGate;
        private Text _parcelValue, _gateHint;
        private int _precisePickups;
        private const float GateRadius = 66f;
        private bool IsPrecisionPickup => _routeLevel >= 2 && Mathf.Abs(_airMail.anchoredPosition.x) <= GateRadius;
        private float _deliveryStart;
        private bool _collectedDelivery;
        private AirLaneGraphic _lanes;
        private RectTransform _windRing;
        private Text _windHint, _contractLabel;
        private Button _contract;
        private int _windSlot = -1;
        private bool _windUsed, _stormSelected, _stormActive;
        private int _gusts, _stormGold;

        private void CreateAirfield()
        {
            _flightIsland = AddArt(Rect("Isla", _battleWorld, new Vector2(0,73), Vector2.one * 1082), FlightArt("Battlegrounds"), Color.white);
            _lanes = Rect("Rutas de vuelo", _battleWorld, Vector2.zero, Vector2.one * 1080).gameObject.AddComponent<AirLaneGraphic>();
        }

        // A single optional delivery passes above the formation, outside all twelve drag targets.
        private void CreateDelivery()
        {
            _mailGate = Rect("Puerta de entrega", _battleWorld, new Vector2(0, 409), new Vector2(224, 125));
            for (int side = -1; side <= 1; side += 2)
            {
                CompassMark(_mailGate, new Vector2(side * 91, 0), 30);
                Surface(Rect("Guía", _mailGate, new Vector2(side * 91, -31), new Vector2(5, 22)), FlightSun);
            }
            var gateTip = Rect("Ventana de entrega", _mailGate, Vector2.up * 67, new Vector2(292, 44));
            Plaque(gateTip, Finish.Hull);
            _gateHint = Label("Entrega precisa", gateTip, "", Vector2.zero, new Vector2(269, 39), 23, FlightSun, true);
            _mailGate.gameObject.SetActive(false);
            _airMail=Rect("Correo de maná",_battleWorld,Vector2.zero,new Vector2(143,108));
            var hit=_airMail.gameObject.AddComponent<Image>();
            hit.color=Color.clear;
            var catchMail=_airMail.gameObject.AddComponent<Button>();
            catchMail.targetGraphic=hit;
            catchMail.onClick.AddListener(CatchDelivery);
            _airMailBird=FlightIcon(_airMail,0,new Vector2(0,20),125);
            var note=Rect("Paquete",_airMail,new Vector2(0,-33),new Vector2(148,47));
            Plaque(note,Finish.Hull);
            _parcelValue = Label("Recoger",note,"+6 maná",Vector2.zero,new Vector2(131,45),26,FlightSun,true);
            _airMail.gameObject.SetActive(false);
        }

        private void TickDelivery()
        {
            if (_mode!=DefenseMode.Campaign || TwoTowers || _collectedDelivery) return;
            float age=_matchClock-_deliveryStart;
            bool visible=age>=0 && age<7f;
            if (_airMail.gameObject.activeSelf != visible) _airMail.gameObject.SetActive(visible);
            if (_routeLevel >= 2 && _mailGate.gameObject.activeSelf != visible) _mailGate.gameObject.SetActive(visible);
            if (!visible) return;
            float dir=(_routeLevel + _wave.currentWave)%2==0 ? 1 : -1;
            _airMail.anchoredPosition=new Vector2(dir*Mathf.Lerp(-301,301,age/7f),409+9*Mathf.Sin(age*4));
            _airMailBird.rectTransform.localScale=new Vector3(dir,1,1);
            RewardCel(_airMailBird,3,(int)(age*12));
            bool perfect = IsPrecisionPickup;
            string value = perfect ? "+10 maná" : "+6 maná";
            if (_parcelValue.text != value) _parcelValue.text = value;
            _parcelValue.color = perfect ? NovvinAqua : FlightSun;
            if (_routeLevel >= 2)
            {
                string hint = perfect ? "¡Ahora!   ·   Pulso −2 s" : age < 3.5f ? "Toca entre los sellos" : "Recoge el envío";
                if (_gateHint.text != hint) _gateHint.text = hint;
                _gateHint.color = perfect ? NovvinAqua : FlightSun;
            }
        }

        private void CatchDelivery()
        {
            if (!_playing || _matchPaused || _paused || _collectedDelivery || !_airMail.gameObject.activeInHierarchy) return;
            _collectedDelivery=true;
            _airMail.gameObject.SetActive(false);
            float before=_economy.currentMana;
            _mailGate.gameObject.SetActive(false);
            bool perfect = IsPrecisionPickup;
            if (perfect)
            {
                _precisePickups++;
                _pulseRemaining = Mathf.Max(0, _pulseRemaining - 2f);
                StageBurst(_airMail.anchoredPosition, FlightSun, 17);
            }
            _economy.AddMana(perfect ? 10 : 6);
            int gain=Mathf.RoundToInt(_economy.currentMana-before);
            RecordTelemetryManaGenerated(gain);
            StageBurst(_airMail.anchoredPosition,NovvinAqua,12);
            string reward = gain == 0 ? "Maná lleno" : $"+{gain} maná";
            SpawnFloatingText(_airMail.anchoredPosition, perfect ? "¡Preciso!  " + reward : reward, perfect ? FlightSun : Cream, 40, .8f, 1.2f);
            PlayCue(0);
            RefreshHud();
        }

        private void CreateWeatherVane(Transform seats)
        {
            _windRing = Rect("Corriente ascendente", seats, Vector2.zero, new Vector2(175,129));
            var beacon = Surface(_windRing, FlightSun);
            beacon.sprite=HarborSeal(); beacon.type=Image.Type.Simple;
            beacon.raycastTarget = false;
            var core = Rect("Núcleo",_windRing,Vector2.zero,new Vector2(159,113));
            var well=Surface(core,new Color32(25,115,124,255));
            well.sprite=HarborSeal(); well.type=Image.Type.Simple;
            _islandMill = FlightIcon(core, 9, Vector2.zero, 85);
            _islandMill.rectTransform.anchoredPosition = new Vector2(0, -2);
            var hint = Rect("Parte meteorológico", _battleWorld, new Vector2(0,-425),new Vector2(820,56));
            Surface(hint, FlightInk);
            _windHint = Label("Efecto del viento",hint,"",Vector2.zero,new Vector2(790,50),27,FlightSun,true);
        }

        private void ConfigureFlight(DefenseMode mode, DefenseMode climate)
        {
            if (_flightWeather == null)
            {
                _flightWeather = Weather(_battleWorld,FlightWeather.Sky.Meadow);
                _flightWeather.rectTransform.anchoredPosition = new Vector2(0,73);
            }
            _windSlot = -1;
            _gusts = _stormGold = _precisePickups = 0;
            _mailGate.gameObject.SetActive(false);
            _stormActive = mode == DefenseMode.Campaign && _stormSelected;
            _stormSelected = false;
            _battleBackdrop.texture = FlightArt("Sky");
            _battleBackdrop.color = new Color32(76,108,142,255);
            int region = mode == DefenseMode.Campaign ? JourneyRules.Region(_routeLevel) : 0;
            int biome = region>0 ? (region-1)%5 : 0;
            bool volcanic = biome >= 3 || mode == DefenseMode.EclipseTower || mode == DefenseMode.BossRush || mode == DefenseMode.LaneSiege;
            bool cold = !volcanic && climate == DefenseMode.Frost;
            bool jungle = climate == DefenseMode.Jungle || mode == DefenseMode.Flood;
            _flightIsland.uvRect = new Rect(volcanic || cold ? .504f : .004f,
                volcanic || jungle ? .004f : .529f, .492f, volcanic || jungle ? .515f : .467f);
            _flightWeather.sky = _stormActive ? FlightWeather.Sky.Gale
                : volcanic ? FlightWeather.Sky.Cinders : cold ? FlightWeather.Sky.Alpine
                : jungle ? FlightWeather.Sky.Canopy : FlightWeather.Sky.Meadow;
            _flightIsland.color = _stormActive ? new Color32(183,183,237,255)
                : mode == DefenseMode.Campaign ? CampaignPalette(climate)
                : climate == DefenseMode.Desert ? new Color32(255,199,144,255) : Color.white;
            _airMail.gameObject.SetActive(false);
            _wave.waypoints = FlightRoute.Build(_routeLevel);
            _portal.anchoredPosition = _wave.waypoints[0]*100;
            _crystal.anchoredPosition = _wave.waypoints[_wave.waypoints.Count-1]*100;
            _lanes.Draw(IsWaveCardsMode ? FrontlineTrails : TwoTowers ? TowerTrails : new[] { _wave.waypoints });
            _windHint.transform.parent.gameObject.SetActive(mode == DefenseMode.Campaign);
            _windRing.gameObject.SetActive(mode == DefenseMode.Campaign);
        }

        private void StartWind(int wave)
        {
            if (_mode != DefenseMode.Campaign) return;
            _deliveryStart=_matchClock + 3f;
            _collectedDelivery=false;
            _mailGate.gameObject.SetActive(false);
            _airMail.gameObject.SetActive(false);
            _windSlot = FlightRoute.WindSlot(_routeLevel, wave);
            _windUsed = false;
            _windRing.anchoredPosition = SlotCenter(_windSlot) + Vector2.down * 8;
            _windRing.GetComponent<Image>().color = FlightSun;
            _windHint.text = (_stormActive ? "TEMPESTAD   /   " : "") + "Molino   ·   +25% ritmo   /   Fusiona aquí para frenar al grupo";
            RecalculateSupport();
        }

        private void ReleaseGust(int destination)
        {
            if (!_playing || destination != _windSlot || _windUsed || _mode != DefenseMode.Campaign) return;
            _windUsed = true;
            ++_gusts;
            foreach (var enemy in _targets)
                if (enemy != null && enemy.gameObject.activeSelf) enemy.ApplySlow(.45f, 3f);
            _economy.AddMana(8);
            RecordTelemetryManaGenerated(8);
            _windHint.text = $"Ráfagas  ×{_gusts}    /    +8 maná    ·    Molino activo hasta la próxima oleada";
            _windRing.GetComponent<Image>().color = NovvinAqua;
            StageBurst(SlotCenter(destination), NovvinAqua, 14);
            SpawnFloatingText(SlotCenter(destination) + Vector2.up * 94, "¡Ráfaga!   +8", FlightSun, 34, .95f, 1.3f);
        }

        private void ChooseContract(bool storm)
        {
            _stormSelected = storm;
            ApplyButtonSkin(_contract, storm ? "BtnCoral" : "TabInactive");
            _contractLabel.text = storm
                ? "Tempestad activa   /   +2 por oleada   ·   +15% vida   ·   +30% oro"
                : "Activar Tempestad    /    +30% de oro por victoria";
        }
    }
}
