using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    internal sealed class ArcadeRecipeStroke : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private Button[] _tiles;
        private Func<int, bool> _visit;
        private int? _finger;
        private int _lastTile;
        private Vector2 _previous;

        internal void Initialize(Button[] tiles, Func<int, bool> visit)
        {
            _tiles = tiles;
            _visit = visit;
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (_finger.HasValue || !Local(data.pressPosition, data, out _previous)) return;
            _finger = data.pointerId;
            _lastTile = -1;
            data.eligibleForClick = false;
            Visit(_previous);
        }

        public void OnDrag(PointerEventData data)
        {
            if (_finger != data.pointerId || !Local(data.position, data, out var current)) return;
            // A short swipe can cross the whole row between two input samples on a slow phone.
            float spacing = ((RectTransform)_tiles[0].transform).rect.width * .35f;
            int samples = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(_previous, current) / spacing), 1, 48);
            for (int i = 1; i <= samples && _finger.HasValue; i++)
                Visit(Vector2.Lerp(_previous, current, (float)i / samples));
            _previous = current;
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (_finger == data.pointerId) Cancel();
        }

        internal void Cancel() => _finger = null;
        private void OnDisable() => Cancel();

        private bool Local(Vector2 screen, PointerEventData data, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen, data.pressEventCamera, out local);

        private void Visit(Vector2 point)
        {
            for (int i = 0; i < _tiles.Length; i++)
            {
                var tile = (RectTransform)_tiles[i].transform;
                if (!tile.rect.Contains(point - tile.anchoredPosition)) continue;
                if (i == _lastTile) return;
                _lastTile = i;
                if (!_visit(i)) Cancel();
                return;
            }
            _lastTile = -1;
        }
    }
}
