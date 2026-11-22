using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CapyMergeDefense.Grid
{
    public class DragDropUnitController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public int slotIndex;
        public MergeGridManager gridManager;
        public RectTransform dragLayer;
        public RawImage unitArt;
        public Func<bool> CanDrag { get; set; }
        public Action<int> OnTap { get; set; }
        public Func<int, int, bool> TryPlace { get; set; }

        internal Func<DragDropUnitController, bool> BeginGuide { get; set; }
        internal Action RefreshGuide { get; set; }
        internal Action<DragDropUnitController> EndGuide { get; set; }
        internal int HoveredSlot { get; private set; } = -1;

        private GridUnitInstance _draggedUnit;
        private RawImage _ghost;
        private float _bounce;
        private int _pointer;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_ghost != null || gridManager == null || dragLayer == null || unitArt == null ||
                CanDrag?.Invoke() == false) return;
            GridUnitInstance source = gridManager.GetUnitAt(slotIndex);
            if (source == null || BeginGuide?.Invoke(this) == false) return;

            _draggedUnit = source;
            _pointer = eventData.pointerId;
            var image = new GameObject("Unidad arrastrada", typeof(RectTransform), typeof(RawImage));
            image.transform.SetParent(dragLayer, false);
            _ghost = image.GetComponent<RawImage>();
            _ghost.rectTransform.sizeDelta = unitArt.rectTransform.sizeDelta;
            _ghost.texture = unitArt.texture;
            _ghost.uvRect = unitArt.uvRect;
            _ghost.color = unitArt.color;
            _ghost.raycastTarget = false;
            dragLayer.SetAsLastSibling();
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_ghost == null || eventData.pointerId != _pointer) return;
            int hovered = SlotUnderPointer(eventData)?.slotIndex ?? -1;
            if (HoveredSlot != hovered)
            {
                HoveredSlot = hovered;
                RefreshGuide?.Invoke();
            }
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, eventData.position,
                    eventData.pressEventCamera, out Vector2 local))
                _ghost.rectTransform.anchoredPosition = local;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_ghost == null || eventData.pointerId != _pointer) return;
            bool validSource = CanContinueDrag();
            CancelDrag();
            var target = SlotUnderPointer(eventData);
            if (!validSource || target == null ||
                !(TryPlace?.Invoke(slotIndex, target.slotIndex) ?? gridManager.TryMoveOrMerge(slotIndex, target.slotIndex)))
                _bounce = 0.20f;
        }

        private DragDropUnitController SlotUnderPointer(PointerEventData eventData)
        {
            var hit = eventData.pointerCurrentRaycast.gameObject;
            var slot = hit != null ? hit.GetComponentInParent<DragDropUnitController>() : null;
            return slot != null && slot.gridManager == gridManager ? slot : null;
        }

        private bool CanContinueDrag() =>
            gridManager != null && _draggedUnit != null &&
            gridManager.GetUnitAt(slotIndex) == _draggedUnit && CanDrag?.Invoke() != false;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && CanDrag?.Invoke() != false)
                OnTap?.Invoke(slotIndex);
        }

        private void Update()
        {
            if (_ghost != null && !CanContinueDrag()) CancelDrag();
            if (_bounce <= 0 || unitArt == null) return;
            _bounce = Mathf.Max(0, _bounce - Time.deltaTime);
            unitArt.rectTransform.localScale = Vector3.one * (1 + 0.12f * Mathf.Sin(_bounce / 0.20f * Mathf.PI));
        }

        private void OnDisable() => CancelDrag();

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) CancelDrag();
        }

        internal void CancelDrag()
        {
            if (_ghost == null) return;
            _ghost.gameObject.SetActive(false);
            Destroy(_ghost.gameObject);
            _ghost = null;
            _draggedUnit = null;
            HoveredSlot = -1;
            EndGuide?.Invoke(this);
        }
    }
}
