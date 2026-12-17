using System.Collections.Generic;
using UnityEngine;

namespace CapyMergeDefense.Core
{
    // Everything is drawn in arena-local metres. Blocks and river crossings are
    // owned by the simulation. Only the islands outside the arena invent terrain.
    internal static class SkyArchitecture
    {
        private const float Unit = .02f;
        private const float Tau = Mathf.PI * 2;
        private static readonly Vector3 Up = Vector3.up;
        private static readonly Vector3 East = Vector3.right;
        private static readonly Vector3 North = Vector3.forward;
        private static readonly Color32
            Shell = new Color32(255,238,194,255), Sand = new Color32(220,181,131,255),
            Chalk = new Color32(255,253,231,255), Gold = new Color32(255,185,46,255),
            Roof = new Color32(10,151,159,255), Tile = new Color32(11,91,117,255),
            Shade = new Color32(39,53,80,255), Flag = new Color32(243,70,31,255),
            Copper = new Color32(185,63,44,255), Timber = new Color32(126,71,50,255),
            Plank = new Color32(200,127,60,255), Moss = new Color32(55,127,71,255),
            Leaf = new Color32(111,174,55,255), Sunlit = new Color32(191,215,66,255),
            Rock = new Color32(109,118,137,255), Slate = new Color32(68,81,115,255),
            Mist = new Color32(126,166,196,255), Amber = new Color32(255,139,33,255);

        internal static void Build(Transform parent, SkyRoyale game)
        {
            var kit = new Workshop();
            foreach (var block in game.Blocks)
            {
                var p = new Vector3(block.Pos.x, 0, block.Pos.y) * Unit;
                p.y=SkyWorld.Elevation(p.z);
                var w = block.Size.x * Unit;
                var d = block.Size.y * Unit;
                switch (block.Kind)
                {
                    case 0: kit.Palace(p, w, d); break;
                    case 1: kit.Keep(p, w, d); break;
                    case 2: kit.Ruins(p, w, d); break;
                    case 3: kit.Grove(p, w, d); break;
                }
            }
            foreach (var bridge in SkyRoyale.Bridges)
                kit.Crossing(new Vector3(bridge.center.x, 0, bridge.center.y) * Unit,
                    bridge.width * Unit, bridge.height * Unit);
            kit.OuterIslands();
            kit.Publish(parent);
        }

        private sealed class Batch
        {
            internal readonly List<Vector3> Points = new List<Vector3>(4096);
            internal readonly List<int> Tris = new List<int>(6144);

            internal void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n = Points.Count;
                Points.Add(a); Points.Add(b); Points.Add(c); Points.Add(d);
                Tris.Add(n); Tris.Add(n+1); Tris.Add(n+2);
                Tris.Add(n+2); Tris.Add(n+3); Tris.Add(n);
            }

