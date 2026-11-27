using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CapyMergeDefense.Core;
using CapyMergeDefense.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CapyMergeDefense.Tests.PlayMode
{
    public sealed class OrchardTouchPlaytest
    {
        private GameObject _root;
        private PortraitMatch _game;
        private SaveAndBackendSyncService _save;
        private Camera _camera;
        private RenderTexture _phoneScreen;
        private readonly List<RaycastResult> _hits = new();

        [SetUp]
        public void OpenOrchard()
        {
            _root = new GameObject("Arcade Touch QA");
            _root.SetActive(false);
            _save = _root.AddComponent<SaveAndBackendSyncService>();
            _save.StorageKey = "CAPY_ARCADE_TOUCH_" + Guid.NewGuid().ToString("N");
            _game = _root.AddComponent<PortraitMatch>();
            _root.SetActive(true);
            _phoneScreen = new RenderTexture(540, 960, 24);
            _phoneScreen.Create();
            var lens = new GameObject("Pantalla táctil de prueba", typeof(Camera));
            lens.transform.SetParent(_root.transform, false);
            _camera = lens.GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = 9.6f;
            _camera.transform.position = new Vector3(0, 0, -10);
            _camera.targetTexture = _phoneScreen;
            var canvas = _root.GetComponentInChildren<Canvas>(true).rootCanvas;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 5f;
            _game.ApplyResponsiveLayoutForTest(new Vector2Int(540, 960), new Rect(0, 0, 540, 960));
            for (int i = 0; i < 45; i++) _game.AdvanceIntro(.1f);
            Press("Continuar como invitado");
            Press("Batallas");
            Press("Elegir juegos del huerto");
        }

        [TearDown]
        public void CloseOrchard()
        {
            if (_save != null)
            {
                PlayerPrefs.DeleteKey(_save.StorageKey);
                PlayerPrefs.DeleteKey(_save.StorageKey + "_backup");
                PlayerPrefs.DeleteKey(_save.StorageKey + "_rev");
            }
            if (_root != null) Object.DestroyImmediate(_root);
            if (_phoneScreen != null)
            {
                _phoneScreen.Release();
                Object.DestroyImmediate(_phoneScreen);
            }
        }

        private RectTransform Find(string name) =>
            _root.GetComponentsInChildren<RectTransform>().Single(r => r.name == name);
        private void Press(string name) => Find(name).GetComponent<Button>().onClick.Invoke();
        private string Caption(string name) => Find(name).GetComponent<Text>().text;
        private Vector2 ScreenPoint(RectTransform target) => RectTransformUtility.WorldToScreenPoint(_camera, target.position);

        private (PointerEventData Data, GameObject Receiver) Down(string name, int finger)
        {
            Canvas.ForceUpdateCanvases();
            // A batch-mode editor has no rendered Game view. uGUI rejects depth -1 until the canvas is drawn.
            _camera.Render();
            var target = Find(name);
            var data = new PointerEventData(EventSystem.current) { pointerId = finger, position = ScreenPoint(target) };
            _hits.Clear();
            EventSystem.current.RaycastAll(data, _hits);
            var graphic = target.GetComponent<Graphic>();
            Assert.IsNotEmpty(_hits, $"Missing raycast at {name}, screen {data.position}, depth {graphic?.depth}, culled {graphic?.canvasRenderer.cull}, camera {_camera.pixelRect}");
            data.pointerPressRaycast = data.pointerCurrentRaycast = _hits[0];
            var receiver = ExecuteEvents.ExecuteHierarchy(_hits[0].gameObject, data, ExecuteEvents.pointerDownHandler);
            Assert.AreEqual(target.gameObject, receiver, "Overlay intercepts " + name);
            return (data, receiver);
        }

        [Test]
        public void JuncoKeepsFastTapsAndChangesDirectionWithoutLiftingWhileJumping()
        {
            Press("Jugar Saltos del Junco");
            var frog = Find("Rana jugable");
            float start = frog.anchoredPosition.x;
            var tap = Down("Caminar a la izquierda", 3);
            ExecuteEvents.Execute(tap.Receiver, tap.Data, ExecuteEvents.pointerUpHandler);
            _game.SendMessage("TickJuncoJump", .1f);
            Assert.Less(frog.anchoredPosition.x, start - 20f);
            float stopped = frog.anchoredPosition.x;
            _game.SendMessage("TickJuncoJump", .1f);
            Assert.AreEqual(stopped, frog.anchoredPosition.x, .01f);

            var direction = Down("Caminar a la izquierda", 5);
            _game.SendMessage("TickJuncoJump", .016f);
            float left = frog.anchoredPosition.x;
            direction.Data.position = ScreenPoint(Find("Caminar a la derecha"));
            ExecuteEvents.Execute(direction.Receiver, direction.Data, ExecuteEvents.dragHandler);
            var jump = Down("Saltar", 9);
            ExecuteEvents.Execute(jump.Receiver, jump.Data, ExecuteEvents.pointerUpHandler);
            _game.SendMessage("TickJuncoJump", .06f);
            Assert.Greater(frog.anchoredPosition.x, left + 15f);
            Assert.Greater(frog.anchoredPosition.y, -332f);

            Press("Pausar Saltos");
            Press("Continuar Saltos");
            float pausedX = frog.anchoredPosition.x;
            _game.SendMessage("TickJuncoJump", .06f);
            Assert.AreEqual(pausedX, frog.anchoredPosition.x, .01f, "Movement survived the pause");
            ExecuteEvents.Execute(direction.Receiver, direction.Data, ExecuteEvents.pointerUpHandler);
        }

        [Test]
        public void AppSuspensionDropsOldFingersAndResumeKeepsNewContactsInJuncoAndRiver()
        {
            Press("Jugar Saltos del Junco");
            var frog = Find("Rana jugable");
            var left = Down("Caminar a la izquierda", 11);
            var jump = Down("Saltar", 12);
            _game.SendMessage("TickJuncoJump", .03f);
            float beforePause = frog.anchoredPosition.x;
            left.Receiver.SendMessage("OnApplicationPause", true);
            jump.Receiver.SendMessage("OnApplicationPause", true);
            left.Data.position = ScreenPoint(Find("Caminar a la derecha"));
            ExecuteEvents.Execute(left.Receiver, left.Data, ExecuteEvents.dragHandler);
            _game.SendMessage("TickJuncoJump", .04f);
            Assert.AreEqual(beforePause, frog.anchoredPosition.x, .01f, "The suspended direction still moves Junco");

            left.Receiver.SendMessage("OnApplicationPause", false);
            jump.Receiver.SendMessage("OnApplicationPause", false);
            var right = Down("Caminar a la derecha", 13);
            ExecuteEvents.Execute(left.Receiver, left.Data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(jump.Receiver, jump.Data, ExecuteEvents.pointerUpHandler);
            right.Receiver.SendMessage("OnApplicationPause", false);
            _game.SendMessage("TickJuncoJump", .04f);
            Assert.Greater(frog.anchoredPosition.x, beforePause + 6f, "Resume or an old release cancelled the new direction");
            ExecuteEvents.Execute(right.Receiver, right.Data, ExecuteEvents.pointerUpHandler);
            Press("Cerrar Saltos del Junco");

            Press("Jugar cruce de corrientes");
            var lane = typeof(PortraitMatch).GetField("_currentLane", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(lane);
            var first = Down("Cauce de tres carriles", 21);
            var second = Down("Cauce de tres carriles", 22);
            void DragTo((PointerEventData Data, GameObject Receiver) contact, int targetLane)
            {
                contact.Data.position = ScreenPoint(Find("Corriente " + (targetLane + 1)));
                ExecuteEvents.Execute(contact.Receiver, contact.Data, ExecuteEvents.dragHandler);
            }
            DragTo(first, 0);
            Assert.AreEqual(0, lane.GetValue(_game));
            first.Receiver.SendMessage("OnApplicationPause", true);
            DragTo(first, 2);
            DragTo(second, 2);
            Assert.AreEqual(0, lane.GetValue(_game), "A suspended contact still steers the river");
            first.Receiver.SendMessage("OnApplicationPause", false);
            DragTo(first, 2);
            Assert.AreEqual(0, lane.GetValue(_game));

            var fresh = Down("Cauce de tres carriles", 23);
            Assert.AreEqual(1, lane.GetValue(_game));
            ExecuteEvents.Execute(first.Receiver, first.Data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(second.Receiver, second.Data, ExecuteEvents.pointerUpHandler);
            fresh.Receiver.SendMessage("OnApplicationPause", false);
            DragTo(fresh, 2);
            Assert.AreEqual(2, lane.GetValue(_game), "A new river stroke was cancelled by resume or an old pointer-up");
            ExecuteEvents.Execute(fresh.Receiver, fresh.Data, ExecuteEvents.pointerUpHandler);
        }

        [Test]
        public void RiverSteersDuringOneDragAndExplainsItsWinLossAndDailyPrize()
        {
            Press("Jugar cruce de corrientes");
            var (finger, river) = Down("Cauce de tres carriles", 4);
            void Steer(int i)
            {
                finger.position = ScreenPoint(Find("Corriente " + (i + 1)));
                ExecuteEvents.Execute(river, finger, ExecuteEvents.dragHandler);
            }
            int food = _save.LoadLocal().journey.food;
            int[] route = { 0, 2, 1, 0, 2, 1, 2, 0, 1, 2, 0, 1, 2, 1, 0 };
            for (int run = 0; run < 2; run++)
            {
                for (int i = 0; i < route.Length; i++)
                {
                    Steer(route[i]);
                    _game.SendMessage("TickRiverCrossing", i < 5 ? 1.95f : i < 10 ? 1.55f : 1.18f);
                }
                Assert.AreEqual("VICTORIA", Caption("Veredicto Cruce"));
                Assert.AreEqual(run == 0 ? "+6 frutas para tu equipo" : "Premio de hoy ya recogido", Caption("Premio Cruce"));
                Assert.AreEqual(food + 6, _save.LoadLocal().journey.food);
                ExecuteEvents.Execute(river, finger, ExecuteEvents.pointerUpHandler);
                Press("Repetir cruce");
                (finger, river) = Down("Cauce de tres carriles", 7);
            }
            Steer(1);
            _game.SendMessage("TickRiverCrossing", 1.95f);
            Steer(0);
            _game.SendMessage("TickRiverCrossing", 1.95f);
            _game.SendMessage("TickRiverCrossing", 1.95f);
            Assert.AreEqual("DERROTA", Caption("Veredicto Cruce"));
            Assert.AreEqual("Sin premio en este intento", Caption("Premio Cruce"));
            Assert.AreEqual(food + 6, _save.LoadLocal().journey.food);
            Press("Cerrar resultado Cruce");
            Assert.IsTrue(Find("Modos del huerto").gameObject.activeInHierarchy);
        }

        [Test]
        public void InterruptedWheelReopensWithTheSameSavedPrizeAndChargesOnce()
        {
            Press("Jugar tómbola");
            var before = _save.LoadLocal();
            Assert.LessOrEqual(before.formatVersion, 22);
            Press("Giro diario de tómbola");
            var daily = _save.LoadLocal();
            Assert.AreEqual(23, daily.formatVersion);
            Assert.AreEqual(OrchardSpinState.Awarded, daily.orchardWheel.state);
            Assert.AreEqual(before.journey.tickets, daily.journey.tickets);
            Assert.AreEqual(before.journey.orchardPlays + 1, daily.journey.orchardPlays);

            void Reopen()
            {
                Press("Cerrar huerto de juegos");
                _game.SendMessage("LoadProfile");
                Press("Jugar tómbola");
            }
            Reopen();
            Assert.AreEqual(OrchardWheelReceipt.Prizes[daily.orchardWheel.sector],
                _root.GetComponentsInChildren<Text>().Single(t => t.name == "Premio" && t.transform.IsChildOf(Find("Premio de la tómbola"))).text);
            Press("Giro diario de tómbola");
            Press("Aceptar premio de tómbola");
            Assert.AreEqual(daily.journey.orchardPlays, _save.LoadLocal().journey.orchardPlays);
            Assert.AreEqual(OrchardSpinState.Seen, _save.LoadLocal().orchardWheel.state);

            Press("Girar o parar tómbola");
            var reserved = _save.LoadLocal();
            Assert.AreEqual(OrchardSpinState.Aiming, reserved.orchardWheel.state);
            Assert.AreEqual(before.journey.tickets - 1, reserved.journey.tickets);
            Reopen();
            var credited = _save.LoadLocal();
            Assert.AreEqual(reserved.orchardWheel.id, credited.orchardWheel.id);
            Assert.AreEqual(reserved.orchardWheel.sector, credited.orchardWheel.sector);
            Assert.AreEqual(OrchardSpinState.Awarded, credited.orchardWheel.state);
            Assert.AreEqual(reserved.journey.tickets, credited.journey.tickets);
            Assert.AreEqual(reserved.journey.orchardPlays + 1, credited.journey.orchardPlays);
            Press("Aceptar premio de tómbola");
            Reopen();
            Assert.IsFalse(_root.GetComponentsInChildren<Button>().Any(b => b.name == "Aceptar premio de tómbola"));
            Assert.AreEqual(credited.journey.orchardPlays, _save.LoadLocal().journey.orchardPlays);
        }

        [Test]
        public void CloudConflictMergesTheReservedSpinCreditAndAcknowledgementOnce()
        {
            var older = _save.LoadLocal();
            var newer = _save.LoadLocal();
            int fruit = older.journey.food, seeds = older.journey.tickets;
            older.chapter = 15; // This snapshot wins by campaign weight.
            Assert.IsTrue(OrchardWheelReceipt.Reserve(newer, 0, 1));
            var merged = CloudSaveSyncCoordinator.ResolveConflictPreserveEntitlements(older, newer);
            Assert.AreEqual(seeds - 1, merged.journey.tickets);
            Assert.AreEqual(fruit, merged.journey.food);
            Assert.AreEqual(OrchardSpinState.Aiming, merged.orchardWheel.state);
            Assert.IsTrue(OrchardWheelReceipt.Award(newer, 1));
            merged = CloudSaveSyncCoordinator.ResolveConflictPreserveEntitlements(merged, newer);
            Assert.AreEqual(fruit + 6, merged.journey.food);
            Assert.AreEqual(1, merged.journey.orchardPlays);
            newer.orchardWheel.state = OrchardSpinState.Seen;
            merged = CloudSaveSyncCoordinator.ResolveConflictPreserveEntitlements(merged, newer);
            Assert.AreEqual(OrchardSpinState.Seen, merged.orchardWheel.state);
            Assert.AreEqual(1, merged.journey.orchardPlays);
            Assert.AreEqual(fruit + 6, merged.journey.food);
            Assert.AreEqual(seeds - 1, merged.journey.tickets);
        }

        [Test]
        public void OneFastSwipeStartsWorkshopFromEitherEndAndConnectsOnlyOneRecipe()
        {
            Press("Jugar taller frutal");
            var touch = Down("Fruta del taller 8", 12);
            touch.Data.pressPosition = touch.Data.position;
            var board = ExecuteEvents.GetEventHandler<IDragHandler>(touch.Receiver);
            Assert.AreEqual("Tablero frutal", board.name);
            ExecuteEvents.Execute(board, touch.Data, ExecuteEvents.beginDragHandler);
            // Two native samples for a full four-tile swipe, from right to left.
            touch.Data.position = ScreenPoint(Find("Fruta del taller 5"));
            ExecuteEvents.Execute(board, touch.Data, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(board, touch.Data, ExecuteEvents.endDragHandler);
            ExecuteEvents.Execute(touch.Receiver, touch.Data, ExecuteEvents.pointerUpHandler);
            _game.SendMessage("AnimateJourneyGames", Time.unscaledTime + .02f);
            Assert.That(Caption("Receta"), Does.Contain("1/3 recetas"));
            Assert.That(Caption("Receta"), Does.Contain("0/4"), "The original stroke advanced the next recipe");
            _game.SendMessage("AnimateJourneyGames", Time.unscaledTime + 48f);
            Assert.AreEqual("DERROTA", Caption("Veredicto Taller"));
            Press("Repetir taller");
            Assert.IsTrue(Find("Fruta del taller 5").GetComponent<Button>().interactable);
            Assert.IsTrue(Find("Fruta del taller 8").GetComponent<Button>().interactable);
        }

        [Test]
        public void EveryDailyCanalForOneYearCanBeSolvedWithinItsTurnAllowance()
        {
            var layouts = new HashSet<string>();
            for (int day = 20000; day < 20365; day++)
            {
                var board = new OrchardCanalPuzzle(day);
                var sameDay = new OrchardCanalPuzzle(day);
                int[] pieces = Enumerable.Range(0, 16).Select(board.Piece).ToArray();
                CollectionAssert.AreEqual(pieces, Enumerable.Range(0, 16).Select(sameDay.Piece).ToArray());
                layouts.Add(string.Join(",", pieces));
                Assert.IsFalse(board.Finished);
                var turns = Solution(board);
                Assert.LessOrEqual(turns.Count, board.TurnsLeft);
                foreach (int tile in turns) { if (!board.Finished) board.Turn(tile); }
                Assert.IsTrue(board.Watering, "Day " + day);
                Assert.IsFalse(board.Turn(0), "Solved board accepted another action");
            }
            Assert.AreEqual(365, layouts.Count);
        }

        [Test]
        public void CanalMenuPauseRewardReplayFailureAndExitWorkThroughTheUi()
        {
            var list = Find("Lista del huerto").GetComponent<ScrollRect>();
            Canvas.ForceUpdateCanvases();
            list.verticalNormalizedPosition = 0f;
            var card = Down("Jugar acequias", 2);
            ExecuteEvents.Execute(card.Receiver, card.Data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(card.Receiver, card.Data, ExecuteEvents.pointerClickHandler);
            int seeds = _save.LoadLocal().journey.tickets;
            var field = typeof(PortraitMatch).GetField("_canalPuzzle", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            OrchardCanalPuzzle Board() => (OrchardCanalPuzzle)field.GetValue(_game);
            int initial = Board().TurnsLeft;
            Press("Pausar acequias");
            // Simulate an outstanding action delivered after the pause.
            Press("Girar acequia 1");
            Assert.AreEqual(initial, Board().TurnsLeft);
            Press("Continuar acequias");
            for (int round = 0; round < 2; round++)
            {
                var board = Board();
                foreach (int tile in Solution(board))
                {
                    if (board.Finished) break;
                    Press("Girar acequia " + (tile + 1));
                }
                Assert.AreEqual("VICTORIA", Caption("Veredicto Acequias"));
                Assert.AreEqual(round == 0 ? "+1 semilla de tómbola" : "Semilla de esta semana recogida", Caption("Premio Acequias"));
                Assert.AreEqual(seeds + 1, _save.LoadLocal().journey.tickets);
                Press("Repetir acequias");
            }
            int decoy = ((Board().SourceRow + 1) % 4) * 4;
            for (int i = 0; i < initial; i++) Press("Girar acequia " + (decoy + 1));
            Assert.AreEqual("DERROTA", Caption("Veredicto Acequias"));
            Assert.AreEqual(seeds + 1, _save.LoadLocal().journey.tickets);
            Press("Cerrar resultado Acequias");
            Assert.IsTrue(Find("Modos del huerto").gameObject.activeInHierarchy);
        }

        // Search from the inlet using only the scrambled board. Accept any affordable connected route.
        private static List<int> Solution(OrchardCanalPuzzle puzzle)
        {
            var moves = new List<int>();
            bool Search(int cell, int from, int visited)
            {
                if ((visited & (1 << cell)) != 0) return false;
                visited |= 1 << cell;
                int startingCount = moves.Count;
                int mask = puzzle.Piece(cell), rotated = mask;
                for (int i = 0; i < 4 && moves.Count <= puzzle.TurnsLeft; i++)
                {
                    if ((rotated & from) != 0)
                    {
                        int dir = rotated ^ from, x = cell % 4, y = cell / 4;
                        x += dir == OrchardCanalPuzzle.East ? 1 : dir == OrchardCanalPuzzle.West ? -1 : 0;
                        y += dir == OrchardCanalPuzzle.South ? 1 : dir == OrchardCanalPuzzle.North ? -1 : 0;
                        if (x == 4 && y == puzzle.OutletRow) return true;
                        if (x >= 0 && x < 4 && y >= 0 && y < 4 && Search(y * 4 + x, OrchardCanalPuzzle.Opposite(dir), visited))
                            return true;
                    }
                    rotated = OrchardCanalPuzzle.Rotate(rotated);
                    if (rotated == mask) break;
                    moves.Add(cell);
                }
                moves.RemoveRange(startingCount, moves.Count - startingCount);
                return false;
            }
            Assert.IsTrue(Search(puzzle.SourceRow * 4, OrchardCanalPuzzle.West, 0), "No route fits the assigned turn budget");
            return moves;
        }
    }
}
