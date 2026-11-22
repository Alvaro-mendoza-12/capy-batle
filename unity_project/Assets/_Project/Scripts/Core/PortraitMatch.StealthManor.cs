using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Sigilo en la Mansión — Top-down stealth infiltration mini-game inspired by Haunted House stealth.
    /// Sneak past sweeping Ghost Lantern vision cones, hide behind stone pillars, use Cloak of Shadows,
    /// collect 3 golden relics per floor, and escape across 3 escalating floors.
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private const int StealthFloors = 3;
        private const int StealthRelicsPerFloor = 3;
        private const int StealthMaxPatrols = 4;
        private const float StealthBoardW = 940f;
        private const float StealthBoardH = 1040f;
        private const float StealthPlayerSpeed = 305f;
        private const float StealthCloakDuration = 2.8f;
        private const float StealthCloakCooldown = 7.0f;

        private sealed class StealthPatrol
        {
            public RectTransform Root;
            public RectTransform Cone;
            public Vector2 Start;
            public Vector2 End;
            public Vector2 Position;
            public float Speed;
            public float Phase;
            public float VisionRange;
            public float VisionHalfCos;
            public float LookAngleRad;
        }

        private RectTransform _stealthPanel, _stealthBoard, _stealthPlayer, _stealthExit;
        private RawImage _stealthHeroArt, _stealthCloakAura;
        private Text _stealthStatus, _stealthGuide, _stealthCloakLabel;
        private Button _stealthCloakBtn, _stealthRetryBtn;
        private readonly RectTransform[] _stealthPillars = new RectTransform[6];
        private readonly Rect[] _stealthPillarRects = new Rect[6];
        private int _stealthActivePillars;
        private readonly RectTransform[] _stealthRelicNodes = new RectTransform[StealthRelicsPerFloor];
        private readonly bool[] _stealthRelicTaken = new bool[StealthRelicsPerFloor];
        private readonly StealthPatrol[] _stealthPatrols = new StealthPatrol[StealthMaxPatrols];
        private int _stealthActivePatrols;

        private Vector2 _stealthPlayerPos;
        private int _stealthFloor, _stealthHearts, _stealthRelicsCollected;
        private float _stealthCloakLeft, _stealthCloakCd, _stealthInvuln;
        private bool _stealthPlaying, _stealthFinished;
        private bool _stealthUp, _stealthDown, _stealthLeft, _stealthRight;

        private static readonly string[] StealthFloorNames =
        {
            "Salón de Velas",
            "Galería de Sombras",
            "Cripta del Reloj"
        };

        private void CreateStealthManor()
        {
            _stealthPanel = ArcadePage("Sigilo en la Mansión");
            var header = Rect("Cabecera de mansión", _stealthPanel, new Vector2(0, 823), new Vector2(1080, 182));
            PinPortraitEdge(header, upper: true);
            Label("Título de mansión", header, "Sigilo en la Mansión", new Vector2(-36, 0), new Vector2(820, 108), 54, GoldStar, true);
            AddClose("Cerrar sigilo", header, 455, 1, CloseStealthManor);

            _stealthStatus = Label("Estado de sigilo", _stealthPanel, "", new Vector2(0, 650), new Vector2(1010, 74), 36, Cream, true);

            _stealthBoard = Rect("Tablero mansión", _stealthPanel, new Vector2(0, 48), new Vector2(StealthBoardW, StealthBoardH));
            _stealthBoard.gameObject.AddComponent<RectMask2D>();
            var floorBg = _stealthBoard.gameObject.AddComponent<Image>();
            floorBg.color = new Color32(28, 22, 42, 255);
            floorBg.raycastTarget = false;

            // Subtle candlelit tile grid lines
            for (int r = -3; r <= 3; r++)
            {
                var hLine = Rect("BaldosaH" + r, _stealthBoard, new Vector2(0, r * 130f), new Vector2(StealthBoardW, 2));
                Surface(hLine, new Color(0.55f, 0.45f, 0.72f, 0.16f));
            }
            for (int c = -3; c <= 3; c++)
            {
                var vLine = Rect("BaldosaV" + c, _stealthBoard, new Vector2(c * 134f, 0), new Vector2(2, StealthBoardH));
                Surface(vLine, new Color(0.55f, 0.45f, 0.72f, 0.16f));
            }

            // Stone pillars
            for (int i = 0; i < _stealthPillars.Length; i++)
            {
                var pillar = Rect("Pilar sombra " + i, _stealthBoard, Vector2.zero, new Vector2(128, 128));
                Surface(pillar, new Color32(66, 56, 88, 255));
                Surface(Rect("Borde pilar", pillar, new Vector2(0, 56), new Vector2(112, 8)), new Color32(120, 105, 152, 255));
                pillar.gameObject.SetActive(false);
                _stealthPillars[i] = pillar;
            }

            // Exit portal at top of manor
            _stealthExit = Rect("Salida de la mansión", _stealthBoard, new Vector2(0, 442), new Vector2(170, 92));
            Surface(_stealthExit, new Color32(46, 154, 134, 210));
            Label("Etiqueta salida", _stealthExit, "SALIDA", Vector2.zero, new Vector2(160, 52), 30, Cream, true);

            // 3 Golden Relics
            Texture2D relicTex = V2Tex("UI/IconGem") ?? V2Tex("UI/IconCoin");
            for (int i = 0; i < StealthRelicsPerFloor; i++)
            {
                var relic = Rect("Reliquia " + i, _stealthBoard, Vector2.zero, new Vector2(72, 72));
                var glow = AddArt(Rect("Brillo reliquia", relic, Vector2.zero, Vector2.one * 86), _pulseTexture ?? CreateRingTexture(), GoldStar);
                glow.raycastTarget = false;
                var art = AddArt(Rect("Icono reliquia", relic, Vector2.zero, Vector2.one * 58), relicTex, GoldStar);
                art.preserveAspect = true;
                art.raycastTarget = false;
                _stealthRelicNodes[i] = relic;
            }

            // Patrolling Ghost Lanterns + sweeping vision beams
            Texture2D ghostTex = StoryImage("Enemies/Moth") ?? V2Tex("UI/IconBoss");
            for (int i = 0; i < StealthMaxPatrols; i++)
            {
                var root = Rect("Patrulla " + i, _stealthBoard, Vector2.zero, new Vector2(82, 82));
                var conePivot = Rect("Cono luz " + i, root, Vector2.zero, new Vector2(260, 118));
                conePivot.pivot = new Vector2(0f, 0.5f);
                var coneImg = conePivot.gameObject.AddComponent<Image>();
                coneImg.color = new Color(1f, 0.72f, 0.22f, 0.34f);
                coneImg.raycastTarget = false;

                var body = AddArt(Rect("Espectro", root, Vector2.zero, Vector2.one * 82), ghostTex, new Color32(255, 188, 138, 255));
                body.preserveAspect = true;
                body.raycastTarget = false;
                root.gameObject.SetActive(false);

                _stealthPatrols[i] = new StealthPatrol
                {
                    Root = root,
                    Cone = conePivot,
                    VisionRange = 240f,
                    VisionHalfCos = 0.78f
                };
            }

            // Player Capybara
            _stealthPlayer = Rect("Capi sigilo", _stealthBoard, new Vector2(0, -430), new Vector2(86, 86));
            _stealthCloakAura = AddArt(Rect("Aura sombra", _stealthPlayer, Vector2.zero, Vector2.one * 108),
                _pulseTexture ?? CreateRingTexture(), new Color(0.55f, 0.35f, 1f, 0.55f));
            _stealthCloakAura.gameObject.SetActive(false);
            var heroArt = AddArt(Rect("Héroe sigilo", _stealthPlayer, Vector2.zero, Vector2.one * 86),
                HeroPortrait("mascot"), Color.white);
            heroArt.preserveAspect = true;
            _stealthHeroArt = heroArt;

            // Bottom D-Pad + Cloak of Shadows
            var controls = Rect("Mandos de sigilo", _stealthPanel, new Vector2(0, -720), new Vector2(1040, 380));
            PinPortraitEdge(controls, upper: false);
            _stealthGuide = Label("Guía sigilo", controls, "", new Vector2(0, 152), new Vector2(990, 62), 29, HubAccent);

            BindStealthHold(ArcadeKey("Sigilo arriba", controls, "▲", new Vector2(-230, 52), new Vector2(170, 92), ArcadeGreen, null, out _),
                held => _stealthUp = held);
            BindStealthHold(ArcadeKey("Sigilo abajo", controls, "▼", new Vector2(-230, -134), new Vector2(170, 92), ArcadeGreen, null, out _),
                held => _stealthDown = held);
            BindStealthHold(ArcadeKey("Sigilo izquierda", controls, "◀", new Vector2(-410, -41), new Vector2(170, 92), ArcadeGreen, null, out _),
                held => _stealthLeft = held);
            BindStealthHold(ArcadeKey("Sigilo derecha", controls, "▶", new Vector2(-50, -41), new Vector2(170, 92), ArcadeGreen, null, out _),
                held => _stealthRight = held);

            _stealthCloakBtn = ArcadeKey("Capa de sombra", controls, "Capa de\nsombra", new Vector2(280, -41), new Vector2(360, 168),
                DeepTeal, ActivateStealthCloak, out _stealthCloakLabel);
            _stealthCloakLabel.resizeTextMaxSize = 34;

            _stealthRetryBtn = ArcadeKey("Repetir sigilo", _stealthPanel, "Jugar de nuevo", new Vector2(0, 40), new Vector2(490, 114),
                Saffron, ResetStealthManor, out _);
            _stealthRetryBtn.gameObject.SetActive(false);
        }

        private static void BindStealthHold(Button btn, System.Action<bool> onChanged)
        {
            var hold = btn.gameObject.AddComponent<ArcadeHold>();
            hold.Changed = onChanged;
        }

        private void OpenStealthManor()
        {
            _stealthPanel.SetAsLastSibling();
            _stealthPanel.gameObject.SetActive(true);
            ResetStealthManor();
        }

        private void CloseStealthManor()
        {
            if (_stealthPanel == null) return;
            _stealthPlaying = false;
            _stealthUp = _stealthDown = _stealthLeft = _stealthRight = false;
            _stealthPanel.gameObject.SetActive(false);
        }

        private void ResetStealthManor()
        {
            _stealthFloor = 0;
            _stealthHearts = 3;
            _stealthPlaying = true;
            _stealthFinished = false;
            _stealthCloakLeft = 0f;
            _stealthCloakCd = 0f;
            _stealthInvuln = 0f;
            _stealthUp = _stealthDown = _stealthLeft = _stealthRight = false;
            _stealthRetryBtn.gameObject.SetActive(false);
            LoadStealthFloor(0);
        }

        private void LoadStealthFloor(int floor)
        {
            _stealthFloor = Mathf.Clamp(floor, 0, StealthFloors - 1);
            _stealthPlayerPos = new Vector2(0, -430);
            _stealthRelicsCollected = 0;
            for (int i = 0; i < StealthRelicsPerFloor; i++)
            {
                _stealthRelicTaken[i] = false;
                _stealthRelicNodes[i].gameObject.SetActive(true);
            }

            // Configure floor pillars, relic positions, and patrolling lantern ghosts
            Vector2[] pillars;
            Vector2[] relics;
            if (_stealthFloor == 0)
            {
                pillars = new[] { new Vector2(-230, -140), new Vector2(230, -140), new Vector2(0, 150) };
                relics = new[] { new Vector2(-340, 20), new Vector2(340, 20), new Vector2(0, 305) };
                SetupStealthPatrol(0, new Vector2(-330, -250), new Vector2(330, -250), 175f, 230f, 0f);
                SetupStealthPatrol(1, new Vector2(330, 250), new Vector2(-330, 250), 195f, 235f, 1.4f);
                _stealthActivePatrols = 2;
            }
            else if (_stealthFloor == 1)
            {
                pillars = new[] { new Vector2(-250, -210), new Vector2(250, -210), new Vector2(-250, 180), new Vector2(250, 180) };
                relics = new[] { new Vector2(-355, -20), new Vector2(355, 290), new Vector2(-355, 310) };
                SetupStealthPatrol(0, new Vector2(-340, -300), new Vector2(340, -300), 210f, 240f, 0f);
                SetupStealthPatrol(1, new Vector2(340, 0), new Vector2(-340, 0), 225f, 245f, 0.8f);
                SetupStealthPatrol(2, new Vector2(-340, 315), new Vector2(340, 315), 240f, 245f, 2.1f);
                _stealthActivePatrols = 3;
            }
            else
            {
                pillars = new[]
                {
                    new Vector2(-240, -240), new Vector2(240, -240),
                    new Vector2(0, -10),
                    new Vector2(-240, 220), new Vector2(240, 220)
                };
                relics = new[] { new Vector2(-360, -90), new Vector2(360, 100), new Vector2(-360, 330) };
                SetupStealthPatrol(0, new Vector2(-340, -340), new Vector2(340, -340), 235f, 245f, 0f);
                SetupStealthPatrol(1, new Vector2(340, -110), new Vector2(-340, -110), 245f, 250f, 1.1f);
                SetupStealthPatrol(2, new Vector2(-340, 115), new Vector2(340, 115), 255f, 250f, 2.0f);
                SetupStealthPatrol(3, new Vector2(340, 335), new Vector2(-340, 335), 275f, 255f, 0.5f);
                _stealthActivePatrols = 4;
            }

            _stealthActivePillars = pillars.Length;
            for (int i = 0; i < _stealthPillars.Length; i++)
            {
                bool active = i < pillars.Length;
                _stealthPillars[i].gameObject.SetActive(active);
                if (active)
                {
                    _stealthPillars[i].anchoredPosition = pillars[i];
                    _stealthPillarRects[i] = new Rect(pillars[i].x - 64f, pillars[i].y - 64f, 128f, 128f);
                }
            }
            for (int i = 0; i < StealthRelicsPerFloor; i++)
                _stealthRelicNodes[i].anchoredPosition = relics[i];
            for (int i = 0; i < StealthMaxPatrols; i++)
                _stealthPatrols[i].Root.gameObject.SetActive(i < _stealthActivePatrols);

            _stealthPlayer.anchoredPosition = _stealthPlayerPos;
            RefreshStealthHud();
        }

        private void SetupStealthPatrol(int index, Vector2 start, Vector2 end, float speed, float range, float phase)
        {
            var p = _stealthPatrols[index];
            p.Start = start;
            p.End = end;
            p.Position = start;
            p.Speed = speed;
            p.Phase = phase;
            p.VisionRange = range;
            p.Cone.sizeDelta = new Vector2(range, 118f);
        }

        private void ActivateStealthCloak()
        {
            if (!_stealthPlaying || _stealthCloakCd > 0f) return;
            _stealthCloakLeft = StealthCloakDuration;
            _stealthCloakCd = StealthCloakCooldown;
            PlayCue(2);
            RefreshStealthHud();
        }

        internal void TickStealthManor(float dt)
        {
            if (!_stealthPlaying || _stealthPanel == null || !_stealthPanel.gameObject.activeInHierarchy) return;
            dt = Mathf.Min(dt, 0.05f);

            if (_stealthCloakLeft > 0f) _stealthCloakLeft = Mathf.Max(0f, _stealthCloakLeft - dt);
            if (_stealthCloakCd > 0f) _stealthCloakCd = Mathf.Max(0f, _stealthCloakCd - dt);
            if (_stealthInvuln > 0f) _stealthInvuln = Mathf.Max(0f, _stealthInvuln - dt);

            float mx = (_stealthRight || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1f : 0f)
                     - (_stealthLeft || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1f : 0f);
            float my = (_stealthUp || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W) ? 1f : 0f)
                     - (_stealthDown || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S) ? 1f : 0f);

            Vector2 move = new Vector2(mx, my);
            if (move.sqrMagnitude > 1f) move.Normalize();
            float spd = StealthPlayerSpeed * (_stealthCloakLeft > 0f ? 1.28f : 1f);
            Vector2 candidate = _stealthPlayerPos + move * (spd * dt);
            candidate.x = Mathf.Clamp(candidate.x, -StealthBoardW * 0.5f + 46f, StealthBoardW * 0.5f - 46f);
            candidate.y = Mathf.Clamp(candidate.y, -StealthBoardH * 0.5f + 46f, StealthBoardH * 0.5f - 46f);

            // Axis-separated pillar collision so Capi slides smoothly around corners
            Vector2 tryX = new Vector2(candidate.x, _stealthPlayerPos.y);
            if (!HitsStealthPillar(tryX, 34f)) _stealthPlayerPos.x = tryX.x;
            Vector2 tryY = new Vector2(_stealthPlayerPos.x, candidate.y);
            if (!HitsStealthPillar(tryY, 34f)) _stealthPlayerPos.y = tryY.y;

            _stealthPlayer.anchoredPosition = _stealthPlayerPos;
            _stealthCloakAura.gameObject.SetActive(_stealthCloakLeft > 0f);
            _stealthHeroArt.color = _stealthCloakLeft > 0f
                ? new Color(0.66f, 0.72f, 1f, 0.55f)
                : (_stealthInvuln > 0f && Mathf.FloorToInt(_stealthInvuln * 14f) % 2 == 0)
                    ? new Color(1f, 0.5f, 0.5f, 0.75f)
                    : Color.white;

            // Collect relics
            for (int i = 0; i < StealthRelicsPerFloor; i++)
            {
                if (_stealthRelicTaken[i]) continue;
                if ((_stealthPlayerPos - _stealthRelicNodes[i].anchoredPosition).sqrMagnitude <= 62f * 62f)
                {
                    _stealthRelicTaken[i] = true;
                    _stealthRelicNodes[i].gameObject.SetActive(false);
                    _stealthRelicsCollected++;
                    PlayCue(2);
                }
            }

            // Update patrols & check lantern vision cone detection
            bool cloaked = _stealthCloakLeft > 0f || _stealthInvuln > 0f;
            for (int i = 0; i < _stealthActivePatrols; i++)
            {
                var p = _stealthPatrols[i];
                float dist = Vector2.Distance(p.Start, p.End);
                float period = Mathf.Max(0.4f, dist / Mathf.Max(50f, p.Speed));
                p.Phase += dt / period;
                float ping = Mathf.PingPong(p.Phase, 1f);
                Vector2 nextPos = Vector2.Lerp(p.Start, p.End, ping);
                Vector2 dir = nextPos - p.Position;
                if (dir.sqrMagnitude > 0.0001f)
                    p.LookAngleRad = Mathf.Atan2(dir.y, dir.x);
                p.Position = nextPos;
                p.Root.anchoredPosition = p.Position;
                p.Cone.localRotation = Quaternion.Euler(0, 0, p.LookAngleRad * Mathf.Rad2Deg);

                if (!cloaked)
                {
                    Vector2 toPlayer = _stealthPlayerPos - p.Position;
                    float d = toPlayer.magnitude;
                    bool touchedBody = d < 54f;
                    bool inBeam = false;
                    if (d > 1f && d < p.VisionRange)
                    {
                        Vector2 look = new Vector2(Mathf.Cos(p.LookAngleRad), Mathf.Sin(p.LookAngleRad));
                        float cos = Vector2.Dot(look, toPlayer / d);
                        if (cos >= p.VisionHalfCos && !LineBlockedByStealthPillar(p.Position, _stealthPlayerPos))
                            inBeam = true;
                    }
                    if (touchedBody || inBeam)
                    {
                        OnStealthSpotted();
                        return;
                    }
                }
            }

            // Check Exit Portal once all 3 relics are collected
            bool exitReady = _stealthRelicsCollected >= StealthRelicsPerFloor;
            _stealthExit.GetComponent<Image>().color = exitReady
                ? new Color32(46, 206, 152, 245)
                : new Color32(55, 72, 92, 165);
            if (exitReady && (_stealthPlayerPos - _stealthExit.anchoredPosition).sqrMagnitude <= 82f * 82f)
            {
                PlayCue(2);
                if (_stealthFloor + 1 < StealthFloors)
                    LoadStealthFloor(_stealthFloor + 1);
                else
                    FinishStealthManor(won: true);
                return;
            }

            RefreshStealthHud();
        }

        private bool HitsStealthPillar(Vector2 pos, float radius)
        {
            for (int i = 0; i < _stealthActivePillars; i++)
            {
                Rect r = _stealthPillarRects[i];
                float cx = Mathf.Clamp(pos.x, r.xMin, r.xMax);
                float cy = Mathf.Clamp(pos.y, r.yMin, r.yMax);
                float dx = pos.x - cx, dy = pos.y - cy;
                if (dx * dx + dy * dy < radius * radius) return true;
            }
            return false;
        }

        private bool LineBlockedByStealthPillar(Vector2 a, Vector2 b)
        {
            for (int s = 1; s <= 5; s++)
            {
                Vector2 sample = Vector2.Lerp(a, b, s / 6f);
                if (HitsStealthPillar(sample, 4f)) return true;
            }
            return false;
        }

        private void OnStealthSpotted()
        {
            _stealthHearts--;
            PlayCue(1);
            if (_stealthHearts <= 0)
            {
                FinishStealthManor(won: false);
                return;
            }
            _stealthPlayerPos = new Vector2(0, -430);
            _stealthPlayer.anchoredPosition = _stealthPlayerPos;
            _stealthInvuln = 1.6f;
            RefreshStealthHud();
        }

        private void FinishStealthManor(bool won)
        {
            _stealthPlaying = false;
            _stealthFinished = true;
            int gold = won ? 135 : 35 + _stealthFloor * 25;
            int fruit = won ? 6 : 2;
            int xp = won ? 40 : 15;
            _economy.AddPermanentGold(gold);
            _profile.journey.food += fruit;
            _profile.journey.experience += xp;
            _profile.journey.orchardPlays++;
            LocalContentRules.Record(_profile.localContent,
                won ? $"Sigilo en la Mansión superado · +{gold} oro" : $"Sigilo en la Mansión · +{gold} oro");
            SaveProfile();
            RefreshHud();
            _stealthStatus.text = won
                ? $"¡Mansión infiltrada! +{gold} oro · +{fruit} frutas · +{xp} EXP"
                : $"¡Te descubrieron! Ganaste +{gold} oro · +{fruit} frutas";
            _stealthGuide.text = "Pulsa Jugar de nuevo o cierra para volver al Huerto.";
            _stealthRetryBtn.gameObject.SetActive(true);
        }

        private void RefreshStealthHud()
        {
            if (_stealthFinished) return;
            string floorName = StealthFloorNames[_stealthFloor];
            _stealthStatus.text = $"Piso {_stealthFloor + 1}/{StealthFloors} · {floorName}  ·  Vidas: {_stealthHearts}  ·  Reliquias: {_stealthRelicsCollected}/{StealthRelicsPerFloor}";
            _stealthGuide.text = _stealthRelicsCollected >= StealthRelicsPerFloor
                ? "¡Todas las reliquias listas! Escapa por la SALIDA superior."
                : "Escóndete tras los pilares, esquiva la luz y recoge las 3 reliquias.";
            bool ready = _stealthCloakCd <= 0f;
            _stealthCloakBtn.interactable = ready;
            _stealthCloakLabel.text = _stealthCloakLeft > 0f
                ? $"Invisible\n{_stealthCloakLeft:0.0} s"
                : ready
                    ? "Capa de\nsombra"
                    : $"Recarga\n{Mathf.CeilToInt(_stealthCloakCd)} s";
        }
    }
}
