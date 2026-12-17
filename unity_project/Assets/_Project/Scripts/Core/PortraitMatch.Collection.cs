using System.Collections.Generic;
using CapyMergeDefense.Animation;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Collection / Bestiary tab, animated Gacha card reveal, Studio Settings
    /// (AudioMixer category volumes + 60/30 FPS Battery mode + Novvin official brand credit),
    /// and Honest Shop / Voluntary Rewarded Ad readiness panel.
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private RectTransform _collectionPanel;
        private RawImage _collectionPreview;
        private Text _collectionTitle, _collectionRarity, _collectionStats, _collectionBio;
        private readonly Dictionary<string, Text> _collectionLevelBadges = new Dictionary<string, Text>(8);
        private string _collectionSelectedId = "capi_archer";
        private GameObject _altarTokenCard;
        private readonly List<RawImage> _gachaCardSlots = new List<RawImage>(5);
        private readonly List<Text> _gachaCardNames = new List<Text>(5);
        private Text _musicVolLabel, _sfxVolLabel, _ambVolLabel, _fpsModeLabel;
        private int _displayMode;
        private int _effectsQuality;
        private Button _audioSettingsTab, _displaySettingsTab;
        private RectTransform _audioSettings, _displaySettings;
        private Text _effectsQualityLabel, _displayExplanation;

        private void CreateCollectionTab(RectTransform campBody)
        {
            _collectionPanel = Rect("Colección de capibaras", campBody, Vector2.zero, Vector2.zero);

            // Showcase box at top of Collection tab with LIVE frame-by-frame animation preview!
            RectTransform stageBox = HubCard("Vitrina", _collectionPanel, new Vector2(0, 310), new Vector2(928, 282), HubSlate, HubAccent);
            _collectionPreview = AddArt(Rect("PreviewAnimado", stageBox, new Vector2(-270, 0), new Vector2(214, 214)), null, Color.white);
            _collectionTitle = Label("NombreHéroe", stageBox, "", new Vector2(138, 92), new Vector2(540, 48), 40, Cream, true);
            _collectionRarity = Label("RarezaHéroe", stageBox, "", new Vector2(138, 42), new Vector2(540, 34), 26, GoldStar, true);
            _collectionStats = Label("StatsHéroe", stageBox, "", new Vector2(138, -8), new Vector2(552, 46), 23, NovvinAqua, true);
            _collectionBio = Label("BioHéroe", stageBox, "", new Vector2(138, -78), new Vector2(540, 82), 23, Parchment);

            // Long-term 4-Stage Card Evolution Panel cleanly positioned between Showcase & List
            CreateEvolutionBar(_collectionPanel, stageBox);

            // Scrollable grid of all selectable fighters
            _collectionLevelBadges.Clear();
            var list = VerticalHubList(_collectionPanel, "Lista de animales", new Vector2(0, -366),
                new Vector2(951, 616), ((_catalogOrder.Count + 3) / 4) * 238);
            for (int i = 0; i < _catalogOrder.Count; i++)
            {
                UnitCatalogEntry u = _catalogOrder[i];
                int col = i % 4;
                int row = i / 4;
                Vector2 pos = new Vector2(-350 + col * 234, -119 - row * 238);
                RectTransform card = HubCard("Tarjeta_" + u.unit_id, list, pos, new Vector2(213, 218),
                    HubSlate, RarityColor(u.rarity));
                card.anchorMin = card.anchorMax = new Vector2(.5f, 1f);
                card.anchoredPosition = pos;
                var face = card.GetComponent<Image>();
                AddRarityPortraitBadge(card, u.rarity, new Vector2(0, 14), new Vector2(138, 150));
                var art = AddArt(Rect("Retrato", card, new Vector2(0, 16), new Vector2(120, 120)), HeroPortrait(u.unit_id), Color.white);
                art.preserveAspect = true;
                bool premium = u.rarity is "Epic" or "Legendary" or "Mythic";
                face.raycastTarget = true;
                if (!premium)
                {
                    UnitProgress up = PlayerProgression.Find(_profile, u.unit_id);
                    var lvlLbl = Label("NivelBadge", card, (up?.level ?? 1).ToString(),
                        new Vector2(-56, 62), new Vector2(44, 34), 23, GoldStar, true);
                    AddLabelOutline(lvlLbl, PlumInk, 2);
                    _collectionLevelBadges[u.unit_id] = lvlLbl;
                }
                var lbl = Label("Etiqueta", card, ShortHeroName(u.unit_id), new Vector2(0, -78), new Vector2(174, 36), 24, Cream, true);
                AddLabelOutline(lbl, PlumInk, 2);

                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = face;
                card.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(btn);
                string capturedId = u.unit_id;
                btn.onClick.AddListener(() => { _audioManager?.PlaySfx("sfx_card_select", 0.8f); SelectCollectionHero(capturedId); });
            }

            SelectCollectionHero(_catalogOrder.Count > 0 ? _catalogOrder[0].unit_id : "capi_archer");
            _collectionPanel.gameObject.SetActive(false);
        }

        private void SelectCollectionHero(string unitId)
        {
            _collectionSelectedId = unitId;
            if (!_catalog.TryGetValue(unitId, out UnitCatalogEntry u)) return;
            UnitProgress prog = PlayerProgression.Find(_profile, unitId);
            int level = prog?.level ?? 1;
            int frags = prog?.fragments ?? 0;
            _previewEvolutionStage = PlayerProgression.EvolutionStage(_profile, unitId);
            foreach (var kv in _collectionLevelBadges)
            {
                UnitProgress p = PlayerProgression.Find(_profile, kv.Key);
                kv.Value.text = (p?.level ?? 1).ToString();
            }
            _collectionTitle.text = u.name;
            _collectionRarity.text = $"{RarityEs(u.rarity)}   ·   Nivel {level}   ·   {frags} fragmentos";
            _collectionRarity.color = RarityColor(u.rarity);
            string elemName = Combat.BattleElements.DisplayName(Combat.BattleElements.ForAbility(u.CombatAbility));
            _collectionStats.text = u.TacticalSupport ? $"[Apoyo] Daño {u.base_damage:0} · Alc. {u.attack_range:0.0}" : IsUnitAttacker(u)
                ? $"[{elemName}] Daño {u.base_damage:0} · {u.attack_interval:0.00}s · Alc. {u.attack_range:0.0}"
                : u.adjacent_attack_speed_bonus > 0
                    ? $"[{elemName} · Apoyo] +{Mathf.RoundToInt(u.adjacent_attack_speed_bonus * 100)}% vel. vecinos"
                    : $"[{elemName} · Economía] +{u.mana_generation_amount:0} Maná / {u.mana_generation_interval:0.0}s";
            if (unitId == "fenec" && IsUnitUnlocked(u))
            {
                _collectionBio.text = FennecPowerDescription(PlayerProgression.EvolutionStage(_profile, unitId));
                RefreshEvolutionPanel(unitId);
                return;
            }
            _collectionBio.text = IsUnitUnlocked(u) ? u.special_mechanic
                : $"{JourneyRules.DiscoveryHint(u.unit_id)} · {u.special_mechanic}";
            RefreshEvolutionPanel(unitId);
        }

        private void AnimateCollectionPreview(float now)
        {
            if (_collectionPanel == null || !_collectionPanel.gameObject.activeInHierarchy || _collectionPreview == null) return;
            if (PreviewActor(_collectionPreview, _collectionSelectedId, _previewEvolutionStage, now)) return;
            FrameStripLibrary.Strip strip = TryGetEvolutionStrip(_collectionSelectedId, _previewEvolutionStage)
                ?? _stripLib.Get(_collectionSelectedId + "_attack")
                ?? _stripLib.Get(_collectionSelectedId + "_walk");
            if (strip != null)
            {
                FrameStripLibrary.ApplyLoop(_collectionPreview, strip, now, 5.2f);
            }
            else
            {
                _collectionPreview.texture = HeroPortrait(_collectionSelectedId);
                _collectionPreview.uvRect = WholeImage;
            }
        }

        private void CreateGachaRevealRow(RectTransform altarPanel)
        {
            _returnToShards = MakeButton("Volver al canje", altarPanel, new Vector2(0, -634), new Vector2(780, 92), Moss,
                () => SetShardPanel(true), out var label);
            label.text = "Elegir fragmentos con oro";
            _returnToShards.gameObject.SetActive(false);
            _gachaCardSlots.Clear();
            _gachaCardNames.Clear();
            for (int i = 0; i < 5; i++)
            {
                float x = -336 + i * 168;
                RectTransform card = Rect("GachaCard_" + i, altarPanel, new Vector2(x, -315), new Vector2(154, 184));
                AddArt(Rect("Fondo", card, Vector2.zero, new Vector2(130, 158)), null, new Color32(36, 26, 54, 240));
                var art = AddArt(Rect("Art", card, new Vector2(0, 14), new Vector2(110, 110)), null, Color.white);
                art.preserveAspect = true;
                var frameObj = Rect("Marco", card, Vector2.zero, new Vector2(154, 184));
                var img = frameObj.gameObject.AddComponent<Image>();
                img.sprite = V2NineSlice("CardFrameEpic", new Vector4(48, 48, 48, 48));
                img.raycastTarget = false;
                var nm = Label("Nombre", card, "", new Vector2(0, -64), new Vector2(136, 30), 21, GoldStar, true);
                AddLabelOutline(nm, PlumInk, 1);
                card.gameObject.SetActive(false);
                _gachaCardSlots.Add(art);
                _gachaCardNames.Add(nm);
            }
        }

        private Button _returnToShards;

        private void SetShardPanel(bool show)
        {
            _altarTokenCard.SetActive(show);
            _buyFragment.gameObject.SetActive(show);
            _returnToShards.gameObject.SetActive(!show);
            if (!show) return;
            foreach (var art in _gachaCardSlots) art.transform.parent.gameObject.SetActive(false);
            _drawStatus.text = "Cada tirada da 3 fragmentos. Elige un héroe desbloqueado para canjear oro.";
        }

        private void ShowGachaRevealCards(List<UnitCatalogEntry> rewards)
        {
            SetShardPanel(rewards.Count == 0);
            for (int i = 0; i < _gachaCardSlots.Count; i++)
            {
                bool show = i < rewards.Count;
                _gachaCardSlots[i].transform.parent.gameObject.SetActive(show);
                if (!show) continue;
                UnitCatalogEntry r = rewards[i];
                _gachaCardSlots[i].texture = HeroPortrait(r.unit_id);
                _gachaCardNames[i].text = ShortHeroName(r.unit_id);
                _gachaCardNames[i].color = RarityColor(r.rarity);
            }
            _audioManager?.PlaySfx("sfx_chest_open", 0.95f);
        }

        private Slider _musicSlider, _effectsSlider, _ambienceSlider;

        private void CreateEnhancedSettings()
        {
            _displayMode = Mathf.Clamp(PlayerPrefs.GetInt("CAPY_DISPLAY_MODE",
                PlayerPrefs.GetInt("CAPY_BATTERY_SAVER", 0) == 0 ? 1 : 0), 0, 2);
            _effectsQuality = Mathf.Clamp(PlayerPrefs.GetInt("CAPY_EFFECTS_QUALITY", 1), 0, 2);
            ApplyPerformanceMode();

            _settingsPanel = HubDestination("Ajustes de Aguas de Junco", out var settings);
            AddHeaderRibbon(settings, "Ajustes", new Vector2(-34, 565), new Vector2(740, 114), 56);
            _audioSettingsTab = MakeButton("Ver ajustes de sonido", settings, new Vector2(-292, 404), new Vector2(276, 94),
                Moss, () => SwitchSettingsTab(0), out var audioTabLabel);
            audioTabLabel.text = "Sonido";
            _displaySettingsTab = MakeButton("Ver ajustes de pantalla", settings, new Vector2(0, 404), new Vector2(276, 94),
                DeepTeal, () => SwitchSettingsTab(1), out var displayTabLabel);
            displayTabLabel.text = "Pantalla";
            _accountSettingsTab = MakeButton("Ver ajustes de cuenta", settings, new Vector2(292, 404), new Vector2(276, 94),
                DeepTeal, () => SwitchSettingsTab(2), out var accountTabLabel);
            accountTabLabel.text = "Cuenta";

            _audioSettings = HubCard("Audio", settings, new Vector2(0, -15), new Vector2(883, 667), HubSlate, HubAccent);
            Label("Título", _audioSettings, "Volumen", new Vector2(-226, 244), new Vector2(320, 70), 51, Cream, true);
            MakeButton("Audio", _audioSettings, new Vector2(207, 242), new Vector2(363, 90), Moss, ToggleAudio, out _audioLabel);
            _audioLabel.resizeTextMaxSize = 35;
            _musicSlider = VolumeControl(_audioSettings, "Música", 91, out _musicVolLabel, volume =>
                _audioManager.SetVolumes(_audioManager.MasterVolume, volume, _audioManager.SfxVolume, _audioManager.AmbienceVolume));
            _effectsSlider = VolumeControl(_audioSettings, "Efectos", -56, out _sfxVolLabel, volume =>
                _audioManager.SetVolumes(_audioManager.MasterVolume, _audioManager.MusicVolume, volume, _audioManager.AmbienceVolume));
            _ambienceSlider = VolumeControl(_audioSettings, "Ambiente", -203, out _ambVolLabel, volume =>
                _audioManager.SetVolumes(_audioManager.MasterVolume, _audioManager.MusicVolume, _audioManager.SfxVolume, volume));

            _displaySettings = HubCard("Pantalla", settings, new Vector2(0, -15), new Vector2(883, 667), HubSlate, HubAmber);
            Label("Fluidez", _displaySettings, "Fotogramas por segundo", new Vector2(0, 225), new Vector2(792, 72), 48, Cream, true);
            MakeButton("ModoRendimiento", _displaySettings, new Vector2(0, 129), new Vector2(748, 98), Moss,
                ToggleBatterySaver, out _fpsModeLabel);
            _fpsModeLabel.resizeTextMaxSize = 42;
            _displayExplanation = Label("Explicación", _displaySettings, "", new Vector2(0, 26), new Vector2(782, 83), 31, Cream);
            Label("Detalle", _displaySettings, "Detalle de efectos", new Vector2(0, -82), new Vector2(785, 73), 45, Cream, true);
            MakeButton("Cambiar detalle", _displaySettings, new Vector2(0, -168), new Vector2(748, 97), Moss,
                CycleEffectsQuality, out _effectsQualityLabel);
            _effectsQualityLabel.resizeTextMaxSize = 42;
            Label("Descripción", _displaySettings, "Partículas, destellos y vibración del escenario.",
                new Vector2(0, -257), new Vector2(791, 65), 29, Cream);

            CreateAccountSettingsCard(settings);
            Label("Versión", settings, $"CAPY-BATTLE  ·  {Application.version}",
                new Vector2(0, -407), new Vector2(841, 54), 29, Cream);
            MakeButton("Repetir la guía de defensa", settings, new Vector2(0, -521), new Vector2(833, 91),
                DeepTeal, StartGuidedDefense, out var review);
            review.text = "Repetir la guía de defensa";
            AddClose("Cerrar ajustes", settings, 426, 565, () => _settingsPanel.gameObject.SetActive(false));
            SwitchSettingsTab(0);
            RefreshSettingsLabels();
        }

        private void SwitchSettings(bool display) => SwitchSettingsTab(display ? 1 : 0);

        private void SwitchSettingsTab(int tabIndex)
        {
            _audioSettings.gameObject.SetActive(tabIndex == 0);
            _displaySettings.gameObject.SetActive(tabIndex == 1);
            if (_accountSettings != null) _accountSettings.gameObject.SetActive(tabIndex == 2);
            _audioSettingsTab.interactable = tabIndex != 0;
            _displaySettingsTab.interactable = tabIndex != 1;
            if (_accountSettingsTab != null) _accountSettingsTab.interactable = tabIndex != 2;
            ApplyTabStyle(_audioSettingsTab, tabIndex == 0);
            ApplyTabStyle(_displaySettingsTab, tabIndex == 1);
            if (_accountSettingsTab != null) ApplyTabStyle(_accountSettingsTab, tabIndex == 2);
            if (tabIndex == 2) RefreshAccountSettingsView();
        }

        private Slider VolumeControl(Transform panel, string name, float y, out Text amount, System.Action<float> change)
        {
            var row = Rect(name, panel, new Vector2(0, y), new Vector2(746, 126));
            var title = Label("Nombre", row, name, new Vector2(-225, 27), new Vector2(290, 52), 39, Cream, true);
            title.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(title, PlumInk, 2);
            amount = Label("Volumen", row, "", new Vector2(288, 27), new Vector2(169, 52), 37, GoldStar, true);
            AddLabelOutline(amount, PlumInk, 2);
            var track = Rect("Control", row, new Vector2(0, -29), new Vector2(746, 52));
            var trackBg = Surface(track, new Color32(20, 17, 42, 245));
            trackBg.raycastTarget = true;
            var trackRim = track.gameObject.AddComponent<Outline>();
            trackRim.effectColor = new Color32(198, 152, 74, 200);
            trackRim.effectDistance = new Vector2(2, -2);
            var run = Rect("Recorrido", track, Vector2.zero, new Vector2(700, 34));
            var fill = Rect("Nivel", run, Vector2.zero, run.sizeDelta);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            Surface(fill, NovvinAqua);
            var handle = Rect("Mando", run, Vector2.zero, new Vector2(44, 44));
            var handleImage = Surface(handle, GoldStar);
            handleImage.raycastTarget = true;
            var handleRim = handle.gameObject.AddComponent<Outline>();
            handleRim.effectColor = PlumInk;
            handleRim.effectDistance = new Vector2(2, -2);
            var slider = track.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.minValue = 0;
            slider.maxValue = 10;
            slider.wholeNumbers = true;
            slider.onValueChanged.AddListener(value =>
            {
                if (_audioManager == null) return;
                change(value / slider.maxValue);
                RefreshSettingsLabels();
            });
            return slider;
        }

        private int DisplayLimit => Mathf.Clamp(Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value), 60, 144);

        private void ToggleBatterySaver()
        {
            _displayMode = (_displayMode + 1) % 3;
            PlayerPrefs.SetInt("CAPY_DISPLAY_MODE", _displayMode);
            PlayerPrefs.Save();
            ApplyPerformanceMode();
            RefreshSettingsLabels();
        }

        private void CycleEffectsQuality()
        {
            _effectsQuality = (_effectsQuality + 1) % 3;
            PlayerPrefs.SetInt("CAPY_EFFECTS_QUALITY", _effectsQuality);
            PlayerPrefs.Save();
            RefreshSettingsLabels();
        }

        private void ApplyPerformanceMode()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = _displayMode == 0 ? 30 : _displayMode == 1 ? 60 : DisplayLimit;
        }

        private void RefreshSettingsLabels()
        {
            if (_audioManager == null) return;
            if (_audioLabel != null) _audioLabel.text = _audioManager.Muted ? "Silenciado" : "Sonido activo";
            ShowVolume(_musicSlider, _musicVolLabel, _audioManager.MusicVolume);
            ShowVolume(_effectsSlider, _sfxVolLabel, _audioManager.SfxVolume);
            ShowVolume(_ambienceSlider, _ambVolLabel, _audioManager.AmbienceVolume);
            _fpsModeLabel.text = _displayMode switch
            {
                0 => "Ahorro · 30 FPS",
                1 => "Fluido · 60 FPS",
                _ => $"Pantalla · Hasta {DisplayLimit} FPS"
            };
            _displayExplanation.text = _displayMode == 2 ? "Límite según la frecuencia que informa tu pantalla." :
                "Toca para alternar entre 30, 60 y el límite de tu pantalla.";
            _effectsQualityLabel.text = _effectsQuality == 0 ? "Suave" : _effectsQuality == 1 ? "Equilibrado" : "Alto";
        }
        private static void ShowVolume(Slider slider, Text amount, float normalized)
        {
            if (slider == null || amount == null) return;
            slider.SetValueWithoutNotify(normalized * slider.maxValue);
            amount.text = $"{Mathf.RoundToInt(normalized * 100)}%";
        }
    }
}
