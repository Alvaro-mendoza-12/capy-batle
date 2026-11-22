using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CapyMergeDefense.Core
{
    internal sealed class ArcadeHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        internal Action<bool> Changed;
        private int? _pointer;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointer.HasValue) return;
            _pointer = eventData.pointerId;
            Changed?.Invoke(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pointer == eventData.pointerId) Release();
        }

        public void OnPointerExit(PointerEventData eventData) => OnPointerUp(eventData);
        private void OnDisable() => Release();

        private void Release()
        {
            if (!_pointer.HasValue) return;
            _pointer = null;
            Changed?.Invoke(false);
        }
    }
}
