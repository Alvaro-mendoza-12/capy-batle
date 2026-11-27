using CapyMergeDefense.Animation;
using CapyMergeDefense.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        internal enum EnemyKind { Bandit, Scout, Tank, Flyer, Slinger, Elite, Queen, AshShaman, VoidStalker, Splitter, MiniSplit }

        private readonly Texture2D[][] _enemyArt = new Texture2D[11][];
        private const float BossRoarWindup = 1.65f;
        private readonly SparkParticle[] _sparks = new SparkParticle[42];
        private RectTransform _cue;
        private CanvasGroup _cueFade;
        private RectTransform _sparksLayer;
        private RawImage _cuePortrait;
        private Text _cueTitle, _cueDetail;
        private RawImage _selectionRange;
        private float _cueAt, _crystalHitAt = -10, _cueLength;
        private int _sparkIndex;

        private struct SparkParticle
        {
            public RawImage Image;
            public Vector2 Origin;
            public Vector2 Speed;
            public Color Tint;
            public float Started;
        }

        internal static EnemyKind SelectEnemy(int wave, int beat, bool boss)
        {
            if (boss) return EnemyKind.Queen;
            if (wave >= 12 && beat % 11 == 5) return EnemyKind.VoidStalker;
            if (wave >= 9 && beat % 11 == 8) return EnemyKind.AshShaman;
            if (wave >= 7 && beat % 13 == 9) return EnemyKind.Elite;
            if (wave >= 5 && beat % 9 == 6) return EnemyKind.Slinger;
            if (wave >= 4 && beat % 7 == 4) return EnemyKind.Flyer;
            if (wave >= 3 && beat % 7 == 5) return EnemyKind.Splitter;
            if (wave >= 3 && beat % 7 == 2) return EnemyKind.Tank;
            if (wave >= 2 && beat % 5 == 3) return EnemyKind.Scout;
            return EnemyKind.Bandit;
        }

        internal static EnemyKind SelectCampaignEnemy(int stage, int wave, int threatWave, int beat, bool boss)
        {
            if (boss) return EnemyKind.Queen;
            if (stage >= 33 && wave >= 2 && beat % 5 == 4) return EnemyKind.VoidStalker;
            if (stage >= 25 && wave >= 2 && beat % 6 == 3) return EnemyKind.AshShaman;
            if (stage >= 2 && wave >= 2)
            {
                if (stage >= 3 && !Data.JourneyRules.UsesTwoTowers(stage) && beat % 6 == 2) return EnemyKind.Splitter;
                if (stage >= 4 && wave >= 3 && beat % 6 == 4) return EnemyKind.Elite;
                if (stage >= 3 && beat % 5 == 2) return EnemyKind.Tank;
                if (beat % 4 == 3)
                {
                    return ((Data.JourneyRules.Region(stage) - 1) % 5) switch
                    {
                        1 => EnemyKind.Flyer,
                        2 => EnemyKind.Slinger,
                        3 => EnemyKind.AshShaman,
                        4 => EnemyKind.VoidStalker,
                        _ => wave >= 3 ? EnemyKind.Flyer : EnemyKind.Scout
                    };
                }
            }
            EnemyKind fallback = SelectEnemy(threatWave, beat, false);
            return Data.JourneyRules.UsesTwoTowers(stage) && fallback == EnemyKind.Splitter ? EnemyKind.Bandit : fallback;
        }

        private bool BossEntersOnThisSpawn => IsBossWave &&
            _remainingToSpawn == (_mode == DefenseMode.Campaign ? 3 : 1);

        private string RegionalEnemyArt(EnemyKind kind)
        {
            if (kind is not (EnemyKind.Bandit or EnemyKind.Scout)) return null;
            DefenseMode climate = _mode == DefenseMode.Campaign ? CampaignClimate : _mode;
            return climate switch
            {
                DefenseMode.Frost => "GlacierFox",
                DefenseMode.Jungle => "FernGecko",
                DefenseMode.Desert => "DuneArmadillo",
                _ => null
            };
        }

        private static (float toughness, float pace, float width) EnemyStyle(EnemyKind kind)
        {
            return kind switch
            {
                EnemyKind.Scout => (.64f, 1.44f, 128),
                EnemyKind.Tank => (1.40f, .72f, 151),
                EnemyKind.Flyer => (.76f, 1.20f, 137),
                EnemyKind.Slinger => (.91f, .96f, 145),
                EnemyKind.Elite => (1.57f, .81f, 162),
                EnemyKind.AshShaman => (1.28f, .88f, 156),
                EnemyKind.VoidStalker => (1.06f, 1.32f, 148),
                EnemyKind.Splitter => (1.22f, .84f, 154),
                EnemyKind.MiniSplit => (.38f, 1.38f, 98),
                EnemyKind.Queen => (1, .65f, 247),
                _ => (1, 1, 134)
            };
        }

        private static int EnemyManaReward(EnemyKind kind) => kind switch
        {
            EnemyKind.Queen => 14,
            EnemyKind.Elite or EnemyKind.AshShaman or EnemyKind.VoidStalker => 6,
            EnemyKind.Splitter => 5,
            EnemyKind.MiniSplit => 2,
            EnemyKind.Tank => 5,
            EnemyKind.Slinger => 4,
            EnemyKind.Flyer => 3,
            _ => 3
        };

        private static string EnemyArtName(EnemyKind kind) => kind switch
        {
                EnemyKind.Scout => "Scout",
                EnemyKind.Tank => "Tank",
                EnemyKind.Splitter => "Tank",
                EnemyKind.MiniSplit => "Bandit",
                EnemyKind.Flyer => "Moth",
                EnemyKind.Slinger => "Slinger",
                EnemyKind.Elite => "Guard",
                EnemyKind.AshShaman => "AshShaman",
                EnemyKind.VoidStalker => "VoidStalker",
                EnemyKind.Queen => "Queen",
                _ => "Bandit"
        };

        private Texture2D[] EnemyArt(EnemyKind kind)
        {
            if (_enemyArt[(int)kind] != null) return _enemyArt[(int)kind];
            Texture2D portrait = StoryImage("Enemies/" + EnemyArtName(kind));
            if (portrait == null && kind == EnemyKind.Elite) portrait = StoryImage("Enemies/Tank");
            _enemyArt[(int)kind] = portrait != null ? new[] { portrait } :
                ArtFor(kind == EnemyKind.Queen ? "obsidian_caiman" : "marsh_bandit").Idle;
            return _enemyArt[(int)kind];
        }

        private void AdvanceEnemyAction(EnemyView view, float delta)
        {
            if (view.Enemy.isBoss && !view.Raged && view.Enemy.currentHp <= view.Enemy.maxHp * .5f)
            {
                view.Raged = true;
                view.Enemy.baseSpeed *= 1.23f;
                view.Enemy.stunResistance = Mathf.Max(view.Enemy.stunResistance, .30f);
                view.Tint = Peach;
                var boss = (CapyMergeDefense.Data.CampaignBossArchetype)(view.Enemy.bossArchetype + 1);
                BattleCue(CapyMergeDefense.Data.CampaignStageCatalog.BossDisplayName(boss, _routeLevel),
                    "Furia · Avanza un 23 % más rápido", view.Animation[0]);
                StageBurst((Vector2)view.Enemy.transform.position * 100, Peach, 15);
                PlayCue(1);
            }

            // Specialized Enemy Behavior 1: Fast Scout Sprint Burst at <= 75% HP (cancelled by Frost slow!)
            if (view.Kind == EnemyKind.Scout && !view.Raged && (_mode != DefenseMode.Campaign || _routeLevel >= 2 || _wave.currentWave >= 2) &&
                view.Enemy.currentHp <= view.Enemy.maxHp * 0.75f && view.Enemy.slowTimer <= 0f)
            {
                view.Raged = true;
                view.Enemy.baseSpeed *= 1.24f;
                Vector2 pos = (Vector2)view.Enemy.transform.localPosition * 100f;
                StageBurst(pos, GoldStar, 6);
                SpawnFloatingText(pos + Vector2.up * 34f, "¡Esprint!", GoldStar, 22, 0.55f, 1.05f);
            }

            // Protector Shield Tether: active Elite & AshShaman radiate 22% protection to adjacent allies
            if ((view.Kind == EnemyKind.Elite || view.Kind == EnemyKind.AshShaman) && view.Enemy.stunTimer <= 0f)
            {
                Vector3 protectorPos = view.Enemy.transform.position;
                foreach (var other in _enemies)
                {
                    if (other == null || other == view || !other.Enemy.gameObject.activeSelf || other.Enemy.isBoss) continue;
                    if ((other.Enemy.transform.position - protectorPos).sqrMagnitude <= 1.85f * 1.85f)
                        other.Enemy.IsProtectedByTether = true;
                }
            }

            // Specialized Enemy Behavior 2: Elite Support Shaman Aura (heals & rallies nearby invaders every 4.8s!)
            if (view.Kind == EnemyKind.Elite && view.Enemy.stunTimer <= 0f && (_mode != DefenseMode.Campaign || _routeLevel >= 4))
            {
                view.ActionDelay -= delta;
                if (view.ActionDelay <= 0f)
                {
                    view.ActionDelay = 4.8f;
                    int rallied = 0;
                    Vector3 originPos = view.Enemy.transform.position;
                    foreach (var other in _enemies)
                    {
                        if (other == null || other == view || !other.Enemy.gameObject.activeSelf || other.Enemy.isBoss) continue;
                        if ((other.Enemy.transform.position - originPos).sqrMagnitude <= 2.2f * 2.2f)
                        {
                            other.Enemy.currentHp = Mathf.Min(other.Enemy.maxHp, other.Enemy.currentHp + other.Enemy.maxHp * 0.08f);
                            rallied++;
                        }
                    }
                    if (rallied > 0)
                    {
                        Vector2 uiPos = (Vector2)view.Enemy.transform.localPosition * 100f;
                        SpawnRingBurst(uiPos, Mint, 180f, 0.32f);
                        SpawnFloatingText(uiPos + Vector2.up * 38f, $"¡Apoyo Élite +{rallied}!", Mint, 23, 0.65f, 1.12f);
                    }
                }
                return;
            }

            // Specialized Enemy Behavior 4 (Cap. 4 Volcánico): AshShaman grants a temporary Magma Barrier Shield to allies!
            if (view.Kind == EnemyKind.AshShaman && view.Enemy.stunTimer <= 0f)
            {
                view.ActionDelay -= delta;
                if (view.ActionDelay <= 0f)
                {
                    view.ActionDelay = 5.2f;
                    int shielded = 0;
                    Vector3 originPos = view.Enemy.transform.position;
                    foreach (var other in _enemies)
                    {
                        if (other == null || other == view || !other.Enemy.gameObject.activeSelf || other.Enemy.isBoss) continue;
                        if ((other.Enemy.transform.position - originPos).sqrMagnitude <= 2.4f * 2.4f && other.Enemy.shieldHp <= 0f)
                        {
                            other.Enemy.SetShield(other.Enemy.maxHp * 0.14f);
                            shielded++;
                            if (shielded >= 2) break;
                        }
                    }
                    if (shielded > 0)
                    {
                        Vector2 uiPos = (Vector2)view.Enemy.transform.localPosition * 100f;
                        SpawnRingBurst(uiPos, Clay, 200f, 0.36f);
                        SpawnFloatingText(uiPos + Vector2.up * 38f, $"¡Escudo Ceniza ×{shielded}!", Peach, 23, 0.70f, 1.15f);
                    }
                }
                return;
            }

            // Specialized Enemy Behavior 5 (Cap. 5 Eclipse): VoidStalker triggers Spectral Phase (45% dmg reduction for 2.4s) at <= 50% HP!
            if (view.Kind == EnemyKind.VoidStalker)
            {
                if (!view.Raged && view.Enemy.currentHp <= view.Enemy.maxHp * 0.50f && view.Enemy.stunTimer <= 0f)
                {
                    view.Raged = true;
                    view.ActionDelay = 2.4f;
                    view.Enemy.damageReduction = 0.45f;
                    view.Tint = new Color32(184, 138, 255, 195);
                    Vector2 uiPos = (Vector2)view.Enemy.transform.localPosition * 100f;
                    SpawnRingBurst(uiPos, NovvinViolet, 190f, 0.34f);
                    SpawnFloatingText(uiPos + Vector2.up * 36f, "¡Fase Espectral!", NovvinViolet, 23, 0.75f, 1.12f);
                }
                else if (view.Raged && view.ActionDelay > 0f)
                {
                    view.ActionDelay -= delta;
                    if (view.ActionDelay <= 0f || view.Enemy.stunTimer > 0f)
                    {
                        view.ActionDelay = 0f;
                        view.Enemy.damageReduction = 0f;
                        view.Tint = Color.white;
                    }
                }
                return;
            }

            if (view.Kind is EnemyKind.Splitter or EnemyKind.MiniSplit) return;

            if (view.Kind != EnemyKind.Slinger || view.Enemy.stunTimer > 0) return;
            view.ActionDelay -= delta;
            if (view.ActionDelay > 0 && view.ActionDelay <= 0.58f && !view.Raged)
            {
                view.Raged = true;
                UnitView previewTarget = FindSlingerTarget(view.Enemy.transform.position);
                if (previewTarget != null)
                {
                    Vector2 at = SlotCenter(previewTarget.Unit.slotIndex);
                    SpawnRingBurst(at, Peach, 145f, 0.50f);
                    SpawnFloatingText(at + Vector2.up * 46f, "¡Apuntando!", Peach, 21, 0.52f, 1.08f);
                }
            }
            if (view.ActionDelay > 0) return;

            // Tactical Slinger AI: prioritizes the highest-rank attacker in range to disrupt the player's carry!
            UnitView bestTarget = FindSlingerTarget(view.Enemy.transform.position);
            if (bestTarget == null) return;
            UnitView closest = bestTarget;
            view.ActionDelay = 5.6f;
            view.Raged = false;
            Vector3 origin = view.Enemy.transform.position;
            if (closest.Unit.StaggerProtection > 0)
            {
                closest.Unit.StaggerProtection--;
                StageBurst((Vector2)closest.Combat.transform.localPosition * 100, Mint, 5);
                FlashAttack(origin, closest.Combat.transform.position, "marsh_slinger");
                return;
            }
            int guard = Data.PlayerProgression.Find(_profile, closest.Unit.unitId)?.guardTraining ?? 0;
            if (closest.Combat.DelayAttack(1.05f * (1f - .04f * guard)))
                FlashAttack(origin, closest.Combat.transform.position, "marsh_slinger");
        }

        internal void JumpToWaveForTest(int wave) => BeginWave(Mathf.Max(1, wave), 0.1f);

        private UnitView FindSlingerTarget(Vector3 origin)
        {
            UnitView bestTarget = null;
            float bestPriority = float.NegativeInfinity;
            float maxRangeSq = 3.35f * 3.35f;
            foreach (var slot in _units)
            {
                if (slot.Unit == null || !_catalog.TryGetValue(slot.Unit.unitId, out var defender) || !IsUnitAttacker(defender)) continue;
                float distSq = (slot.Combat.transform.position - origin).sqrMagnitude;
                if (distSq >= maxRangeSq) continue;
                float prio = slot.Unit.rank * 10f - distSq;
                if (prio <= bestPriority) continue;
                bestPriority = prio;
                bestTarget = slot;
            }
            return bestTarget;
        }

        internal struct PendingSplitterSpawn
        {
            public Vector3 WorldPos;
            public int WaypointIdx;
            public int Lane;
            public float MaxHp;
            public float Speed;
            public BattleElement Element;
        }

        private readonly System.Collections.Generic.Queue<PendingSplitterSpawn> _pendingSplitSpawns =
            new System.Collections.Generic.Queue<PendingSplitterSpawn>(12);

        private void EnqueueSplitterChildren(EnemyEntity deadSplitter)
        {
            if (deadSplitter == null || !deadSplitter.isSplitter || deadSplitter.isMiniSplit) return;
            _pendingSplitSpawns.Enqueue(new PendingSplitterSpawn
            {
                WorldPos = deadSplitter.transform.position,
                WaypointIdx = deadSplitter.CurrentWaypointIndex,
                Lane = deadSplitter.Lane,
                MaxHp = Mathf.Max(22f, deadSplitter.maxHp * 0.34f),
                Speed = Mathf.Max(1.45f, deadSplitter.baseSpeed * 1.48f),
                Element = deadSplitter.Element
            });
        }

        private void FlushPendingSplitterSpawns()
        {
            while (_pendingSplitSpawns.Count > 0)
            {
                var req = _pendingSplitSpawns.Dequeue();
                if (_enemies.Count >= 26) continue;
                var route = RouteFor(req.Lane);
                for (int i = 0; i < 2; i++)
                {
                    EnemyView child = _pool.Count > 0 ? _pool.Pop() : CreateEnemy();
                    Vector3 offset = new Vector3((i == 0 ? -0.18f : 0.18f), (i == 0 ? 0.12f : -0.12f), 0f);
                    child.Enemy.Initialize(route, req.MaxHp, req.Speed, boss: false);
                    child.Enemy.SyncWaypointAt(req.WaypointIdx, req.WorldPos + offset);
                    child.Enemy.Lane = req.Lane;
                    child.Enemy.Element = req.Element;
                    child.Enemy.isSplitter = false;
                    child.Enemy.isMiniSplit = true;
                    child.Enemy.manaReward = 2;
                    child.Enemy.crystalDamage = 1;
                    child.Kind = EnemyKind.MiniSplit;
                    child.NextCounterattack = _matchClock + 2.5f;
                    child.ActionDelay = 3f;
                    child.Raged = false;
                    child.Animation = EnemyArt(EnemyKind.MiniSplit);
                    child.WalkStrip = _stripLib.Get("enemy_Bandit_walk");
                    child.RoarStrip = null;
                    child.WalkTime = i * 0.35f;
                    child.LastHp = req.MaxHp;
                    child.HitFlashUntil = -1f;
                    child.Tint = new Color32(150, 245, 190, 255);
                    child.Art.color = child.Tint;
                    child.Facing = 1f;
                    child.Art.rectTransform.localScale = Vector3.one;
                    child.Art.texture = child.Animation[0];
                    child.Art.uvRect = WholeImage;
                    FrameStripLibrary.ApplyFrame(child.Art, child.WalkStrip, 0);
                    child.Art.rectTransform.sizeDelta = Vector2.one * 96f;
                    Vector2 uiStart = (Vector2)(req.WorldPos + offset) * 100f;
                    ShowEnemyArt(child, uiStart);
                    if (child.Shadow != null)
                    {
                        child.Shadow.rectTransform.sizeDelta = new Vector2(68f, 22f);
                        child.Shadow.rectTransform.anchoredPosition = uiStart + new Vector2(0, -34f);
                        child.Shadow.gameObject.SetActive(true);
                    }
                    if (child.HealthImage != null) child.HealthImage.color = Mint;
                    _enemies.Add(child);
                    _targets.Add(child.Enemy);
                }
                Vector2 fxPos = (Vector2)req.WorldPos * 100f;
                SpawnRingBurst(fxPos, Mint, 170f, 0.32f);
                StageBurst(fxPos, Mint, 10);
                SpawnFloatingText(fxPos + Vector2.up * 36f, "¡División!", Mint, 24, 0.65f, 1.15f);
            }
        }

        private void CreateBattleCues()
        {
            _sparksLayer = Rect("Partículas del junco", _battleWorld, Vector2.zero, Vector2.zero);
            _cue = HubCard("Aviso de oleada", _battle, new Vector2(0, -514), new Vector2(970, 66), HubCoal, HubAccent);
            _cueFade = _cue.gameObject.AddComponent<CanvasGroup>();
            _cueFade.blocksRaycasts = false;
            _cuePortrait = AddArt(Rect("Retrato", _cue, new Vector2(-443, 0), Vector2.one * 51), null, Color.clear);
            _cueTitle = Label("Oleada", _cue, "", new Vector2(-225, 0), new Vector2(348, 58), 31, Cream, true);
            _cueDetail = Label("Táctica", _cue, "", new Vector2(197, 0), new Vector2(510, 58), 27, Mint);
            _cue.gameObject.SetActive(false);
        }

        private void BattleCue(string title, string detail, Texture2D portrait)
        {
            _cueAt = _matchClock;
            _cueLength = portrait != null ? 3.1f : 2.1f;
            _cueTitle.text = title;
            _cueDetail.text = detail;
            _cuePortrait.texture = portrait;
            _cuePortrait.color = portrait != null ? Color.white : Color.clear;
            _status.enabled = false;
            _cueFade.alpha = 1;
            _cue.gameObject.SetActive(true);
        }

        private void CrystalHurt(int lives)
        {
            _crystalHitAt = _matchClock;
            StageBurst(_wave.waypoints[_wave.waypoints.Count - 1] * 100, Peach, 14);
            if (lives > 0) PlayCue(4);
        }

        private Vector2 SlotCenter(int index) =>
            ((RectTransform)_units[index].Art.rectTransform.parent).anchoredPosition;

        private float LaneReach(Vector3 origin)
        {
            if (IsWaveCardsMode)
                return Mathf.Min(Mathf.Abs(origin.x - FrontlineTrails[0][0].x),
                    Mathf.Min(Mathf.Abs(origin.x - FrontlineTrails[1][0].x), Mathf.Abs(origin.x - FrontlineTrails[2][0].x))) + 1.15f;
            if (TwoTowers)
                return Mathf.Min(Mathf.Abs(origin.x - TowerTrails[0][0].x), Mathf.Abs(origin.x - TowerTrails[1][0].x)) + .66f;
            float nearest = float.PositiveInfinity;
            for (int i = 1; i < _wave.waypoints.Count; i++)
            {
                Vector3 start = _wave.waypoints[i - 1];
                Vector3 segment = _wave.waypoints[i] - start;
                if (segment.sqrMagnitude <= Mathf.Epsilon) continue;
                float at = Mathf.Clamp01(Vector3.Dot(origin - start, segment) / segment.sqrMagnitude);
                nearest = Mathf.Min(nearest, (origin - (start + segment * at)).magnitude);
            }
            return float.IsInfinity(nearest) ? 0 : nearest + 1.35f;
        }

        private void ShowAttackReach(int index)
        {
            UnitView slot = _units[index];
            if (slot.Unit == null || slot.Combat.attackRange <= 0f) return;
            _selectionRange.texture = V2Tex("UI/TacticalRingV4") ?? _pulseTexture ?? CreateRingTexture();
            _selectionRange.color = new Color(0.77f, 0.93f, 1f, 0.30f);
            _selectionRange.rectTransform.anchoredPosition = SlotCenter(index);
            // The outer rim of the texture is 87.5% of its extent.
            _selectionRange.rectTransform.sizeDelta = Vector2.one * (slot.Combat.attackRange * 200 / .875f);
            _selectionRange.gameObject.SetActive(true);
        }

        private void StageBurst(Vector2 at, Color tint, int count)
        {
            count = _effectsQuality == 0 ? Mathf.Min(count, 4) : _effectsQuality == 1 ? Mathf.Min(count, 12) : count;
            for (int i = 0; i < count; i++)
            {
                ref SparkParticle particle = ref _sparks[_sparkIndex++ % _sparks.Length];
                if (particle.Image == null)
                {
                    var rect = Rect("Chispa", _sparksLayer, at, Vector2.one * 16);
                    particle.Image = AddArt(rect, null, tint);
                    rect.localRotation = Quaternion.Euler(0, 0, 45);
                }
                float angle = (i * 2.399963f) + _sparkIndex * .13f;
                particle.Origin = at;
                particle.Tint = tint;
                particle.Started = _matchClock;
                particle.Speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (80 + (i % 5) * 47);
                particle.Image.rectTransform.anchoredPosition = at;
                particle.Image.color = tint;
                particle.Image.gameObject.SetActive(true);
            }
        }

        private void ClearBattleCues()
        {
            _cue.gameObject.SetActive(false);
            if (_bossHeraldV4 != null) _bossHeraldV4.gameObject.SetActive(false);
            _status.enabled = true;
            _crystalHitAt = -10;
            foreach (var particle in _sparks)
                if (particle.Image != null) particle.Image.gameObject.SetActive(false);
        }

        private void AnimateBattleCues()
        {
            if (!_playing) return;
            float hurt = Mathf.Clamp01(1 - (_matchClock - _crystalHitAt) / .48f);
            _lifeLabel.color = Color.Lerp(Cream, Peach, hurt);
            _lifeLabel.rectTransform.localScale = Vector3.one * (1 + .14f * hurt);
            if (_cue.gameObject.activeSelf)
            {
                float age = _matchClock - _cueAt;
                float enter = Mathf.SmoothStep(0, 1, age / .18f);
                _cueFade.alpha = enter * Mathf.Clamp01((_cueLength - age) / .4f);
                if (age >= _cueLength)
                {
                    _cue.gameObject.SetActive(false);
                    _status.enabled = true;
                }
            }

            foreach (var particle in _sparks)
            {
                if (particle.Image == null || !particle.Image.gameObject.activeSelf) continue;
                float t = _matchClock - particle.Started;
                float fade = 1 - t / .48f;
                if (fade <= 0)
                {
                    particle.Image.gameObject.SetActive(false);
                    continue;
                }
                particle.Image.rectTransform.anchoredPosition = particle.Origin + particle.Speed * t - Vector2.up * (t * t * 95);
                particle.Image.rectTransform.localScale = Vector3.one * fade;
                particle.Image.color = new Color(particle.Tint.r, particle.Tint.g, particle.Tint.b, fade);
            }
        }
    }
}
