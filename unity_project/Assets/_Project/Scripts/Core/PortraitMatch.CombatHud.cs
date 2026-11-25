using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CombatPlateGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 4f || rect.height <= 4f) return;

            // 7-layer 2.5D sculpted imperial plate:
            // L1 Outer obsidian ink contour, L2 Burnished bronze-gold metallic rim,
            // L3 Lower 3D bevel lip shadow, L4 Vertical 2-stop gradient body,
            // L5 Inner hairline bevel groove, L6 Top specular chamfer highlight,
            // L7 Corner champagne diamond rivets (on plates >= 90x46).
            AddBeveledBox(mesh, rect, 12f, new Color(.06f, .04f, .12f, color.a));

            Rect rim = InsetRect(rect, 3f);
            if (rim.width > 4f && rim.height > 4f)
            {
                Color rimTop = Color.Lerp(color, new Color(0.98f, 0.84f, 0.42f, color.a), .62f);
                Color rimBot = Color.Lerp(color, new Color(0.64f, 0.44f, 0.16f, color.a), .56f);
                AddGradBeveledBox(mesh, rim, 10f, rimBot, rimTop);
            }

            Rect lip = Rect.MinMaxRect(rect.xMin + 5f, rect.yMin + 4f, rect.xMax - 5f, Mathf.Min(rect.yMax - 5f, rect.yMin + 13f));
            if (lip.width > 8f && lip.height > 2f)
            {
                Color lipDark = new Color(color.r * 0.42f, color.g * 0.36f, color.b * 0.46f, color.a * 0.94f);
                AddQuad(mesh, lip.xMin + 4f, lip.yMin, lip.xMax - 4f, lip.yMax, lipDark);
            }

            Rect body = Rect.MinMaxRect(rect.xMin + 6f, rect.yMin + 8f, rect.xMax - 6f, rect.yMax - 6f);
            if (body.width <= 4f || body.height <= 4f)
                body = InsetRect(rect, 5f);
            if (body.width > 3f && body.height > 3f)
            {
                Color bodyTop = Color.Lerp(color, new Color(1f, 0.97f, 0.90f, color.a), 0.10f);
                Color bodyBot = new Color(color.r * 0.84f, color.g * 0.80f, color.b * 0.86f, color.a);
                AddGradBeveledBox(mesh, body, 8f, bodyBot, bodyTop);

                if (body.width > 48f && body.height > 32f)
                {
                    Color groove = new Color(0.05f, 0.03f, 0.10f, 0.24f * color.a);
                    AddQuad(mesh, body.xMin + 10f, body.yMin + 1f, body.xMax - 10f, body.yMin + 3f, groove);
                    AddQuad(mesh, body.xMin + 10f, body.yMax - 4f, body.xMax - 10f, body.yMax - 2f, new Color(1f, 0.98f, 0.92f, 0.16f * color.a));
                }

                if (body.height > 26f && body.width > 32f)
                {
                    float cornerInset = Mathf.Min(12f, body.width * 0.22f);
                    Color sheen = new Color(1f, 0.97f, 0.88f, 0.22f * color.a);
                    AddGradQuad(mesh, body.xMin + cornerInset, Mathf.Max(body.yMin + 2f, body.yMax - 7f), body.xMax - cornerInset, body.yMax - 1.5f,
                        new Color(sheen.r, sheen.g, sheen.b, sheen.a * 0.2f), sheen);
                }

                if (rect.width >= 90f && rect.height >= 46f)
                {
                    Color rivetOuter = new Color(0.18f, 0.11f, 0.06f, 0.65f * color.a);
                    Color rivetCore = new Color(0.99f, 0.87f, 0.48f, 0.88f * color.a);
                    float rx0 = body.xMin + 9f;
                    float rx1 = body.xMax - 9f;
                    float ry0 = body.yMin + 8f;
                    float ry1 = body.yMax - 8f;
                    AddRivet(mesh, rx0, ry0, 3.6f, rivetOuter, rivetCore);
                    AddRivet(mesh, rx1, ry0, 3.6f, rivetOuter, rivetCore);
                    AddRivet(mesh, rx0, ry1, 3.6f, rivetOuter, rivetCore);
                    AddRivet(mesh, rx1, ry1, 3.6f, rivetOuter, rivetCore);
                }
            }
        }

        private static Rect InsetRect(Rect rect, float inset)
            => Rect.MinMaxRect(rect.xMin + inset, rect.yMin + inset, rect.xMax - inset, rect.yMax - inset);

        private static void AddBeveledBox(VertexHelper mesh, Rect box, float corner, Color shade)
            => AddGradBeveledBox(mesh, box, corner, shade, shade);

        private static void AddGradBeveledBox(VertexHelper mesh, Rect box, float corner, Color bottomCol, Color topCol)
        {
            float c = Mathf.Min(corner, box.width * 0.28f, box.height * 0.28f);
            if (c < 1.5f)
            {
                AddGradQuad(mesh, box.xMin, box.yMin, box.xMax, box.yMax, bottomCol, topCol);
                return;
            }
            float tMidLow = c / box.height;
            float tMidHigh = 1f - c / box.height;
            Color midLow = Color.Lerp(bottomCol, topCol, tMidLow);
            Color midHigh = Color.Lerp(bottomCol, topCol, tMidHigh);
            AddGradQuad(mesh, box.xMin, box.yMin + c, box.xMax, box.yMax - c, midLow, midHigh);
            AddGradQuad(mesh, box.xMin + c, box.yMax - c, box.xMax - c, box.yMax, midHigh, topCol);
            AddGradQuad(mesh, box.xMin + c, box.yMin, box.xMax - c, box.yMin + c, bottomCol, midLow);
        }

        private static void AddRivet(VertexHelper mesh, float cx, float cy, float radius, Color outer, Color core)
        {
            AddDiamond(mesh, cx, cy, radius, outer);
            AddDiamond(mesh, cx, cy, radius * 0.62f, core);
        }

        private static void AddDiamond(VertexHelper mesh, float cx, float cy, float r, Color shade)
        {
            int v = mesh.currentVertCount;
            mesh.AddVert(new Vector2(cx, cy + r), shade, Vector2.zero);
            mesh.AddVert(new Vector2(cx + r, cy), shade, Vector2.zero);
            mesh.AddVert(new Vector2(cx, cy - r), shade, Vector2.zero);
            mesh.AddVert(new Vector2(cx - r, cy), shade, Vector2.zero);
            mesh.AddTriangle(v, v + 1, v + 2);
            mesh.AddTriangle(v + 2, v + 3, v);
        }

        private static void AddGradQuad(VertexHelper mesh, float left, float bottom, float right, float top, Color bottomCol, Color topCol)
        {
            int vertex = mesh.currentVertCount;
            mesh.AddVert(new Vector2(left, bottom), bottomCol, Vector2.zero);
            mesh.AddVert(new Vector2(left, top), topCol, Vector2.zero);
            mesh.AddVert(new Vector2(right, top), topCol, Vector2.zero);
            mesh.AddVert(new Vector2(right, bottom), bottomCol, Vector2.zero);
            mesh.AddTriangle(vertex, vertex + 1, vertex + 2);
            mesh.AddTriangle(vertex + 2, vertex + 3, vertex);
        }

        private static void AddQuad(VertexHelper mesh, float left, float bottom, float right, float top, Color shade)
            => AddGradQuad(mesh, left, bottom, right, top, shade, shade);
    }

    public sealed partial class PortraitMatch
    {
        private Text _summonCostCaption, _summonAvailabilityCaption;
        private static readonly Color SummonReadyFill = new Color32(246, 186, 58, 255);
        private static readonly Color SummonReadyInk = new Color32(44, 26, 56, 255);
        private static readonly Color SummonBlockedFill = new Color32(34, 34, 76, 255);
        private static readonly Color SummonBlockedHint = new Color32(255, 212, 118, 255);

        private Button MakeClassicSummonButton(Transform parent)
        {
            var button = MakeCombatButton("Invocar", parent, new Vector2(-304, -762), new Vector2(316, 126),
                Moss, Summon, out _summonLabel);
            // Keep the original touch area and listener while preventing vertical truncation of any line.
            _summonLabel.text = "Invocar";
            _summonLabel.rectTransform.anchoredPosition = new Vector2(0, 33);
            _summonLabel.rectTransform.sizeDelta = new Vector2(288, 48);
            _summonLabel.fontSize = 35;
            _summonLabel.resizeTextMinSize = 20;
            _summonLabel.resizeTextMaxSize = 35;
            _summonLabel.verticalOverflow = VerticalWrapMode.Overflow;
            var states = button.colors;
            states.disabledColor = Color.white; // The blocked face is drawn explicitly, not dimmed twice.
            states.pressedColor = new Color32(224, 214, 198, 255);
            button.colors = states;
            _summonCostCaption = Label("Costo de invocación", button.transform, "", new Vector2(0, -4),
                new Vector2(288, 36), 24, Cream, true);
            _summonCostCaption.resizeTextMinSize = 16;
            _summonCostCaption.resizeTextMaxSize = 24;
            _summonCostCaption.verticalOverflow = VerticalWrapMode.Overflow;
            _summonAvailabilityCaption = Label("Disponibilidad de invocación", button.transform, "", new Vector2(0, -37),
                new Vector2(288, 32), 21, Cream);
            _summonAvailabilityCaption.resizeTextMinSize = 14;
            _summonAvailabilityCaption.resizeTextMaxSize = 21;
            _summonAvailabilityCaption.verticalOverflow = VerticalWrapMode.Overflow;
            return button;
        }

        private void RefreshClassicSummonButton(int cost)
        {
            bool readyToAct = _playing && !_matchPaused;
            bool canAfford = _economy.currentMana >= cost;
            bool hasSpace = readyToAct && _grid.FindFirstEmptySlot() >= 0;
            bool available = readyToAct && canAfford && hasSpace;
            _summon.interactable = available;
            _summon.targetGraphic.color = available ? SummonReadyFill : SummonBlockedFill;
            _summonLabel.color = available ? SummonReadyInk : Cream;
            _summonCostCaption.color = available ? SummonReadyInk : NovvinAqua;
            _summonAvailabilityCaption.color = available ? SummonReadyInk : SummonBlockedHint;
            var lblOutline = _summonLabel.GetComponent<Outline>();
            if (lblOutline != null) lblOutline.enabled = !available;
            _summonCostCaption.text = $"Costo: {cost} maná";
            _summonAvailabilityCaption.text = !_playing ? "Fuera de combate"
                : _matchPaused ? "Combate en pausa"
                : !hasSpace ? "Libera una casilla"
                : !canAfford ? $"Maná insuficiente (+{Mathf.CeilToInt(cost - _economy.currentMana)})"
                : "Disponible";
        }

        private void AddCombatPanel(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var node = Rect(name, parent, position, size);
            var plate = node.gameObject.AddComponent<CombatPlateGraphic>();
            plate.color = new Color32(25, 23, 56, 248);
            plate.raycastTarget = false;
            var sh = node.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.04f, 0.02f, 0.10f, 0.62f);
            sh.effectDistance = new Vector2(0, -8);
        }

        private Button MakeCombatButton(string name, Transform parent, Vector2 position, Vector2 size,
            Color action, UnityAction click, out Text label)
        {
            var node = Rect(name, parent, position, size);
            var plate = node.gameObject.AddComponent<CombatPlateGraphic>();
            plate.color = action == Moss ? new Color32(36, 134, 98, 255)
                : action == Clay ? new Color32(204, 86, 62, 255)
                : action == Saffron ? new Color32(236, 174, 48, 255)
                : new Color32(34, 94, 142, 255);
            var sh = node.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.05f, 0.03f, 0.12f, 0.56f);
            sh.effectDistance = new Vector2(0, -5);
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            var states = button.colors;
            states.disabledColor = new Color(.56f, .58f, .68f, .80f);
            states.pressedColor = new Color(.78f, .82f, .92f, 1f);
            button.colors = states;
            node.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(button);
            button.onClick.AddListener(() => { PlayCue(0); click(); });
            label = Label("Texto", node, "", Vector2.zero, size - new Vector2(28, 20), 38, Cream, true);
            label.font = _hubHeadingFont ?? label.font;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(label, PlumInk, 2);
            return button;
        }
    }
}

