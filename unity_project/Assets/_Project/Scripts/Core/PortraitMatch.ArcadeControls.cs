using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private ArcadeDirectionPad CreateArcadePad(RectTransform dock, string name, bool horizontal)
        {
            Vector2 center = horizontal ? new Vector2(-215, -12) : new Vector2(-222, -22);
            Vector2 size = horizontal ? new Vector2(536, 152) : new Vector2(510, 244);
            RectTransform area = Rect("Mando de movimiento " + name, dock, center, size);
            var pad = new ArcadeDirectionPad(area, horizontal);
            Surface(area, new Color32(24, 45, 48, 255)).raycastTarget = true;
            area.gameObject.AddComponent<ArcadeHold>().Pad = pad;

            void AddKey(string title, Vector2 axis, Vector2 at, Vector2 keySize)
            {
                var rect = Rect(title, area, at, keySize);
                var face = StyleBeveledSurface(rect, new Color32(44, 105, 91, 255), new Color32(100, 160, 133, 255), -3);
                face.raycastTarget = true;
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = face;
                button.transition = Selectable.Transition.None;
                var input = rect.gameObject.AddComponent<ArcadeHold>();
                input.Pad = pad;
                input.Axis = axis;
                pad.AddKey(axis, face);

                var arrow = Rect("Dirección", rect, Vector2.zero, new Vector2(46f, 48f));
                arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg);
                for (int i = -1; i <= 1; i += 2)
                {
                    var stroke = Rect("Trazo", arrow, new Vector2(0, i * 9f), new Vector2(38f, 10f));
                    stroke.localRotation = Quaternion.Euler(0, 0, -i * 36f);
                    Surface(stroke, Cream).raycastTarget = false;
                }
            }

            if (horizontal)
            {
                AddKey("Caminar a la izquierda", Vector2.left, Vector2.left * 131, new Vector2(249, 133));
                AddKey("Caminar a la derecha", Vector2.right, Vector2.right * 131, new Vector2(249, 133));
            }
            else
            {
                AddKey(name + " arriba", Vector2.up, new Vector2(0, 60), new Vector2(165, 106));
                AddKey(name + " abajo", Vector2.down, new Vector2(0, -60), new Vector2(165, 106));
                AddKey(name + " izquierda", Vector2.left, new Vector2(-166, 0), new Vector2(146, 124));
                AddKey(name + " derecha", Vector2.right, new Vector2(166, 0), new Vector2(146, 124));
            }
            return pad;
        }

        private static Vector2 ArcadeMove(ArcadeDirectionPad pad, float delta, bool horizontalOnly = false)
        {
            Vector2 move = pad.Read(delta);
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) move.x -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) move.x += 1f;
            if (!horizontalOnly)
            {
                if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) move.y -= 1f;
                if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) move.y += 1f;
            }
            return Vector2.ClampMagnitude(move, 1f);
        }

        private sealed class ArcadeRoundResult
        {
            internal RectTransform Page;
            internal PortraitArtwork Crest;
            internal Text Outcome, Title, Stats, Reward;
            internal Texture2D Victory, Defeat;
            internal Button Replay, Next;

            internal void Show(bool won, string title, string stats, string reward, bool canAdvance = false)
            {
                Outcome.text = won ? "VICTORIA" : "DERROTA";
                Outcome.color = won ? GoldStar : Peach;
                Title.text = title;
                Stats.text = stats;
                Reward.text = reward;
                Crest.texture = won ? Victory : Defeat;
                bool next = canAdvance && Next != null;
                if (Next != null) Next.gameObject.SetActive(next);
                ((RectTransform)Replay.transform).anchoredPosition = new Vector2(0, next ? -405 : -277);
                Page.SetAsLastSibling();
                Page.gameObject.SetActive(true);
                EventSystem.current?.SetSelectedGameObject((next ? Next : Replay).gameObject);
            }

            internal void Hide() => Page.gameObject.SetActive(false);
        }

        private ArcadeRoundResult CreateArcadeRoundResult(RectTransform page, string game, string replayName,
            Action replay, Action close, Action advance = null)
        {
            var root = Rect("Resultado " + game, page, Vector2.zero, new Vector2(1080, 1920));
            AddPortraitShade(root, new Color32(21, 25, 42, 255));
            var paper = V2Tex("UI/HubBackdropV4");
            if (paper != null)
            {
                var texture = AddArt(Rect("Textura del resultado", root, Vector2.zero, _stage.sizeDelta), paper,
                    new Color32(176, 179, 193, 45));
                FillPortraitViewport(texture.rectTransform, texture);
            }
            var corner = Rect("Salida del resultado", root, new Vector2(445, 854), new Vector2(94, 94));
            PinPortraitEdge(corner, true);
            AddClose("Cerrar resultado " + game, corner, 0, 0, () => close());
            var crest = AddArt(Rect("Emblema del resultado", root, new Vector2(0, 345), Vector2.one * 270),
                null, Color.white);
            crest.preserveAspect = true;

            var result = new ArcadeRoundResult
            {
                Page = root, Crest = crest,
                Victory = V2Tex("UI/VictoryCrestV4"), Defeat = V2Tex("UI/DefeatCrestV4"),
                Outcome = Label("Veredicto " + game, root, "", new Vector2(0, 147), new Vector2(820, 58), 39, GoldStar, true),
                Title = Label("Cierre " + game, root, "", new Vector2(0, 51), new Vector2(914, 108), 64, Cream, true),
                Stats = Label("Balance " + game, root, "", new Vector2(0, -59), new Vector2(914, 66), 34, Mint),
                Reward = Label("Premio " + game, root, "", new Vector2(0, -147), new Vector2(914, 90), 38, GoldStar, true)
            };
            result.Replay = ArcadeKey(replayName, root, "Volver a jugar", new Vector2(0, -277), new Vector2(700, 110),
                advance == null ? Saffron : ArcadeGreen, () => replay(), out _);
            if (advance != null)
                result.Next = ArcadeKey("Avanzar desde " + game, root, "Siguiente nivel", new Vector2(0, -260),
                    new Vector2(700, 110), Saffron, () => advance(), out _);
            result.Hide();
            return result;
        }
    }
}
