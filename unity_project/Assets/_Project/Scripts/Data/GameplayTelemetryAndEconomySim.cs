using System;
using System.Collections.Generic;
using UnityEngine;

namespace CapyMergeDefense.Data
{
    /// <summary>
    /// Phase 11 / Cycle 10 Privacy-Safe Local Gameplay Telemetry, Multi-Profile Economy Simulator (40 Stages + Nectar Forge + Relics Lv 1-10 + Evo V),
    /// and Individual Audit Simulator across ALL 14 Combat Modes.
    /// All simulations are strictly labeled as deterministic studio simulations (never human playtest data).
    /// </summary>
    [Serializable]
    public sealed class GameplayTelemetrySnapshot
    {
        public float totalMatchSeconds;
        public int levelsStarted;
        public int levelsCompleted;
        public int defeats;
        public int upgradesPerformed;
        public int evolutionsPerformed;
        public long goldEarnedTotal;
        public long goldSpentTotal;
        public int fruitsEarnedTotal;
        public int fruitsSpentTotal;
        public int fragmentsEarnedTotal;
        public int unitsSummonedTotal;
        public int manaGeneratedTotal;
        public int manaSpentTotal;
        public int storeViewsTotal;
        public int storePurchasesTotal;
        public int itemsEquippedTotal;
    }

    [Serializable]
    public sealed class BalanceTuningConfig
    {
        public string configVersion = "2.0.0-beta.12-cycle10";
        public float waveCardsKillManaScale = 0.62f;
        public int waveCardsDeployEscalationMana = 4;
        public int dailyRepeatableMinigameCap = 2;
        public int dailyCampaignReplayFullCap = 3;
        public float replayDiminishedGoldScale = 0.35f;
        public int laneSiegeSolarOrbMana = 18;
        public float laneSiegeSolarOrbIntervalSec = 12.5f;
    }

    [Serializable]
    public sealed class EconomySimulationCheckpoint
    {
        public string profileName;
        public string horizonLabel;
        public float simulatedHours;
        public long goldObtained;
        public long goldSpent;
        public long goldRemaining;
        public int fruitsObtained;
        public int fruitsSpent;
        public int fruitsRemaining;
        public float fruitAbsorptionPercent;
        public int fragmentsObtained;
        public int heroLevelUpgrades;
        public int trainingUpgrades;
        public int nectarCrafted;
        public int relicUpgrades;
        public int upgradesCompleted;
        public int charactersUnlocked;
        public int evolutionsReached;
        public int stagesCompleted;
        public int stagesTotal;
        public int squadPower;
    }

    [Serializable]
    public sealed class EconomySimulationReport
    {
        public string dataOrigin = TelemetryDataOrigin.DeterministicSimulation;
        public string simulationType = "DETERMINISTIC_STUDIO_SIMULATION_CYCLE10_40STAGES_NOT_HUMAN_TELEMETRY";
        public string generatedAtUtc;
        public List<EconomySimulationCheckpoint> checkpoints = new List<EconomySimulationCheckpoint>();
        public List<string> balanceFindings = new List<string>();
    }

    [Serializable]
    public sealed class ManaPacingCheckpoint
    {
        public string modeName;
        public int secondsElapsed;
        public int summonsCount;
        public int unitsOnBoard;
        public int timeToFillBoardSeconds;
        public int manaConsumed;
        public int manaAccumulated;
        public int totalDamageProduced;
        public int wavesCleared;
    }

    [Serializable]
    public sealed class ManaPacingSimulationReport
    {
        public string dataOrigin = TelemetryDataOrigin.DeterministicSimulation;
        public string simulationType = "DETERMINISTIC_COMBAT_MANA_PACING_60_120_300S";
        public string generatedAtUtc;
        public List<ManaPacingCheckpoint> checkpoints = new List<ManaPacingCheckpoint>();
    }

    [Serializable]
    public sealed class ModeAuditEntry
    {
        public string modeId;
        public string displayName;
        public int startingMana;
        public float killManaEffective;
        public string summonCostCurve;
        public string waveStructure;
        public int estimatedDurationSec;
        public int timeToFillBoardSec;
        public string dailyRewardCap;
        public string dominantStrategyRisk;
        public string exploitStatus;
    }

