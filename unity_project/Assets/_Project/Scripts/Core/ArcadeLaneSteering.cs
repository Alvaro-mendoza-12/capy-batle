using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CapyMergeDefense.Core
{
    internal sealed class ArcadeLaneSteering : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IDragHandler
    {
        internal Action<int> Steer;
        internal int LaneCount;
        private int? _pointer;
        private int _lane = -1;

        public void OnPointerDown(PointerEventData e)
        {
            if (_pointer.HasValue || e.button != PointerEventData.InputButton.Left) return;
            _pointer = e.pointerId;
            Track(e);
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnDrag(PointerEventData e) { if (_pointer == e.pointerId) Track(e); }
        public void OnPointerUp(PointerEventData e) { if (_pointer == e.pointerId) Cancel(); }
        internal void Cancel() { _pointer = null; _lane = -1; }
        private void OnDisable() => Cancel();
        private void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
        private void OnApplicationPause(bool paused) { if (paused) Cancel(); }

        private void Track(PointerEventData e)
        {
            var area = (RectTransform)transform;
            if (LaneCount < 1 || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    area, e.position, e.pressEventCamera, out Vector2 local)) return;
            int lane = Mathf.Clamp(Mathf.FloorToInt(Mathf.InverseLerp(area.rect.xMin, area.rect.xMax, local.x) * LaneCount),
                0, LaneCount - 1);
            if (_lane == lane) return;
            _lane = lane;
            Steer?.Invoke(lane);
        }
    }
}
