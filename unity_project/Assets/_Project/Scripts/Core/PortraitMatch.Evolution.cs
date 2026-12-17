using System.Collections.Generic;
using CapyMergeDefense.Animation;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Four pixel costumes plus the ancestral progression aura.
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private Text _evoStageTitle, _evoRequirement, _evoEssenceText, _evoButtonLabel;
        private int _previewEvolutionStage;
        private Button _evolveButton;
        private RawImage _collectionEvoAura;
        private readonly Image[] _evoPips = new Image[5];
        private readonly Dictionary<string, FrameStripLibrary.Strip> _evoStrips = new Dictionary<string, FrameStripLibrary.Strip>(16);

        private static readonly Color[] EvoAuraColors =
        {
            new Color(0f, 0f, 0f, 0f),                      // Stage I: Básico
            new Color(0.22f, 0.88f, 0.86f, 0.42f),          // Stage II: Capa / Novvin Aqua
            new Color(0.68f, 0.36f, 1.00f, 0.52f),          // Stage III: Sombrero / Amatista
            new Color(1.00f, 0.80f, 0.24f, 0.68f),          // Stage IV: Supercapibara Ascendido / Oro Solar
            new Color(0.95f, 0.42f, 1.00f, 0.82f)           // Stage V: Guardián Ancestral / Astral Mítico
        };

        internal static string EvolutionStageRoman(int stage) => stage switch
        {
            1 => "II",
            2 => "III",
            3 => "IV",
            >= 4 => "V",
            _ => "I"
        };

        internal static string EvolutionStageTitle(string unitId, int stage)
        {
            stage = Mathf.Clamp(stage, 0, PlayerProgression.MaxEvolutionStage);
            if (stage >= 4)
            {
                return unitId switch
                {
                    "fenec" => "Etapa V · Espíritu Ancestral del Sol",
                    "capi_frost" => "Etapa V · Guardián Ancestral del Glaciar",
                    "capi_archer" => "Etapa V · Arquero Ancestral del Eclipse",
                    "capi_pyro" => "Etapa V · Fénix Ancestral del Volcán",
                    "capi_alchemist" => "Etapa V · Oráculo Ancestral del Manantial",
                    "capi_wind_totem" => "Etapa V · Sinfonía Ancestral del Junco",
                    "capi_lightning" => "Etapa V · Soberano Ancestral del Rayo",
                    "capi_seismic_golem" => "Etapa V · Monolito Ancestral de Basalto",
                    "capi_solar_valkyrie" => "Etapa V · Valquiria Ancestral del Eclipse",
                    _ => "Etapa V · Guardián Ancestral Mítico"
                };
            }
            return unitId switch
            {
                "fenec" => stage switch
                {
                    0 => "Etapa I · Cachorro de la duna",
                    1 => "Etapa II · Vigía de la brasa",
                    2 => "Etapa III · Guardián de dos colas",
                    _ => "Etapa IV · Espíritu de las brasas"
                },
                "capi_frost" => stage switch
                {
                    0 => "Etapa I · Aprendiz del Bastón",
                    1 => "Etapa II · Hechicero de Capa Azul",
                    2 => "Etapa III · Mago de Sombrero Glacial",
                    _ => "Etapa IV · Supercapibara Glacial Ascendido"
                },
                "capi_archer" => stage switch
                {
                    0 => "Etapa I · Arquero de Bambú Básico",
                    1 => "Etapa II · Explorador de Capa Verde",
                    2 => "Etapa III · Cazador de Penacho Real",
                    _ => "Etapa IV · Supercapibara Arquero Dorado"
                },
                "capi_pyro" => stage switch
                {
                    0 => "Etapa I · Chispa del Farol",
                    1 => "Etapa II · Piromante de Manto Carmesí",
                    2 => "Etapa III · Maestro de Corona Ígnea",
                    _ => "Etapa IV · Supercapibara Fénix Termal"
                },
                "capi_alchemist" => stage switch
                {
                    0 => "Etapa I · Aprendiz de Matraz",
                    1 => "Etapa II · Boticario de Capa Violeta",
                    2 => "Etapa III · Alquimista de Birrete Arcano",
                    _ => "Etapa IV · Supercapibara Sabio del Manantial"
                },
                "capi_wind_totem" => stage switch
                {
                    0 => "Etapa I · Bardo de Hoja Joven",
                    1 => "Etapa II · Juglar de Capa de Brisa",
                    2 => "Etapa III · Maestro de Corona Floral",
                    _ => "Etapa IV · Supercapibara Sinfonía Viva"
                },
                "capi_lightning" => stage switch
                {
                    0 => "Etapa I · Escudero de Chispa",
                    1 => "Etapa II · Caballero de Capa Eléctrica",
                    2 => "Etapa III · Paladín de Yelmo Tormenta",
                    _ => "Etapa IV · Supercapibara Señor del Rayo"
                },
                "capi_seismic_golem" => stage switch
                {
                    0 => "Etapa I · Guardián de Roca",
                    1 => "Etapa II · Coloso de Manto de Musgo",
                    2 => "Etapa III · Titán de Corona Rúnica",
                    _ => "Etapa IV · Supercapibara Monolito Ancestral"
                },
                "capi_solar_valkyrie" => stage switch
                {
                    0 => "Etapa I · Mensajera del Alba",
                    1 => "Etapa II · Valquiria de Manto Solar",
                    2 => "Etapa III · Serafín de Diadema Áurea",
                    _ => "Etapa IV · Supercapibara Radiante Suprema"
                },
                _ => stage switch
                {
                    0 => "Etapa I · Combatiente Básico",
                    1 => "Etapa II · Guardián con Capa",
                    2 => "Etapa III · Maestro Coronado",
                    _ => "Etapa IV · Forma Ascendida"
                }
            };
        }

        private FrameStripLibrary.Strip TryGetEvolutionStrip(string unitId, int stage)
        {
            if (stage <= 0) return null;
            string key = VisualStem(unitId, stage);
            var attack = _stripLib.Get(key + "_attack");
            if (attack != null) return attack;
            if (_evoStrips.TryGetValue(key, out var cached)) return cached;
            Texture2D tex = StoryImage("Evolutions/" + key);
            if (tex == null)
            {
                _evoStrips[key] = null;
                return null;
            }
            int frames = Mathf.Clamp(Mathf.RoundToInt(tex.width / (float)Mathf.Max(1, tex.height)), 1, 8);
            var strip = new FrameStripLibrary.Strip { Texture = tex, FrameCount = frames };
            _evoStrips[key] = strip;
            return strip;
        }

        private void CreateEvolutionBar(RectTransform collectionPanel, RectTransform stageBox)
        {
            // Subtle radiant evolution aura behind the Collection showcase portrait
            _collectionEvoAura = AddArt(Rect("AuraEvolucionVitrina", stageBox, new Vector2(-270, 0), new Vector2(236, 236)),
                _pulseTexture ?? CreateRingTexture(), Color.clear);
            _collectionEvoAura.transform.SetSiblingIndex(0);

            // Dedicated Evolution Card centered between Vitrina (y=340) and Scroll List (y=-340)
            var evoCard = HubCard("Panel de evolución", collectionPanel, new Vector2(0, 62), new Vector2(928, 178), HubSlate, HubAmber);
            _evoStageTitle = Label("EtapaEvolucion", evoCard, "", new Vector2(-108, 48), new Vector2(572, 42), 29, GoldStar, true);
            _evoStageTitle.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(_evoStageTitle, PlumInk, 2);
            _evoEssenceText = Label("SaldoEsencias", evoCard, "", new Vector2(286, 48), new Vector2(236, 38), 25, NovvinAqua, true);
            _evoEssenceText.alignment = TextAnchor.MiddleRight;
            AddLabelOutline(_evoEssenceText, PlumInk, 2);

            // 5 visual stage progression pips (I -> II -> III -> IV -> V)
            for (int i = 0; i < 5; i++)
            {
                var pip = Rect("EtapaPip_" + i, evoCard, new Vector2(-366 + i * 64, -2), new Vector2(58, 50));
                int previewStage = i;
                _evoPips[i] = Surface(pip, HubCoal);
                var step = pip.gameObject.AddComponent<Button>();
                step.targetGraphic = _evoPips[i];
                step.onClick.AddListener(() =>
                {
                    _previewEvolutionStage = previewStage;
                    RefreshEvolutionPanel(_collectionSelectedId);
                });
                Label("Num", pip, EvolutionStageRoman(i), Vector2.zero, new Vector2(50, 30), 21, Cream, true);
            }

            _evoRequirement = Label("RequisitosEvolucion", evoCard, "", new Vector2(-108, -52), new Vector2(572, 40), 22, Parchment);
            _evoRequirement.alignment = TextAnchor.MiddleLeft;

            _evolveButton = MakeButton("Evolucionar carta", evoCard, new Vector2(296, -24), new Vector2(254, 80),
                Saffron, TryEvolveSelectedHero, out _evoButtonLabel);
            _evoButtonLabel.text = "Evolucionar";
            _evoButtonLabel.resizeTextMaxSize = 30;
        }

        private void RefreshEvolutionPanel(string unitId)
        {
            if (_evoStageTitle == null || _profile == null) return;
            UnitProgress prog = PlayerProgression.Find(_profile, unitId);
            int stage = Mathf.Clamp(prog?.evolutionStage ?? 0, 0, PlayerProgression.MaxEvolutionStage);
            int level = prog?.level ?? 1;
            int frags = prog?.fragments ?? 0;

            string title = EvolutionStageTitle(unitId, _previewEvolutionStage);
            if (_actors != null)
                foreach (var actor in _actors)
                    if (actor.id == unitId && _previewEvolutionStage < actor.titles.Length)
                    {
                        title = $"Etapa {EvolutionStageRoman(_previewEvolutionStage)} · {actor.titles[_previewEvolutionStage]}";
                        break;
                    }
            _evoStageTitle.text = _previewEvolutionStage == stage ? title : $"Vista previa · {title}";
            _evoEssenceText.text = $"Esencias: {_profile.evolutionEssence}";

            for (int i = 0; i < _evoPips.Length; i++)
            {
                if (_evoPips[i] == null) continue;
                _evoPips[i].color = i == _previewEvolutionStage ? Moss : i <= stage ? DeepTeal : new Color32(34, 44, 56, 220);
            }

            if (_collectionEvoAura != null)
                _collectionEvoAura.color = EvoAuraColors[_previewEvolutionStage];

            if (stage >= PlayerProgression.MaxEvolutionStage)
            {
                _evoRequirement.text = $"Evolución máxima · +{Mathf.RoundToInt((PlayerProgression.EvolutionPowerMultiplier(stage) - 1f) * 100)}% poder · Alcance y cadencia ascendidos";
                _evolveButton.interactable = false;
                _evolveButton.transition = Selectable.Transition.None;
                ApplyButtonSkin(_evolveButton, "BtnGold", Color.white, darkText: true);
                _evoButtonLabel.text = "Ascendido";
                return;
            }

            _catalog.TryGetValue(unitId, out var catEntry);
            string rarity = catEntry?.rarity ?? "Common";
            int reqLv = PlayerProgression.EvolutionRequiredLevel(stage);
            int reqFrag = PlayerProgression.EvolutionFragmentCost(stage, rarity);
            long reqGold = PlayerProgression.EvolutionGoldCost(stage, rarity);
            int reqEss = PlayerProgression.EvolutionEssenceCost(stage, rarity);
            int reqFruit = PlayerProgression.EvolutionFruitCost(stage, rarity);
            int reqNectar = PlayerProgression.EvolutionNectarCost(stage, rarity);
            int food = _profile.journey?.food ?? 0;
            int nectar = _profile.commercial?.ascensionNectar ?? 0;
            int nextBonus = Mathf.RoundToInt((PlayerProgression.EvolutionPowerMultiplier(stage + 1) - 1f) * 100);
            string nectarPart = reqNectar > 0 ? $" · {nectar}/{reqNectar} néctar" : "";
            _evoRequirement.text = $"Siguiente (+{nextBonus}%): Nv {level}/{reqLv} · {frags}/{reqFrag} frag · {food}/{reqFruit} frut{nectarPart} · {reqGold:N0} oro · {reqEss} esenc.";
            if (unitId == "fenec")
                _evoRequirement.text += $" · {_profile.journey.fennecWins}/{PlayerProgression.FennecRequiredWins(stage)} victorias";
            _profile.gold = _economy.permanentGold;
            bool canEvolve = catEntry != null && IsUnitUnlocked(catEntry) && PlayerProgression.CanEvolve(_profile, unitId, rarity);
            _evolveButton.interactable = canEvolve;
            _evolveButton.transition = Selectable.Transition.None;
            ApplyButtonSkin(_evolveButton, canEvolve ? "BtnGold" : "TabInactive",
                canEvolve ? Color.white : new Color32(182, 184, 210, 220), darkText: canEvolve);
            _evoButtonLabel.text = $"Evolucionar {EvolutionStageRoman(stage + 1)}";
        }

        internal void TryEvolveSelectedHero()
        {
            if (_playing || string.IsNullOrEmpty(_collectionSelectedId)) return;
            _profile.gold = _economy.permanentGold;
            if (!_catalog.TryGetValue(_collectionSelectedId, out var catEntry) || !IsUnitUnlocked(catEntry)) return;
            string rarity = catEntry?.rarity ?? "Common";
            int prevStage = PlayerProgression.EvolutionStage(_profile, _collectionSelectedId);
            long goldSpent = PlayerProgression.EvolutionGoldCost(prevStage, rarity);
            int fruitsSpent = PlayerProgression.EvolutionFruitCost(prevStage, rarity);
            if (!PlayerProgression.TryEvolve(_profile, _collectionSelectedId, rarity)) return;
            _economy.permanentGold = _profile.gold;
            GrantSeasonXp(60);
            RecordMissionUpgrade();
            RecordTelemetryUpgrade(goldSpent, fruitsSpent, isEvolution: true);
            SaveProfile();
            _audioManager?.PlaySfx("sfx_victory", 0.90f, 0.04f);
            SelectCollectionHero(_collectionSelectedId);
            RefreshCamp();
            RefreshHud();
        }

        private void ApplyBattleUnitEvolutionVisual(UnitView slot, string unitId)
        {
            if (slot == null) return;
            int stage = PlayerProgression.EvolutionStage(_profile, unitId);
            if (slot.RarityRing != null && stage > 0)
            {
                Color c = EvoAuraColors[stage];
                c.a = Mathf.Max(c.a, 0.72f);
                slot.RarityRing.color = c;
            }
            if (slot.Rank != null)
            {
                if (stage > 0) slot.Rank.text = $"R{slot.Unit.rank} · {EvolutionStageRoman(stage)}";
                slot.Rank.color = stage >= 3 ? GoldStar : stage == 2 ? Lilac : stage == 1 ? NovvinAqua : Color.clear;
            }
            var evoStrip = TryGetEvolutionStrip(unitId, stage);
            if (evoStrip != null)
            {
                slot.IdleStrip = _stripLib.Get(VisualStem(unitId, stage) + "_idle");
                slot.AttackStrip = evoStrip;
                FrameStripLibrary.ApplyFrame(slot.Art, slot.IdleStrip ?? evoStrip, 0);
            }
        }
    }
}
