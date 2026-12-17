using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RawImage _flightIsland;
        private AirLaneGraphic _lanes;
        private RectTransform _windRing;
        private Text _windHint, _contractLabel;
        private Button _contract;
        private int _windSlot = -1;
        private bool _windUsed, _stormSelected, _stormActive;
        private int _gusts, _stormGold;

        private void CreateAirfield()
        {
            _flightIsland = AddArt(Rect("Isla", _battleWorld, new Vector2(0,73), Vector2.one * 1082), FlightArt("Meadow"), Color.white);
            _lanes = Rect("Rutas de vuelo", _battleWorld, Vector2.zero, Vector2.one * 1080).gameObject.AddComponent<AirLaneGraphic>();
        }

        private void CreateWeatherVane(Transform seats)
        {
            _windRing = Rect("Corriente ascendente", seats, Vector2.zero, new Vector2(175,129));
            var beacon = Surface(_windRing, FlightSun);
            beacon.raycastTarget = false;
            var core = Rect("Núcleo",_windRing,Vector2.zero,new Vector2(159,113));
            Surface(core,new Color32(25,115,124,255));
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
            _gusts = _stormGold = 0;
            _stormActive = mode == DefenseMode.Campaign && _stormSelected;
            _stormSelected = false;
            _battleBackdrop.texture = FlightArt("Sky");
            _battleBackdrop.color = new Color32(76,108,142,255);
            int region = mode == DefenseMode.Campaign ? JourneyRules.Region(_routeLevel) : 0;
            _flightIsland.texture = FlightArt(region >= 4 || mode == DefenseMode.EclipseTower || mode == DefenseMode.BossRush
                ? "Eclipse" : climate == DefenseMode.Frost ? "Ice" : "Meadow");
            _flightWeather.sky = _stormActive ? FlightWeather.Sky.Gale
                : region >= 4 || mode == DefenseMode.EclipseTower ? FlightWeather.Sky.Cinders
                : climate == DefenseMode.Frost ? FlightWeather.Sky.Alpine
                : climate == DefenseMode.Jungle ? FlightWeather.Sky.Canopy : FlightWeather.Sky.Meadow;
            _flightIsland.color = _stormActive ? new Color32(183,183,237,255)
                : mode == DefenseMode.Campaign ? CampaignPalette(climate)
                : climate == DefenseMode.Desert ? new Color32(255,199,144,255) : Color.white;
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
