using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    internal sealed class RoyaleStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        internal Vector2 Direction;
        internal RectTransform Handle;
        private int? _finger;
        internal bool Held => _finger.HasValue;
        public void OnPointerDown(PointerEventData ev)
        {
            if (Held) return;
            _finger=ev.pointerId;
            OnDrag(ev);
        }
        public void OnDrag(PointerEventData ev)
        {
            if (_finger!=ev.pointerId) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,ev.position,
                ev.pressEventCamera,out var at))
            {
                Direction=Vector2.ClampMagnitude(at/87f,1);
                Handle.anchoredPosition=Direction*70;
            }
        }
        public void OnPointerUp(PointerEventData ev) { if (_finger==ev.pointerId) ResetStick(); }
        internal void ResetStick()
        {
            _finger=null;
            Direction=Vector2.zero;
            if(Handle!=null) Handle.anchoredPosition=Vector2.zero;
        }
        private void OnDisable() => ResetStick();
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class RoyaleBoundary : MaskableGraphic
    {
        internal float Radius;
        internal bool Radar;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float width=Radar?1.7f:5;
            for(int k=0;k<=96;k++)
            {
                float a=k*Mathf.PI/48;
                var unit=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                int i=mesh.currentVertCount;
                mesh.AddVert(unit*Radius,new Color32(124,255,244,239),Vector2.zero);
                mesh.AddVert(unit*(Radius+width),new Color32(110,229,255,255),Vector2.zero);
                mesh.AddVert(unit*(Radius+width),new Color32(112,42,181,126),Vector2.zero);
                mesh.AddVert(unit*(Radar?340:7000),new Color32(48,20,121,225),Vector2.zero);
                if(i==0) continue;
                for(int j=i; j<=i+2;j+=2)
                {
                    mesh.AddTriangle(j-4,j,j-3);
                    mesh.AddTriangle(j-3,j,j+1);
                }
            }
        }
    }
}
