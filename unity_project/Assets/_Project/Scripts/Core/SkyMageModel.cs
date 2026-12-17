using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CapyMergeDefense.Core
{
    // Local +Z is forward. The simulation moves the parent and owns the jump arc.
    internal sealed class SkyMageModel
    {
        private static readonly Color Gold = new Color32(255, 191, 61, 255);
        private static readonly Color Light = new Color32(255, 242, 190, 255);
        private static readonly Color Ink = new Color32(54, 29, 42, 255);
        private static readonly Color Leather = new Color32(100, 47, 31, 255);
        private static readonly Color[] Cloth =
        {
            new Color32(197, 44, 56, 255), new Color32(49, 85, 185, 255), new Color32(19, 143, 104, 255)
        };
        private static readonly Color[] Velvet =
        {
            new Color32(105, 21, 56, 255), new Color32(45, 35, 108, 255), new Color32(7, 76, 85, 255)
        };
        private static readonly Color[] Gem =
        {
            new Color32(255, 118, 31, 255), new Color32(93, 241, 255, 255), new Color32(177, 254, 79, 255)
        };

        private readonly Transform _body, _head, _hat, _cape, _tail, _staff, _crystal, _charm;
        private readonly Transform[] _hips = new Transform[2], _knees = new Transform[2],
            _arms = new Transform[2], _eyes = new Transform[2], _ears = new Transform[2];
        private readonly float _phase;
        private float _stride, _run, _air, _lastTime = -1;

        private static Transform Joint(Transform parent, string name, float x, float y, float z)
        {
            var obj = new GameObject(name) { layer = parent.gameObject.layer };
            var tr = obj.transform;
            tr.SetParent(parent, false);
            tr.localPosition = new Vector3(x, y, z);
            return tr;
        }

        // Shared surfaces of revolution, including tilted profiles for the floppy hat and brush.
        // Only the joints move. No vertex buffers or materials are made inside Pose().
        private static Mesh Lathe(string name, int sides, params Vector4[] rings)
        {
            var verts = new Vector3[sides * rings.Length];
            var indices = new List<int>((rings.Length - 1) * sides * 6);
            for (int j = 0; j < rings.Length; ++j)
            {
                var ring = rings[j]; // elevation, radius, horizontal offset, depth offset
                for (int i = 0; i < sides; ++i)
                {
                    int a = j * sides + i, b = j * sides + (i + 1) % sides;
                    float angle = i * (2 * Mathf.PI / sides);
                    verts[a] = new Vector3(ring.z + Mathf.Sin(angle) * ring.y, ring.x,
                        ring.w + Mathf.Cos(angle) * ring.y);
                    if (j + 1 == rings.Length) continue;
                    indices.Add(a); indices.Add(b); indices.Add(a + sides);
                    indices.Add(b); indices.Add(b + sides); indices.Add(a + sides);
                }
            }
            var mesh = new Mesh { name = name, vertices = verts };
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static Vector4 Ring(float y, float radius, float x = 0, float z = 0)
            => new Vector4(y, radius, x, z);

        private static readonly Mesh Round = Lathe("Pompón", 12, Ring(-.5f, 0), Ring(-.43f, .25f),
            Ring(-.25f, .43f), Ring(0, .5f), Ring(.25f, .43f), Ring(.43f, .25f), Ring(.5f, 0));
        private static readonly Mesh Head = Lathe("Mejillas", 20, Ring(-.284f, 0), Ring(-.265f, .19f),
            Ring(-.214f, .308f), Ring(-.128f, .38f), Ring(0, .376f), Ring(.145f, .325f),
            Ring(.232f, .22f), Ring(.25f, 0));
        private static readonly Mesh Crystal = Lathe("Cristal", 6, Ring(-.5f, 0),
            Ring(-.12f, .5f), Ring(.14f, .45f), Ring(.5f, 0));
        private static readonly Mesh Cone = Lathe("Sombrero de viaje", 20, Ring(0, .318f),
            Ring(.087f, .308f), Ring(.132f, .278f), Ring(.228f, .203f, -.02f, -.02f),
            Ring(.342f, .144f, -.064f, -.04f), Ring(.416f, .094f, -.139f, -.085f),
            Ring(.44f, .054f, -.218f, -.117f), Ring(.399f, .012f, -.316f, -.162f));
        private static readonly Mesh Mantle = Lathe("Manto", 16, Ring(-.435f, 0, 0, -.33f),
            Ring(-.435f, .334f, 0, -.319f), Ring(-.325f, .31f, 0, -.271f),
            Ring(-.12f, .255f, 0, -.202f), Ring(0, .198f, 0, -.096f), Ring(0, 0));
        private static readonly Mesh Brush = Lathe("Cola", 10, Ring(0, .045f), Ring(.19f, .11f, .082f),
            Ring(.325f, .12f, .122f), Ring(.424f, .095f, .13f));
        private static readonly Mesh Point = Lathe("Punta", 10, Ring(0, .5f), Ring(.32f, .414f), Ring(1, 0));

        private static Transform Shape(Transform parent, Mesh mesh, string name, Color color,
            float x, float y, float z, float w = 1, float h = 1, float d = 1)
        {
            var tr = Joint(parent, name, x, y, z);
            tr.localScale = new Vector3(w, h, d);
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = tr.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = SkyWorld.Paint(color);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return tr;
        }

        private static Transform Oval(Transform parent, string name, Color color, float x, float y, float z,
            float w, float h, float d) => Shape(parent, Round, name, color, x, y, z, w, h, d);

        public SkyMageModel(Transform parent, int role, bool fox)
        {
            int id = Mathf.Clamp(role, 0, 2);
            Color main = Cloth[id], dark = Velvet[id], jewel = Gem[id];
            Color fur = fox ? new Color32(242, 104, 37, 255) : new Color32(216, 137, 70, 255);
            Color muzzle = fox ? Light : new Color32(144, 76, 44, 255);
            _phase = Mathf.Repeat(parent.GetInstanceID() * .317f, 6.28f);
            _body = Joint(parent, "Pecho", 0, .312f, 0);
            Oval(_body, "Túnica", main, 0, .136f, 0, .592f, .546f, .49f);
            Oval(_body, "Fajín", Leather, 0, .089f, 0, .611f, .139f, .5f);
            Oval(_body, "Hebilla", Gold, 0, .089f, .251f, .128f, .1f, .038f);
            Oval(_body, "Cuello", dark, 0, .342f, 0, .656f, .182f, .557f);
            Oval(_body, "Ribete", Gold, 0, .307f, 0, .619f, .135f, .553f);
            Shape(_body, Crystal, "Broche", jewel, 0, .302f, .288f, .105f, .144f, .058f);

            _cape = Joint(_body, "Capa", 0, .34f, -.077f);
            // Nested hems and the kite-shaped guild badge face the chase camera.
            Shape(_cape, Mantle, "Forro", dark, 0, 0, 0, 1, 1, .5f);
            Shape(_cape, Mantle, "Bordado", Gold, 0, .019f, -.021f, 1.002f, 1, .5f);
            Shape(_cape, Mantle, "Sobrecapa", main, 0, .046f, -.044f, 1.004f, 1, .5f);
            var crest = Joint(_cape, "Brújula", 0, -.218f, -.327f);
            crest.localRotation = Quaternion.Euler(20, 0, 0);
            Shape(crest, Crystal, "Norte", Gold, 0, 0, 0, .118f, .284f, .048f);
            Shape(crest, Crystal, "Este", Gold, 0, 0, 0, .096f, .245f, .048f)
                .localRotation = Quaternion.Euler(0, 0, 90);
            Shape(crest, Crystal, "Núcleo", jewel, 0, 0, -.026f, .081f, .124f, .045f);
            // The small travel pack, flask and braided hem are visible over the shoulder.
            var pouch=Joint(_cape,"Bandolera",-.233f,-.254f,-.322f);
            pouch.localRotation=Quaternion.Euler(19,-16,-10);
            Oval(pouch,"Bolso",Leather,0,0,0,.244f,.23f,.127f);
            Oval(pouch,"Solapa",new Color32(189,93,42,255),0,.055f,-.031f,.232f,.134f,.11f);
            Oval(pouch,"Hebilla",Gold,0,.012f,-.09f,.053f,.054f,.013f);
            Oval(pouch,"Frasco",jewel,.097f,.082f,-.063f,.104f,.121f,.086f);
            Oval(pouch,"Tapón",Gold,.097f,.146f,-.065f,.071f,.045f,.061f);
            for(int j=0;j<7;j++)
            {
                float phi=(j-3)*.338f;
                Shape(_cape,Crystal,"Bordado",Gold,Mathf.Sin(phi)*.325f,-.336f,-.318f-.132f*Mathf.Cos(phi),.026f,.045f,.026f);
            }
            if (fox)
            {
                _tail = Joint(_body, "Cola del zorro", .125f, -.033f, -.215f);
                Shape(_tail, Brush, "Pelaje", fur, 0, 0, 0);
                Shape(_tail, Point, "Pincel", Light, .13f, .423f, 0, .191f, .21f, .191f);
            }

            _head = Joint(_body, "Cabeza", 0, .61f, .025f);
            Shape(_head, Head, "Cara", fur, 0, 0, 0, 1, 1, .862f);
            Oval(_head, "Hocico", muzzle, 0, -.099f, .298f, fox ? .315f : .385f, .257f, .223f);
            Oval(_head, "Trufa", Ink, 0, -.051f, .402f, .117f, .075f, .052f);
            Oval(_head, "Brillo", Light, -.022f, -.033f, .424f, .027f, .014f, .008f);
            Oval(_head, "Labio", Ink, 0, -.113f, .409f, .014f, .079f, .01f);
            for (int i = 0; i < 2; ++i)
            {
                int s = i * 2 - 1;
                _eyes[i] = Joint(_head, "Párpado", s * .188f, .01f, .275f);
                _eyes[i].localRotation = Quaternion.Euler(0, s * 24, 0);
                Oval(_eyes[i], "Ojo", Ink, 0, 0, 0, .088f, .123f, .046f);
                Oval(_eyes[i], "Destello", Color.white, -.013f, .022f, .021f, .029f, .032f, .009f);
                Oval(_head, "Rubor", new Color32(255, 137, 104, 255), s * .26f, -.068f, .235f, .122f, .048f, .027f)
                    .localRotation = Quaternion.Euler(0, s * 39, 0);
                Oval(_head, "Sonrisa", Ink, s * .032f, -.145f, .405f, .074f, .018f, .014f)
                    .localRotation = Quaternion.Euler(0, 0, s * 13);
                _ears[i] = Joint(_head, "Oreja", s * .328f, .118f, .055f);
                if (fox)
                {
                    Shape(_ears[i], Point, "Punta", fur, 0, 0, 0, .223f, .344f, .183f);
                    Shape(_ears[i], Point, "Interior", Light, 0, .013f, .044f, .166f, .213f, .124f);
                }
                else
                {
                    Oval(_ears[i], "Oreja redonda", fur, 0, .046f, 0, .20f, .214f, .122f);
                    Oval(_ears[i], "Interior", Leather, 0, .049f, .034f, .096f, .121f, .047f);
                }
                _hips[i] = Joint(parent, "Pierna", s * .135f, .298f, 0);
                Oval(_hips[i], "Calzón", dark, 0, -.057f, 0, .179f, .191f, .168f);
                _knees[i] = Joint(_hips[i], "Rodilla", 0, -.113f, 0);
                Oval(_knees[i], "Botín", Leather, 0, -.086f, 0, .168f, .173f, .162f);
                Oval(_knees[i], "Pata", muzzle, 0, -.113f, .039f, .186f, .144f, .252f);
                _arms[i] = Joint(_body, "Hombro", s * .247f, .264f, .014f);
                Oval(_arms[i], "Manga", dark, 0, -.1f, 0, .213f, .288f, .218f);
                Oval(_arms[i], "Puño", Gold, 0, -.177f, 0, .205f, .082f, .205f);
                Oval(_arms[i], "Mano", fur, 0, -.242f, 0, .154f, .158f, .157f);
            }

            _hat = Joint(_head, "Sombrero", 0, .228f, -.05f);
            Oval(_hat, "Ala dorada", Gold, 0, 0, 0, 1.025f, .074f, .914f);
            Oval(_hat, "Terciopelo", dark, 0, .012f, 0, 1.006f, .098f, .9f);
            Shape(_hat, Cone, "Copa", main, 0, .023f, 0);
            Oval(_hat, "Cinta", dark, 0, .108f, 0, .647f, .132f, .647f);
            Oval(_hat, "Galón", Gold, 0, .074f, 0, .663f, .04f, .663f);
            Shape(_hat, Crystal, "Insignia", Gold, 0, .122f, .323f, .159f, .192f, .076f);
            Shape(_hat, Crystal, "Gema", jewel, 0, .126f, .352f, .105f, .134f, .049f);
            for(int k=0;k<8;k++)
            {
                float a=k*.7854f;
                Shape(_hat,Crystal,"Luz del viajero",k%2==0 ? Gold : Light,Mathf.Sin(a)*.316f,.112f,Mathf.Cos(a)*.316f,.039f,.057f,.042f);
            }
            Shape(_hat,Crystal,"Pluma",jewel,.256f,.239f,-.187f,.074f,.333f,.034f).localRotation=Quaternion.Euler(0,0,-32);
            Shape(_hat,Crystal,"Pluma corta",Gold,.299f,.187f,-.184f,.061f,.216f,.041f).localRotation=Quaternion.Euler(0,0,-55);
            _charm = Joint(_hat, "Colgante", -.316f, .422f, -.162f);
            Oval(_charm, "Cordón", Gold, 0, -.067f, 0, .014f, .158f, .014f);
            Shape(_charm, Crystal, "Amuleto", Gold, 0, -.173f, 0, .094f, .166f, .094f);
            Shape(_charm, Crystal, "Piedra", jewel, 0, -.173f, -.024f, .07f, .123f, .064f);

            _staff = Joint(_arms[1], "Báculo", 0, -.245f, .032f);
            SkyWorld.Part(_staff, PrimitiveType.Cylinder, "Vara", new Vector3(0, .065f, 0),
                new Vector3(.046f, .393f, .046f), Leather);
            Oval(_staff, "Pomo", Gold, 0, -.315f, 0, .078f, .093f, .078f);
            Oval(_staff, "Florón", Gold, 0, .449f, 0, .178f, .114f, .178f);
            _crystal = Joint(_staff, "Foco", 0, .567f, 0);
            Shape(_crystal, Crystal, "Prisma", jewel, 0, 0, 0, .158f, .236f, .158f);
            Shape(_crystal, Crystal, "Luz", Light, 0, .011f, -.063f, .052f, .116f, .053f);
            Pose(0, false, false, 0, 0, 0);
        }

        internal void Pose(float time, bool moving, bool airborne, float cast, float talent, float hurt)
        {
            float dt = Mathf.Clamp(time - _lastTime, 0, .1f);
            _lastTime = time;
            _air = Mathf.MoveTowards(_air, airborne ? 1 : 0, 12 * dt);
            _run = Mathf.MoveTowards(_run, moving ? 1 : 0, 8 * dt);
            _stride += dt * 15.5f * _run;
            float t = time + _phase;
            float breath = Mathf.Sin(2.62f * t);
            float gait = _run * (1 - _air), step = Mathf.Sin(_stride) * gait;
            float lift = Mathf.Abs(step);
            float magic = Mathf.Sin(Mathf.PI * Mathf.Clamp01(talent / .45f));
            float reach = Mathf.Sin(Mathf.PI * Mathf.Clamp01(cast / .24f));
            float recoil = Mathf.Clamp01(hurt / .17f);
            float blink = Mathf.Clamp01((Mathf.Repeat(t, 3.59f) - 3.42f) / .17f);
            float eyelid = 1 - .93f * Mathf.Max(Mathf.Sin(blink * Mathf.PI), recoil);
            _body.localPosition = new Vector3(.018f * step, .312f + .009f * breath + .039f * lift, 0);
            _body.localRotation = Quaternion.Euler(9 * gait - 14 * recoil - 7 * magic,
                -10 * step - 16 * reach, 4 * step + 9 * recoil);
            _head.localRotation = Quaternion.Euler(-6 * gait + 2 * breath - 7 * magic,
                7 * step + 11 * reach, 3 * Mathf.Sin(1.7f * t) - 3 * step);
            _hat.localRotation = Quaternion.Euler(5 + 4 * lift + 8 * _air, 0, 6 + 3 * step);
            _charm.localRotation = Quaternion.Euler(16 * gait + 15 * _air, 0, 12 * breath + 24 * step);
            _cape.localRotation = Quaternion.Euler(8 + 27 * gait + 35 * _air + 17 * magic +
                (3 + 6 * _run) * Mathf.Sin(6 * t), 8 * step, 3 * step);
            if (_tail != null)
                _tail.localRotation = Quaternion.Euler(-79 + 17 * breath + 16 * lift, 9 * step, -22 + 12 * Mathf.Sin(5 * t));
            for (int i = 0; i < 2; ++i)
            {
                int sign = 2 * i - 1;
                float kick = Mathf.Max(0, Mathf.Cos(_stride) * sign) * gait;
                _hips[i].localRotation = Quaternion.Euler(38 * step * sign - 24 * kick - (21 + sign * 18) * _air, 0, 0);
                _knees[i].localRotation = Quaternion.Euler(51 * kick + (58 + sign * 19) * _air, 0, 0);
                _ears[i].localRotation = Quaternion.Euler(7 * breath + 13 * lift - 18 * recoil, 0, -sign * (26 + 4 * breath));
                _eyes[i].localScale = new Vector3(1, eyelid, 1);
            }
            _arms[0].localRotation = Quaternion.Euler(-13 - 39 * step - 19 * magic, 0,
                -16 - 31 * _air - 57 * magic - 15 * reach);
            float elbow = -38 + 14 * step - 42 * reach - 70 * magic;
            float spread = 28 + 13 * _air + 12 * magic;
            _arms[1].localRotation = Quaternion.Euler(elbow, 0, spread);
            _staff.localRotation = Quaternion.Inverse(_arms[1].localRotation) *
                Quaternion.Euler(8 + 5 * breath + 49 * reach - 14 * magic, 0, -13 + 3 * step);
            _crystal.localRotation = Quaternion.Euler(0, 104 * time + 180 * magic, 0);
            _crystal.localScale = Vector3.one * (1 + .08f * breath + .48f * reach + .78f * magic);
        }
    }
}
