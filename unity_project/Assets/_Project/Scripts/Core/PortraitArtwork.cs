using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    internal sealed class PortraitArtwork : RawImage
    {
        private bool _preserveAspect;

        public bool preserveAspect
        {
            get => _preserveAspect;
            set
            {
                if (_preserveAspect == value) return;
                _preserveAspect = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            if (!_preserveAspect || texture == null)
            {
                base.OnPopulateMesh(vertices);
                return;
            }

            Rect box = GetPixelAdjustedRect();
            Rect uv = uvRect;
            Vector2 source = new Vector2(texture.width * Mathf.Abs(uv.width), texture.height * Mathf.Abs(uv.height));
            if (source.x <= 0 || source.y <= 0 || box.width <= 0 || box.height <= 0)
            {
                vertices.Clear();
                return;
            }

            Vector2 fitted = source * Mathf.Min(box.width / source.x, box.height / source.y);
            Vector2 min = box.center - fitted * .5f;
            Vector2 max = min + fitted;
            vertices.Clear();
            vertices.AddVert(new Vector3(min.x, min.y), color, new Vector2(uv.xMin, uv.yMin));
            vertices.AddVert(new Vector3(min.x, max.y), color, new Vector2(uv.xMin, uv.yMax));
            vertices.AddVert(new Vector3(max.x, max.y), color, new Vector2(uv.xMax, uv.yMax));
            vertices.AddVert(new Vector3(max.x, min.y), color, new Vector2(uv.xMax, uv.yMin));
            vertices.AddTriangle(0, 1, 2);
            vertices.AddTriangle(2, 3, 0);
        }
    }
}