            internal void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int n = Points.Count;
                Points.Add(a); Points.Add(b); Points.Add(c);
                Tris.Add(n); Tris.Add(n+1); Tris.Add(n+2);
            }
        }

        private sealed class Workshop
        {
            private readonly Dictionary<Color32, Batch> _batches = new Dictionary<Color32, Batch>();
            private readonly System.Random _dice = new System.Random(461);
            private float Rand(float lo, float hi) => lo + (hi-lo)*(float)_dice.NextDouble();

            private Batch Get(Color32 tint)
            {
                if (!_batches.TryGetValue(tint, out var b))
                    _batches[tint] = b = new Batch();
                return b;
            }

            internal void Publish(Transform parent)
            {
                var owner = new GameObject("Reino del viento");
                owner.transform.SetParent(parent, false);
                var life = owner.AddComponent<SkyStonework>();
                foreach (var item in _batches)
                {
                    var b = item.Value;
                    var mesh = new Mesh { name = "Arquitectura · " + ColorUtility.ToHtmlStringRGB(item.Key) };
                    if (b.Points.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.SetVertices(b.Points);
                    mesh.SetTriangles(b.Tris, 0);
                    mesh.RecalculateNormals();
                    mesh.UploadMeshData(true);
                    life.Owned.Add(mesh);
                    var node = new GameObject(mesh.name);
                    node.transform.SetParent(owner.transform, false);
                    node.AddComponent<MeshFilter>().sharedMesh = mesh;
                    node.AddComponent<MeshRenderer>().sharedMaterial = SkyWorld.Stone(item.Key);
                }
                life.AddFlags(_flags, SkyWorld.Stone(Flag));
            }

            private static Vector3 Rad(float a) => East*Mathf.Cos(a) + North*Mathf.Sin(a);

            // Base-centred footprint. A shallow taper also draws hip roofs and cut stone.
            private void Block(Vector3 p, float w, float h, float d, Color32 tint, float taper = 1)
            {
                var b = Get(tint);
                Vector3 x = East*w*.5f, z = North*d*.5f, q = p + Up*h;
                Vector3 a = p+x+z, c = p-x+z, e = p-x-z, g = p+x-z;
                x *= taper; z *= taper;
                Vector3 k = q+x+z, l = q-x+z, m = q-x-z, n = q+x-z;
                b.Face(a,k,l,c); b.Face(c,l,m,e); b.Face(e,m,n,g); b.Face(g,n,k,a);
                b.Face(k,n,m,l); b.Face(a,c,e,g);
            }

            private void Ring(Vector3 p, float r, float end, float h, Color32 tint,
                int sides = 10, float stretch = 1, float turn = 0)
            {
                var b = Get(tint);
                var top = p+Up*h;
                for (int j=0; j<sides; j++)
                {
                    var a = Rad(turn+j*Tau/sides);
                    var c = Rad(turn+(j+1)*Tau/sides);
                    a.x *= stretch; c.x *= stretch;
                    var lo = p+a*r; var next = p+c*r;
                    var hi = top+a*end; var last = top+c*end;
                    if (end > 0)
                    {
                        b.Face(lo,hi,last,next);
                        b.Tri(top,last,hi);
                    }
                    else b.Tri(lo,top,next);
                    b.Tri(p,lo,next);
                }
            }

            private void Gem(Vector3 p, float r, Color32 tint, float stretch=1)
            {
                Ring(p-Up*r*.79f,r*.4f,r,.79f*r,tint,7,stretch);
                Ring(p,r,.43f*r,.81f*r,tint,7,stretch);
            }

            private void Arch(Vector3 p, Vector3 normal, float width, float height, Color32 tint)
            {
                var b = Get(tint);
                var side = Vector3.Cross(Up, normal) * (width*.5f);
                var top = p + Up*(height - width*.5f);
                b.Face(p-side,p+side,top+side,top-side);
                var prev = top + side;
                for (int j=1; j<=6; j++)
                {
                    float a = j*Mathf.PI/6;
                    var next = top + side*Mathf.Cos(a) + Up*(width*.5f*Mathf.Sin(a));
                    b.Tri(top,prev,next);
                    prev=next;
                }
            }

            private void Window(Vector3 p, Vector3 normal, float w, float h, bool entry = false)
            {
                Arch(p,normal,w,h,entry ? Gold : Sand);
                Arch(p + normal*.018f,normal,w*.74f,h-w*.13f,entry ? Timber : Shade);
                Arch(p + normal*.035f + Up*(h*.34f),normal,w*.32f,h*.4f,entry ? Gold : Amber);
            }


            private void Spire(Vector3 p, float r, bool red)
            {
                var light = red ? Flag : Roof;
                var dark = red ? Copper : Tile;
                Ring(p,r*1.06f,r*1.08f,r*.105f,Gold,16);
                Ring(p+Up*r*.10f,r*1.1f,r*.97f,r*.13f,dark,16);
                if (red)
                    Ring(p+Up*r*.23f,r*.97f,r*.08f,r*1.27f,light,12);
                else
                {
                    Ring(p+Up*r*.23f,r*.97f,r*.89f,r*.4f,light,16);
                    Ring(p+Up*r*.63f,r*.89f,r*.64f,r*.38f,light,16);
                    Ring(p+Up*r*1.01f,r*.64f,r*.11f,r*.3f,light,16);
                }
                var tip = p+Up*r*(red ? 1.49f : 1.30f);
                Ring(tip,r*.12f,0,r*.66f,Gold,8);
                Gem(tip+Up*r*.24f,r*.14f,Gold);
            }

            private void Turret(Vector3 p, float radius, float height, bool red)
            {
                Ring(p,radius,radius*.89f,height,Shell,12);
                Ring(p,radius*1.04f,radius*1.04f,radius*.31f,Sand,12);
                Ring(p+Up*(height-radius*1.65f),radius*.94f,radius*.94f,.12f,Gold,12);
                for (int j=0;j<6;j++)
                {
                    var n = Rad((j*2+.5f)*Tau/12);
                    Window(p+Up*(height-radius*1.47f)+n*radius*.908f,n,radius*.52f,radius*.88f);
                }
                Ring(p+Up*(height-.24f),radius*.96f,radius*1.03f,.24f,Chalk,12);
                Spire(p+Up*height,radius,red);
            }

            internal void Palace(Vector3 p, float w, float d)
            {
                Block(p,w,.57f,d,Sand);
                Block(p+Up*.57f,w-.16f,3.53f,d-.16f,Shell);
                Block(p+Up*3.82f,w,.33f,d,Gold);
                Block(p+Up*4.15f,w,.61f,d,Tile,.77f);
                Ring(p+Up*4.76f,2.73f,2.73f,1.18f,Chalk,16);
                for (int i=0; i<16; i++)
                {
                    var face = Rad((i+.5f)*Tau/16);
                    Arch(p+face*2.7f+Up*4.82f,face,.46f,.96f,Tile);
                }
                Spire(p+Up*5.94f,2.7f,false);
                for (int side=0;side<4;side++)
                {
                    var n = Rad(side*Tau/4);
                    var along = Vector3.Cross(Up,n);
                    var wall = p+n*(side%2==0?w:d)*.5f;
                    Window(wall,n,2.34f,3.44f,true);
                    for (int s=-1;s<=1;s+=2)
                    {
                        var column = wall + along*(s*1.51f);
                        Ring(column,.22f,.2f,3.77f,Chalk,8);
                        Ring(column+Up*3.46f,.22f,.34f,.32f,Gold,8);
                        Window(wall+along*(s*2.19f)+Up*1.28f,n,.72f,1.91f);
                    }
                    Turret(p+(n+along)*2.98f,.98f,5.72f,false);
                    Mast(p+(n+along)*2.98f+Up*7.19f);
                }
            }

            internal void Keep(Vector3 p,float w,float d)
            {
                bool house = p.z<0;
                Block(p,w,.32f,d,Rock);
                Block(p+Up*.32f,w-.18f,.24f,d-.18f,Sand);
                if (!house)
                {
                    Turret(p+Up*.56f,1.69f,3.24f,p.x>0);
                    Mast(p+Up*6.43f);
                    Window(p+Up*.23f-North*1.72f,-North,1.22f,2.24f,true);
                    for (int i=0;i<4;i++)
                    {
                        var q=p+Rad((i+.5f)*Tau/4)*2.24f;
                        Block(q,.65f,1.14f,.65f,Shell);
                        Block(q+Up*1.14f,.68f,.23f,.68f,Gold,.72f);
                    }
                    return;
                }
                Block(p+Up*.56f,3.66f,2.38f,3.66f,Shell);
                Block(p+Up*2.86f,4.03f,.16f,4.03f,Timber);
                Block(p+Up*3.02f,4.08f,.7f,4.08f,Copper,.64f);
                Block(p+Up*3.72f,2.68f,.88f,2.68f,Flag,.28f);
                Block(p+Up*4.60f,.81f,.12f,.81f,Gold);
                Block(p+new Vector3(1.17f,3,.66f),.47f,1.6f,.49f,Sand);
                Block(p+new Vector3(1.17f,4.6f,.66f),.57f,.15f,.59f,Timber);
                for (int i=0;i<4;i++)
                {
                    var n = Rad(i*Tau/4);
                    var wall = p+n*1.846f;
                    var tangent = Vector3.Cross(Up,n);
                    Window(wall+Up*.3f,n,1.05f,2.09f,true);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Window(wall+Up*.93f+tangent*(s*1.13f),n,.75f,1.42f);
                        Block(p+(n+tangent)*1.78f,.19f,2.93f,.19f,Timber);
                    }
                    for (int k=-3;k<=3;k++)
                        Block(wall+Up*2.48f+tangent*(k*.41f),i%2==0?.36f:.409f,.28f,
                            i%2==0?.409f:.36f,k%2==0?Amber:Chalk,.93f);
                }
            }

            internal void Ruins(Vector3 p,float w,float d)
            {
                bool wide = w>d;
                float len = Mathf.Max(w,d);
                var dir = wide ? East : North;
                int count = Mathf.RoundToInt(len);
                bool broken = p.z < 0;
                Block(p,w,.34f,d,Rock);
                Block(p+Up*.34f,w-.08f,.63f,d-.08f,Sand);
                for(int j=0;j<count;j++)
                {
                    var q = p+dir*(j-count*.5f+.5f);
                    bool pillar = j==0 || j==count-1;
                    float h = pillar ? 2.34f : broken ? Rand(1.14f,1.92f) : 1.82f;
                    float span = pillar ? 1.94f : 1.57f;
                    Block(q+Up*.97f,wide?.993f:span,h-.97f,wide?span:.993f,j%3==0?Chalk:Shell);
                    Block(q+Up*h,wide?.996f:span+.06f,.14f,wide?span+.06f:.996f,pillar?Gold:Sand);
                    if (pillar || (!broken && j%2==0))
                        Block(q+Up*(h+.14f),wide?.74f:span,.44f,wide?span:.74f,Shell);
                    if (j==0 && !broken) Mast(q+Up*(h+.58f));
                    if (j%3==1)
                    {
                        Gem(q+Up*(h+.16f),.42f,Moss);
                        Gem(q+Up*(h+.34f)+dir*.27f,.33f,Leaf);
                    }
                }
            }

            private void Tree(Vector3 p,float s,bool pine)
            {
                Ring(p,.26f*s,.13f*s,2.29f*s,Timber,7);
                if (pine)
                {
                    for (int i=0;i<3;i++)
                        Ring(p+Up*(1.1f+i*.86f)*s,(1.17f-.19f*i)*s,0,1.95f*s,
                            i==0 ? Moss : i==1 ? Leaf : Sunlit,9,1,i*.33f);
                }
                else
                {
                    Gem(p+Up*2.25f*s,1.31f*s,Moss);
                    Gem(p+(Up*2.71f+East*.73f)*s,.91f*s,Leaf);
                    Gem(p+(Up*2.55f-East*.77f-North*.22f)*s,.95f*s,Leaf);
                    Gem(p+(Up*3.28f+North*.14f)*s,1.03f*s,Sunlit);
                }
            }

            internal void Grove(Vector3 p,float w,float d)
            {
                Ring(p,d*.49f,d*.42f,.36f,Slate,8,w/d,.26f);
                Ring(p+Up*.36f,d*.42f,d*.33f,.43f,Rock,8,w/d,.26f);
                Tree(p+Up*.75f,Rand(.83f,1.15f),p.z>0);
                for (int i=0;i<5;i++)
                {
                    var q = Rad(i*Tau/5);
                    q.x *= w*.37f; q.z *= d*.37f;
                    Gem(p+q+Up*.56f,Rand(.43f,.68f),i%2==0 ? Moss : Leaf);
                    Gem(p+q+Up*1.03f,.13f,i%2==0 ? Amber : Flag);
                }
            }


            internal void Crossing(Vector3 p,float w,float d)
            {
                // The deck never rises more than 3 cm, even at the two thresholds.
                Block(p-Up*.23f,w,.23f,d,Timber);
                float plank = d/14;
                for(int j=0;j<14;j++)
                    Block(p+North*((j-6.5f)*plank),w-.04f,.03f,plank-.015f,j%3==0 ? Sand : Plank);
                for(int s=-1;s<=1;s+=2)
                {
                    var beam = p+East*((w*.5f-.12f)*s);
                    Block(beam+Up*.34f,.14f,.12f,d,Timber);
                    Block(beam+Up*.46f,.15f,.04f,d,Gold);
                    for(int j=-2;j<=2;j++)
                    {
                        var q = beam+North*(j*(d-.24f)*.25f);
                        Block(q-Up*.52f,.22f,1.1f,.22f,Timber);
                        Block(q+Up*.58f,.26f,.1f,.26f,Gold,.78f);
                        if(Mathf.Abs(j)==2)
                        {
                            Ring(q+Up*.68f,.11f,.15f,.24f,Amber,6);
                            Ring(q+Up*.92f,.19f,0,.18f,Tile,6);
                        }
                    }
                }
            }

            private readonly List<Vector3> _flags = new List<Vector3>();
            private void Mast(Vector3 p)
            {
                Ring(p,.051f,.045f,2.24f,Timber,6);
                Gem(p+Up*2.26f,.116f,Gold);
                _flags.Add(p+Up*2.12f);
            }

            // Snow crests and hanging rocks stand beyond the walkable boundary.
            internal void OuterIslands()
            {
                for (int i=0;i<11;i++)
                {
                    var dir = Rad(i*Tau/11+.26f);
                    float radius = Rand(7,13);
                    var p = dir*Rand(101,117)+Up*Rand(-6.5f,6);
                    Ring(p-Up*radius*1.94f,.65f,radius*.83f,radius*1.53f,Slate,9,1,.31f);
                    Ring(p-Up*radius*.41f,radius*.83f,radius,radius*.41f,Rock,9,1,.31f);
                    Ring(p,radius,radius*.96f,.7f,Moss,9,1,.31f);
                    p+=Up*.7f;
                    for(int j=0;j<7;j++)
                    {
                        var rim = p+Rad(j*Tau/7)*radius*.77f;
                        Tree(rim,Rand(1.2f,2.16f),j%3==0);
                        if(j%2==0)
                            Ring(rim-Up*radius*1.57f,.32f,radius*.26f,radius*1.48f,Rock,6);
                    }
                    if (i%2==0)
                    {
                        Turret(p,2.42f,Rand(9,15),false);
                        Turret(p+East*4.7f,1.53f,7.85f,true);
                        Turret(p-East*4.7f,1.31f,9.38f,false);
                        Block(p,10.7f,4.16f,3.32f,Shell);
                        Block(p+Up*4.16f,10.8f,.33f,3.47f,Gold);
                    }
                    else
                    {
                        for (int j=-1;j<=1;j++)
                        {
                            var foot = p+East*j*radius*.45f;
                            float h = j==0 ? 23 : Rand(10,17);
                            Ring(foot,radius*.66f,radius*.21f,h*.68f,Mist,7);
                            Ring(foot+Up*h*.68f,radius*.21f,0,h*.32f,Chalk,7);
                        }
                    }
                }
                for (int i=0;i<4;i++)
                {
                    var airship = Rad(i*Tau/4+.51f)*74+Up*(11+i*2.62f);
                    Gem(airship,2.38f,Shell,2.75f);
                    for(int j=-1;j<=1;j++)
                    {
                        var rope = airship+East*(j*2.65f);
                        Block(rope-Up*3.55f,.08f,2.56f,.08f,Timber);
                    }
                    Block(airship-Up*4.2f,4.37f,.94f,1.45f,Timber,1.35f);
                    Block(airship-Up*3.26f,5.97f,.21f,2,Gold);
                    Block(airship+East*5.94f-Up*1.44f,1.53f,3.3f,.23f,Flag,.62f);
                    Block(airship+East*5.52f,1.74f,.25f,4.29f,Amber);
                }
            }
        }
    }

    // One shared animated cloth mesh. The fixed edge stays attached to the mast
    // while the crest reaches the free edge with a delay and a flutter.
    internal sealed class SkyStonework : MonoBehaviour
    {
        internal readonly List<Mesh> Owned = new List<Mesh>();
        private Mesh _cloth;
        private Vector3[] _poles, _clothPoints;
        private const int Steps = 8;
        private int _frame = -1;

        internal void AddFlags(List<Vector3> poles, Material material)
        {
            if(poles.Count==0) return;
            _poles = poles.ToArray();
            _clothPoints = new Vector3[poles.Count*(Steps+1)*2];
            var faces = new int[poles.Count*Steps*12];
            int f=0;
            for(int i=0;i<poles.Count;i++)
                for(int j=0;j<Steps;j++)
                {
                    int k = (i*(Steps+1)+j)*2;
                    faces[f++]=k; faces[f++]=k+1; faces[f++]=k+2;
                    faces[f++]=k+1; faces[f++]=k+3; faces[f++]=k+2;
                    faces[f++]=k+2; faces[f++]=k+1; faces[f++]=k;
                    faces[f++]=k+2; faces[f++]=k+3; faces[f++]=k+1;
                }
            _cloth = new Mesh { name="Banderines del viento" };
            Owned.Add(_cloth);
            _cloth.MarkDynamic();
            Update();
            _cloth.triangles = faces;
            var normals = new Vector3[_clothPoints.Length];
            for(int i=0;i<normals.Length;i++) normals[i]=Vector3.up;
            _cloth.normals = normals;
            gameObject.AddComponent<MeshFilter>().sharedMesh = _cloth;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void Update()
        {
            int tick=Mathf.FloorToInt(Time.time*24);
            if (_frame==tick || _cloth==null) return;
            _frame=tick;
            int v=0;
            for (int i=0;i<_poles.Length;i++)
                for(int j=0;j<=Steps;j++)
                {
                    float u=j/(float)Steps;
                    float wave=tick*.27f-u*6.72f+i;
                    var p=_poles[i]+new Vector3(1.34f*u,u*(.12f*Mathf.Cos(wave)-.16f),u*.29f*Mathf.Sin(wave));
                    _clothPoints[v++]=p;
                    _clothPoints[v++]=p-Vector3.up*(.74f-.58f*u*u);
                }
            _cloth.vertices=_clothPoints;
        }

        private void OnDestroy()
        {
            foreach (var mesh in Owned) if(mesh!=null) Destroy(mesh);
        }
    }
}
