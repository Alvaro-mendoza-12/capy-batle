using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private static RiverGraphic CreateRiver(RectTransform parent, float side)
        {
            var view = Rect("Ríos y puentes",parent,Vector2.zero,Vector2.one*side).gameObject.AddComponent<RiverGraphic>();
            view.raycastTarget = false;
            view.Radar = side < 500;
            return view;
        }
    }

    // Mesh generated from the same world-space rectangles used by movement and pathfinding.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class RiverGraphic : MaskableGraphic
    {
        internal bool Radar;
        private int _frame = -1;
        internal void Animate(float elapsed)
        {
            int frame = Mathf.FloorToInt(elapsed * 24);
            if (frame == _frame) return;
            _frame = frame;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper m)
        {
            m.Clear();
            float scale = rectTransform.rect.width / (2 * SkyRoyale.MapHalf);
            float t = _frame / 24f;
            void Fill(float x,float y,float w,float h,Color32 low, Color32 high)
            {
                int v = m.currentVertCount;
                m.AddVert(new Vector2(x-w/2,y-h/2)*scale,low,Vector2.zero);
                m.AddVert(new Vector2(x-w/2,y+h/2)*scale,high,Vector2.zero);
                m.AddVert(new Vector2(x+w/2,y+h/2)*scale,high,Vector2.zero);
                m.AddVert(new Vector2(x+w/2,y-h/2)*scale,low,Vector2.zero);
                m.AddTriangle(v,v+1,v+2);
                m.AddTriangle(v,v+2,v+3);
            }
            var shadow = new Color32(67,56,50,239);
            var water = new Color32(14,120,168,255);
            var foam = new Color32(185,255,255,172);
            var gold = new Color32(255,216,116,255);
            foreach (var river in SkyRoyale.Rivers)
            {
                float y = river.center.y, w = river.width, h = river.height;
                Fill(0,y,w,h+15,shadow,new Color32(91,123,62,255));
                Fill(0,y,w,h,new Color32(84,217,196,255),water);
                if (Radar) continue;
                for (int bank=-1;bank<=1;bank+=2)
                {
                    float edge = y+bank*h/2;
                    Fill(0,edge-bank*12,w,24,bank<0?foam:water,bank<0?water:foam);
                    for(int i=0;i<120;i++)
                    {
                        float x=15+30*i-SkyRoyale.MapHalf;
                        float a=Mathf.Sin(4*i+bank);
                        Fill(x,edge+bank*4,30,10+7*a,shadow,new Color32(175,177,97,255));
                        Fill(x,edge-bank*(9+a*3),24+5*Mathf.Cos(t*3+i),2+Mathf.Sin(i+t*4),foam,Color.white);
                    }
                }
                for(int i=0;i<170;i++)
                {
                    float u=Mathf.Repeat(i*.61803f,1);
                    float x=Mathf.Repeat(i*73+t*(46+u*87)*Mathf.Sign(y),w-60)-w/2+30;
                    float ripple=2.2f*t+i;
                    float dy=y+(u-.5f)*(h-40)+Mathf.Sin(ripple)*4;
                    float width=16+14*Mathf.Cos(ripple);
                    Fill(x,dy,width,2.2f,foam,Color.clear);
                    Fill(x+4,dy-3,width*.4f,1.3f,foam,Color.clear);
                }
            }
            foreach(var bridge in SkyRoyale.Bridges)
            {
                float x=bridge.center.x,y=bridge.center.y,w=bridge.width,h=bridge.height;
                Fill(x+3,y-4,w+6,h+4,shadow,shadow);
                Fill(x,y,w,h,gold,gold);
                if (Radar) continue;
                for(int i=0;i<12;i++)
                {
                    float middle = y+(i-5.5f)*h/12;
                    Fill(x,middle,w,h/12,new Color32(98,52,38,255),gold);
                    Fill(x,middle,w,h/12-3,new Color32(169,91,49,255),new Color32(232,171,89,255));
                    Fill(x+Mathf.Sin(i)*30,middle+2,44,1,shadow,Color.clear);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    float rail=x+(w*.5f-6)*side;
                    Fill(rail,y,16,h,shadow,shadow);
                    Fill(rail-2,y,8,h,new Color32(149,73,42,255),gold);
                    for(int i=-1;i<=1;i++)
                    {
                        float mid=y+i*(h/2-7);
                        Fill(rail,mid,24,26,shadow,shadow);
                        Fill(rail,mid+2,19,19,new Color32(153,84,34,255),gold);
                        Fill(rail,mid+3,10,10,water,foam);
                    }
                }
            }
        }
    }
}
