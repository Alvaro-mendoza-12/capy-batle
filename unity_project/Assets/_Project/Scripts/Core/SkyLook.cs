using UnityEngine;
using UnityEngine.EventSystems;

namespace CapyMergeDefense.Core
{
    // Only drags that start on world pixels rotate the camera. The two sticks own their touches.
    internal sealed class SkyLook : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        private int? _finger;
        private Vector2 _turn;
        private bool _pressed;
        internal bool Firing { get { bool fire=_pressed || _finger == -1; _pressed=false; return fire; } }
        public void OnPointerDown(PointerEventData ev)
        {
            if(_finger.HasValue) return;
            _finger=ev.pointerId;
            _pressed=_finger==-1;
        }
        public void OnDrag(PointerEventData ev)
        {
            if(_finger==ev.pointerId) _turn+=ev.delta*(178f/Mathf.Max(1,Screen.width));
        }
        public void OnPointerUp(PointerEventData ev) { if(_finger==ev.pointerId) _finger=null; }
        internal Vector2 Consume()
        {
            var delta=_turn;
            _turn=Vector2.zero;
            return delta;
        }
        internal void ResetInput() { _finger=null; _pressed=false; _turn=Vector2.zero; }
        private void OnDisable() => ResetInput();
    }
}
