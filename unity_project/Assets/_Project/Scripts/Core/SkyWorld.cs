using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    // One isolated scene drawn through a portrait viewport. Simulation positions are in map units.
    internal sealed class SkyWorld : MonoBehaviour
    {
        private const int Layer = 28;
        private const float Scale = .02f;
        private static readonly Color[] Magic = { new Color(1,.36f,.06f),new Color(.17f,.83f,1),new Color(.16f,1,.58f) };
        private static readonly Color[] Gems = {Color.cyan,new Color(1,.14f,.31f),new Color(.1f,.47f,1),new Color(1,.45f,.07f),
            new Color(1,.87f,.2f),new Color(1,.22f,.06f),new Color(.89f,.16f,1),new Color(.06f,1,.53f)};
        private static readonly Dictionary<(Color,int),Material> Paints = new();
        private static int _users;
        private Camera _lens;
        private RawImage _display;
        internal void Resize(float aspect)
        {
            if(_lens==null) return;
            int h=Mathf.Clamp(Mathf.Min(Screen.width,Screen.height),720,1080);
            int w=Mathf.RoundToInt(h*aspect);
            if(_image!=null && _image.width==w && _image.height==h) return;
            if(_image!=null) { _lens.targetTexture=null; _image.Release(); Destroy(_image); }
            _image=new RenderTexture(w,h,24){name="Castillos en tercera persona",antiAliasing=2};
            _image.Create();
            _lens.targetTexture=_image;
            _display.texture=_image;
        }
        private RenderTexture _image;
        private Transform _scene, _edge, _crew;
        private SkyRoyale _match;
        private readonly Transform[] _actors = new Transform[SkyRoyale.PlayerCount];
        private readonly Transform[] _shadows = new Transform[SkyRoyale.PlayerCount];
        private readonly SkyMageModel[] _models = new SkyMageModel[SkyRoyale.PlayerCount];
        private readonly List<Transform> _drops = new(), _shots = new();
        private readonly List<Material> _local = new();
        private float _yaw, _pitch, _gestureEnd;
        internal Vector2 Forward => new Vector2(Mathf.Sin(_yaw*Mathf.Deg2Rad), Mathf.Cos(_yaw*Mathf.Deg2Rad));
        internal float Yaw => _yaw;
        internal void Orbit(float x,float y) { _yaw=Mathf.Repeat(_yaw+x,360); _pitch=Mathf.Clamp(_pitch+y,3,37); }
        internal void Salute() { _gestureEnd = _match.Elapsed+1.2f; }
        internal static Material Paint(Color color) => Tint(color,0);
        internal static Material Stone(Color color) => Tint(color,1);
        private static Material Tint(Color color,int kind)
        {
            if(Paints.TryGetValue((color,kind),out var mat) && mat!=null) return mat;
            mat = new Material(Resources.Load<Shader>("Flight/Kingdom")) {color=color,enableInstancing=true};
            mat.SetFloat("_Kind",kind);
            Paints[(color,kind)] = mat;
            return mat;
        }
        private Material Veil(Color color,bool storm=false)
        {
            var mat=new Material(Resources.Load<Shader>("Flight/Veil")){color=color};
            mat.SetFloat("_Storm",storm?1:0);
            _local.Add(mat);
            return mat;
        }
        internal static Transform Part(Transform parent,PrimitiveType type,string name,Vector3 localPos,Vector3 localScale,Color color)
        {
            var go=GameObject.CreatePrimitive(type);
            go.name=name;
            go.layer=Layer;
            var col=go.GetComponent<Collider>();
            if(col!=null) col.enabled=false;
            var r=go.GetComponent<Renderer>();
            r.sharedMaterial=Paint(color);
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
            var t=go.transform;
            t.SetParent(parent,false);
            t.localPosition=localPos;
            t.localScale=localScale;
            return t;
        }
        private static Transform Group(string label,Transform parent)
        {
            var node=new GameObject(label).transform;
            node.SetParent(parent,false);
            node.gameObject.layer=Layer;
            return node;
        }
        private static void SetLayer(Transform node)
        {
            node.gameObject.layer=Layer;
            for(int i=0;i<node.childCount;i++) SetLayer(node.GetChild(i));
        }
        internal static float Elevation(float z)
        {
            float a=Mathf.InverseLerp(35,47,Mathf.Abs(z));
            return a*a*(3-2*a)*(z>0 ? 3.75f : 2.25f);
        }
        private static Vector3 World(Vector2 pos,float height=0) =>
            new Vector3(pos.x*Scale,Elevation(pos.y*Scale)+height,pos.y*Scale);
        private Mesh _land, _meadow;
        private void Hills(Material grass)
        {
            const int n=240;
            var verts=new Vector3[(n+1)*2];
            var uv=new Vector2[verts.Length];
            var tris=new int[6*n];
            float half=SkyRoyale.MapHalf*Scale;
            for(int i=0;i<=n;i++)
            {
                float u=i/(float)n, z=(2*u-1)*half;
                verts[i*2]=new Vector3(-half,Elevation(z),z);
                verts[i*2+1]=new Vector3(half,Elevation(z),z);
                uv[i*2]=new Vector2(0,u);
                uv[i*2+1]=new Vector2(1,u);
                if(i==0) continue;
                int j=(i-1)*6, v=i*2;
                tris[j]=v-2; tris[j+1]=v; tris[j+2]=v-1;
                tris[j+3]=v-1; tris[j+4]=v; tris[j+5]=v+1;
            }
            _land=new Mesh {name="Terrazas del cielo", vertices=verts, uv=uv, triangles=tris};
            _land.RecalculateNormals();
            var island=Group("Pradera",_scene);
            island.gameObject.AddComponent<MeshFilter>().sharedMesh=_land;
            island.gameObject.AddComponent<MeshRenderer>().sharedMaterial=grass;
        }
        private Transform Ground(string label,Vector3 pos,float w,float h,Material mat)
        {
            var t=Part(_scene,PrimitiveType.Quad,label,pos,new Vector3(w,h,1),Color.white);
            t.localRotation=Quaternion.Euler(90,0,0);
            t.GetComponent<Renderer>().sharedMaterial=mat;
            return t;
        }
        private void CreateScene(RawImage display,SkyRoyale game)
        {
            _users++;
            _scene=Group("Islas de Ámbar",null);
            _scene.localPosition=new Vector3(0,1500,0);
            _lens=Group("Cámara de aventura",_scene).gameObject.AddComponent<Camera>();
            _lens.cullingMask=1<<Layer;
            _lens.clearFlags=CameraClearFlags.SolidColor;
            _lens.backgroundColor=new Color(.47f,.8f,1);
            _lens.nearClipPlane=.07f;
            _lens.farClipPlane=215;
            _lens.depth=-55;
            _lens.fieldOfView=58;
            _lens.allowHDR=false;
            _display=display;
            Resize(16f/9);
            var sky=Part(_scene,PrimitiveType.Sphere,"Bóveda",Vector3.zero,Vector3.one*274,Color.white);
            sky.GetComponent<Renderer>().sharedMaterial=Tint(Color.white,4);
            var grass=Tint(Color.white,3);
            grass.mainTexture=Resources.Load<Texture2D>("Flight/Land");
            Hills(grass);
            foreach(var r in SkyRoyale.Rivers)
                Ground("Agua",World(r.center,.013f),r.width*Scale,r.height*Scale,Tint(Color.white,2));
            SkyArchitecture.Build(_scene,game);
            _meadow=SkyMeadow.Plant(_scene,game,Tint(Color.white,6));
            var shade=Veil(new Color(.11f,.13f,.23f,.73f));
            foreach(var b in game.Blocks)
                Ground("Sombra de la fortaleza",World(b.Pos,.018f)+new Vector3(.38f,0,.41f),b.Size.x*.041f+1,b.Size.y*.041f+1,shade);
            for(int i=0;i<_shadows.Length;i++) _shadows[i]=Ground("Sombra del mago",Vector3.zero,1.65f,1.1f,shade);
            _edge=Part(_scene,PrimitiveType.Cylinder,"Tempestad",Vector3.zero,Vector3.one,Color.white);
            _edge.GetComponent<Renderer>().sharedMaterial=Veil(new Color(.53f,.18f,.87f,.45f),true);
            SetLayer(_scene);
        }

        internal void StartRound(RawImage display,SkyRoyale game)
        {
            if(_scene==null) CreateScene(display,game);
            _scene.gameObject.SetActive(true);
            if(_crew!=null) { _crew.gameObject.SetActive(false); Destroy(_crew.gameObject); }
            _crew=Group("Tripulación",_scene);
            _match=game;
            _gestureEnd=0;
            _pitch=11;
            var look=-game.Fighters[0].Pos;
            _yaw=Mathf.Atan2(look.x,look.y)*Mathf.Rad2Deg;
            for(int i=0;i<_actors.Length;i++)
            {
                _actors[i]=Group(i==0?"Capitán":"Rival",_crew);
                _models[i]=new SkyMageModel(_actors[i],game.Fighters[i].Class,i!=0 && i%4==0);
            }
            SetLayer(_crew);
            Present();
        }

        private Transform Prize(int kind)
        {
            var group=Group("Botín",_scene);
            var gold=new Color(1,.71f,.09f);
            if(kind==3)
            {
                Part(group,PrimitiveType.Cube,"Cofre",Vector3.zero,new Vector3(.81f,.52f,.53f),new Color(.72f,.2f,.055f));
                Part(group,PrimitiveType.Cube,"Tapa",Vector3.up*.19f,new Vector3(.86f,.11f,.56f),gold);
                for(int k=-1;k<=1;k+=2)
                    Part(group,PrimitiveType.Cube,"Herraje",Vector3.right*(k*.25f),new Vector3(.062f,.55f,.55f),gold);
                Part(group,PrimitiveType.Cube,"Cierre",Vector3.up*.05f,new Vector3(.14f,.14f,.61f),Color.cyan);
            }
            else
            {
                if(kind>=5) Part(group,PrimitiveType.Cylinder,"Foco",Vector3.down*.12f,new Vector3(.065f,.44f,.065f),gold);
                var gem=Part(group,kind==1?PrimitiveType.Sphere:PrimitiveType.Cube,"Cristal",Vector3.up*(kind>=5?.32f:0),
                    kind==4?new Vector3(.12f,.61f,.21f):Vector3.one*.36f,Gems[kind]);
                gem.localRotation=Quaternion.Euler(35,0,45);
                if(kind==1) Part(group,PrimitiveType.Cylinder,"Tapón",Vector3.up*.23f,new Vector3(.14f,.09f,.14f),gold);
                if(kind>=5) for(int k=-1;k<=1;k+=2)
                    Part(group,PrimitiveType.Cube,"Corona",new Vector3(k*.19f,.21f,0),new Vector3(.08f,.36f,.07f),gold).localRotation=Quaternion.Euler(0,0,-k*25);
            }
            return group;
        }

        private readonly List<int> _kinds=new();
        private void LootAndMagic()
        {
            for(int i=0;i<_match.Loot.Count;i++)
            {
                var item=_match.Loot[i];
                if(i==_drops.Count) { _drops.Add(null); _kinds.Add(-1); }
                if(_kinds[i]!=item.Kind)
                {
                    if(_drops[i]!=null) { _drops[i].gameObject.SetActive(false); Destroy(_drops[i].gameObject); }
                    _drops[i]=Prize(item.Kind); _kinds[i]=item.Kind;
                }
                var t=_drops[i];
                t.gameObject.SetActive(!item.Taken);
                if(item.Taken) continue;
                t.localPosition=World(item.Pos,item.Kind==3?.31f:.69f+.085f*Mathf.Sin(_match.Elapsed*3+i));
                t.localRotation=Quaternion.Euler(0,item.Kind==3?i*61:95*_match.Elapsed+i*37,0);
            }
            for(int i=_match.Loot.Count;i<_drops.Count;i++) _drops[i].gameObject.SetActive(false);
            for(int i=0;i<_match.Shots.Count;i++)
            {
                var s=_match.Shots[i];
                if(i==_shots.Count)
                {
                    var t=Part(_scene,PrimitiveType.Sphere,"Estrella",Vector3.zero,new Vector3(.27f,.27f,.6f),Color.white);
                    Part(t,PrimitiveType.Sphere,"Estela",Vector3.back*.9f,new Vector3(.39f,.39f,1.76f),Color.white);
                    _shots.Add(t);
                }
                var p=_shots[i];
                p.gameObject.SetActive(true);
                p.localPosition=World(s.Pos,1f);
                p.forward=new Vector3(s.Vel.x,0,s.Vel.y).normalized;
                p.GetComponent<Renderer>().sharedMaterial=Tint(s.Focus>0?Gems[s.Focus]:Magic[s.Class],5);
            }
            for(int i=_match.Shots.Count;i<_shots.Count;i++) _shots[i].gameObject.SetActive(false);
        }

        internal void Present()
        {
            var me=_match.Fighters[0];
            float t=_match.Elapsed;
            Vector3 eye=World(me.Pos,2.96f+.75f*me.Height*Scale);
            _lens.transform.localPosition=eye-World(Forward)*294;
            _lens.transform.localRotation=Quaternion.Euler(_pitch,_yaw,0);
            _lens.transform.localPosition+=_lens.transform.right*.52f+Vector3.up*(_pitch-11)*.084f;
            Shader.SetGlobalFloat("_SkyTime",t);
            Shader.SetGlobalFloat("_SkyBase",_scene.position.y);
            Shader.SetGlobalVector("_SkyHero",_scene.position+World(me.Pos,1));
            _edge.localPosition=World(_match.Center,4);
            _edge.localScale=new Vector3(2*_match.Radius*Scale,4,2*_match.Radius*Scale);
            for(int i=0;i<_actors.Length;i++)
            {
                var f=_match.Fighters[i];
                var body=_actors[i];
                body.gameObject.SetActive(f.Alive);
                _shadows[i].gameObject.SetActive(f.Alive);
                if(!f.Alive) continue;
                _shadows[i].localPosition=World(f.Pos,.047f);
                var gesture=i==0 && t<_gestureEnd;
                var face=i==0 && f.AttackFlash<=0?Forward:f.Facing;
                body.localRotation=Quaternion.Euler(0,Mathf.Atan2(face.x,face.y)*Mathf.Rad2Deg+(gesture?360*(_gestureEnd-t)/1.2f:0),0);
                body.localPosition=World(f.Pos,f.Height*Scale+(gesture?.4f*Mathf.Abs(Mathf.Sin((_gestureEnd-t)*5.236f)):0));
                _models[i].Pose(t+i*.32f,f.Moving,f.Height>.01f,f.AttackFlash,f.SkillFlash,f.HitFlash);
            }
            LootAndMagic();
        }
        internal bool Project(Vector2 pos,out Vector2 label)
        {
            var at=_lens.WorldToViewportPoint(_scene.position+World(pos,2.12f));
            label=new Vector2((at.x-.5f)*1080*_image.width/_image.height,(at.y-.5f)*1080);
            if(at.z<1 || at.z>21 || Mathf.Abs(label.x)>510*_image.width/_image.height || Mathf.Abs(label.y)>415) return false;
            var from=_match.Fighters[0].Pos;
            return !_match.Occluded(from,pos);
        }
        private void OnDisable() { if(_scene!=null) _scene.gameObject.SetActive(false); }
        private void OnDestroy()
        {
            if(_image==null) return;
            if(_lens!=null) _lens.targetTexture=null;
            _image.Release();
            Destroy(_image);
            Destroy(_land);
            Destroy(_meadow);
            if(_scene!=null) Destroy(_scene.gameObject);
            foreach(var m in _local) Destroy(m);
            if(--_users==0)
            {
                foreach(var m in Paints.Values) Destroy(m);
                Paints.Clear();
            }
        }
    }
}
