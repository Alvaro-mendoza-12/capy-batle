using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CanalTileArt : MaskableGraphic
    {
        private int _mask, _entry, _cel = -1;
        private float _turnAngle;
        internal bool Playing { get; set; }

        internal void SetWaterway(int mask, int entry, bool turned)
        {
            if (turned && !PortraitMatch.IsReducedMotionPreferred)
                _turnAngle = Mathf.Min(180f, _turnAngle + 90f);
            if (_mask == mask && _entry == entry && !turned) return;
            _mask = mask;
            _entry = entry;
            transform.localRotation = Quaternion.Euler(0f, 0f, _turnAngle);
            SetVerticesDirty();
        }

        private void Update()
        {
            if (!Playing) return;
            bool reduced = PortraitMatch.IsReducedMotionPreferred;
            if (_turnAngle > 0f)
            {
                _turnAngle = reduced ? 0f : Mathf.MoveTowards(_turnAngle, 0f, Time.unscaledDeltaTime * 720f);
                transform.localRotation = Quaternion.Euler(0f, 0f, _turnAngle);
            }
            if (_entry == 0) return;
            int next = reduced ? 0 : Mathf.FloorToInt(Time.unscaledTime * 14f) % 14;
            if (next == _cel) return;
            _cel = next;
            SetVerticesDirty();
        }

        private static Vector2 End(int side, float radius) => side switch
        {
            OrchardCanalPuzzle.North => Vector2.up * radius,
            OrchardCanalPuzzle.East => Vector2.right * radius,
            OrchardCanalPuzzle.South => Vector2.down * radius,
            _ => Vector2.left * radius
        };

        private static Vector2 Point(Vector2 a, Vector2 b, float t) =>
            a * ((1f - t) * (1f - t)) + b * (t * t);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_mask == 0) return;
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f;
            int from = _entry == 0 ? _mask & -_mask : _entry;
            Vector2 a = End(from, radius), b = End(from ^ _mask, radius);
            Ribbon(vh, a, b, radius * .33f, new Color32(31, 40, 34, 255));
            Ribbon(vh, a, b, radius * .27f, new Color32(206, 167, 101, 255));
            Ribbon(vh, a, b, radius * .18f, _entry == 0 ? new Color32(84, 68, 50, 255) : new Color32(64, 185, 181, 255));
            if (_entry == 0) return;
            Vector2 center = Point(a, b, (_cel + 1f) / 15f);
            float r = radius * .075f;
            int n = vh.currentVertCount;
            Color32 foam = new Color32(219, 255, 228, 255);
            vh.AddVert(center + Vector2.up * r, foam, Vector2.zero);
            vh.AddVert(center + Vector2.right * r, foam, Vector2.zero);
            vh.AddVert(center + Vector2.down * r, foam, Vector2.zero);
            vh.AddVert(center + Vector2.left * r, foam, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }

        private static void Ribbon(VertexHelper vh, Vector2 a, Vector2 b, float width, Color32 tint)
        {
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f;
                Vector2 mid = Point(a, b, t);
                Vector2 tangent = (t * b - (1f - t) * a).normalized;
                Vector2 normal = new Vector2(-tangent.y, tangent.x) * width;
                int n = vh.currentVertCount;
                vh.AddVert(mid - normal, tint, Vector2.zero);
                vh.AddVert(mid + normal, tint, Vector2.zero);
                if (i == 0) continue;
                vh.AddTriangle(n - 2, n - 1, n);
                vh.AddTriangle(n - 1, n + 1, n);
            }
        }
    }
}
