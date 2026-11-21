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

        private RawImage _ghost;
        private float _bounce;
        private int _pointer;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_ghost != null || gridManager == null || dragLayer == null ||
                unitArt == null || gridManager.GetUnitAt(slotIndex) == null || CanDrag?.Invoke() == false)
                return;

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
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, eventData.position,
                    eventData.pressEventCamera, out Vector2 local))
                _ghost.rectTransform.anchoredPosition = local;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_ghost == null || eventData.pointerId != _pointer) return;
            ClearGhost();
            var hit = eventData.pointerCurrentRaycast.gameObject;
            var target = hit != null ? hit.GetComponentInParent<DragDropUnitController>() : null;
            if (target == null || CanDrag?.Invoke() == false ||
                !(TryPlace?.Invoke(slotIndex, target.slotIndex) ?? gridManager.TryMoveOrMerge(slotIndex, target.slotIndex)))
                _bounce = 0.20f;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && CanDrag?.Invoke() != false)
                OnTap?.Invoke(slotIndex);
        }

        private void Update()
        {
            if (_bounce <= 0 || unitArt == null) return;
            _bounce = Mathf.Max(0, _bounce - Time.deltaTime);
            unitArt.rectTransform.localScale = Vector3.one * (1 + 0.12f * Mathf.Sin(_bounce / 0.20f * Mathf.PI));
        }

        private void OnDisable() => ClearGhost();

        private void ClearGhost()
        {
            if (_ghost == null) return;
            Destroy(_ghost.gameObject);
            _ghost = null;
        }
    }
}
