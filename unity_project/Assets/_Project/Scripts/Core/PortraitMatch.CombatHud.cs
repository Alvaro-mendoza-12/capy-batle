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
            const float corner = 12f;
            for (int layer = 0; layer < 3; layer++)
            {
                float inset = 5 * layer;
                Rect box = Rect.MinMaxRect(rect.xMin + inset, rect.yMin + inset, rect.xMax - inset, rect.yMax - inset);
                if (box.width <= 2 * corner || box.height <= 2 * corner) return;
                Color shade = layer switch
                {
                    0 => new Color(.08f, .10f, .13f, color.a),
                    1 => Color.Lerp(color, new Color(1, .91f, .73f, color.a), .35f),
                    _ => color
                };
                AddQuad(mesh, box.xMin, box.yMin + corner, box.xMax, box.yMax - corner, shade);
                AddQuad(mesh, box.xMin + corner, box.yMax - corner, box.xMax - corner, box.yMax, shade);
                AddQuad(mesh, box.xMin + corner, box.yMin, box.xMax - corner, box.yMin + corner, shade);
            }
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
        private void AddCombatPanel(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var plate = Rect(name, parent, position, size).gameObject.AddComponent<CombatPlateGraphic>();
            plate.color = new Color32(24, 38, 47, 255);
            plate.raycastTarget = false;
        }

        private Button MakeCombatButton(string name, Transform parent, Vector2 position, Vector2 size,
            Color action, UnityAction click, out Text label)
        {
            var node = Rect(name, parent, position, size);
            var plate = node.gameObject.AddComponent<CombatPlateGraphic>();
            plate.color = action == Moss ? new Color32(42, 116, 92, 255)
                : action == Clay ? new Color32(145, 79, 56, 255)
                : new Color32(46, 68, 103, 255);
            var button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            var states = button.colors;
            states.disabledColor = new Color(.56f, .60f, .65f, .79f);
            states.pressedColor = new Color(.74f, .80f, .88f, 1f);
            button.colors = states;
            button.onClick.AddListener(() => { PlayCue(0); click(); });
            label = Label("Texto", node, "", Vector2.zero, size - new Vector2(28, 22), 39, Cream, true);
            label.font = _hubHeadingFont ?? label.font;
            return button;
        }
    }
}

