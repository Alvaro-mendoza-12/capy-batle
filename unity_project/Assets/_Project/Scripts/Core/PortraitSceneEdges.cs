using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>Continues the scene art past the 1080 × 1920 interaction canvas.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PortraitSceneEdges : MaskableGraphic
    {
        private Texture _scene;
        private Rect _artBounds;
        private Rect _uv;

        public override Texture mainTexture => _scene == null ? Texture2D.whiteTexture : _scene;

        internal void SetScene(Texture scene, Color tint, Rect artBounds, Rect uv)
        {
            if (_scene != scene)
            {
                _scene = scene;
                SetMaterialDirty();
            }

            color = tint;
            if (_artBounds == artBounds && _uv == uv) return;
            _artBounds = artBounds;
            _uv = uv;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;
            if (_artBounds.width <= 0 || _artBounds.height <= 0) return;

            for (int row = 0; row < 3; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    if (row == 1 && column == 1) continue;
                    GetBand(column, area.xMin, _artBounds.xMin, _artBounds.xMax, area.xMax,
                        _uv.xMin, _uv.xMax, out float left, out float right, out float u1, out float u2);
                    GetBand(row, area.yMin, _artBounds.yMin, _artBounds.yMax, area.yMax,
                        _uv.yMin, _uv.yMax, out float bottom, out float top, out float v1, out float v2);
                    if (right <= left || top <= bottom) continue;

                    int start = mesh.currentVertCount;
                    mesh.AddVert(new Vector3(left, bottom), color, new Vector2(u1, v1));
                    mesh.AddVert(new Vector3(left, top), color, new Vector2(u1, v2));
                    mesh.AddVert(new Vector3(right, top), color, new Vector2(u2, v2));
                    mesh.AddVert(new Vector3(right, bottom), color, new Vector2(u2, v1));
                    mesh.AddTriangle(start, start + 1, start + 2);
                    mesh.AddTriangle(start, start + 2, start + 3);
                }
            }
        }

        private static void GetBand(int band, float edgeLow, float artLow, float artHigh, float edgeHigh,
            float uvLow, float uvHigh, out float low, out float high, out float startUv, out float endUv)
        {
            float sampleScale = (uvHigh - uvLow) / (artHigh - artLow);
            float maxSample = (uvHigh - uvLow) * .24f;
            switch (band)
            {
                case 0:
                    low = edgeLow;
                    high = artLow;
                    startUv = uvLow + Mathf.Min((artLow - edgeLow) * sampleScale, maxSample);
                    endUv = uvLow;
                    break;
                case 2:
                    low = artHigh;
                    high = edgeHigh;
                    startUv = uvHigh;
                    endUv = uvHigh - Mathf.Min((edgeHigh - artHigh) * sampleScale, maxSample);
                    break;
                default:
                    low = artLow;
                    high = artHigh;
                    startUv = uvLow;
                    endUv = uvHigh;
                    break;
            }
        }
    }
}
