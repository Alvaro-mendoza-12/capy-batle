using System;
using System.Collections.Generic;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using CapyMergeDefense.Grid;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Commercial Production Ecosystem (v1.4.0):
    /// 1. Local League Duel ("Duelo de Liga") against a scripted rival with pressure sends and a local trophy ladder.
    /// 2. PvZ-inspired "Asedio Solar" (3-lane barricades + tappable glowing Solar Mana Orbs!).
    /// 3. 30-Day Season Pass ("Pase del Santuario" — 10 long-term tiers with Gold, Gems, Essences & Skins).
    /// 4. Unlockable Capybara Skins ("Clásico", "Guardia Novvin", "Invernal", "Dorado Solar").
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private const int SeasonMaxTier = 10;
        private const int SeasonXpPerTier = 100;
        private const int ArenaDuelWaves = 5;
        private const float FirstRivalPressureSeconds = 14f;
        private const float RivalPressureSeconds = 15f;
        private const int LaneSiegeWaves = 5;
        private const int DailyLeagueEssenceCap = 3;

        private static readonly string[] SkinNames =
        {
            "Clásico de Junco",
            "Guardia Real Novvin",
            "Abriguito Invernal",
            "Dorado del Manantial"
        };

        private static readonly string[] SkinUnlockHints =
        {
            "Inicial",
            "150 trofeos o Pase Nv 2",
            "Valle nevado o Pase Nv 4",
            "400 trofeos o Pase Nv 6"
        };

        private static readonly Color[] SkinTints =
        {
            Color.white,
            new Color(0.68f, 0.98f, 1.00f, 1f),
            new Color(0.76f, 0.86f, 1.00f, 1f),
            new Color(1.00f, 0.88f, 0.56f, 1f)
        };

        private static readonly (string Name, int Trophies)[] LeagueRivals =
        {
            ("Aprendiz Loto", 60),
            ("Capitán Yuzu", 180),
            ("Lady Amatista", 420),
            ("Maestro Bambú", 860),
            ("Oráculo Novvin", 1560)
        };

        private RectTransform _leagueEvents;
        private Button _leagueTab;
        private Text _leagueSummary, _leagueBoardText, _seasonStatus, _seasonClaimLabel;
        private Button _seasonClaimButton;
        private RectTransform _seasonBarFill;
        private readonly Button[] _skinButtons = new Button[4];
        private readonly Text[] _skinButtonLabels = new Text[4];

        // Live Arena Duel HUD state
        private RectTransform _duelHud;
        private RectTransform _rivalHpFill;
        private Text _duelRivalName, _duelScoreText, _rivalPressureLabel;
        private float _rivalHp = 100f;
        private float _rivalPressureTimer = FirstRivalPressureSeconds;
        private int _lastRivalPressureSeconds = -1;
        private string _currentRivalName = "Capitán Yuzu";
        private int _duelTrophyDelta;
        private int _duelEssenceEarned;

        // Live Solar Lane Siege HUD & Tappable Mana Orbs (PvZ mechanic!)
        private RectTransform _siegeHud;
        private readonly Text[] _barricadeLabels = new Text[3];
        private readonly int[] _barricadeLives = { 3, 3, 3 };
        private Button _solarOrbButton;
        private RectTransform _solarOrbRect;
        private float _solarOrbSpawnTimer = 5.5f;
        private float _solarOrbDespawnTimer;

        internal bool IsArenaDuelMode => _mode == DefenseMode.ArenaDuel;
        internal bool IsLaneSiegeMode => _mode == DefenseMode.LaneSiege;
        internal int BarricadeLife(int lane) => (uint)lane < 3 ? _barricadeLives[lane] : 0;
        internal float RivalHealthPercent => Mathf.Clamp01(_rivalHp / 100f);

        internal static string LeagueNameFor(int trophies) => trophies switch
        {
            >= 1500 => "Leyenda Novvin",
            >= 800 => "Liga Amatista",
            >= 400 => "Liga Oro",
            >= 150 => "Liga Plata",
            _ => "Liga Bronce"
        };

        private void CreateCompetitiveBattleHud()
        {
            // 1. Competitive Duel Bar (sits cleanly at y=668 replacing Gold chip area in ArenaDuel)
            _duelHud = Rect("HUD Duelo de Liga", _battle, Vector2.zero, Vector2.zero);
            var rivalCard = FramedPlate("Rival de Liga", _duelHud, new Vector2(246, 671), new Vector2(450, 82), Ink, NovvinViolet);
            _duelRivalName = Label("NombreRival", rivalCard, "Rival", new Vector2(0, 17), new Vector2(390, 34), 24, GoldStar, true);
            var barBg = Rect("BarraRivalBg", rivalCard, new Vector2(-96, -17), new Vector2(205, 14));
            AddArt(barBg, null, new Color32(34, 24, 56, 255));
            _rivalHpFill = Rect("BarraRivalFill", barBg, Vector2.zero, Vector2.zero);
            _rivalHpFill.anchorMin = Vector2.zero;
            _rivalHpFill.anchorMax = Vector2.up;
            _rivalHpFill.pivot = new Vector2(0, 0.5f);
            AddArt(_rivalHpFill, null, Clay);
            _rivalPressureLabel = Label("Próximo ataque del rival", rivalCard, "", new Vector2(109, -16),
                new Vector2(186, 32), 22, Cream, true);
            _duelScoreText = Label("PresionDuelo", _duelHud, "", new Vector2(0, 598), new Vector2(720, 36), 24, NovvinAqua, true);
            AddLabelOutline(_duelScoreText, PlumInk, 2);
            _duelHud.gameObject.SetActive(false);

            // 2. PvZ-style Solar Lane Siege Barricade HUD + Tappable Solar Mana Orb!
            _siegeHud = Rect("HUD Asedio Solar", _battle, Vector2.zero, Vector2.zero);
            for (int i = 0; i < 3; i++)
            {
                float x = -316f + i * 316f;
                _barricadeLabels[i] = ResourceChip("Barricada " + (i + 1), _siegeHud, new Vector2(x, 671), 290, Sigil.Shield,
                    i == 1 ? GoldStar : NovvinAqua);
            }
            _siegeHud.gameObject.SetActive(false);

            // Tappable Solar Mana Orb inside arena mask so players actively tap to collect +18 Mana!
            _solarOrbRect = Rect("Orbe Solar", _battleWorld, new Vector2(0, 60), new Vector2(126, 126));
            var orbGlow = AddArt(Rect("BrilloOrbe", _solarOrbRect, Vector2.zero, new Vector2(126, 126)),
                _pulseTexture ?? CreateRingTexture(), new Color(1f, 0.86f, 0.25f, 0.88f));
            AddV2Icon(_solarOrbRect, "UI/IconMana", Vector2.zero, new Vector2(72, 72));
            var orbLbl = Label("ValorOrbe", _solarOrbRect, "+18", new Vector2(0, -44), new Vector2(96, 30), 24, GoldStar, true);
            AddLabelOutline(orbLbl, PlumInk, 2);
            var orbHit = _solarOrbRect.gameObject.AddComponent<Image>();
            orbHit.color = Color.clear;
            orbHit.raycastTarget = true;
            _solarOrbButton = _solarOrbRect.gameObject.AddComponent<Button>();
            _solarOrbButton.targetGraphic = orbHit;
            _solarOrbButton.onClick.AddListener(() => CollectSolarOrb());
            _solarOrbRect.gameObject.SetActive(false);
        }

        private void ConfigureCompetitiveMode(DefenseMode mode)
        {
            if (_duelHud == null) CreateCompetitiveBattleHud();
            bool duel = mode == DefenseMode.ArenaDuel;
            bool siege = mode == DefenseMode.LaneSiege;

            _duelHud.gameObject.SetActive(duel);
            _siegeHud.gameObject.SetActive(siege);
            _solarOrbRect.gameObject.SetActive(false);

            if (duel)
            {
                _goldLabel.transform.parent.gameObject.SetActive(false);
                _rivalHp = 100f;
                _rivalPressureTimer = FirstRivalPressureSeconds;
                _lastRivalPressureSeconds = -1;
                _duelTrophyDelta = 0;
                _duelEssenceEarned = 0;
                int tierIdx = Mathf.Clamp(_profile.arenaTrophies / 300, 0, LeagueRivals.Length - 1);
                _currentRivalName = LeagueRivals[tierIdx].Name;
                _duelRivalName.text = $"RIVAL IA · {_currentRivalName}";
                _duelScoreText.text = $"{LeagueNameFor(_profile.arenaTrophies)} · Fusiona rango 2+ para enviar presión";
                RefreshCompetitiveHud();
            }
            else if (siege)
            {
                _lifeLabel.transform.parent.gameObject.SetActive(false);
                _goldLabel.transform.parent.gameObject.SetActive(false);
                _barricadeLives[0] = _barricadeLives[1] = _barricadeLives[2] = 3;
                _solarOrbSpawnTimer = 4.0f;
                _solarOrbDespawnTimer = 0f;
                RefreshCompetitiveHud();
            }
        }

        internal bool CollectSolarOrb()
        {
            if (!_playing || _matchPaused || !IsLaneSiegeMode || _solarOrbRect == null || !_solarOrbRect.gameObject.activeSelf)
                return false;
            Vector2 pos = _solarOrbRect.anchoredPosition;
            _solarOrbRect.gameObject.SetActive(false);
            _solarOrbDespawnTimer = 0f;
            _economy.AddMana(18);
            RecordTelemetryManaGenerated(18);
            StageBurst(pos, GoldStar, 14);
            SpawnFloatingText(pos + Vector2.up * 26, "+18 Maná Solar", GoldStar, 34, 0.85f, 1.3f);
            _audioManager?.PlaySfx("sfx_mana_orb", 0.9f, 0.08f);
            _status.text = "¡Orbe solar recogido! +18 maná para reforzar tus carriles.";
            RefreshHud();
            return true;
        }

        private void NotifyCompetitiveMerge(GridUnitInstance result)
        {
            if (!_playing || !IsArenaDuelMode || result == null) return;
            float pressureDmg = result.rank >= 3 ? 18f : 10f;
            _rivalHp = Mathf.Max(0f, _rivalHp - pressureDmg);
            _duelScoreText.text = $"¡Presión enviada a {_currentRivalName}! (-{Mathf.RoundToInt(pressureDmg)}% defensa rival)";
            RefreshCompetitiveHud();
            if (_rivalHp <= 0f)
                EndMatch(true, false);
        }

        private void TickCompetitiveMode(float delta)
        {
            if (!_playing || _matchPaused) return;
            if (IsArenaDuelMode)
            {
                // The scripted rival dispatches an extra invader on a fixed timer.
                _rivalPressureTimer -= delta;
                if (_rivalPressureTimer <= 0f)
                {
                    _rivalPressureTimer = RivalPressureSeconds;
                    SpawnEnemy(false);
                    _duelScoreText.text = $"¡{_currentRivalName} envió un invasor extra a tu tablero!";
                    SpawnFloatingText(new Vector2(0, 390), "¡ATAQUE RIVAL!", Peach, 34, 0.9f, 1.25f);
                }
                RefreshCompetitiveHud();
            }
            else if (IsLaneSiegeMode)
            {
                if (_solarOrbRect.gameObject.activeSelf)
                {
                    _solarOrbDespawnTimer -= delta;
                    float bob = 1f + 0.08f * Mathf.Sin(_matchClock * 6f);
                    _solarOrbRect.localScale = Vector3.one * bob;
                    if (_solarOrbDespawnTimer <= 0f)
                        _solarOrbRect.gameObject.SetActive(false);
                }
                else
                {
                    _solarOrbSpawnTimer -= delta;
                    if (_solarOrbSpawnTimer <= 0f)
                    {
                        _solarOrbSpawnTimer = 12.5f;
                        _solarOrbDespawnTimer = 5.5f;
                        _solarOrbRect.anchoredPosition = new Vector2(VisualRange(-330f, 330f), VisualRange(-180f, 260f));
                        _solarOrbRect.SetAsLastSibling();
                        _solarOrbRect.gameObject.SetActive(true);
                    }
                }
            }
        }

        private bool HandleLaneSiegeBreach(EnemyEntity enemy)
        {
            if (!IsLaneSiegeMode) return false;
            int lane = Mathf.Clamp(enemy.Lane, 0, 2);
            _barricadeLives[lane] = Mathf.Max(0, _barricadeLives[lane] - enemy.crystalDamage);
            StageBurst(FrontlineTrails[lane][1] * 100f, Peach, 16);
            TriggerScreenShake(0.18f, 10f);
            PlayCue(4);
            RefreshCompetitiveHud();
            if (_barricadeLives[lane] <= 0)
            {
                _wave.crystalLives = 0;
                LoseMatch();
            }
            return true;
        }

        private void RefreshCompetitiveHud()
        {
            if (IsArenaDuelMode && _rivalHpFill != null)
            {
                _rivalHpFill.anchorMax = new Vector2(Mathf.Clamp01(_rivalHp / 100f), 1f);
                int seconds = Mathf.Max(0, Mathf.CeilToInt(_rivalPressureTimer));
                if (seconds != _lastRivalPressureSeconds)
                {
                    _lastRivalPressureSeconds = seconds;
                    _rivalPressureLabel.text = $"Ataque en {seconds} s";
                    _rivalPressureLabel.color = seconds <= 3 ? Peach : Cream;
                }
            }
            else if (IsLaneSiegeMode)
            {
                string[] tags = { "Izq.", "Cen.", "Der." };
                for (int i = 0; i < 3; i++)
                {
                    if (_barricadeLabels[i] == null) continue;
                    _barricadeLabels[i].text = $"{tags[i]} {_barricadeLives[i]}/3";
                    _barricadeLabels[i].color = _barricadeLives[i] <= 1 ? Peach : Cream;
                }
            }
        }

        private void GrantSeasonXp(int xp)
        {
            if (_profile == null || xp <= 0) return;
            _profile.seasonXp = Mathf.Min(SeasonMaxTier * SeasonXpPerTier, _profile.seasonXp + xp);
            CheckSkinUnlocks();
        }

        private void AwardCompetitiveRewards(bool won)
        {
            if (_profile == null) return;
            GrantSeasonXp(won ? 45 : 15);
            if (_mode == DefenseMode.Frost && won)
                _profile.unlockedSkinsMask |= 1 << 2; // Abriguito Invernal unlocked!

            if (IsArenaDuelMode)
            {
                if (won)
                {
                    _duelTrophyDelta = 30;
                    _profile.arenaTrophies += 30;
                    bool fullArenaGold = MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(_profile, UtcDay(), "arena_duel", 4);
                    _earnedGold += fullArenaGold ? 180 : 50;
                    int today = UtcDay();
                    if (_profile.leagueDailyEssenceDay < today)
                    {
                        _profile.leagueDailyEssenceDay = today;
                        _profile.leagueDailyEssences = 0;
                    }
                    if (_profile.leagueDailyEssences < DailyLeagueEssenceCap)
                    {
                        _profile.leagueDailyEssences++;
                        _profile.evolutionEssence++;
                        _duelEssenceEarned = 1;
                    }
                }
                else
                {
                    _duelTrophyDelta = _profile.arenaTrophies >= 15 ? -15 : 0;
                    _profile.arenaTrophies = Mathf.Max(0, _profile.arenaTrophies + _duelTrophyDelta);
                }
            }
            else if (IsLaneSiegeMode && won)
            {
                bool fullSiege = MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(_profile, UtcDay(), "lane_siege", 2);
                _earnedGold += fullSiege ? 160 : 40;
                if (fullSiege)
                {
                    _profile.evolutionEssence++;
                    _duelEssenceEarned = 1;
                }
            }
            CheckSkinUnlocks();
        }

        private void CheckSkinUnlocks()
        {
            if (_profile == null) return;
            _profile.unlockedSkinsMask |= 1;
            int seasonTier = _profile.seasonXp / SeasonXpPerTier;
            if (_profile.arenaTrophies >= 150 || seasonTier >= 2) _profile.unlockedSkinsMask |= 1 << 1;
            if (seasonTier >= 4) _profile.unlockedSkinsMask |= 1 << 2;
            if (_profile.arenaTrophies >= 400 || seasonTier >= 6) _profile.unlockedSkinsMask |= 1 << 3;
        }

        private void CreateLeagueAndSeasonTab(RectTransform parent)
        {
            _leagueEvents = Rect("Liga y Pase", parent, Vector2.zero, Vector2.zero);
            var list = VerticalHubList(_leagueEvents, "Lista Liga y Pase", new Vector2(0, -129), new Vector2(960, 1272), 1460);

            // 1. Competitive League Ladder Card
            var leagueCard = HubCard("Liga Competitiva", list, new Vector2(0, -594), new Vector2(920, 396), HubSlate, HubAmber);
            leagueCard.anchorMin = leagueCard.anchorMax = new Vector2(0.5f, 1f);
            leagueCard.anchoredPosition = new Vector2(0, -594);
            FlightIcon(leagueCard, 2, new Vector2(-366, 124), 112);
            Label("TituloLiga", leagueCard, "Liga de pilotos · Contra la IA", new Vector2(20, 134), new Vector2(680, 62), 46, GoldStar, true);
            _leagueSummary = Label("ResumenLiga", leagueCard, "", new Vector2(0, 62), new Vector2(840, 56), 30, NovvinAqua, true);
            _leagueBoardText = Label("Clasificacion", leagueCard, "", new Vector2(0, -24), new Vector2(840, 108), 24, Parchment);
            MakeButton("Jugar duelo desde liga", leagueCard, new Vector2(0, -134), new Vector2(660, 86), Clay,
                () => StartDefense(DefenseMode.ArenaDuel), out var duelLbl);
            duelLbl.text = "Jugar contra la IA";
            duelLbl.resizeTextMaxSize = 31;

            // 2. 30-Day Season Pass ("Pase del Santuario") Card
            var seasonCard = HubCard("Pase del Santuario", list, new Vector2(0, -188), new Vector2(920, 344), HubSlate, HubAccent);
            seasonCard.anchorMin = seasonCard.anchorMax = new Vector2(0.5f, 1f);
            seasonCard.anchoredPosition = new Vector2(0, -188);
            FlightIcon(seasonCard, 3, new Vector2(-366, 104), 109);
            Label("TituloPase", seasonCard, "Pase de vuelo · Temporada 1", new Vector2(28, 108), new Vector2(720, 58), 40, Cream, true);
            _seasonStatus = Label("ProgresoPase", seasonCard, "", new Vector2(0, 36), new Vector2(840, 56), 28, HubAmber, true);
            var barBg = Rect("BarraPaseBg", seasonCard, new Vector2(0, -20), new Vector2(780, 22));
            Surface(barBg, HubCoal);
            _seasonBarFill = Rect("BarraPaseFill", barBg, Vector2.zero, Vector2.zero);
            _seasonBarFill.anchorMin = Vector2.zero;
            _seasonBarFill.anchorMax = Vector2.up;
            _seasonBarFill.pivot = new Vector2(0, 0.5f);
            Surface(_seasonBarFill, NovvinAqua);
            _seasonClaimButton = MakeButton("Cobrar pase", seasonCard, new Vector2(0, -104), new Vector2(814, 84),
                Moss, ClaimNextSeasonTier, out _seasonClaimLabel);
            _seasonClaimLabel.resizeTextMaxSize = 31;

            // 3. Unlockable Capybara Skins Card
            var skinCard = HubCard("Vestidor de Skins", list, new Vector2(0, -1100), new Vector2(920, 580), HubSlate, HubAmber);
            skinCard.anchorMin = skinCard.anchorMax = new Vector2(0.5f, 1f);
            skinCard.anchoredPosition = new Vector2(0, -1100);
            Label("TituloSkins", skinCard, "Vestidor de la tripulación", new Vector2(0, 232), new Vector2(840, 58), 40, Cream, true);

            for (int i = 0; i < SkinNames.Length; i++)
            {
                int skinIdx = i;
                int col = i % 2;
                int row = i / 2;
                Vector2 pos = new Vector2(col == 0 ? -218 : 218, 72 - row * 224);
                var cell = HubCard("Skin_" + i, skinCard, pos, new Vector2(414, 200), HubCoal, i == 3 ? HubAmber : HubAccent);
                var preview = AddArt(Rect("VistaSkin", cell, new Vector2(-132, 16), new Vector2(110, 110)),
                    HeroPortrait("mascot"), SkinTints[i]);
                preview.preserveAspect = true;
                PostcardActor(preview, "mascot_walk", 6f + i);
                var title = Label("NombreSkin", cell, SkinNames[i], new Vector2(58, 44), new Vector2(246, 48), 26, Cream, true);
                title.alignment = TextAnchor.MiddleLeft;
                var hint = Label("Desbloqueo", cell, SkinUnlockHints[i], new Vector2(58, -4), new Vector2(246, 42), 21, Parchment);
                hint.alignment = TextAnchor.MiddleLeft;
                _skinButtons[i] = MakeButton("Equipar skin " + i, cell, new Vector2(0, -60), new Vector2(354, 58),
                    DeepTeal, () => EquipCapySkin(skinIdx), out _skinButtonLabels[i]);
                _skinButtonLabels[i].resizeTextMaxSize = 26;
            }
            _leagueEvents.gameObject.SetActive(false);
        }

        private void RefreshLeagueAndSeason()
        {
            if (_leagueSummary == null || _profile == null) return;
            CheckSkinUnlocks();
            int trophies = _profile.arenaTrophies;
            string league = LeagueNameFor(trophies);
            _leagueSummary.text = $"{league}  ·  {trophies:N0} trofeos  ·  Esencias: {_profile.evolutionEssence}";

            int rank = 1;
            var lines = new List<string>(4);
            foreach (var r in LeagueRivals)
                if (r.Trophies > trophies) rank++;
            lines.Add($"Puesto local: #{rank}   ·   Meta diaria: {_profile.leagueDailyEssences}/{DailyLeagueEssenceCap} esencias");
            int showIdx = Mathf.Clamp(trophies / 300, 0, LeagueRivals.Length - 2);
            lines.Add($"Rivales IA: {LeagueRivals[showIdx].Name} ({LeagueRivals[showIdx].Trophies})  ·  {LeagueRivals[showIdx + 1].Name} ({LeagueRivals[showIdx + 1].Trophies})");
            _leagueBoardText.text = string.Join("\n", lines);

            int unlockedTier = Mathf.Clamp(_profile.seasonXp / SeasonXpPerTier, 0, SeasonMaxTier);
            int nextTier = _profile.seasonClaimedTier + 1;
            float progress = Mathf.Clamp01(_profile.seasonXp / (float)(SeasonMaxTier * SeasonXpPerTier));
            _seasonBarFill.anchorMax = new Vector2(progress, 1f);
            _seasonStatus.text = $"Nivel {unlockedTier}/{SeasonMaxTier}  ·  {_profile.seasonXp} XP  ·  Premios cobrados: {_profile.seasonClaimedTier}";
            bool canClaim = _profile.seasonClaimedTier < unlockedTier && nextTier <= SeasonMaxTier;
            _seasonClaimButton.interactable = canClaim;
            _seasonClaimLabel.text = nextTier > SeasonMaxTier
                ? "Temporada 1 completada"
                : canClaim
                    ? $"Cobrar {150 + nextTier * 40} oro · 1 esencia · 6 frutas" + (nextTier % 3 == 0 ? " · 15 gemas" : "")
                    : $"Faltan {nextTier * SeasonXpPerTier - _profile.seasonXp} XP para el nivel {nextTier}";

            for (int i = 0; i < _skinButtons.Length; i++)
            {
                bool unlocked = (_profile.unlockedSkinsMask & (1 << i)) != 0;
                bool equipped = _profile.equippedSkin == i;
                _skinButtons[i].interactable = unlocked && !equipped;
                _skinButtons[i].transition = Selectable.Transition.None;
                ApplyButtonSkin(_skinButtons[i], equipped ? "BtnGold" : unlocked ? "BtnJade" : "TabInactive",
                    unlocked || equipped ? Color.white : new Color32(178, 178, 200, 215), darkText: equipped);
                _skinButtonLabels[i].text = equipped ? "Equipada" : unlocked ? "Equipar" : "Bloqueada";
            }
            ApplyEquippedSkinVisual();
        }

        internal void ClaimNextSeasonTier()
        {
            if (_playing || _profile == null) return;
            int unlockedTier = Mathf.Clamp(_profile.seasonXp / SeasonXpPerTier, 0, SeasonMaxTier);
            if (_profile.seasonClaimedTier >= unlockedTier || _profile.seasonClaimedTier >= SeasonMaxTier) return;
            _profile.seasonClaimedTier++;
            int tier = _profile.seasonClaimedTier;
            _economy.AddPermanentGold(150 + tier * 40);
            _profile.evolutionEssence++;
            _profile.journey.food += 6;
            RecordTelemetryFruitsEarned(6);
            if (tier % 3 == 0) _economy.AddGems(15);
            CheckSkinUnlocks();
            SaveProfile();
            _audioManager?.PlaySfx("sfx_gift_open", 0.95f, 0.03f);
            RefreshLeagueAndSeason();
            RefreshHud();
        }

        internal void EquipCapySkin(int index)
        {
            if (_profile == null || (uint)index >= (uint)SkinNames.Length) return;
            if ((_profile.unlockedSkinsMask & (1 << index)) == 0) return;
            _profile.equippedSkin = index;
            SaveProfile();
            _audioManager?.PlaySfx("sfx_card_select", 0.85f);
            RefreshLeagueAndSeason();
        }

        private void ApplyEquippedSkinVisual()
        {
            int skin = Mathf.Clamp(_profile?.equippedSkin ?? 0, 0, SkinTints.Length - 1);
            Color tint = SkinTints[skin];
            foreach (var c in _livingCampers)
                if (c.Id == "mascot" && c.Image != null && c.Image.color.a > 0.1f)
                    c.Image.color = tint;
            if (_lodgeMascot != null)
                _lodgeMascot.color = tint;
        }
    }
}
