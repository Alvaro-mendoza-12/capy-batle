using System.Collections.Generic;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private const string JumpArt = "CapyArcade/PixelFrog/";
        private const float JumpHalfWidth = 24f, JumpFeet = 28f, JumpHead = 31f;
        private const float JumpWall = 432f;
        private static readonly string[] JumpFruitTypes = { "Apple", "Bananas", "Kiwi", "Cherries" };
        private static readonly Vector2 JumpStart = new Vector2(-278, -332);
        private static readonly Color JumpMint = new Color32(170, 234, 179, 255);

        private sealed class JumpCourse
        {
            public readonly string Name;
            public readonly Color Sky;
            public readonly Rect[] Ledges;
            public readonly Vector2[] Fruit;
            public readonly Vector2 Dock;
            public readonly int[] PatrolLedges;
            public readonly float TimeLimit;

            public JumpCourse(string name, Color sky, float timeLimit, Rect[] ledges, Vector2 dock,
                Vector2[] fruit, params int[] patrolLedges)
            {
                Name = name;
                Sky = sky;
                Ledges = ledges;
                Fruit = fruit;
                Dock = dock;
                PatrolLedges = patrolLedges;
                TimeLimit = timeLimit;
            }
        }

        private static Rect ReedLedge(float left, float top, float width, float thickness = 40) =>
            new Rect(left, top - thickness, width, thickness);

        private static readonly JumpCourse[] JumpCourses =
        {
            new JumpCourse("Canal del refugio", new Color32(190, 229, 206, 255), 48f,
                new[] { ReedLedge(-432, -360, 864), ReedLedge(-419, -230, 110), ReedLedge(-304, -111, 113),
                    ReedLedge(-185, 6, 114), ReedLedge(-65, 123, 117), ReedLedge(58, 230, 115),
                    ReedLedge(180, 319, 120), ReedLedge(310, 392, 119) },
                new Vector2(367, 421),
                new[] { new Vector2(-320, -332), new Vector2(-70, -332), new Vector2(-366, -201),
                    new Vector2(-248, -82), new Vector2(-129, 35), new Vector2(-6, 152),
                    new Vector2(115, 259), new Vector2(239, 348) }),
            new JumpCourse("Invernadero", new Color32(236, 214, 170, 255), 51f,
                new[] { ReedLedge(-432, -360, 864), ReedLedge(309, -232, 111), ReedLedge(181, -107, 122),
                    ReedLedge(61, 11, 112), ReedLedge(-59, 133, 111), ReedLedge(-194, 244, 121),
                    ReedLedge(-319, 322, 116), ReedLedge(-428, 402, 102) },
                new Vector2(-379, 431),
                new[] { new Vector2(-336, -332), new Vector2(342, -332), new Vector2(369, -203),
                    new Vector2(240, -78), new Vector2(117, 40), new Vector2(-8, 162),
                    new Vector2(-127, 273), new Vector2(-258, 351) }, 1),
            new JumpCourse("Torre de semillas", new Color32(169, 203, 237, 255), 56f,
                new[] { ReedLedge(-432, -360, 864), ReedLedge(-419, -226, 90), ReedLedge(-258, -135, 87),
                    ReedLedge(-162, -13, 108), ReedLedge(-37, 119, 98), ReedLedge(79, 231, 96),
                    ReedLedge(198, 313, 108), ReedLedge(328, 408, 101) },
                new Vector2(374, 437),
                new[] { new Vector2(-352, -332), new Vector2(50, -332), new Vector2(-370, -197),
                    new Vector2(-214, -106), new Vector2(-111, 16), new Vector2(12, 148),
                    new Vector2(126, 260), new Vector2(249, 342) }, 2, 6)
        };

        private sealed class JumpPatrol
        {
            public RawImage Art;
            public Rect Ledge;
            public int CellWidth;
            public float Offset;
            public float Period;
        }

        private readonly List<RawImage> _jumpFruits = new();
        private readonly List<JumpPatrol> _jumpPatrols = new();
        private RectTransform _jumpPanel, _jumpBoard, _jumpWorld, _jumpPausePanel;
        private RawImage _jumpPlayer, _jumpBackdropFill;
        private PortraitArtwork _jumpDockArt;
        private Texture2D _jumpIdle, _jumpRun, _jumpAscent, _jumpFall;
        private Text _jumpStatus, _jumpInstructions, _jumpLevelLabel, _jumpResultLabel;
        private Button _jumpNormalButton, _jumpDoubleButton, _jumpRetry, _jumpPrev, _jumpNext;
        private bool _jumpLeft, _jumpRight, _jumpGrounded, _jumpPlaying, _jumpDouble, _jumpFinished, _jumpPaused;
        private Vector2 _jumpPosition;
        private float _jumpSpeedY, _jumpRemaining, _jumpFacing, _jumpBuffer, _jumpGroundGrace, _jumpImmune;
        private int _jumpCollected, _jumpLevel, _jumpHealth;
        private int _lastJumpSeconds = -1, _lastJumpFruitCount = -1, _lastJumpHealth = -1;
        private int JumpGoal => _jumpDouble ? 8 : 6;
        private JumpCourse Course => JumpCourses[_jumpLevel];

        private void CreateJuncoJump()
        {
            _jumpPanel = CreateMinigameChrome(
                "Saltos del Junco",
                "Saltos del Junco",
                GoldStar,
                "Cerrar Saltos del Junco",
                "Pausar Saltos",
                CloseJuncoJump,
                ToggleJuncoJumpPause,
                out var topHud,
                out var bottomDock,
                out _,
                topHeight: 332f,
                bottomHeight: 232f);

            // Level selector & challenge switcher cleanly inside the pinned Top Safe-Area HUD!
            _jumpPrev = ArcadeKey("Nivel de salto anterior", topHud, "‹", new Vector2(-436f, 24f), new Vector2(104f, 68f), ArcadeInk,
                () => SelectJumpLevel(_jumpLevel - 1), out _);
            _jumpNext = ArcadeKey("Siguiente nivel de salto", topHud, "›", new Vector2(436f, 24f), new Vector2(104f, 68f), ArcadeInk,
                () => SelectJumpLevel(_jumpLevel + 1), out _);
            _jumpLevelLabel = Label("Nivel de Saltos", topHud, "", new Vector2(0f, 24f), new Vector2(730f, 60f), 32, JumpMint, true);
            AddLabelOutline(_jumpLevelLabel, PlumInk, 2);

            _jumpNormalButton = ArcadeKey("Reto de salto normal", topHud, "Exploración", new Vector2(-246f, -48f),
                new Vector2(468f, 66f), ArcadeInk, () => SetJumpChallenge(false), out var normLbl);
            normLbl.resizeTextMaxSize = 30;
            _jumpDoubleButton = ArcadeKey("Reto de salto doble", topHud, "Contrarreloj ×2", new Vector2(246f, -48f),
                new Vector2(468f, 66f), ArcadeInk, () => SetJumpChallenge(true), out var dblLbl);
            dblLbl.resizeTextMaxSize = 30;

            CreateHudPill(topHud, "Fruta y tiempo", new Vector2(0f, -120f), new Vector2(968f, 62f),
                "UI/IconStar", Mint, out _jumpStatus);
            _jumpStatus.resizeTextMaxSize = 33;

            // Stretched full-screen platformer playfield (preserves exact 864x920 local physics world!)
            _jumpBoard = CreateFramedPlayfield(_jumpPanel, "Escenario de plataformas", 1044f, 1280f,
                new Color32(140, 196, 168, 255));
            var repeatBg = LoadJumpArt("Background");
            if (repeatBg != null) repeatBg.wrapMode = TextureWrapMode.Repeat;
            _jumpBackdropFill = AddArt(Rect("Fondo cielo Saltos", _jumpBoard, Vector2.zero, Vector2.zero),
                repeatBg, JumpCourses[0].Sky);
            _jumpBackdropFill.rectTransform.anchorMin = Vector2.zero;
            _jumpBackdropFill.rectTransform.anchorMax = Vector2.one;
            _jumpBackdropFill.rectTransform.offsetMin = _jumpBackdropFill.rectTransform.offsetMax = Vector2.zero;
            _jumpBackdropFill.uvRect = new Rect(0, 0, 12, 16);

            StretchPortraitBand(_jumpBoard, topReserved: 362f, bottomReserved: 260f, minHeight: 880f, maxHeight: 1620f);

            // Bottom Thumb-Zone Controls: Left / Right / Jump cleanly grounded
            _jumpInstructions = Label("Cómo jugar Saltos", bottomDock, "", new Vector2(0f, 68f), new Vector2(980f, 68f), 28, Cream, true);
            _jumpInstructions.resizeTextMinSize = 18;
            _jumpInstructions.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(_jumpInstructions, PlumInk, 2);

            var left = ArcadeKey("Caminar a la izquierda", bottomDock, "◀", new Vector2(-366f, -38f), new Vector2(228f, 108f),
                ArcadeGreen, null, out _);
            left.gameObject.AddComponent<ArcadeHold>().Changed = held => _jumpLeft = held;
            var right = ArcadeKey("Caminar a la derecha", bottomDock, "▶", new Vector2(-114f, -38f), new Vector2(228f, 108f),
                ArcadeGreen, null, out _);
            right.gameObject.AddComponent<ArcadeHold>().Changed = held => _jumpRight = held;
            var jump = ArcadeKey("Saltar", bottomDock, "Saltar", new Vector2(274f, -38f), new Vector2(416f, 108f),
                Saffron, null, out _);
            jump.gameObject.AddComponent<ArcadeHold>().Changed = held => { if (held) _jumpBuffer = .14f; };

            _jumpRetry = ArcadeKey("Reintentar Saltos", _jumpPanel, "", new Vector2(0f, -40f), new Vector2(542f, 122f),
                Saffron, () => ResetJuncoJump(), out _jumpResultLabel);

            _jumpPausePanel = CreateMinigamePauseOverlay(
                _jumpPanel,
                "Saltos del Junco",
                "Continuar Saltos",
                "Reiniciar Saltos pausa",
                "Salir Saltos",
                () => _jumpPaused = false,
                () => { _jumpPaused = false; ResetJuncoJump(); },
                CloseJuncoJump);

            _jumpIdle = LoadJumpArt("Idle");
            _jumpRun = LoadJumpArt("Run");
            _jumpAscent = LoadJumpArt("Jump");
            _jumpFall = LoadJumpArt("Fall");
        }

        private void ToggleJuncoJumpPause()
        {
            if (_jumpPanel == null || !_jumpPanel.gameObject.activeSelf) return;
            _jumpPaused = !_jumpPaused;
            if (_jumpPaused) { _jumpLeft = _jumpRight = false; _jumpBuffer = 0f; }
            if (_jumpPausePanel != null)
            {
                _jumpPausePanel.SetAsLastSibling();
                _jumpPausePanel.gameObject.SetActive(_jumpPaused);
            }
        }

        private static Texture2D LoadJumpArt(string name)
        {
            Texture2D art = Resources.Load<Texture2D>(JumpArt + name);
            if (art != null) art.filterMode = FilterMode.Point;
            return art;
        }

        private static void AddJumpLedge(RectTransform parent, Rect platform, Texture2D atlas)
        {
            int count = Mathf.CeilToInt(platform.width / 43f);
            float step = platform.width / count;
            for (int i = 0; i < count; i++)
            {
                var tile = AddArt(Rect("Suelo", parent, new Vector2(platform.xMin + (i + .5f) * step, platform.center.y),
                    new Vector2(step + .15f, platform.height)), atlas, atlas == null ? Moss : Color.white);
                if (atlas == null) continue;
                float source = i == 0 ? 96f : i + 1 == count ? 128f : 112f;
                tile.uvRect = new Rect(source / atlas.width, 1f - 16f / atlas.height, 16f / atlas.width, 16f / atlas.height);
            }
        }

        private void BuildJumpCourse()
        {
            if (_jumpWorld != null)
            {
                _jumpWorld.gameObject.SetActive(false);
                Destroy(_jumpWorld.gameObject);
            }
            _jumpFruits.Clear();
            _jumpPatrols.Clear();
            if (_jumpBackdropFill != null) _jumpBackdropFill.color = Course.Sky;
            _jumpWorld = Rect("Paseo de plataformas", _jumpBoard, Vector2.zero, new Vector2(864, 920));
            SetPortraitBandChild(_jumpBoard, _jumpWorld, new Vector2(864f, 920f), stretchChildAxes: true);
            var backdrop = LoadJumpArt("Background");
            if (backdrop != null) backdrop.wrapMode = TextureWrapMode.Repeat;
            AddArt(_jumpWorld, backdrop, Course.Sky).uvRect = new Rect(0, 0, 10, 12);
            var soil = LoadJumpArt("Terrain");
            foreach (var ledge in Course.Ledges) AddJumpLedge(_jumpWorld, ledge, soil);
            _jumpDockArt = AddArt(Rect("Farol de llegada", _jumpWorld, Course.Dock, new Vector2(80, 74)),
                V2Tex("UI/IconFestival"), Color.white);
            _jumpDockArt.preserveAspect = true;
            for (int i = 0; i < Course.Fruit.Length; i++)
                _jumpFruits.Add(AddArt(Rect("Fruta de Saltos " + (i + 1), _jumpWorld, Course.Fruit[i], Vector2.one * 50),
                    LoadJumpArt(JumpFruitTypes[i % JumpFruitTypes.Length]), Color.white));

            for (int i = 0; i < Course.PatrolLedges.Length; i++)
            {
                bool chief = _jumpLevel == 2 && i == 1;
                int frameWidth = chief ? 38 : 34;
                var texture = LoadJumpArt(chief ? "ReedChief" : "ReedPatrol");
                var art = AddArt(Rect(chief ? "Jefe de semillas" : "Patrulla del huerto", _jumpWorld, Vector2.zero,
                    new Vector2(frameWidth * 3.3f, 28 * 3.3f)), texture, Color.white);
                _jumpPatrols.Add(new JumpPatrol
                {
                    Art = art, CellWidth = frameWidth, Ledge = Course.Ledges[Course.PatrolLedges[i]],
                    Period = chief ? 2.5f : 3.4f, Offset = 19 * i
                });
            }
            _jumpPlayer = AddArt(Rect("Rana jugable", _jumpWorld, JumpStart, Vector2.one * 103), _jumpIdle, Color.white);
        }

        private void OpenJuncoJump()
        {
            _jumpDouble = false;
            _jumpPlaying = false;
            _jumpPaused = false;
            if (_jumpPausePanel != null) _jumpPausePanel.gameObject.SetActive(false);
            _jumpPanel.SetAsLastSibling();
            _jumpPanel.gameObject.SetActive(true);
            SelectJumpLevel(Mathf.Min(_profile.arcadeJumpBestLevel, JumpCourses.Length - 1));
        }

        private void CloseJuncoJump()
        {
            if (_jumpPanel == null) return;
            _jumpPlaying = _jumpPaused = _jumpLeft = _jumpRight = false;
            _jumpBuffer = 0;
            if (_jumpPausePanel != null) _jumpPausePanel.gameObject.SetActive(false);
            _jumpPanel.gameObject.SetActive(false);
        }

        private void SelectJumpLevel(int level)
        {
            if (_jumpPlaying || level < 0 || level >= JumpCourses.Length || level > _profile.arcadeJumpBestLevel) return;
            _jumpLevel = level;
            _jumpLevelLabel.text = $"Nivel {level + 1}/{JumpCourses.Length} · {Course.Name}";
            BuildJumpCourse();
            ResetJuncoJump();
        }

        private void SetJumpChallenge(bool doubleReward)
        {
            if (_jumpPlaying) return;
            _jumpDouble = doubleReward;
            ResetJuncoJump();
        }

        private void UpdateJumpSelectors()
        {
            _jumpPrev.interactable = !_jumpPlaying && _jumpLevel > 0;
            _jumpNext.interactable = !_jumpPlaying && _jumpLevel + 1 < JumpCourses.Length &&
                _jumpLevel < _profile.arcadeJumpBestLevel;
            _jumpNormalButton.interactable = !_jumpPlaying;
            _jumpDoubleButton.interactable = !_jumpPlaying;
            _jumpNormalButton.image.color = _jumpDouble ? ArcadeInk : ArcadeGreen;
            _jumpDoubleButton.image.color = _jumpDouble ? ArcadeGreen : ArcadeInk;
        }

        private void ResetJuncoJump()
        {
            _jumpPosition = JumpStart;
            _jumpFacing = 1f;
            _jumpSpeedY = _jumpBuffer = _jumpGroundGrace = _jumpImmune = 0f;
            _jumpGrounded = true;
            _jumpPlaying = _jumpFinished = _jumpPaused = _jumpLeft = _jumpRight = false;
            _jumpCollected = 0;
            _jumpHealth = 3;
            _jumpRemaining = Course.TimeLimit * (_jumpDouble ? .65f : 1f);
            _lastJumpSeconds = -1;
            _jumpRetry.gameObject.SetActive(false);
            foreach (var fruit in _jumpFruits) fruit.gameObject.SetActive(true);
            UpdateJumpSelectors();
            _jumpInstructions.text = $"Recoge {JumpGoal} frutas y alcanza el farol. Muévete para empezar.";
            DrawJuncoJump(Time.unscaledTime, false);
        }

        private void TickJuncoJump(float delta)
        {
            if (_jumpPanel == null || !_jumpPanel.gameObject.activeSelf || _jumpPaused) return;
            float horizontal = (_jumpRight || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                             - (_jumpLeft || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow)) _jumpBuffer = .14f;
            if (!_jumpPlaying && !_jumpFinished && (horizontal != 0 || _jumpBuffer > 0))
            {
                _jumpPlaying = true;
                UpdateJumpSelectors();
                _jumpInstructions.text = "Mantén una flecha para caminar. Salta para subir o esquivar.";
            }
            if (_jumpPlaying)
            {
                _jumpRemaining = Mathf.Max(0, _jumpRemaining - delta);
                if (_jumpRemaining == 0) FinishJuncoJump(false, "Se acabó el tiempo.");
                if (horizontal != 0) _jumpFacing = Mathf.Sign(horizontal);
                float remainingStep = Mathf.Min(.12f, delta);
                while (_jumpPlaying && remainingStep > .0001f)
                {
                    float step = Mathf.Min(.016f, remainingStep);
                    MoveJumpPlayer(step, horizontal);
                    CheckJumpPickups();
                    remainingStep -= step;
                }
            }
            DrawJuncoJump(Time.unscaledTime, _jumpPlaying && horizontal != 0);
        }

        private void CheckJumpPickups()
        {
            foreach (var fruit in _jumpFruits)
            {
                if (!fruit.gameObject.activeSelf || (fruit.rectTransform.anchoredPosition - _jumpPosition).sqrMagnitude > 48 * 48) continue;
                fruit.gameObject.SetActive(false);
                _jumpCollected++;
                _audioManager?.PlaySfx("sfx_fruit_link", 0.82f, 0.08f);
                PlayCue(0);
            }
            if (_jumpCollected >= JumpGoal && (Course.Dock - _jumpPosition).sqrMagnitude < 48 * 48)
                FinishJuncoJump(true);
        }

        private void MoveJumpPlayer(float step, float horizontal)
        {
            _jumpGroundGrace = _jumpGrounded ? .10f : Mathf.Max(0, _jumpGroundGrace - step);
            if (_jumpGroundGrace > 0 && _jumpBuffer > 0)
            {
                _jumpSpeedY = 907f;
                _jumpGroundGrace = _jumpBuffer = 0f;
            }
            _jumpBuffer = Mathf.Max(0, _jumpBuffer - step);
            _jumpImmune = Mathf.Max(0, _jumpImmune - step);
            _jumpSpeedY -= 1740f * step;

            float oldX = _jumpPosition.x;
            float newX = Mathf.Clamp(oldX + horizontal * 455f * step, -JumpWall + JumpHalfWidth, JumpWall - JumpHalfWidth);
            foreach (Rect ledge in Course.Ledges)
            {
                if (_jumpPosition.y - JumpFeet >= ledge.yMax || _jumpPosition.y + JumpHead <= ledge.yMin) continue;
                if (oldX + JumpHalfWidth <= ledge.xMin && newX + JumpHalfWidth > ledge.xMin)
                    newX = ledge.xMin - JumpHalfWidth;
                if (oldX - JumpHalfWidth >= ledge.xMax && newX - JumpHalfWidth < ledge.xMax)
                    newX = ledge.xMax + JumpHalfWidth;
            }
            _jumpPosition.x = newX;

            float oldY = _jumpPosition.y;
            float newY = Mathf.Min(457f, oldY + _jumpSpeedY * step);
            bool descending = _jumpSpeedY <= 0;
            _jumpGrounded = false;
            bool hitVertical = false;
            foreach (Rect ledge in Course.Ledges)
            {
                if (newX + JumpHalfWidth <= ledge.xMin || newX - JumpHalfWidth >= ledge.xMax) continue;
                if (descending && oldY - JumpFeet >= ledge.yMax && newY - JumpFeet <= ledge.yMax)
                {
                    newY = ledge.yMax + JumpFeet;
                    _jumpGrounded = hitVertical = true;
                }
                if (!descending && oldY + JumpHead <= ledge.yMin && newY + JumpHead >= ledge.yMin)
                {
                    newY = ledge.yMin - JumpHead;
                    hitVertical = true;
                }
            }
            _jumpPosition.y = newY;
            if (hitVertical) _jumpSpeedY = 0f;

            DrawJumpPatrols(Course.TimeLimit * (_jumpDouble ? .65f : 1f) - _jumpRemaining);
            if (_jumpImmune > 0) return;
            foreach (var patrol in _jumpPatrols)
            {
                Vector2 distance = patrol.Art.rectTransform.anchoredPosition - _jumpPosition;
                if (Mathf.Abs(distance.x) >= 45f || Mathf.Abs(distance.y) >= 43f) continue;
                _jumpHealth--;
                _jumpImmune = 1.2f;
                PlayCue(1);
                if (_jumpHealth == 0) FinishJuncoJump(false, "La patrulla te alcanzó.");
                break;
            }
        }

        private void DrawJumpPatrols(float elapsed)
        {
            foreach (var patrol in _jumpPatrols)
            {
                float time = elapsed + patrol.Offset;
                float phase = Mathf.PingPong(time / patrol.Period, 1f);
                var rect = patrol.Art.rectTransform;
                rect.anchoredPosition = new Vector2(Mathf.Lerp(patrol.Ledge.xMin + 28, patrol.Ledge.xMax - 28, phase),
                    patrol.Ledge.yMax + 28);
                rect.localScale = new Vector3(Mathf.Repeat(time / patrol.Period, 2f) < 1 ? -1 : 1, 1, 1);
                DrawJumpFrames(patrol.Art, patrol.Art.texture as Texture2D, time, patrol.CellWidth);
            }
        }

        private void DrawJuncoJump(float now, bool moving)
        {
            Texture2D pose = _jumpGrounded ? (moving ? _jumpRun : _jumpIdle) : (_jumpSpeedY > 0 ? _jumpAscent : _jumpFall);
            DrawJumpFrames(_jumpPlayer, pose, now);
            _jumpPlayer.rectTransform.anchoredPosition = _jumpPosition;
            _jumpPlayer.rectTransform.localScale = new Vector3(_jumpFacing, 1, 1);
            _jumpPlayer.color = _jumpImmune > 0 ? new Color(1, .68f, .68f, .75f) : Color.white;
            _jumpDockArt.color = _jumpCollected >= JumpGoal ? Color.white : new Color(.64f, .70f, .68f, .8f);
            if (!_jumpPlaying && !_jumpFinished) DrawJumpPatrols(0);
            foreach (var fruit in _jumpFruits)
                if (fruit.gameObject.activeSelf) DrawJumpFrames(fruit, fruit.texture as Texture2D, now);
            int seconds = Mathf.CeilToInt(_jumpRemaining);
            if (seconds == _lastJumpSeconds && _jumpCollected == _lastJumpFruitCount && _jumpHealth == _lastJumpHealth) return;
            _lastJumpSeconds = seconds;
            _lastJumpFruitCount = _jumpCollected;
            _lastJumpHealth = _jumpHealth;
            _jumpStatus.text = $"{_jumpCollected}/{JumpGoal} frutas     {seconds} s     {_jumpHealth}/3 vidas";
        }

        private static void DrawJumpFrames(RawImage image, Texture2D sheet, float now, int frameWidth = 0)
        {
            if (sheet == null || sheet.height == 0) return;
            int count = Mathf.Max(1, sheet.width / (frameWidth == 0 ? sheet.height : frameWidth));
            int frame = Mathf.FloorToInt(now * 20f) % count;
            image.texture = sheet;
            image.uvRect = new Rect(frame / (float)count, 0, 1f / count, 1);
        }

        private void FinishJuncoJump(bool reachedDock, string failure = "")
        {
            _jumpPlaying = false;
            _jumpFinished = true;
            _jumpRetry.gameObject.SetActive(true);
            _jumpResultLabel.text = reachedDock ? "Repetir nivel" : "Reintentar";
            if (reachedDock)
            {
                _profile.arcadeJumpBestLevel = Mathf.Max(_profile.arcadeJumpBestLevel,
                    Mathf.Min(_jumpLevel + 1, JumpCourses.Length));
                int bonus = 0;
                if (_profile.arcadeFruitRewardDay < UtcDay())
                {
                    bonus = _jumpDouble ? 6 : 3;
                    _profile.arcadeFruitRewardDay = UtcDay();
                    _profile.journey.food += bonus;
                }
                string reward = bonus > 0 ? $" · +{bonus} frutas" : " · Premio diario ya recogido";
                _jumpInstructions.text = "¡Farol encendido!" + reward;
                LocalContentRules.Record(_profile.localContent, $"Saltos del Junco · Nivel {_jumpLevel + 1}" + (bonus > 0 ? reward : ""));
                RecordMissionMinigameWin(5);
                SaveProfile();
                _audioManager?.PlaySfx("sfx_victory", 0.88f, 0f);
                PlayCue(2);
            }
            else _jumpInstructions.text = failure;
            UpdateJumpSelectors();
        }
    }
}
