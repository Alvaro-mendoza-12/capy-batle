using System;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Cycle 10B Playable Expansion Systems:
    /// 1. Active Sanctuary Relic Combat Skill ("Bendición de Reliquia"):
    ///    Real second tactical ability button in battle powered by the player's equipped Relic (Lv 1..10):
    ///    - Amuleto de Yuzu: Lluvia de Maná (+14 + 2*Lv Mana)
    ///    - Lente de Escarcha: Ráfaga Glacial (45% global slow for 3.5 + 0.25*Lv s)
    ///    - Tambor Novvin: Redoble de Guerra (+22 + 2*Lv % board attack speed surge for 5s)
    ///    - Corona del Guardián: Escudo del Santuario (35% heal all defenders + shield-breaker nova)
    /// 2. Endgame Challenge Mode: "Torre del Eclipse" (15 Progressive Mutator Floors, 1-time non-exploitable milestone rewards).
    /// 3. In-Game Human QA, Performance, Save Security & Retention Diagnostics Modal (1-tap clipboard copy).
    /// </summary>
    public sealed partial class PortraitMatch
    {
        public const int EclipseTowerMaxFloors = 15;

        // Active Relic Combat Skill
        private Button _relicSkillBtn;
        private Text _relicSkillLabel;
        private float _relicSkillCooldown;
        private float _relicSpeedSurgeUntil;
        private float _relicSpeedSurgeBonus;

        // Torre del Eclipse (15-Floor Endgame Challenge)
        private int _eclipseTowerCurrentFloor = 1;
        private RectTransform _eclipseTowerPanel;
        private Text _eclipseTowerTitle, _eclipseTowerMutatorText, _eclipseTowerRewardText, _eclipseTowerStartLabel;
        private Button _eclipseTowerEntryBtn;
        private Text _eclipseTowerEntryLabel;

        // Human QA Diagnostics Modal
        private RectTransform _qaDiagnosticsModal;
        private Text _qaDiagnosticsBody, _qaCopyNotice, _qaConsentBtnLabel;

        internal bool IsEclipseTowerMode => _mode == DefenseMode.EclipseTower;
        internal int EclipseTowerCurrentFloor => _eclipseTowerCurrentFloor;
        internal float RelicActiveCooldownRemaining => _relicSkillCooldown;
        internal float ActiveRelicSpeedSurgeBonus => _matchClock < _relicSpeedSurgeUntil ? _relicSpeedSurgeBonus : 0f;

        private void CreateRelicActiveAndEclipseTowerSystems()
        {
            CreateRelicActiveCombatButton();
            CreateEclipseTowerPanel();
            CreateQaDiagnosticsModal();
        }

        // ============================================================
        // 1. PLAYABLE RELIC ACTIVE COMBAT SKILL ("Bendición de Reliquia")
        // ============================================================

        private void CreateRelicActiveCombatButton()
        {
            if (_battle == null) return;
            // Sits cleanly on the right of the mana bar row (y=-645, x=+264), hidden when no Relic equipped or in WaveCards/Coop!
            _relicSkillBtn = MakeCombatButton("Bendición de Reliquia", _battle, new Vector2(264, -645), new Vector2(414, 72),
                DeepTeal, () => TriggerRelicActiveSkill(), out _relicSkillLabel);
            _relicSkillLabel.fontSize = _relicSkillLabel.resizeTextMaxSize = 25;
            _relicSkillLabel.resizeTextMinSize = 15;
            _relicSkillBtn.gameObject.SetActive(false);
        }

        private void ResetRelicActiveSkill()
        {
            _relicSkillCooldown = 0f;
            _relicSpeedSurgeUntil = -1f;
            _relicSpeedSurgeBonus = 0f;
            RefreshRelicActiveSkillUi();
        }

        private float RelicActiveBaseCooldown(int relicLv) =>
            Mathf.Max(14f, 24f - (Mathf.Clamp(relicLv, 1, PlayerProgression.RelicMaxLevel) - 1) * 0.9f);

        internal static string RelicActiveName(int relicIdx) => relicIdx switch
        {
            0 => "Lluvia de Maná",
            1 => "Ráfaga Glacial",
            2 => "Redoble de Guerra",
            3 => "Escudo Santuario",
            _ => "Bendición"
        };

        internal bool TriggerRelicActiveSkill()
        {
            if (!_playing || _matchPaused || _profile == null) return false;
            int relicIdx = _profile.equippedRelic;
            if (relicIdx < 0 || relicIdx >= RelicCount || _relicSkillCooldown > 0f) return false;

            int relicLv = PlayerProgression.RelicLevel(_profile, relicIdx);
            _relicSkillCooldown = RelicActiveBaseCooldown(relicLv);

            switch (relicIdx)
            {
                case 0: // Amuleto de Yuzu: Lluvia de Maná
                {
                    int manaGrant = 14 + relicLv * 2;
                    _economy.AddMana(manaGrant);
                    RecordTelemetryManaGenerated(manaGrant);
                    SpawnRingBurst(new Vector2(0, -100), GoldStar, 320f, 0.45f);
                    SpawnFloatingText(new Vector2(0, 60), $"¡Lluvia de Maná +{manaGrant}!", GoldStar, 34, 0.95f, 1.32f);
                    _status.text = $"Amuleto de Yuzu (Nv.{relicLv}): +{manaGrant} maná inmediato.";
                    break;
                }
                case 1: // Lente de Escarcha: Ráfaga Glacial
                {
                    float dur = 3.5f + relicLv * 0.25f;
                    int slowed = 0;
                    foreach (var enemy in _targets)
                    {
                        if (enemy == null || !enemy.gameObject.activeSelf) continue;
                        enemy.ApplySlow(0.45f, dur);
                        slowed++;
                    }
                    SpawnRingBurst(new Vector2(0, 40), NovvinAqua, 380f, 0.50f);
                    SpawnFloatingText(new Vector2(0, 80), $"¡Ráfaga Glacial ({dur:0.0}s)!", NovvinAqua, 34, 0.95f, 1.32f);
                    _status.text = $"Lente de Escarcha (Nv.{relicLv}): ralentizó a {slowed} invasores.";
                    break;
                }
                case 2: // Tambor Novvin: Redoble de Guerra
                {
                    _relicSpeedSurgeBonus = 0.22f + relicLv * 0.02f;
                    _relicSpeedSurgeUntil = _matchClock + 5.0f;
                    RecalculateSupport();
                    SpawnRingBurst(new Vector2(0, -80), Saffron, 360f, 0.48f);
                    SpawnFloatingText(new Vector2(0, 60), $"¡Redoble +{Mathf.RoundToInt(_relicSpeedSurgeBonus * 100)}% vel.!", Saffron, 34, 0.95f, 1.32f);
                    _status.text = $"Tambor Novvin (Nv.{relicLv}): +{Mathf.RoundToInt(_relicSpeedSurgeBonus * 100)}% velocidad durante 5 s.";
                    break;
                }
                default: // Corona del Guardián: Escudo del Santuario
                {
                    int healed = 0;
                    foreach (var slot in _units)
                    {
                        if (slot?.Unit == null) continue;
                        float heal = slot.Unit.BattleMaxHealth * 0.35f;
                        slot.Unit.BattleHealth = Mathf.Min(slot.Unit.BattleMaxHealth, slot.Unit.BattleHealth + heal);
                        RefreshDefenderHealth(slot);
                        healed++;
                    }
                    float shieldBlast = 30f + relicLv * 6f;
                    foreach (var enemy in _targets)
                    {
                        if (enemy == null || !enemy.gameObject.activeSelf) continue;
                        enemy.TakeDamage(shieldBlast, isCrit: true, bonusVsShield: true);
                    }
                    SpawnRingBurst(new Vector2(0, -40), Mint, 380f, 0.50f);
                    SpawnFloatingText(new Vector2(0, 70), "¡Escudo del Santuario!", Mint, 34, 0.95f, 1.32f);
                    _status.text = $"Corona del Guardián (Nv.{relicLv}): curó a {healed} capis y golpeó escudos enemigos.";
                    break;
                }
            }

            _audioManager?.PlaySfx("sfx_merge_nova", 0.85f, 0.06f);
            RefreshRelicActiveSkillUi();
            RefreshHud();
            return true;
        }

        private void TickRelicActiveSkill(float delta)
        {
            if (!_playing || _matchPaused) return;
            bool hadSurge = _relicSpeedSurgeBonus > 0f && _matchClock >= _relicSpeedSurgeUntil;
            if (_relicSkillCooldown > 0f)
                _relicSkillCooldown = Mathf.Max(0f, _relicSkillCooldown - delta);
            if (hadSurge)
            {
                _relicSpeedSurgeBonus = 0f;
                RecalculateSupport();
            }
        }

        private void RefreshRelicActiveSkillUi()
        {
            if (_relicSkillBtn == null) return;
            int rIdx = _profile != null ? _profile.equippedRelic : -1;
            bool show = _playing && rIdx >= 0 && rIdx < RelicCount && !IsWaveCardsMode && _mode != DefenseMode.LocalCoop;
            _relicSkillBtn.gameObject.SetActive(show);
            if (!show) return;
            bool ready = _relicSkillCooldown <= 0f && !_matchPaused;
            _relicSkillBtn.interactable = ready;
            _relicSkillLabel.text = ready
                ? $"Reliquia · {RelicActiveName(rIdx)}"
                : $"{RelicActiveName(rIdx)} · {Mathf.CeilToInt(_relicSkillCooldown)} s";
        }

        // ============================================================
        // 2. TORRE DEL ECLIPSE (15 PROGRESSIVE ENDGAME CHALLENGE FLOORS)
        // ============================================================

        internal static int EclipseTowerWavesForFloor(int floor) =>
            Mathf.Clamp(2 + (Mathf.Clamp(floor, 1, EclipseTowerMaxFloors) - 1) / 3, 2, 5);

        internal static string EclipseTowerMutatorLabel(int floor) => ((Mathf.Max(1, floor) - 1) % 5) switch
        {
            0 => "Mutador: Escudos Astrales (+22% escudo a tanques y jefes)",
            1 => "Mutador: Enjambre Veloz (+16% velocidad enemiga)",
            2 => "Mutador: Maná Escaso (−15% maná por bajas · usa Alquimista/Reliquia)",
            3 => "Mutador: Asedio de Chamanes (Chamanes de Ceniza y Acosadores del Vacío)",
            _ => "Mutador: Trono del Eclipse (Jefe Supremo de 3 fases con Escolta)"
        };

        private void CreateEclipseTowerPanel()
        {
            _eclipseTowerPanel = HubDestination("Torre del Eclipse", out var page);
            AddClose("Cerrar torre del eclipse", page, 429, 510, () => _eclipseTowerPanel.gameObject.SetActive(false));

            var title = Label("TituloTorreEclipse", page, "Torre del Eclipse", new Vector2(-38, 511), new Vector2(792, 99), 54, GoldStar, true);
            AddLabelOutline(title, PlumInk, 3);
            ScenePreview(page, StoryImage("Lodge/ArenaEclipse") ?? StoryImage("Lodge/ArenaFrost"), new Vector2(0, 232), new Vector2(891, 354));

            _eclipseTowerTitle = Label("PisoTorreEclipse", page, "", new Vector2(0, -18), new Vector2(880, 62), 38, NovvinAqua, true);
            AddLabelOutline(_eclipseTowerTitle, PlumInk, 2);
            _eclipseTowerMutatorText = Label("MutadorTorreEclipse", page, "", new Vector2(0, -108), new Vector2(880, 112), 29, Cream, true);
            _eclipseTowerRewardText = Label("PremioTorreEclipse", page, "", new Vector2(0, -228), new Vector2(880, 96), 27, GoldStar, true);

            MakeButton("Iniciar piso Torre Eclipse", page, new Vector2(0, -372), new Vector2(792, 102), Saffron,
                StartNextEclipseTowerFloor, out _eclipseTowerStartLabel);
            _eclipseTowerStartLabel.resizeTextMaxSize = 36;

            if (_regularBattles != null)
            {
                _eclipseTowerEntryBtn = MakeButton("Torre del Eclipse desde modos", _regularBattles, new Vector2(238, -573), new Vector2(456, 108),
                    Clay, OpenEclipseTowerPanel, out _eclipseTowerEntryLabel);
                _eclipseTowerEntryLabel.text = "Torre Eclipse (15)";
                _eclipseTowerEntryLabel.resizeTextMaxSize = 31;
            }
        }

        internal void OpenEclipseTowerPanel()
        {
            if (_playing || _eclipseTowerPanel == null || _profile == null) return;
            int best = Mathf.Clamp(_profile.commercial?.eclipseTowerBestFloor ?? 0, 0, EclipseTowerMaxFloors);
            int nextFloor = Mathf.Min(EclipseTowerMaxFloors, best + 1);
            _eclipseTowerCurrentFloor = nextFloor;
            bool alreadyClearedAll = best >= EclipseTowerMaxFloors;

            _eclipseTowerTitle.text = alreadyClearedAll
                ? $"¡Torre Completada! ({best}/{EclipseTowerMaxFloors}) · Piso {nextFloor}"
                : $"Piso {nextFloor} / {EclipseTowerMaxFloors}  ·  {EclipseTowerWavesForFloor(nextFloor)} oleadas";
            _eclipseTowerMutatorText.text = EclipseTowerMutatorLabel(nextFloor);

            long firstGold = 200 + nextFloor * 30;
            bool givesNectar = nextFloor % 2 == 0;
            bool givesGems = nextFloor % 3 == 0;
            bool givesEssence = nextFloor % 5 == 0;
            string rew = alreadyClearedAll
                ? "Modo práctica: +45 oro (todos los premios de hito ya reclamados)"
                : $"1.ª victoria Piso {nextFloor}: +{firstGold} oro · +6 frutas"
                  + (givesNectar ? " · +1 Néctar" : "")
                  + (givesGems ? $" · +{15 + nextFloor * 2} gemas" : "")
                  + (givesEssence ? " · +2 Esencias" : "");
            _eclipseTowerRewardText.text = rew;
            _eclipseTowerStartLabel.text = alreadyClearedAll ? "Practicar Piso 15" : $"Desafiar Piso {nextFloor}";

            _eclipseTowerPanel.SetAsLastSibling();
            _eclipseTowerPanel.gameObject.SetActive(true);
        }

        internal void StartNextEclipseTowerFloor()
        {
            if (_playing || _profile == null) return;
            int best = Mathf.Clamp(_profile.commercial?.eclipseTowerBestFloor ?? 0, 0, EclipseTowerMaxFloors);
            _eclipseTowerCurrentFloor = Mathf.Min(EclipseTowerMaxFloors, best + 1);
            if (_eclipseTowerPanel != null) _eclipseTowerPanel.gameObject.SetActive(false);
            StartDefense(DefenseMode.EclipseTower);
        }

        private void AwardEclipseTowerRewards(bool won)
        {
            if (!won || !IsEclipseTowerMode || _profile == null) return;
            _profile.commercial ??= new CommercialProgress();
            int floor = Mathf.Clamp(_eclipseTowerCurrentFloor, 1, EclipseTowerMaxFloors);
            if (floor > _profile.commercial.eclipseTowerBestFloor)
            {
                _profile.commercial.eclipseTowerBestFloor = floor;
                long bonusGold = 200 + floor * 30;
                _earnedGold += bonusGold;
                _profile.journey.food += 6;
                RecordTelemetryFruitsEarned(6);
                string extra = $"\nTorre del Eclipse Piso {floor} ✓ · +{bonusGold} oro · +6 frutas";
                if (floor % 2 == 0)
                {
                    _profile.commercial.ascensionNectar++;
                    extra += " · +1 Néctar";
                }
                if (floor % 3 == 0)
                {
                    int gems = 15 + floor * 2;
                    _economy.AddGems(gems);
                    extra += $" · +{gems} gemas";
                }
                if (floor % 5 == 0)
                {
                    _profile.evolutionEssence += 2;
                    extra += " · +2 Esencias";
                }
                _journeyResult += extra;
                LocalContentRules.Record(_profile.localContent, $"Torre del Eclipse · Piso {floor}/{EclipseTowerMaxFloors}");
            }
            else
            {
                _earnedGold += 45;
                _journeyResult += "\nTorre del Eclipse (práctica) · +45 oro";
            }
        }

        // ============================================================
        // 3. IN-GAME HUMAN QA & RETENTION DIAGNOSTICS MODAL
        // ============================================================

        private void CreateQaDiagnosticsModal()
        {
            _qaDiagnosticsModal = HubPanel("Diagnóstico QA y Retención", out var shell, 1280f);
            var fullBackdrop = Surface(Rect("TelonOpacoQa", _qaDiagnosticsModal, Vector2.zero, new Vector2(1200, 2200)), new Color(0.03f, 0.03f, 0.08f, 0.96f));
            fullBackdrop.transform.SetAsFirstSibling();
            fullBackdrop.raycastTarget = true;

            var opaqueFill = Surface(Rect("FondoOpacoQa", shell, Vector2.zero, new Vector2(932, 1248)), new Color(0.07f, 0.06f, 0.16f, 0.99f));
            opaqueFill.transform.SetAsFirstSibling();
            opaqueFill.raycastTarget = false;
            AddClose("Cerrar diagnóstico QA", shell, 428, 568, () => _qaDiagnosticsModal.gameObject.SetActive(false));

            var title = Label("TituloQaModal", shell, "Diagnóstico QA · Producción", new Vector2(-42, 570), new Vector2(780, 60), 40, GoldStar, true);
            title.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(title, PlumInk, 3);

            var bodyCard = HubCard("CuerpoQaModal", shell, new Vector2(0, 126), new Vector2(884, 756), HubCoal, HubAccent);
            _qaDiagnosticsBody = Label("TextoQaModal", bodyCard, "", Vector2.zero, new Vector2(828, 708), 22, Cream);
            _qaDiagnosticsBody.alignment = TextAnchor.UpperLeft;
            _qaDiagnosticsBody.resizeTextMinSize = 14;

            _qaCopyNotice = Label("AvisoCopiarQa", shell, "", new Vector2(0, -296), new Vector2(860, 44), 23, Mint, true);

            MakeButton("Alternar consentimiento analítica", shell, new Vector2(0, -376), new Vector2(840, 74), Clay,
                ToggleAnalyticsConsentPreference, out _qaConsentBtnLabel);
            _qaConsentBtnLabel.resizeTextMaxSize = 25;

            MakeButton("Copiar reporte QA", shell, new Vector2(-216, -480), new Vector2(408, 86), Moss, CopyQaDiagnosticsToClipboard, out var copyLbl);
            copyLbl.text = "Copiar reporte QA";
            copyLbl.resizeTextMaxSize = 27;

            MakeButton("Refrescar métricas QA", shell, new Vector2(216, -480), new Vector2(408, 86), DeepTeal, RefreshQaDiagnosticsModal, out var refLbl);
            refLbl.text = "Refrescar datos";
            refLbl.resizeTextMaxSize = 27;

            if (_accountSettings != null)
            {
                MakeButton("Abrir diagnóstico QA", _accountSettings, new Vector2(274, 250), new Vector2(212, 62), DeepTeal,
                    OpenQaDiagnosticsModal, out var qaBtnLbl);
                qaBtnLbl.text = "QA / Métricas";
                qaBtnLbl.resizeTextMaxSize = 23;
            }
        }

        internal void OpenQaDiagnosticsModal()
        {
            if (_qaDiagnosticsModal == null) return;
            RefreshQaDiagnosticsModal();
            if (_qaCopyNotice != null) _qaCopyNotice.text = "Datos locales de sesión · Analítica remota solo bajo opt-in explícito.";
            _qaDiagnosticsModal.SetAsLastSibling();
            _qaDiagnosticsModal.gameObject.SetActive(true);
        }

        internal void ToggleAnalyticsConsentPreference()
        {
            if (_profile == null) return;
            bool next = !(_profile.commercial?.analyticsConsentGranted == true);
            AnalyticsAndRetentionTracker.ApplyConsentPreference(_profile, next);
            SaveProfile();
            RefreshQaDiagnosticsModal();
            if (_qaCopyNotice != null)
            {
                bool connected = AnalyticsAndRetentionTracker.ActiveSink != null &&
                                 AnalyticsAndRetentionTracker.ActiveSink.IsExternalBackendConnected;
                _qaCopyNotice.text = next
                    ? (connected
                        ? "Opt-in activado · Colector anónimo NOVVIN conectado."
                        : "Opt-in activado (cola anónima lista; sin servidor externo configurado aún).")
                    : "Opt-in desactivado · Cola remota vaciada; modo 100% local.";
            }
        }

        internal string BuildFullHumanQaDiagnosticsText()
        {
            string perf = _perfProfiler != null ? _perfProfiler.BuildDiagnosticsLine() : "[Perf QA] No inicializado";
            string sec = _save != null ? _save.AuditLocalSaveSecurity(_profile) : "[Seguridad] N/A";
            string ret = AnalyticsAndRetentionTracker.BuildRetentionSummaryReport(_profile);
            string bal = GenerateTelemetryBalanceDiagnosticReport();
            bool serverBilling = _billing != null && _billing.IsServerReceiptVerificationActive;
            string billingLine = $"[Google Play Billing] Tienda={(_billing != null && _billing.IsStoreReady ? "CONECTADA" : "OFFLINE/PC")} · " +
                                 $"ValidaciónServidor={(serverBilling ? "ACTIVA" : "PROVISIONAL_SOLO_CLIENTE")} · " +
                                 $"EstadoNOVVIN={(string.IsNullOrEmpty(LastPurchaseVerificationStatus) ? "Sin compras en sesión" : LastPurchaseVerificationStatus)}";
            var integrityReport = _playIntegrity.EvaluateReadiness();
            string integrityLine = $"[Play Integrity] {integrityReport.Detail}";
            string clockLine = _clockGuard.BuildClockStatusLine();
            string cloudLine = $"[Cloud Save] {_cloudSync.LastSyncStatus} · RevServidor={_cloudSync.LastSyncedServerRevision} · Pendiente={(_cloudSync.HasPendingDirtySync ? "Sí" : "No")}";
            var sink = AnalyticsAndRetentionTracker.ActiveSink;
            string consentLine = $"[Consentimiento Analítica] Opt-in={(sink != null && sink.IsRemoteTransmissionConsented ? "SÍ" : "NO")} · " +
                                 $"ColaRemota={sink?.QueuedRemoteBatchCount ?? 0} · " +
                                 $"Colector={(sink != null && sink.IsExternalBackendConnected ? "CONECTADO" : "PENDIENTE_ENDPOINT")}";
            string deviceLine = $"[Dispositivo] {SystemInfo.deviceModel} · OS={SystemInfo.operatingSystem} · RAM={SystemInfo.systemMemorySize}MB · GPU={SystemInfo.graphicsDeviceName} · Screen={Screen.width}x{Screen.height}";
            return $"{deviceLine}\n{perf}\n{sec}\n{billingLine}\n{integrityLine}\n{clockLine}\n{cloudLine}\n{consentLine}\n\n{ret}\n{bal}";
        }

        private void RefreshQaDiagnosticsModal()
        {
            if (_qaDiagnosticsBody != null)
                _qaDiagnosticsBody.text = BuildFullHumanQaDiagnosticsText();
            if (_qaConsentBtnLabel != null)
            {
                bool granted = _profile?.commercial?.analyticsConsentGranted == true;
                _qaConsentBtnLabel.text = granted
                    ? "Analítica anónima (Opt-in): ACTIVA · Toca para desactivar"
                    : "Analítica anónima (Opt-in): DESACTIVADA · Toca para permitir";
            }
        }

        private void CopyQaDiagnosticsToClipboard()
        {
            string report = BuildFullHumanQaDiagnosticsText();
            GUIUtility.systemCopyBuffer = report;
            if (_qaCopyNotice != null)
                _qaCopyNotice.text = "Reporte QA copiado al portapapeles · Pégalo en tu formulario de pruebas.";
        }
    }
}
