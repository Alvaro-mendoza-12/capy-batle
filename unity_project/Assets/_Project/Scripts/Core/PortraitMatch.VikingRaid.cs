using System.Collections.Generic;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Incursión Vikinga — Real-time snowy fjord action-survivor arena inspired by Viking Village & 3D Game Kit.
    /// Pilot Capi Vikingo freely across the fjord, auto-throw spinning axes at incoming Frost Raiders,
    /// unleash Storm Shout AoE, collect mid-run Power Runes, and defeat the Frost Chieftain boss.
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private const float VikingArenaW = 940f;
        private const float VikingArenaH = 1040f;
        private const float VikingGoalSeconds = 45f;
        private const float VikingShoutCooldown = 6.5f;
        private const int VikingMaxEnemies = 14;
        private const int VikingMaxAxes = 10;
        private const int VikingMaxRunes = 4;

        private sealed class VikingRaider
        {
            public RectTransform Rect;
            public RawImage Art;
            public Vector2 Pos;
            public float Hp;
            public float MaxHp;
            public float Speed;
            public bool IsBoss;
            public bool Active;
        }

        private sealed class VikingAxe
        {
            public RectTransform Rect;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Life;
            public float Damage;
            public bool Active;
        }

        private sealed class VikingRune
        {
            public RectTransform Rect;
            public Vector2 Pos;
            public int Kind; // 0 = +1 Axe, 1 = +Speed, 2 = +Damage, 3 = +1 Shield
            public bool Active;
        }

        private RectTransform _vikingPanel, _vikingArena, _vikingHero, _vikingShoutRing;
        private RawImage _vikingHeroArt;
        private Text _vikingStatus, _vikingGuide, _vikingShoutLabel;
        private Button _vikingShoutBtn, _vikingRetryBtn;
        private readonly List<VikingRaider> _vikingEnemies = new List<VikingRaider>(VikingMaxEnemies);
        private readonly List<VikingAxe> _vikingAxes = new List<VikingAxe>(VikingMaxAxes);
        private readonly List<VikingRune> _vikingRunes = new List<VikingRune>(VikingMaxRunes);

        private Vector2 _vikingPos;
        private float _vikingElapsed, _vikingSpawnCd, _vikingAxeCd, _vikingShoutCd, _vikingShoutAnim, _vikingInvuln;
        private int _vikingHearts, _vikingKills, _vikingAxeCount;
        private float _vikingSpeedMult, _vikingDamageMult;
        private bool _vikingPlaying, _vikingFinished, _vikingBossSpawned;
        private bool _vikingUp, _vikingDown, _vikingLeft, _vikingRight;

        private void CreateVikingRaid()
        {
            _vikingPanel = ArcadePage("Incursión Vikinga");
            var header = Rect("Cabecera vikinga", _vikingPanel, new Vector2(0, 823), new Vector2(1080, 182));
            PinPortraitEdge(header, upper: true);
            Label("Título vikingo", header, "Incursión Vikinga", new Vector2(-36, 0), new Vector2(820, 108), 54, NovvinAqua, true);
            AddClose("Cerrar incursión vikinga", header, 455, 1, CloseVikingRaid);

            _vikingStatus = Label("Estado vikingo", _vikingPanel, "", new Vector2(0, 650), new Vector2(1010, 74), 36, Cream, true);

            _vikingArena = Rect("Fiordo nevado", _vikingPanel, new Vector2(0, 48), new Vector2(VikingArenaW, VikingArenaH));
            _vikingArena.gameObject.AddComponent<RectMask2D>();
            Texture2D frostTex = StoryImage("ArenaFrost") ?? StoryImage("Lodge/Winter");
            var bg = AddArt(_vikingArena, frostTex, frostTex != null ? new Color(0.84f, 0.92f, 1f, 1f) : new Color32(34, 58, 86, 255));
            bg.raycastTarget = false;

            // Storm Shout expanding ring
            _vikingShoutRing = Rect("Onda grito vikingo", _vikingArena, Vector2.zero, Vector2.one * 80);
            var shoutImg = AddArt(_vikingShoutRing, _pulseTexture ?? CreateRingTexture(), GoldStar);
            shoutImg.raycastTarget = false;
            _vikingShoutRing.gameObject.SetActive(false);

            // Power Rune pool
            Texture2D runeTex = V2Tex("UI/IconMana") ?? V2Tex("UI/IconGem");
            for (int i = 0; i < VikingMaxRunes; i++)
            {
                var r = Rect("Runa vikinga " + i, _vikingArena, Vector2.zero, new Vector2(68, 68));
                AddArt(Rect("Aura runa", r, Vector2.zero, Vector2.one * 82), _pulseTexture ?? CreateRingTexture(), NovvinAqua).raycastTarget = false;
                var art = AddArt(Rect("Símbolo runa", r, Vector2.zero, Vector2.one * 54), runeTex, GoldStar);
                art.preserveAspect = true;
                art.raycastTarget = false;
                r.gameObject.SetActive(false);
                _vikingRunes.Add(new VikingRune { Rect = r });
            }

            // Enemy Raider pool
            Texture2D raiderTex = StoryImage("Enemies/GlacierFox") ?? StoryImage("Enemies/Bandit");
            for (int i = 0; i < VikingMaxEnemies; i++)
            {
                var r = Rect("Invasor vikingo " + i, _vikingArena, Vector2.zero, new Vector2(88, 88));
                var art = AddArt(r, raiderTex, Color.white);
                art.preserveAspect = true;
                art.raycastTarget = false;
                r.gameObject.SetActive(false);
                _vikingEnemies.Add(new VikingRaider { Rect = r, Art = art });
            }

            // Spinning Axe projectile pool
            Texture2D axeTex = V2Tex("VFX/ProjSolar") ?? V2Tex("VFX/ProjArrow");
            for (int i = 0; i < VikingMaxAxes; i++)
            {
                var r = Rect("Hacha vikinga " + i, _vikingArena, Vector2.zero, new Vector2(58, 58));
                var art = AddArt(r, axeTex, GoldStar);
                art.preserveAspect = true;
                art.raycastTarget = false;
                r.gameObject.SetActive(false);
                _vikingAxes.Add(new VikingAxe { Rect = r });
            }

            // Hero Viking Capybara
            _vikingHero = Rect("Capi vikingo", _vikingArena, Vector2.zero, new Vector2(102, 102));
            AddArt(Rect("Anillo héroe vikingo", _vikingHero, Vector2.zero, Vector2.one * 116),
                _pulseTexture ?? CreateRingTexture(), new Color(0.32f, 0.92f, 1f, 0.42f)).raycastTarget = false;
            var heroArt = AddArt(Rect("Cuerpo vikingo", _vikingHero, Vector2.zero, Vector2.one * 96),
                HeroPortrait("capi_lightning") ?? HeroPortrait("mascot"), Color.white);
            heroArt.preserveAspect = true;
            _vikingHeroArt = heroArt;

            // Controls (D-Pad + Storm Shout)
            var controls = Rect("Mandos vikingos", _vikingPanel, new Vector2(0, -720), new Vector2(1040, 380));
            PinPortraitEdge(controls, upper: false);
            _vikingGuide = Label("Guía vikinga", controls, "", new Vector2(0, 152), new Vector2(990, 62), 29, HubAmber);

            BindStealthHold(ArcadeKey("Vikingo arriba", controls, "▲", new Vector2(-230, 52), new Vector2(170, 92), ArcadeGreen, null, out _),
                held => _vikingUp = held);
            BindStealthHold(ArcadeKey("Vikingo abajo", controls, "▼", new Vector2(-230, -134), new Vector2(170, 92), ArcadeGreen, null, out _),
                held => _vikingDown = held);
            BindStealthHold(ArcadeKey("Vikingo izquierda", controls, "◀", new Vector2(-410, -41), new Vector2(170, 92), ArcadeGreen, null, out _),
                held => _vikingLeft = held);
            BindStealthHold(ArcadeKey("Vikingo derecha", controls, "▶", new Vector2(-50, -41), new Vector2(170, 92), ArcadeGreen, null, out _),
                held => _vikingRight = held);

            _vikingShoutBtn = ArcadeKey("Grito de tormenta", controls, "Grito de\ntormenta", new Vector2(280, -41), new Vector2(360, 168),
                Clay, TriggerVikingStormShout, out _vikingShoutLabel);
            _vikingShoutLabel.resizeTextMaxSize = 34;

            _vikingRetryBtn = ArcadeKey("Repetir incursión vikinga", _vikingPanel, "Luchar de nuevo", new Vector2(0, 40), new Vector2(490, 114),
                Saffron, ResetVikingRaid, out _);
            _vikingRetryBtn.gameObject.SetActive(false);
        }

        private void OpenVikingRaid()
        {
            _vikingPanel.SetAsLastSibling();
            _vikingPanel.gameObject.SetActive(true);
            ResetVikingRaid();
        }

        private void CloseVikingRaid()
        {
            if (_vikingPanel == null) return;
            _vikingPlaying = false;
            _vikingUp = _vikingDown = _vikingLeft = _vikingRight = false;
            _vikingPanel.gameObject.SetActive(false);
        }

        private void ResetVikingRaid()
        {
            _vikingPos = Vector2.zero;
            _vikingElapsed = 0f;
            _vikingSpawnCd = 0.6f;
            _vikingAxeCd = 0.25f;
            _vikingShoutCd = 0f;
            _vikingShoutAnim = 0f;
            _vikingInvuln = 0f;
            _vikingHearts = 4;
            _vikingKills = 0;
            _vikingAxeCount = 1;
            _vikingSpeedMult = 1f;
            _vikingDamageMult = 1f;
            _vikingPlaying = true;
            _vikingFinished = false;
            _vikingBossSpawned = false;
            _vikingUp = _vikingDown = _vikingLeft = _vikingRight = false;

            foreach (var e in _vikingEnemies) { e.Active = false; e.Rect.gameObject.SetActive(false); }
            foreach (var a in _vikingAxes) { a.Active = false; a.Rect.gameObject.SetActive(false); }
            foreach (var r in _vikingRunes) { r.Active = false; r.Rect.gameObject.SetActive(false); }
            _vikingShoutRing.gameObject.SetActive(false);
            _vikingRetryBtn.gameObject.SetActive(false);
            _vikingHero.anchoredPosition = Vector2.zero;
            _vikingGuide.text = "Muévete por el fiordo: las hachas apuntan solas. ¡Recoge runas!";
            RefreshVikingHud();
        }

        private void TriggerVikingStormShout()
        {
            if (!_vikingPlaying || _vikingShoutCd > 0f) return;
            _vikingShoutCd = VikingShoutCooldown;
            _vikingShoutAnim = 0.45f;
            _vikingShoutRing.anchoredPosition = _vikingPos;
            _vikingShoutRing.sizeDelta = Vector2.one * 80f;
            _vikingShoutRing.gameObject.SetActive(true);
            PlayCue(2);

            float radius = 340f;
            float dmg = 42f * _vikingDamageMult;
            for (int i = 0; i < _vikingEnemies.Count; i++)
            {
                var e = _vikingEnemies[i];
                if (!e.Active) continue;
                Vector2 delta = e.Pos - _vikingPos;
                float d = delta.magnitude;
                if (d <= radius)
                {
                    Vector2 push = d > 1f ? delta / d : Vector2.up;
                    e.Pos += push * (e.IsBoss ? 90f : 210f);
                    DamageVikingRaider(e, dmg);
                }
            }
            RefreshVikingHud();
        }

        internal void TickVikingRaid(float dt)
        {
            if (!_vikingPlaying || _vikingPanel == null || !_vikingPanel.gameObject.activeInHierarchy) return;
            dt = Mathf.Min(dt, 0.05f);
            _vikingElapsed += dt;

            if (_vikingShoutCd > 0f) _vikingShoutCd = Mathf.Max(0f, _vikingShoutCd - dt);
            if (_vikingInvuln > 0f) _vikingInvuln = Mathf.Max(0f, _vikingInvuln - dt);

            if (_vikingShoutAnim > 0f)
            {
                _vikingShoutAnim = Mathf.Max(0f, _vikingShoutAnim - dt);
                float t = 1f - _vikingShoutAnim / 0.45f;
                _vikingShoutRing.sizeDelta = Vector2.one * Mathf.Lerp(90f, 680f, t);
                if (_vikingShoutAnim <= 0f) _vikingShoutRing.gameObject.SetActive(false);
            }

            // Player 360 movement
            float mx = (_vikingRight || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1f : 0f)
                     - (_vikingLeft || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1f : 0f);
            float my = (_vikingUp || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W) ? 1f : 0f)
                     - (_vikingDown || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S) ? 1f : 0f);
            Vector2 move = new Vector2(mx, my);
            if (move.sqrMagnitude > 1f) move.Normalize();
            _vikingPos += move * (330f * _vikingSpeedMult * dt);
            _vikingPos.x = Mathf.Clamp(_vikingPos.x, -VikingArenaW * 0.5f + 54f, VikingArenaW * 0.5f - 54f);
            _vikingPos.y = Mathf.Clamp(_vikingPos.y, -VikingArenaH * 0.5f + 54f, VikingArenaH * 0.5f - 54f);
            _vikingHero.anchoredPosition = _vikingPos;
            _vikingHeroArt.color = (_vikingInvuln > 0f && Mathf.FloorToInt(_vikingInvuln * 14f) % 2 == 0)
                ? new Color(1f, 0.5f, 0.5f, 0.7f)
                : Color.white;

            // Spawn Raiders + Frost Chieftain Boss at 30s
            _vikingSpawnCd -= dt;
            if (!_vikingBossSpawned && _vikingElapsed >= 30f)
            {
                _vikingBossSpawned = true;
                SpawnVikingRaider(boss: true);
                _vikingGuide.text = "¡Llegó el JEFE ESCARCHA! Esquiva y lanza Grito de tormenta.";
            }
            else if (_vikingSpawnCd <= 0f)
            {
                SpawnVikingRaider(boss: false);
                _vikingSpawnCd = Mathf.Lerp(1.35f, 0.62f, Mathf.Clamp01(_vikingElapsed / VikingGoalSeconds));
            }

            // Auto-throw spinning Viking Axes at nearest enemy
            _vikingAxeCd -= dt;
            if (_vikingAxeCd <= 0f)
            {
                var nearest = FindNearestVikingEnemy();
                if (nearest != null)
                {
                    FireVikingAxes(nearest.Pos);
                    _vikingAxeCd = 0.58f;
                }
            }

            // Advance axes
            for (int i = 0; i < _vikingAxes.Count; i++)
            {
                var axe = _vikingAxes[i];
                if (!axe.Active) continue;
                axe.Life -= dt;
                axe.Pos += axe.Vel * dt;
                axe.Rect.anchoredPosition = axe.Pos;
                axe.Rect.Rotate(0f, 0f, -540f * dt);
                if (axe.Life <= 0f || Mathf.Abs(axe.Pos.x) > VikingArenaW * 0.55f || Mathf.Abs(axe.Pos.y) > VikingArenaH * 0.55f)
                {
                    axe.Active = false;
                    axe.Rect.gameObject.SetActive(false);
                    continue;
                }
                for (int eIdx = 0; eIdx < _vikingEnemies.Count; eIdx++)
                {
                    var e = _vikingEnemies[eIdx];
                    if (!e.Active) continue;
                    float hitR = e.IsBoss ? 78f : 56f;
                    if ((axe.Pos - e.Pos).sqrMagnitude <= hitR * hitR)
                    {
                        DamageVikingRaider(e, axe.Damage);
                        axe.Active = false;
                        axe.Rect.gameObject.SetActive(false);
                        break;
                    }
                }
            }

            // Collect Power Runes
            for (int i = 0; i < _vikingRunes.Count; i++)
            {
                var r = _vikingRunes[i];
                if (!r.Active) continue;
                if ((_vikingPos - r.Pos).sqrMagnitude <= 68f * 68f)
                {
                    r.Active = false;
                    r.Rect.gameObject.SetActive(false);
                    ApplyVikingRune(r.Kind);
                }
            }

            // Advance enemies toward Capi Vikingo
            for (int i = 0; i < _vikingEnemies.Count; i++)
            {
                var e = _vikingEnemies[i];
                if (!e.Active) continue;
                Vector2 dir = _vikingPos - e.Pos;
                float d = dir.magnitude;
                if (d > 1f) e.Pos += (dir / d) * (e.Speed * dt);
                e.Rect.anchoredPosition = e.Pos;

                float contact = e.IsBoss ? 72f : 54f;
                if (d <= contact && _vikingInvuln <= 0f)
                {
                    _vikingHearts--;
                    _vikingInvuln = 1.25f;
                    PlayCue(1);
                    if (_vikingHearts <= 0)
                    {
                        FinishVikingRaid(won: false);
                        return;
                    }
                }
            }

            if (_vikingElapsed >= VikingGoalSeconds)
            {
                FinishVikingRaid(won: true);
                return;
            }
            RefreshVikingHud();
        }

        private void SpawnVikingRaider(bool boss)
        {
            VikingRaider slot = null;
            for (int i = 0; i < _vikingEnemies.Count; i++)
                if (!_vikingEnemies[i].Active) { slot = _vikingEnemies[i]; break; }
            if (slot == null) return;

            int side = Random.Range(0, 4);
            Vector2 pos = side switch
            {
                0 => new Vector2(Random.Range(-420f, 420f), VikingArenaH * 0.5f - 20f),
                1 => new Vector2(Random.Range(-420f, 420f), -VikingArenaH * 0.5f + 20f),
                2 => new Vector2(-VikingArenaW * 0.5f + 20f, Random.Range(-460f, 460f)),
                _ => new Vector2(VikingArenaW * 0.5f - 20f, Random.Range(-460f, 460f))
            };
            slot.Active = true;
            slot.IsBoss = boss;
            slot.Pos = pos;
            slot.MaxHp = boss ? 210f : 32f + _vikingElapsed * 0.9f;
            slot.Hp = slot.MaxHp;
            slot.Speed = boss ? 132f : Random.Range(125f, 182f);
            slot.Rect.sizeDelta = boss ? new Vector2(148, 148) : new Vector2(88, 88);
            slot.Art.texture = boss
                ? (StoryImage("Enemies/Queen") ?? StoryImage("Enemies/Guard"))
                : (StoryImage("Enemies/GlacierFox") ?? StoryImage("Enemies/Bandit"));
            slot.Art.color = boss ? new Color32(170, 232, 255, 255) : Color.white;
            slot.Rect.anchoredPosition = pos;
            slot.Rect.gameObject.SetActive(true);
        }

        private VikingRaider FindNearestVikingEnemy()
        {
            VikingRaider best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < _vikingEnemies.Count; i++)
            {
                var e = _vikingEnemies[i];
                if (!e.Active) continue;
                float sq = (e.Pos - _vikingPos).sqrMagnitude;
                if (sq < bestDist) { bestDist = sq; best = e; }
            }
            return best;
        }

        private void FireVikingAxes(Vector2 targetPos)
        {
            Vector2 baseDir = (targetPos - _vikingPos).normalized;
            if (baseDir.sqrMagnitude < 0.01f) baseDir = Vector2.up;
            int shots = Mathf.Clamp(_vikingAxeCount, 1, 3);
            for (int s = 0; s < shots; s++)
            {
                VikingAxe slot = null;
                for (int i = 0; i < _vikingAxes.Count; i++)
                    if (!_vikingAxes[i].Active) { slot = _vikingAxes[i]; break; }
                if (slot == null) return;

                float spreadDeg = shots == 1 ? 0f : (s - (shots - 1) * 0.5f) * 16f;
                float rad = spreadDeg * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(
                    baseDir.x * Mathf.Cos(rad) - baseDir.y * Mathf.Sin(rad),
                    baseDir.x * Mathf.Sin(rad) + baseDir.y * Mathf.Cos(rad));

                slot.Active = true;
                slot.Pos = _vikingPos;
                slot.Vel = dir * 640f;
                slot.Life = 1.6f;
                slot.Damage = 22f * _vikingDamageMult;
                slot.Rect.anchoredPosition = _vikingPos;
                slot.Rect.gameObject.SetActive(true);
            }
        }

        private void DamageVikingRaider(VikingRaider e, float amount)
        {
            e.Hp -= amount;
            if (e.Hp > 0f) return;
            e.Active = false;
            e.Rect.gameObject.SetActive(false);
            _vikingKills++;
            PlayCue(0);
            if (_vikingKills % 4 == 0 || e.IsBoss)
                SpawnVikingRune(e.Pos);
            if (e.IsBoss)
                FinishVikingRaid(won: true);
        }

        private void SpawnVikingRune(Vector2 at)
        {
            for (int i = 0; i < _vikingRunes.Count; i++)
            {
                if (_vikingRunes[i].Active) continue;
                var r = _vikingRunes[i];
                r.Active = true;
                r.Pos = at;
                r.Kind = Random.Range(0, 4);
                r.Rect.anchoredPosition = at;
                r.Rect.gameObject.SetActive(true);
                return;
            }
        }

        private void ApplyVikingRune(int kind)
        {
            PlayCue(2);
            switch (kind)
            {
                case 0:
                    _vikingAxeCount = Mathf.Min(3, _vikingAxeCount + 1);
                    _vikingGuide.text = "¡Runa de Hacha! Ahora lanzas " + _vikingAxeCount + " hachas a la vez.";
                    break;
                case 1:
                    _vikingSpeedMult = Mathf.Min(1.55f, _vikingSpeedMult + 0.16f);
                    _vikingGuide.text = "¡Runa del Viento! +16% velocidad en el fiordo.";
                    break;
                case 2:
                    _vikingDamageMult = Mathf.Min(2.4f, _vikingDamageMult + 0.30f);
                    _vikingGuide.text = "¡Runa de Fuerza! +30% daño en hachas y grito.";
                    break;
                default:
                    _vikingHearts = Mathf.Min(6, _vikingHearts + 1);
                    _vikingGuide.text = "¡Runa Escudo! Recuperaste +1 vida.";
                    break;
            }
        }

        private void FinishVikingRaid(bool won)
        {
            _vikingPlaying = false;
            _vikingFinished = true;
            int gold = won ? 150 : Mathf.Min(110, 30 + _vikingKills * 5);
            int xp = won ? 45 : 15 + _vikingKills;
            _economy.AddPermanentGold(gold);
            _profile.journey.experience += xp;
            _profile.journey.orchardPlays++;
            if (won) PlayerProgression.AddFragments(_profile, "capi_lightning", 2);
            LocalContentRules.Record(_profile.localContent,
                won ? $"Incursión Vikinga ganada · +{gold} oro y 2 frag. Rayo" : $"Incursión Vikinga · {_vikingKills} bajas · +{gold} oro");
            SaveProfile();
            RefreshHud();
            _vikingStatus.text = won
                ? $"¡Fiordo defendido! +{gold} oro · +2 frag. Rayo · +{xp} EXP"
                : $"Caíste tras {_vikingKills} invasores · +{gold} oro · +{xp} EXP";
            _vikingGuide.text = "Pulsa Luchar de nuevo o cierra para volver al Huerto.";
            _vikingRetryBtn.gameObject.SetActive(true);
        }

        private void RefreshVikingHud()
        {
            if (_vikingFinished) return;
            int left = Mathf.Max(0, Mathf.CeilToInt(VikingGoalSeconds - _vikingElapsed));
            _vikingStatus.text = $"Tiempo: {left}s  ·  Vidas: {_vikingHearts}  ·  Bajas: {_vikingKills}  ·  Hachas ×{_vikingAxeCount}";
            bool ready = _vikingShoutCd <= 0f;
            _vikingShoutBtn.interactable = ready;
            _vikingShoutLabel.text = ready ? "Grito de\ntormenta" : $"Recarga\n{Mathf.CeilToInt(_vikingShoutCd)} s";
        }
    }
}
