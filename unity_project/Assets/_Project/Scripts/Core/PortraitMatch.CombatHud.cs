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
            float cut = Mathf.Min(22,rect.height*.20f);
            float l = rect.xMin, r = rect.xMax, b = rect.yMin, t = rect.yMax;
            AddQuad(mesh,l+cut,b,r-cut,t,color);
            AddQuad(mesh,l,b,l+cut,t-cut,color);
            AddQuad(mesh,r-cut,b+cut,r,t,color);
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector2(l,t-cut),color,Vector2.zero);
            mesh.AddVert(new Vector2(l+cut,t),color,Vector2.zero);
            mesh.AddVert(new Vector2(l+cut,t-cut),color,Vector2.zero);
            mesh.AddVert(new Vector2(r-cut,b),color,Vector2.zero);
            mesh.AddVert(new Vector2(r-cut,b+cut),color,Vector2.zero);
            mesh.AddVert(new Vector2(r,b+cut),color,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2);
            mesh.AddTriangle(start+3,start+4,start+5);
        }

        private static void AddQuad(VertexHelper mesh, float left, float bottom, float right, float top, Color shade)
        {
            int vertex = mesh.currentVertCount;
            mesh.AddVert(new Vector2(left, bottom), shade, Vector2.zero);
            mesh.AddVert(new Vector2(left, top), shade, Vector2.zero);
            mesh.AddVert(new Vector2(right, top), shade, Vector2.zero);
            mesh.AddVert(new Vector2(right, bottom), shade, Vector2.zero);
            mesh.AddTriangle(vertex, vertex + 1, vertex + 2);
            mesh.AddTriangle(vertex + 2, vertex + 3, vertex);
        }
    }

    public sealed partial class PortraitMatch
    {
        private Text _summonCostCaption, _summonAvailabilityCaption;
        private static readonly Color SummonReadyFill = new Color32(246, 186, 58, 255);
        private static readonly Color SummonReadyInk = new Color32(44, 26, 56, 255);
        private static readonly Color SummonBlockedFill = new Color32(28, 65, 86, 255);
        private static readonly Color SummonBlockedHint = new Color32(255, 212, 118, 255);

        private Button MakeClassicSummonButton(Transform parent)
        {
            var button = MakeCombatButton("Invocar", parent, new Vector2(0, -766), new Vector2(350, 146),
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
            plate.color = new Color32(8, 32, 53, 239);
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
                : action == Clay ? new Color32(198, 68, 39, 255)
                : new Color32(16, 116, 133, 255);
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

