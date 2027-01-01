using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace CapyMergeDefense.Core
{
    // Only the selected hero is resident. 1:1 skin vertices and two 24 fps pose tracks.
    internal sealed class AlisiosDeck : MonoBehaviour, IDragHandler
    {
        internal static readonly string[] Heroes={"Bruna","Rolo","Numa","Lila","Kiro","Yuna","Taro"};
        private struct Pose { public Vector3 P,S; public Quaternion Q; }
        private const int StudioLayer=29;
        private GameObject _studio;
        private Transform _body;
        private RenderTexture _target;
        private Material _material;
        private Mesh _mesh;
        private Camera _lens;
        private Transform[] _joints;
        private Pose[] _frames;
        private int _idle,_wave;
        private float _yaw=-12f,_time;
        internal int Hero { get; private set; } = -1;

        private static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());

        internal void Equip(int hero)
        {
            hero=Mathf.Clamp(hero,0,Heroes.Length-1);
            if(hero==Hero && Weapon<0) return;
            var data=Resources.Load<TextAsset>("Flight/Deck"+Heroes[hero]);
            if(data==null) throw new InvalidDataException("Falta pieza de cubierta "+Heroes[hero]);
            using var reader=new BinaryReader(new MemoryStream(data.bytes,false));
            if(reader.ReadUInt32()!=0x31494C41) throw new InvalidDataException("Formato de tripulante incorrecto");
            int nv=reader.ReadInt32(),ni=reader.ReadInt32(),nj=reader.ReadInt32();
            _idle=reader.ReadInt32();_wave=reader.ReadInt32();
            var vertices=new Vector3[nv];var normals=new Vector3[nv];var colors=new Color32[nv];
            var weights=new BoneWeight[nv];var indices=new int[ni];
            for(int i=0;i<nv;i++)
            {
                vertices[i]=V(reader);normals[i]=V(reader);
                colors[i]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
                int a=reader.ReadByte(),b=reader.ReadByte();
                float w=reader.ReadUInt16()/65535f;
                weights[i]=new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-w,weight1=w};
            }
            for(int i=0;i<ni;i++) indices[i]=reader.ReadUInt16();
            var frames=new Pose[nj*(_idle+_wave)];
            for(int i=0;i<frames.Length;i++)
            {
                frames[i].P=V(reader);
                frames[i].Q=new Quaternion(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                frames[i].S=V(reader);
            }
            Resources.UnloadAsset(data);
            BeginModel();
            // BeginModel releases the previous model, including its poses.
            _frames=frames;
            Weapon=-1;
            _body=new GameObject(Heroes[hero]).transform;_body.gameObject.layer=StudioLayer;
            _body.SetParent(_studio.transform,false);
            var skin=_body.gameObject.AddComponent<SkinnedMeshRenderer>();
            _joints=new Transform[nj];
            var bind=new Matrix4x4[nj];
            for(int i=0;i<nj;i++)
            {
                bind[i]=Matrix4x4.identity;
                _joints[i]=new GameObject("Joint "+i).transform;
                _joints[i].SetParent(_body,false);
            }
            _mesh=new Mesh{name=Heroes[hero],vertices=vertices,normals=normals,colors32=colors,
                triangles=indices,bindposes=bind,boneWeights=weights};
            _mesh.RecalculateBounds();
            // A square viewport must also fit the tail during a full turn and the greeting.
            _lens.aspect=1f;
            float radiusSquared=0f;
            foreach(var v in vertices)
                radiusSquared=Mathf.Max(radiusSquared,v.x*v.x+v.z*v.z);
            _lens.orthographicSize=Mathf.Max(Mathf.Sqrt(radiusSquared),_mesh.bounds.size.y*.62f);
            _lens.transform.localPosition=new Vector3(0,_mesh.bounds.center.y,7f);
            skin.bones=_joints;skin.rootBone=_body;skin.sharedMesh=_mesh;skin.sharedMaterial=_material;
            skin.localBounds=new Bounds(Vector3.up*1.5f,Vector3.one*8);
            skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.receiveShadows=false;
            _time=0;Hero=hero;Animate(0);
            _studio.SetActive(isActiveAndEnabled);
        }

        internal int Weapon { get; private set; } = -1;
        internal string WeaponTitle { get; private set; }
        internal string WeaponDetails { get; private set; }
        private float _pitch;
        private byte[] _arsenal;
        private void BeginModel()
        {
            if(_studio==null)
            {
                _studio=new GameObject("Estudio de Alisios");
                _studio.transform.position=new Vector3(0,4000,0);
                _material=new Material(Resources.Load<Shader>("Flight/DeckSkin"));
                var cameraRoot=new GameObject("Retrato 3D");
                cameraRoot.transform.SetParent(_studio.transform,false);
                _lens=cameraRoot.AddComponent<Camera>();
                _lens.cullingMask=1<<StudioLayer;
                _lens.clearFlags=CameraClearFlags.SolidColor;
                _lens.backgroundColor=Color.clear;
                _lens.orthographic=true;_lens.nearClipPlane=.2f;_lens.farClipPlane=14f;
                _lens.depth=-60;_lens.allowHDR=false;
                _lens.transform.localRotation=Quaternion.Euler(0,180,0);
                int size=Application.isMobilePlatform ? 576 : 800;
                _target=new RenderTexture(size,size,24,RenderTextureFormat.ARGB32);
                RestorePortrait();
                var display=GetComponent<RawImage>();
                display.uvRect=new Rect(0,0,1,1);display.raycastTarget=true;
            }
            if(_body!=null) { _body.gameObject.SetActive(false);Destroy(_body.gameObject);Destroy(_mesh); }
            _pitch=0;
            _yaw=-12;
            _frames=null;
            _joints=null;
        }

        internal void InspectWeapon(int slot)
        {
            if (slot<0 || slot>=15) throw new System.ArgumentOutOfRangeException(nameof(slot));
            if (Weapon==slot) return;
            if (_arsenal==null)
            {
                var data=Resources.Load<TextAsset>("Flight/Arsenal");
                if (data==null) throw new InvalidDataException("Falta el arsenal de cubierta");
                _arsenal=data.bytes;
                Resources.UnloadAsset(data);
            }
            using var r=new BinaryReader(new MemoryStream(_arsenal,false));
            if (r.ReadUInt32()!=0x314D5241) throw new InvalidDataException("Formato de arsenal");
            int offset=0;
            for (int i=0;i<15;i++)
            {
                int at=r.ReadInt32();
                string title=r.ReadString(), info=r.ReadString();
                if (slot!=i) continue;
                offset=at;
                WeaponTitle=title; WeaponDetails=info;
            }
            r.BaseStream.Position+=offset;
            int count=r.ReadInt32(), length=r.ReadInt32();
            var vertices=new Vector3[count]; var normals=new Vector3[count];
            var colors=new Color32[count]; var indices=new int[length];
            for (int i=0;i<count;i++)
            {
                vertices[i]=V(r); normals[i]=V(r);
                colors[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
            }
            for (int i=0;i<length;i++) indices[i]=r.ReadUInt16();
            BeginModel();
            _body=new GameObject(WeaponTitle).transform;
            _body.gameObject.layer=StudioLayer;
            _body.SetParent(_studio.transform,false);
            _mesh=new Mesh{name=WeaponTitle,vertices=vertices,normals=normals,colors32=colors,triangles=indices};
            _mesh.RecalculateBounds();
            _body.gameObject.AddComponent<MeshFilter>().sharedMesh=_mesh;
            var display=_body.gameObject.AddComponent<MeshRenderer>();
            display.sharedMaterial=_material;
            display.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            display.receiveShadows=false;
            _lens.aspect=1;
            _lens.transform.localPosition=new Vector3(0,0,7);
            _lens.orthographicSize=Mathf.Max(.1f,_mesh.bounds.extents.magnitude*1.04f);
            _yaw=79f;_pitch=-8f;
            Hero=-1;Weapon=slot;
            _body.localRotation=Quaternion.Euler(_pitch,_yaw,0);
            _studio.SetActive(isActiveAndEnabled);
        }

        internal void SetZoom(bool large)
        {
            if(_body!=null) _body.localScale=Vector3.one*(large ? 1.32f : 1f);
        }
        public void OnDrag(PointerEventData data)
        {
            data.eligibleForClick=false;
            _yaw+=data.delta.x*490f/Mathf.Max(1,Screen.width);
            if (Weapon>=0) _pitch=Mathf.Clamp(_pitch-data.delta.y*240f/Mathf.Max(1,Screen.height),-85f,85f);
        }
        private void Update()
        {
            if (Weapon>=0) _body.localRotation=Quaternion.Euler(_pitch,_yaw,0);
            else if(Hero>=0) Animate(Time.unscaledDeltaTime);
        }
        private void Animate(float step)
        {
            _time=Mathf.Repeat(_time+step,12f);
            _body.localRotation=Quaternion.Euler(0,_yaw+Mathf.Sin(_time*Mathf.PI/6f)*9,0);
            float frame=Mathf.Repeat(_time*24f,_idle-1);
            float wave=Mathf.Clamp(_time*24,0,_wave-1.001f)+_idle;
            float weight=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(_time,(_wave-1)/24f-_time)*5));
            for(int j=0;j<_joints.Length;j++)
            {
                var p=Sample(j,frame);
                if(weight>0) p=Mix(p,Sample(j,wave),weight);
                _joints[j].localPosition=p.P;_joints[j].localRotation=p.Q;_joints[j].localScale=p.S;
            }
        }

        private Pose Sample(int j,float f)
        {
            int pos=(int)f*_joints.Length+j;
            return Mix(_frames[pos],_frames[pos+_joints.Length],f-(int)f);
        }
        private static Pose Mix(Pose a,Pose b,float t) => new Pose {
            P=Vector3.LerpUnclamped(a.P,b.P,t), Q=Quaternion.LerpUnclamped(a.Q,b.Q,t),
            S=Vector3.LerpUnclamped(a.S,b.S,t) };
        // Android can discard the render texture without disabling the component.
        // Clear a fresh target to transparent before the UI can sample it.
        private void RestorePortrait()
        {
            if (!isActiveAndEnabled || _lens==null || _target==null) return;
            var image=GetComponent<RawImage>();
            if (!_target.IsCreated())
            {
                image.enabled=false;
                image.texture=null;
                _lens.enabled=false;
                if (!_target.Create()) return;
                var previous=RenderTexture.active;
                try
                {
                    RenderTexture.active=_target;
                    GL.Clear(true,true,Color.clear);
                }
                finally { RenderTexture.active=previous; }
            }
            _lens.targetTexture=_target;
            _lens.enabled=true;
            image.texture=_target;
            image.enabled=true;
        }
        private void OnEnable()
        {
            RestorePortrait();
            if (_studio!=null) _studio.SetActive(true);
        }
        private void OnApplicationPause(bool paused)
        {
            if (!paused) RestorePortrait();
        }
        private void OnApplicationFocus(bool focused)
        {
            if (focused) RestorePortrait();
        }
        private void OnDisable()
        {
            // A RawImage can outlive its render texture when leaving the gallery.
            // Never submit the released target as an opaque black quad.
            var image=GetComponent<RawImage>();
            if (image!=null && image.texture==_target) { image.enabled=false; image.texture=null; }
            if (_studio!=null) _studio.SetActive(false);
            if (_lens!=null) _lens.targetTexture=null;
            if (_target!=null && _target.IsCreated()) _target.Release();
        }
        private void OnDestroy()
        {
            if(_lens!=null) _lens.targetTexture=null;
            if(_target!=null) { _target.Release();Destroy(_target); }
            if(_studio!=null) Destroy(_studio);
            if(_mesh!=null) Destroy(_mesh);
            if(_material!=null) Destroy(_material);
        }
    }
}
