using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    internal sealed class ArcadeDirectionPad
    {
        private readonly RectTransform _area;
        private readonly bool _horizontal;
        private readonly List<(Vector2 Axis, Graphic Face)> _keys = new(4);
        private Vector2 _direction;
        private int? _owner;
        private bool _sampled;
        private float _tapRemaining;

        internal ArcadeDirectionPad(RectTransform area, bool horizontal)
        {
            _area = area;
            _horizontal = horizontal;
        }

        internal void AddKey(Vector2 axis, Graphic face) => _keys.Add((axis, face));

        internal bool Press(PointerEventData e, Vector2 axis)
        {
            if (_owner.HasValue) return false;
            _owner = e.pointerId;
            _tapRemaining = 0f;
            _sampled = false;
            if (axis == Vector2.zero) Drag(e);
            else SetDirection(axis);
            return true;
        }

        internal void Drag(PointerEventData e)
        {
            if (_owner != e.pointerId || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _area, e.position, e.pressEventCamera, out Vector2 local)) return;
            Vector2 half = _area.rect.size * 0.5f;
            var axis = new Vector2(local.x / half.x, _horizontal ? 0f : local.y / half.y);
            if (axis.sqrMagnitude < .055f) axis = Vector2.zero;
            else axis.Normalize();
            SetDirection(axis);
        }

        internal void Release(int owner)
        {
            if (_owner != owner) return;
            _owner = null;
            // Some phones deliver both events between two gameplay updates.
            if (!_sampled && _direction != Vector2.zero) _tapRemaining = .065f;
            else SetDirection(Vector2.zero);
        }

        internal Vector2 Read(float delta)
        {
            if (_owner.HasValue)
            {
                _sampled = true;
                return _direction;
            }
            if (_tapRemaining <= 0f || delta <= 0f) return Vector2.zero;
            Vector2 step = _direction * Mathf.Min(1f, _tapRemaining / delta);
            _tapRemaining = Mathf.Max(0f, _tapRemaining - delta);
            if (_tapRemaining == 0f) SetDirection(Vector2.zero);
            return step;
        }

        internal void Cancel()
        {
            _owner = null;
            _tapRemaining = 0f;
            SetDirection(Vector2.zero);
        }

        private void SetDirection(Vector2 direction)
        {
            if (_direction == direction) return;
            _direction = direction;
            foreach (var (axis, face) in _keys)
                face.color = Vector2.Dot(direction, axis) > .44f
                    ? new Color32(71, 184, 151, 255) : new Color32(44, 105, 91, 255);
        }
    }

    internal sealed class ArcadeHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IDragHandler
    {
        internal Action<bool> Changed;
        internal ArcadeDirectionPad Pad;
        internal Vector2 Axis;
        private int? _pointer;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || _pointer.HasValue) return;
            if (Pad != null && !Pad.Press(eventData, Axis)) return;
            _pointer = eventData.pointerId;
            Changed?.Invoke(true);
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;
        public void OnDrag(PointerEventData eventData) => Pad?.Drag(eventData);

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pointer != eventData.pointerId) return;
            Pad?.Release(eventData.pointerId);
            _pointer = null;
            Changed?.Invoke(false);
        }

        private void OnDisable() => Cancel();
        private void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
        private void OnApplicationPause(bool paused) { if (paused) Cancel(); }

        private void Cancel()
        {
            if (!_pointer.HasValue) return;
            Pad?.Cancel();
            _pointer = null;
            Changed?.Invoke(false);
        }
    }
}
