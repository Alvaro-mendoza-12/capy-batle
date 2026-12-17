using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    // Rebuild only this mesh, at 30 poses per second. Every seed has a stable phase.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class FlightWeather : MaskableGraphic
    {
        internal enum Sky { Deck, Archipelago, Alpine, Gale, Cinders, Canopy, Meadow, Launch }
        internal Sky sky;
        private int _frame = -1;
        private VertexHelper _mesh;
        private float t;
        private static readonly Color Light = new Color(1,.95f,.72f);
        private static readonly Color Spray = new Color(.78f,.97f,1);
        private void Update()
        {
            int frame = Mathf.FloorToInt(Time.unscaledTime * 30);
            if (_frame == frame) return;
            _frame = frame;
            SetVerticesDirty();
        }

        private static float Seed(int i) => Mathf.Repeat(i * .618034f + .172f, 1);
        private static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        private void Beam(Vector2 a,Vector2 b,float start,float end,Color col,float alpha)
        {
            Vector2 d=(b-a).normalized;
            Vector2 side=new Vector2(-d.y,d.x);
            int n=_mesh.currentVertCount;
            col.a=alpha;
            _mesh.AddVert(a+side*start,col,Vector2.zero);
            _mesh.AddVert(b+side*end,col,Vector2.zero);
            _mesh.AddVert(b-side*end,col,Vector2.zero);
            _mesh.AddVert(a-side*start,col,Vector2.zero);
            _mesh.AddTriangle(n,n+1,n+2);
            _mesh.AddTriangle(n,n+2,n+3);
        }
        private void Mist(Vector2 at,Vector2 size,Color c,float alpha)
        {
            int n=_mesh.currentVertCount;
            c.a=alpha;
            _mesh.AddVert(at,c,Vector2.zero);
            c.a=0;
            for(int j=0;j<12;j++)
            {
                _mesh.AddVert(at+Dir(j*Mathf.PI/6)*size,c,Vector2.zero);
                _mesh.AddTriangle(n,n+1+j,n+1+(j+1)%12);
            }
        }
        private void Falls(float x,float y,float height,float width)
        {
            for(int i=0;i<42;i++)
            {
                float s=Seed(i);
                float u=Mathf.Repeat(t*(.69f+.42f*s)+Seed(i*7),1);
                float a=u*u;
                Vector2 p=new Vector2(x + (Seed(i*3)-.5f)*width*(1+a) + 4*a*Mathf.Sin(18*u+i),y-height*a);
                Beam(p,p+new Vector2(.8f,3+u*29),.4f+1.6f*s,.4f,Spray,.78f*Mathf.Sin(u*3.14f));
                if(i<13)
                {
                    Vector2 foam=new Vector2(x+(s-.5f)*(width+34*u),y-height+u*38);
                    Mist(foam,Vector2.one*(7+22*u),Spray,.52f*(1-u));
                }
            }
        }
        private void Sun(Vector2 p)
        {
            Mist(p, Vector2.one*(168+15*Mathf.Sin(t*1.8f)),Light,.8f);
            Mist(p, Vector2.one*63,Color.white,1);
            for(int i=0;i<14;i++)
            {
                Vector2 d=Dir(i*.449f+.09f*t);
                Beam(p+12*d,p+d*(78+33*Mathf.Sin(t+i)),2,.1f,Light,.38f);
            }
        }
        private void Cloud(float x,float y,float size)
        {
            for (int i=0;i<15;i++)
            {
                float phase=t*.65f+7*i;
                var p=new Vector2(x+size*(i-7)*.24f,y+size*(Seed(i)-.5f)*.38f);
                p.y+=9*Mathf.Sin(phase);
                float r=size*(.48f+Seed(i*4)*.49f+.19f*Mathf.Sin(phase));
                Mist(p,new Vector2(r*1.44f,r),Spray,.29f);
                Mist(p+Vector2.up*r*.27f,new Vector2(r,r*.68f),Color.white,.21f);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            _mesh=vh;
            _mesh.Clear();
            t=_frame/30f;
            if(sky==Sky.Deck || sky==Sky.Archipelago || sky==Sky.Launch)
            {
                bool map=sky==Sky.Archipelago;
                Sun(map ? new Vector2(186,650) : new Vector2(41,531));
                Cloud(Mathf.Repeat(870+t*32,1620)-810,430,114);
                Cloud(730-Mathf.Repeat(t*23,1540),240,98);
                if(map)
                {
                    Falls(-296,294,320,21);
                    Falls(-351,292,173,7);
                    Falls(317,420,105,12);
                    Falls(227,317,137,12);
                }
                else if(sky==Sky.Deck)
                {
                    Falls(-276,270,83,19);
                    Falls(-272,60,86,18);
                    Falls(-446,82,101,19);
                    Falls(-323,64,91,14);
                }
                for(int i=0;i<6;i++)
                {
                    float x=740-Mathf.Repeat(55*t+i*38,1550);
                    float flap=Mathf.Sin(6*t+i*2);
                    var p=new Vector2(x,339+Mathf.Abs(i-3)*31+12*flap);
                    for(int k=-1;k<=1;k+=2)
                    {
                        Vector2 elbow=p+new Vector2(k*9,5+flap*6);
                        Beam(p,elbow,1.8f,2.3f,Color.white,.94f);
                        Beam(elbow,elbow+new Vector2(k*12,flap*8-4),2.4f,0,Color.white,.94f);
                    }
                }
                _mesh=null;
                return;
            }
            bool rain=sky==Sky.Gale, hot=sky==Sky.Cinders, leaves=sky==Sky.Canopy;
            for(int i=0;i<(rain?92:34);i++)
            {
                float f=Seed(5*i), s=Seed(i);
                float u=Mathf.Repeat(t*(rain?1.35f+s*.8f:.16f+s*.16f)+f,1);
                float x=Mathf.Repeat(1090*Seed(i*13)+(rain?-245*u:45*Mathf.Sin(6*u+i)),1090)-545;
                var p=new Vector2(x,hot?1010*u-505:505-1010*u);
                if(rain) Beam(p,p+new Vector2(8,32+f*30),1,.1f,Spray,.32f);
                else if(leaves)
                {
                    Vector2 tip=Dir(i+t*3)*12;
                    float w=Mathf.Abs(Mathf.Sin(t*5+i))*5;
                    Beam(p-tip,p,0,w,new Color(.65f,1,.24f),.78f);
                    Beam(p,p+tip,w,0,new Color(.29f,.74f,.29f),.86f);
                }
                else
                {
                    Color c=hot?new Color(1,.4f,.08f):sky==Sky.Alpine?Spray:Light;
                    Mist(p,Vector2.one*(7+s*13),c,.55f);
                    Beam(p,p+Vector2.up*6,2,1,c,.8f);
                }
            }
            _mesh=null;
        }
    }
}
