using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>Blends the neighbouring terrain into the old shortcut painted between the two route endpoints.</summary>
    internal sealed class ArenaTerrainFill : RawImage
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = GetPixelAdjustedRect();
            const int edgeVertices = 4;
            const float border = .09f;
            for (int row = 0; row < edgeVertices; row++)
            {
                float y = Band(row, border);
                for (int column = 0; column < edgeVertices; column++)
                {
                    float x = Band(column, border);
                    Color tint = color;
                    if (row is 0 or 3 || column is 0 or 3) tint.a = 0;
                    mesh.AddVert(new Vector3(Mathf.Lerp(bounds.xMin, bounds.xMax, x), Mathf.Lerp(bounds.yMin, bounds.yMax, y)),
                        tint, new Vector2(Mathf.Lerp(uvRect.xMin, uvRect.xMax, x), Mathf.Lerp(uvRect.yMin, uvRect.yMax, y)));
                    if (row == 0 || column == 0) continue;
                    int topRight = row * edgeVertices + column;
                    mesh.AddTriangle(topRight - edgeVertices - 1, topRight - 1, topRight);
                    mesh.AddTriangle(topRight - edgeVertices - 1, topRight, topRight - edgeVertices);
                }
            }
        }

        private static float Band(int index, float border) => index switch
        {
            0 => 0f,
            1 => border,
            2 => 1f - border,
            _ => 1f
        };
    }
}