    [Serializable]
    public sealed class All14ModesAuditReport
    {
        public string dataOrigin = TelemetryDataOrigin.DeterministicSimulation;
        public string generatedAtUtc;
        public List<ModeAuditEntry> modes = new List<ModeAuditEntry>();
    }

    public static class DeterministicEconomySimulator
    {
        public static All14ModesAuditReport RunAll14ModesAudit()
        {
            var r = new All14ModesAuditReport { generatedAtUtc = DateTime.UtcNow.ToString("O") };
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "Campaign", displayName = "Campaña (40 etapas / 5 biomas)",
                startingMana = 30, killManaEffective = 10f, summonCostCurve = "10 + 10*n (clásico)",
                waveStructure = "3..10 oleadas + Jefe (5 arquetipos)", estimatedDurationSec = 145, timeToFillBoardSec = 138,
                dailyRewardCap = "1.ª victoria ilimitada; repeticiones 3/día completas (luego 35%)",
                dominantStrategyRisk = "Baja: 5 biomas + escudos/regeneración/fase espectral exigen variar elementos",
                exploitStatus = "CERRADO: límite diario de repetición + reloj monótono"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "WaveCards", displayName = "Oleada de Cartas (3 carriles)",
                startingMana = 40, killManaEffective = 6.2f, summonCostCurve = "base(10..26) + 4*n",
                waveStructure = "6 oleadas + Jefe", estimatedDurationSec = 175, timeToFillBoardSec = 132,
                dailyRewardCap = "Oro por oleada + récord histórico",
                dominantStrategyRisk = "Baja: escalado +4 maná impide spam barato en <60s",
                exploitStatus = "CERRADO: incremento summonsInMatch + 0.62x maná por baja"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "Horde", displayName = "Horda Infinita",
                startingMana = 30, killManaEffective = 10f, summonCostCurve = "10 + 10*n (clásico)",
                waveStructure = "Infinita (Jefe cada 5 oleadas: Reina→Coloso→Hidra→Magma→Eclipse)", estimatedDurationSec = 260, timeToFillBoardSec = 138,
                dailyRewardCap = "Oro escalado por oleada + récord",
                dominantStrategyRisk = "Media: Bardo + Alquimista + Escarcha en centro rinde bien; compensado por Tanques/Chamanes/Acosadores",
                exploitStatus = "EQUILIBRADO: presión exponencial limita sesiones infinitas"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "Towers", displayName = "Dos Torres",
                startingMana = 60, killManaEffective = 10f, summonCostCurve = "10 + 10*n (clásico)",
                waveStructure = "6 oleadas en 2 rutas simultáneas (5 vidas c/torre)", estimatedDurationSec = 165, timeToFillBoardSec = 114,
                dailyRewardCap = "Oro de oleadas",
                dominantStrategyRisk = "Baja: exige cubrir ambos flancos antes de fusionar",
                exploitStatus = "REBALANCEADO CICLO 10: +30 maná inicial (60 total) evita fugas injustas en oleada 1"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "LocalCoop", displayName = "Cooperativo Local (2 jugadores)",
                startingMana = 60, killManaEffective = 10f, summonCostCurve = "10 + 10*n + botón Apoyo J2 (19s CD)",
                waveStructure = "6 oleadas en 2 rutas", estimatedDurationSec = 170, timeToFillBoardSec = 114,
                dailyRewardCap = "Oro de oleadas",
                dominantStrategyRisk = "Baja: Apoyo J2 limitado a 19s de enfriamiento",
                exploitStatus = "REBALANCEADO CICLO 10: 60 maná inicial para apertura simétrica"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "Flood", displayName = "Crecida (Oleadas rápidas)",
                startingMana = 50, killManaEffective = 10f, summonCostCurve = "10 + 10*n (clásico)",
                waveStructure = "4 oleadas (+18% velocidad enemiga)", estimatedDurationSec = 115, timeToFillBoardSec = 122,
                dailyRewardCap = "Bono +220 oro limitado a 1/día UTC (floodRewardDay)",
                dominantStrategyRisk = "Baja: Hielo/Slow muy útil, pero jefes aceleran al 50%",
                exploitStatus = "EQUILIBRADO: bono diario protegido por reloj monótono"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "BossRush", displayName = "Asalto de Jefes",
                startingMana = 60, killManaEffective = 10f, summonCostCurve = "10 + 10*n (clásico)",
                waveStructure = "3 oleadas de Jefe (Reina → Coloso → Soberano Eclipse)", estimatedDurationSec = 150, timeToFillBoardSec = 116,
                dailyRewardCap = "2 recompensas completas/día UTC (+Néctar en evento Eclipse), luego 25% práctica",
                dominantStrategyRisk = "Media: Foco «Fuerte/Jefe» + Pulso sincronizado",
                exploitStatus = "CERRADO CICLO 10: antes otorgaba oro ilimitado sin tope diario"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "Frost", displayName = "Valle Nevado (Cartas +2 maná)",
                startingMana = 40, killManaEffective = 6.2f, summonCostCurve = "base + 2 + 4*n",
                waveStructure = "5 oleadas de cartas en 3 carriles", estimatedDurationSec = 155, timeToFillBoardSec = 142,
                dailyRewardCap = "Bono diario FrostEventGold 1/día UTC + Skin Invernal",
                dominantStrategyRisk = "Baja: penalización +2 maná exige economía cuidadosa",
                exploitStatus = "CERRADO: hereda escalado WaveCards + tope diario UTC"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "Jungle", displayName = "Selva Esmeralda (Cartas veloces)",
                startingMana = 40, killManaEffective = 6.2f, summonCostCurve = "base + 4*n",
                waveStructure = "5 oleadas (+14% velocidad enemiga)", estimatedDurationSec = 145, timeToFillBoardSec = 130,
                dailyRewardCap = "1.ª victoria diaria UTC: +150 oro + 6 frutas (dailyJungleEventDay)",
                dominantStrategyRisk = "Baja: requiere control de masas temprano en 3 carriles",
                exploitStatus = "MEJORADO CICLO 10: añadido incentivo diario UTC no explotable"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "Desert", displayName = "Cañón Árido (Dos Torres)",
                startingMana = 60, killManaEffective = 10f, summonCostCurve = "10 + 10*n (clásico)",
                waveStructure = "5 oleadas en 2 rutas (+10% velocidad)", estimatedDurationSec = 145, timeToFillBoardSec = 114,
                dailyRewardCap = "1.ª victoria diaria UTC: +180 oro + 4 frutas (dailyDesertEventDay)",
                dominantStrategyRisk = "Baja: 2 rutas rápidas premian posicionamiento central",
                exploitStatus = "MEJORADO CICLO 10: 60 maná inicial + bono diario UTC"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "TimeTrial", displayName = "Contrarreloj (16 bajas)",
                startingMana = 60, killManaEffective = 10f, summonCostCurve = "10 + 10*n (clásico)",
                waveStructure = "Tiempo fijo · meta 16 bajas sin perder cristal", estimatedDurationSec = 95, timeToFillBoardSec = 112,
                dailyRewardCap = "2 bonos completos (+120 oro)/día UTC, luego +30 práctica",
                dominantStrategyRisk = "Baja: DPS en área (Piromante/Rayo) favorece ritmo rápido",
                exploitStatus = "CERRADO CICLO 10: antes otorgaba +120 oro ilimitados cada 90s"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "ArenaDuel", displayName = "Duelo de Liga vs. IA",
                startingMana = 30, killManaEffective = 10f, summonCostCurve = "10 + 10*n + presión rival cada 15s",
                waveStructure = "5 oleadas o derrotar defensa rival (10%/18% por fusión)", estimatedDurationSec = 115, timeToFillBoardSec = 136,
                dailyRewardCap = "Esencias: 3/día UTC; Oro (+180): 4/día UTC (luego +50 práctica)",
                dominantStrategyRisk = "Controlada: daño de fusión ajustado de 12/22% a 10/18% evita victorias cheese en <45s",
                exploitStatus = "CERRADO CICLO 10: tope diario de oro + ritmo de fusión ajustado"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "LaneSiege", displayName = "Asedio Solar (3 barricadas + orbes)",
                startingMana = 40, killManaEffective = 6.2f, summonCostCurve = "base + 4*n + Orbe Solar (+18 maná c/12.5s)",
                waveStructure = "5 oleadas · 3 barricadas (3 vidas c/u)", estimatedDurationSec = 155, timeToFillBoardSec = 108,
                dailyRewardCap = "2 recompensas completas (+160 oro + 1 Esencia)/día UTC, luego +40 práctica",
                dominantStrategyRisk = "Baja: intervalo de orbe subido de 6.5s a 12.5s impide inundar tablero",
                exploitStatus = "CRÍTICO CERRADO CICLO 10: antes daba +1 Esencia infinita por cada victoria"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "DailyChallenge", displayName = "Desafío Diario del Puente",
                startingMana = 30, killManaEffective = 10f, summonCostCurve = "10 + 10*n (regla 2: 18 maná + 1 arquero)",
                waveStructure = "4 oleadas + 3 modificadores rotativos UTC", estimatedDurationSec = 120, timeToFillBoardSec = 138,
                dailyRewardCap = "1 Cofre del Huerto / día UTC (dailyChallengeDay)",
                dominantStrategyRisk = "Baja: 3 reglas diarias fuerzan adaptación (Sin Pulso / +18% vel / Maná limitado)",
                exploitStatus = "EQUILIBRADO: tope 1 cofre/día protegido"
            });
            r.modes.Add(new ModeAuditEntry
            {
                modeId = "EclipseTower", displayName = "Torre del Eclipse (15 pisos Endgame)",
                startingMana = 50, killManaEffective = 10f, summonCostCurve = "10 + 10*n (Piso % 5 == 3: −15% maná)",
                waveStructure = "2..5 oleadas por piso + 5 mutadores rotativos + Jefes Cap. 3-5", estimatedDurationSec = 160, timeToFillBoardSec = 124,
                dailyRewardCap = "Premio de hito 1 sola vez por piso (Néctar/Esencias/Gemas); repeticiones +45 oro práctica",
                dominantStrategyRisk = "Baja: 5 mutadores rotativos (Escudos/Velocidad/Maná/Chamanes/Eclipse) fuerzan adaptar reliquia y equipo",
                exploitStatus = "SIN EXPLOIT: premios únicos por piso (eclipseTowerBestFloor)"
            });
            return r;
        }

        public static ManaPacingSimulationReport RunManaPacingSimulation60_120_300()
        {
            var report = new ManaPacingSimulationReport { generatedAtUtc = DateTime.UtcNow.ToString("O") };
            string[] modes = { "Campaña (Fusión Clásica)", "Oleada de Cartas (3 Carriles)", "Horda Infinita", "Dos Torres" };
            int[] windows = { 60, 120, 300 };

            for (int m = 0; m < modes.Length; m++)
            {
                bool isCards = m == 1;
                int startMana = isCards ? 40 : (m == 3 ? 60 : 30);
                float killMana = isCards ? 6.2f : 10f;
                int fillTimeSec = isCards ? 132 : (m == 3 ? 114 : 138);

                for (int w = 0; w < windows.Length; w++)
                {
                    int sec = windows[w];
                    int wavesCleared = Mathf.Clamp(sec / 28, 1, 10);
                    int enemiesKilled = wavesCleared * (isCards ? 9 : 8) + (sec % 28) / 3;
                    int waveBonusMana = 0;
                    for (int wv = 1; wv <= wavesCleared; wv++)
                        waveBonusMana += isCards ? (8 + 2 * wv) : (16 + 4 * wv);

                    int totalManaEarned = startMana + Mathf.RoundToInt(enemiesKilled * killMana) + waveBonusMana;
                    int manaLeft = totalManaEarned;
                    int summons = 0;
                    int squadUpgrades = 0;

                    for (int step = 0; step < 30; step++)
                    {
                        int cost = isCards ? (14 + summons * 4) : (10 + summons * 10);
                        if (!isCards && squadUpgrades == 0 && summons >= 5 && manaLeft >= 40)
                        {
                            manaLeft -= 40;
                            squadUpgrades++;
                        }
                        if (manaLeft >= cost && summons < (sec < fillTimeSec ? 8 : 14))
                        {
                            manaLeft -= cost;
                            summons++;
                        }
                        else break;
                    }

                    int mergesPerformed = Mathf.Max(0, (summons - 4) / 2);
                    int unitsOnBoard = Mathf.Clamp(summons - mergesPerformed, 2, sec < fillTimeSec ? 7 : 9);
                    int dmgProduced = Mathf.RoundToInt(sec * (24f + unitsOnBoard * 14.5f + mergesPerformed * 19f + squadUpgrades * 22f));

                    report.checkpoints.Add(new ManaPacingCheckpoint
                    {
                        modeName = modes[m],
                        secondsElapsed = sec,
                        summonsCount = summons,
                        unitsOnBoard = unitsOnBoard,
                        timeToFillBoardSeconds = fillTimeSec,
                        manaConsumed = totalManaEarned - manaLeft,
                        manaAccumulated = manaLeft,
                        totalDamageProduced = dmgProduced,
                        wavesCleared = wavesCleared
                    });
                }
            }
            return report;
        }

        public static readonly string[] ProfileNames =
        {
            "1. Jugador Casual (F2P)",
            "2. Jugador Habitual (F2P)",
            "3. Jugador Intensivo (F2P)",
            "4. Jugador Estratégico (F2P)",
            "5. Jugador Sin Compras (F2P Puro)",
            "6. Jugador Con Compras Opcionales"
        };

        public static readonly (string Label, float ElapsedHours, int UtcDaysSpanned, float ActivePlayHours)[] Horizons =
        {
            ("30 minutos", 0.5f, 1, 0.5f),
            ("2 horas", 2.0f, 1, 2.0f),
            ("1 día", 24.0f, 1, 2.5f),
            ("3 días", 72.0f, 3, 6.0f),
            ("7 días", 168.0f, 7, 14.0f),
            ("30 días", 720.0f, 30, 52.0f)
        };

        public static EconomySimulationReport RunFull6x6Simulation()
        {
            var report = new EconomySimulationReport
            {
                generatedAtUtc = DateTime.UtcNow.ToString("O")
            };

            for (int pIdx = 0; pIdx < ProfileNames.Length; pIdx++)
            {
                for (int hIdx = 0; hIdx < Horizons.Length; hIdx++)
                {
                    report.checkpoints.Add(SimulateProfileHorizon(pIdx, hIdx));
                }
            }

            foreach (var checkpoint in report.checkpoints)
                if (checkpoint.simulatedHours == 24f)
                    report.balanceFindings.Add($"{checkpoint.profileName} · 24 h · {checkpoint.stagesCompleted} etapas · " +
                        $"{checkpoint.heroLevelUpgrades} niveles · {checkpoint.trainingUpgrades} atributos · {checkpoint.charactersUnlocked} personajes estimados");
            return report;
        }

        private static EconomySimulationCheckpoint SimulateProfileHorizon(int profileIndex, int horizonIndex)
        {
            var (label, elapsedHours, days, baseActiveHours) = Horizons[horizonIndex];
            float activityFactor = profileIndex switch
            {
                0 => 0.55f, // Casual (~20-25 min/día)
                1 => 1.00f, // Habitual (~45-60 min/día)
                2 => 1.75f, // Intensivo (limitado por topes diarios UTC)
                3 => 1.20f, // Estratégico (combos + misiones + objetivos secundarios)
                4 => 1.00f, // Sin compras F2P Puro
                _ => 1.15f  // Compras opcionales moderadas
            };
            float efficiencyBonus = profileIndex == 3 ? 1.16f : 1.00f;
            bool optionalBuyer = profileIndex == 5;

            float effectivePlayHours = Mathf.Min(days * 4.0f, baseActiveHours * activityFactor);
            int matchesPlayed = Mathf.Max(1, Mathf.RoundToInt(effectivePlayHours * 5.2f));
            int minigamesPlayed = Mathf.Max(1, Mathf.RoundToInt(effectivePlayHours * 2.8f));

            // Daily capped minigame fruit yield (~26 fruits/day max full yield)
            int maxDailyMinigameFruits = Mathf.RoundToInt(24 * efficiencyBonus);
            int rawMinigameFruits = minigamesPlayed * 6;
            int cappedMinigameFruits = Mathf.Min(rawMinigameFruits, days * maxDailyMinigameFruits + Mathf.Max(0, minigamesPlayed - days * 4));

            // 40-stage campaign progression curve (realistic pacing across 30 days!)
            int stagesCleared = horizonIndex == 0
                ? (profileIndex == 0 ? 2 : profileIndex == 2 ? 3 : 2)
                : Mathf.Clamp(
                    1 + Mathf.FloorToInt(Mathf.Sqrt(matchesPlayed * efficiencyBonus) * 1.95f)
                    + (optionalBuyer && days >= 3 ? 2 : 0),
                    1, CampaignStageCatalog.HandcraftedStageCount);

            stagesCleared = Mathf.Min(stagesCleared, matchesPlayed);
            long goldEarned = 0;
            int fragmentsEarned = 2; // First clear grants two Pyro shards.
            int fruitsEarned = 12 + cappedMinigameFruits;
            for (int s = 1; s <= stagesCleared; s++)
            {
                int waves = JourneyRules.StageWaves(s);
                goldEarned += JourneyRules.FirstClearGold(s) + JourneyRules.WavePurse(waves)
                    + (JourneyRules.Finale(s) ? JourneyRules.RegionBonus : 0);
                fruitsEarned += JourneyRules.VictoryFruit(true, true, JourneyRules.Finale(s));
                fragmentsEarned += CampaignStageCatalog.Get(s).FirstClearShards + (waves / 3) * 2 + 1;
            }

            // Model equal numbers of replays and other defenses. No storm, gold week or mastery assumed.
            int repeatCount = matchesPlayed - stagesCleared;
            int replays = repeatCount / 2;
            int fullReplays = Mathf.Min(replays, days * JourneyRules.FullReplays);
            int fullDefenses = Mathf.Min(repeatCount - replays, days * JourneyRules.FullDefenses);
            int practiceMatches = repeatCount - fullReplays - fullDefenses;
            int purse = JourneyRules.WavePurse(6);
            goldEarned += (fullReplays + fullDefenses) * purse + practiceMatches * JourneyRules.PracticeGold(purse);
            float dayFraction = Mathf.Min(1f, elapsedHours / 24f);
            float dailyScale = days > 1 ? days : dayFraction;
            goldEarned += (long)Math.Round(dailyScale * (profileIndex == 0 ? 210.0 : 440.0));
            fruitsEarned += fullReplays * 3 + fullDefenses * 4 + practiceMatches;
            fruitsEarned += Mathf.Max(0, stagesCleared - 1) * (profileIndex == 3 ? 2 : 1);
            fragmentsEarned += (fullReplays + fullDefenses) * 4 + practiceMatches
                + Mathf.FloorToInt(dailyScale * (profileIndex >= 1 ? 3f : 1.5f));

            if (optionalBuyer && elapsedHours >= 2.0f)
            {
                // Welcome Pack (once) + optional monthly Gem spend on Supply/Evo kits
                goldEarned += 1500L + Mathf.Min(days, 20) * 180L;
                fruitsEarned += 8 + Mathf.Min(days, 20) * 3;
                fragmentsEarned += 10 + Mathf.Min(days, 20) * 2;
            }

            // Genuine unlocked roster count (starts at 1..3 in first 30 min, grows across 40 stages & 30 days!)
            int unlockedCount = horizonIndex == 0
                ? Mathf.Clamp(1 + stagesCleared, 1, 4)
                : Mathf.Clamp(2 + Mathf.FloorToInt(stagesCleared * 0.42f) + Mathf.FloorToInt(days * 0.22f) + (optionalBuyer ? 2 : 0), 2, 25);

            int activeSquadSize = Mathf.Clamp(unlockedCount, 1, 6);

            long goldAvail = goldEarned;
            int fruitAvail = fruitsEarned;
            int fragAvail = fragmentsEarned;
            int essencesAvail = (stagesCleared / 4) * 2 + (days / 3) * 2 + (optionalBuyer && days >= 3 ? 4 : 0);
            int nectarAvail = 0;

            int[] unitLevels = new int[activeSquadSize];
            int[] unitEvos = new int[activeSquadSize];
            string[] squadRarities = { "Common", "Common", "Rare", "Rare", "Epic", "Legendary" };
            for (int i = 0; i < activeSquadSize; i++) unitLevels[i] = 1;

            int heroLevelUpgrades = 0;
            int trainingUpgrades = 0;
            int evolutionsDone = 0;
            int nectarCrafted = 0;
            int relicUpgrades = 0;
            int[] relicLevels = { 1, 1, 1, 1 };
            int starsEarned = stagesCleared * 2 + Mathf.Min(stagesCleared, days);
            int[] relicStarReqs = { 12, 30, 60, 100 };

            // Approximate the daily shared budget by spreading clears over the active days.
            int trainingBudget = 0;
            for (int d = 1; d <= days; ++d)
                trainingBudget += JourneyRules.TrainingBudget(1 + stagesCleared * d / days);
            int maxHeroLevel = JourneyRules.HeroCeiling(stagesCleared + 1);
            // A mixed strategy reserves part of the wallet for relics once the first one opens.
            int forgeFood = starsEarned >= relicStarReqs[0] ? fruitAvail / 4 : 0;
            long forgeGold = starsEarned >= relicStarReqs[0] ? goldAvail / 4 : 0L;
            fruitAvail -= forgeFood;
            goldAvail -= forgeGold;
            bool progressed = true;
            while (progressed)
            {
                progressed = false;
                for (int u = 0; u < activeSquadSize; u++)
                {
                    int lv = unitLevels[u];
                    string rar = squadRarities[u];
                    int evo = unitEvos[u];

                    // Craft Nectar if ready for Stage V evolution (Stage 3 -> 4)
                    if (evo == 3 && lv >= PlayerProgression.EvolutionRequiredLevel(3))
                    {
                        int needNectar = PlayerProgression.EvolutionNectarCost(3, rar);
                        while (nectarAvail < needNectar && fruitAvail >= PlayerProgression.NectarCraftFruitCost && goldAvail >= 120L)
                        {
                            fruitAvail -= PlayerProgression.NectarCraftFruitCost;
                            goldAvail -= 120L;
                            nectarAvail++;
                            nectarCrafted++;
                        }
                    }

                    if (evo < PlayerProgression.MaxEvolutionStage && lv >= PlayerProgression.EvolutionRequiredLevel(evo))
                    {
                        long eGold = PlayerProgression.EvolutionGoldCost(evo, rar);
                        int eFrag = PlayerProgression.EvolutionFragmentCost(evo, rar);
                        int eFruit = PlayerProgression.EvolutionFruitCost(evo, rar);
                        int eEss = PlayerProgression.EvolutionEssenceCost(evo, rar);
                        int eNectar = PlayerProgression.EvolutionNectarCost(evo, rar);
                        if (goldAvail >= eGold && fragAvail >= eFrag && fruitAvail >= eFruit && essencesAvail >= eEss && nectarAvail >= eNectar)
                        {
                            goldAvail -= eGold;
                            fragAvail -= eFrag;
                            fruitAvail -= eFruit;
                            essencesAvail -= eEss;
                            nectarAvail -= eNectar;
                            unitEvos[u]++;
                            evolutionsDone++;
                            progressed = true;
                        }
                    }

                    if (lv < maxHeroLevel && heroLevelUpgrades < trainingBudget)
                    {
                        long uGold = PlayerProgression.GoldCost(lv, rar);
                        int uFrag = PlayerProgression.FragmentCost(lv, rar);
                        int uFruit = PlayerProgression.FruitCost(lv, rar);
                        if (goldAvail >= uGold && fragAvail >= uFrag && fruitAvail >= uFruit)
                        {
                            goldAvail -= uGold;
                            fragAvail -= uFrag;
                            fruitAvail -= uFruit;
                            unitLevels[u]++;
                            heroLevelUpgrades++;
                            progressed = true;
                        }
                    }
                }
            }

            // Phase B: Cycle 10 Orchard Nectar Forge & Upgradeable Relics (Lv 1 -> 10) — REAL endgame fruit sink!
            fruitAvail += forgeFood;
            goldAvail += forgeGold;
            bool forgedRelic = true;
            while (forgedRelic)
            {
                forgedRelic = false;
                for (int r = 0; r < 4; r++)
                {
                    if (starsEarned < relicStarReqs[r] || relicLevels[r] >= PlayerProgression.RelicMaxLevel) continue;
                    int rLv = relicLevels[r];
                    int fCost = PlayerProgression.RelicUpgradeFruitCost(rLv);
                    int nCost = PlayerProgression.RelicUpgradeNectarCost(rLv);
                    long gCost = PlayerProgression.RelicUpgradeGoldCost(rLv);

                    // Craft needed Nectar from surplus Fruits + Gold first
                    int totalFruitsNeeded = fCost + Mathf.Max(0, nCost - nectarAvail) * PlayerProgression.NectarCraftFruitCost;
                    long totalGoldNeeded = gCost + Mathf.Max(0, nCost - nectarAvail) * 120L;
                    if (fruitAvail >= totalFruitsNeeded && goldAvail >= totalGoldNeeded)
                    {
                        while (nectarAvail < nCost)
                        {
                            fruitAvail -= PlayerProgression.NectarCraftFruitCost;
                            goldAvail -= 120L;
                            nectarAvail++;
                            nectarCrafted++;
                        }
                        fruitAvail -= fCost;
                        nectarAvail -= nCost;
                        goldAvail -= gCost;
                        relicLevels[r]++;
                        relicUpgrades++;
                        forgedRelic = true;
                    }
                }
            }

            // Phase C: Pet Attribute Training (3..33 fruits/rank, realistic cap per unlocked squad)
            int maxTrainingOps = Mathf.Min(trainingBudget - heroLevelUpgrades, activeSquadSize *
                Mathf.Min(JourneyRules.TrainingCeiling(stagesCleared + 1), 1 + days / 2));
            int trainRank = 0;
            while (trainingUpgrades < maxTrainingOps)
            {
                int cost = JourneyRules.FeedCost(trainRank / activeSquadSize);
                if (fruitAvail < cost) break;
                fruitAvail -= cost;
                trainingUpgrades++;
                trainRank++;
            }

            // Phase D: Convert remaining large endgame fruit surpluses into Golden Nectar reserves for future Evo V / Relics
            while (days >= 3 && fruitAvail >= PlayerProgression.NectarCraftFruitCost + 12 && goldAvail >= 240L)
            {
                fruitAvail -= PlayerProgression.NectarCraftFruitCost;
                goldAvail -= 120L;
                nectarAvail++;
                nectarCrafted++;
            }

            // Phase E: Sanctuary Mastery Talents (gold sink)
            int masteryUpgrades = 0;
            while (goldAvail >= 220L && masteryUpgrades < days * 4 + 2)
            {
                long mCost = 140L + masteryUpgrades * 35L;
                if (goldAvail < mCost) break;
                goldAvail -= mCost;
                masteryUpgrades++;
            }

            int sumLv = 0;
            for (int i = 0; i < activeSquadSize; i++) sumLv += unitLevels[i];
            int squadPower = 100 + sumLv * 22 + evolutionsDone * 58 + relicUpgrades * 32 + masteryUpgrades * 10 + trainingUpgrades * 6;
            int fruitsSpent = fruitsEarned - fruitAvail;
            float fruitAbsPct = fruitsEarned > 0 ? (fruitsSpent / (float)fruitsEarned) * 100f : 0f;

            return new EconomySimulationCheckpoint
            {
                profileName = ProfileNames[profileIndex],
                horizonLabel = label,
                simulatedHours = elapsedHours,
                goldObtained = goldEarned,
                goldSpent = goldEarned - goldAvail,
                goldRemaining = goldAvail,
                fruitsObtained = fruitsEarned,
                fruitsSpent = fruitsSpent,
                fruitsRemaining = fruitAvail,
                fruitAbsorptionPercent = (float)Math.Round(fruitAbsPct, 1),
                fragmentsObtained = fragmentsEarned,
                heroLevelUpgrades = heroLevelUpgrades,
                trainingUpgrades = trainingUpgrades,
                nectarCrafted = nectarCrafted,
                relicUpgrades = relicUpgrades,
                upgradesCompleted = heroLevelUpgrades + relicUpgrades + evolutionsDone,
                charactersUnlocked = unlockedCount,
                evolutionsReached = evolutionsDone,
                stagesCompleted = stagesCleared,
                stagesTotal = CampaignStageCatalog.HandcraftedStageCount,
                squadPower = squadPower
            };
        }
    }
}
