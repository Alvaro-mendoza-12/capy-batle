using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private const int CanalMissionIndex = 9;
        private readonly CanalTileArt[] _canalTiles = new CanalTileArt[OrchardCanalPuzzle.Side * OrchardCanalPuzzle.Side];
        private RectTransform _canalPanel, _canalPausePage, _canalSource, _canalOutlet;
        private Text _canalTurns, _canalReward;
        private OrchardCanalPuzzle _canalPuzzle;
        private ArcadeRoundResult _canalResult;
        private bool _canalPaused;

        private static Vector2 CanalCell(int col, int row) => new Vector2((col - 1.5f) * 186f, (1.5f - row) * 186f);

        private void OpenCanal()
        {
            if (_canalPanel == null) CreateCanal();
            _canalPanel.SetAsLastSibling();
            _canalPanel.gameObject.SetActive(true);
            ResetCanal();
        }

        private void CreateCanal()
        {
            _canalPanel = CreateMinigameChrome("Acequias del huerto", "Acequias del huerto", GoldStar,
                "Cerrar acequias", "Pausar acequias", CloseCanal, () => SetCanalPaused(true),
                out var header, out var dock, out _, topHeight: 205, bottomHeight: 222, bottomInset: 50);
            CreateHudPill(header, "Giros de acequias", new Vector2(0, -48), new Vector2(962, 68),
                "UI/IconMana", NovvinAqua, out _canalTurns);
            var board = CreateFramedPlayfield(_canalPanel, "Acequias del día", 1044, 1370,
                new Color32(88, 114, 97, 255), StoryImage("PetPark"));
            var table = Rect("Mesa de acequias", board, Vector2.zero, new Vector2(1010, 1050));
            StretchPortraitBand(board, 232, 290, minHeight: 960, maxHeight: 1700,
                scaledChild: table, designChildSize: table.sizeDelta);

            var bed = Rect("Jardín de regadío", table, Vector2.zero, new Vector2(1010, 970));
            StyleBeveledSurface(bed, new Color32(28, 51, 49, 247), new Color32(211, 171, 104, 255));
            var title = Label("Objetivo acequias", bed, "Del manantial al brote", new Vector2(0, 423),
                new Vector2(875, 70), 43, Cream, true);
            AddLabelOutline(title, PlumInk, 2);
            for (int i = 0; i < _canalTiles.Length; i++)
            {
                int index = i;
                int col = i % OrchardCanalPuzzle.Side, row = i / OrchardCanalPuzzle.Side;
                var cell = Rect("Girar acequia " + (index + 1), bed, CanalCell(col, row), new Vector2(180, 180));
                var face = Surface(cell, (col + row) % 2 == 0 ? new Color32(64, 83, 66, 255) : new Color32(57, 75, 64, 255));
                face.raycastTarget = true;
                var button = cell.gameObject.AddComponent<Button>();
                button.targetGraphic = face;
                button.onClick.AddListener(() => TurnCanal(index));
                var art = Rect("Cauce", cell, Vector2.zero, cell.sizeDelta).gameObject.AddComponent<CanalTileArt>();
                art.raycastTarget = false;
                _canalTiles[index] = art;
            }
            _canalSource = CreateCanalMarker(bed, "Naciente", V2Tex("UI/IconMana"));
            _canalOutlet = CreateCanalMarker(bed, "Huerto", StoryImage("Lodge/OrchardFruit1"));
            var guide = Label("Guía de acequias", dock, "Toca un tramo para girarlo. Lleva el agua hasta el huerto.",
                new Vector2(0, 38), new Vector2(960, 90), 34, Cream, true);
            AddLabelOutline(guide, PlumInk, 2);
            _canalReward = Label("Semilla del riego", dock, "", new Vector2(0, -52), new Vector2(950, 52), 29, GoldStar);
            _canalPausePage = CreateMinigamePauseOverlay(_canalPanel, "Acequias", "Continuar acequias",
                "Reiniciar acequias en pausa", "Salir de acequias", () => SetCanalPaused(false), ResetCanal, CloseCanal);
        }

        private RectTransform CreateCanalMarker(RectTransform bed, string name, Texture art)
        {
            var marker = Rect(name + " de la acequia", bed, Vector2.zero, new Vector2(100, 140));
            var icon = AddArt(Rect("Señal", marker, Vector2.zero, Vector2.one * 84), art, Color.white);
            icon.preserveAspect = true;
            Label("Nombre de orilla", marker, name, new Vector2(0, -64), new Vector2(124, 50), 29, Cream, true);
            return marker;
        }

        private void ResetCanal()
        {
            MissionsAndAlbumCatalog.RollCounters(_profile, UtcDay());
            _canalPuzzle = new OrchardCanalPuzzle(_profile.commercial.highWaterUtcDay);
            _canalSource.anchoredPosition = new Vector2(-438, CanalCell(0, _canalPuzzle.SourceRow).y);
            _canalOutlet.anchoredPosition = new Vector2(438, CanalCell(0, _canalPuzzle.OutletRow).y);
            _canalReward.text = CanEarnCanalSeed ? "Primera victoria semanal · 1 semilla de tómbola" : "Semilla de esta semana recogida";
            _canalResult?.Hide();
            SetCanalPaused(false);
            DrawCanal(-1);
        }

        private bool CanEarnCanalSeed => (_profile.commercial.weeklyMinigamesMask & (1 << CanalMissionIndex)) == 0;

        private void SetCanalPaused(bool paused)
        {
            _canalPaused = paused;
            _canalPausePage.gameObject.SetActive(paused);
            if (paused) _canalPausePage.SetAsLastSibling();
            foreach (CanalTileArt tile in _canalTiles) tile.Playing = !paused && !_canalPuzzle.Finished;
        }

        private void CloseCanal()
        {
            if (_canalPanel != null) _canalPanel.gameObject.SetActive(false);
        }

        private void DrawCanal(int changed)
        {
            _canalTurns.text = $"Reto diario  ·  {_canalPuzzle.TurnsLeft} giros disponibles";
            for (int i = 0; i < _canalTiles.Length; i++)
                _canalTiles[i].SetWaterway(_canalPuzzle.Piece(i), _canalPuzzle.FlowEntry(i), turned: i == changed);
        }

        private void TurnCanal(int index)
        {
            if (_canalPaused || !_canalPuzzle.Turn(index)) return;
            PlayCue(0);
            DrawCanal(index);
            if (!_canalPuzzle.Finished) return;

            foreach (CanalTileArt tile in _canalTiles) tile.Playing = false;
            bool won = _canalPuzzle.Watering;
            string reward = "Puedes volver a intentar el trazado de hoy.";
            if (won)
            {
                MissionsAndAlbumCatalog.RollCounters(_profile, UtcDay());
                bool earnSeed = CanEarnCanalSeed;
                RecordMissionMinigameWin(CanalMissionIndex);
                _profile.journey.orchardPlays++;
                if (earnSeed) _profile.journey.tickets++;
                reward = earnSeed ? "+1 semilla de tómbola" : "Semilla de esta semana recogida";
                LocalContentRules.Record(_profile.localContent, earnSeed ? "Acequias · +1 semilla" : "Acequias · huerto regado");
                SaveProfile();
                RefreshHud();
                _audioManager?.PlaySfx("sfx_victory", .85f, 0f);
            }
            _canalResult ??= CreateArcadeRoundResult(_canalPanel, "Acequias", "Repetir acequias", ResetCanal, CloseCanal);
            _canalResult.Show(won, won ? "¡El huerto florece!" : "Se acabaron los giros",
                won ? $"{_canalPuzzle.TurnsLeft} giros sobrantes" : "El agua se detuvo antes del brote.", reward);
        }
    }
}
