using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private const int MotionFrames = 60;
        private const int MotionColumns = 10;
        private const int MotionRows = MotionFrames / MotionColumns;
        private static readonly Rect WholeImage = new Rect(0, 0, 1, 1);
        private Texture2D _archerShot;
        private Material _refugeWater;
        private RawImage _loadingArt;
        private CanvasGroup _loadingFade;
        private RectTransform _loading, _loadingProgress;
        private RectTransform _novvinWordmark, _novvinCrop;
        private int _loadedActors;
        private bool _studioSoundPlayed;
        private readonly Drift[] _motes = new Drift[28];
        private Texture2D _mistTexture;

        private struct Drift
        {
            public RawImage Image;
            public Vector2 At;
            public float Seed;
            public Color Tint;
            public bool Mist;
        }

        private static void MotionFrame(RawImage image, Texture2D atlas, int frame)
        {
            frame = Mathf.Clamp(frame, 0, MotionFrames - 1);
            int column = frame % MotionColumns;
            int row = MotionRows - 1 - frame / MotionColumns;
            float marginX = .55f / atlas.width;
            float marginY = .55f / atlas.height;
            Rect uv = new Rect(column / (float)MotionColumns + marginX, row / (float)MotionRows + marginY,
                1f / MotionColumns - marginX * 2, 1f / MotionRows - marginY * 2);
            if (image.texture != atlas) image.texture = atlas;
            if (image.uvRect != uv) image.uvRect = uv;
        }

        private static int LoopPose(float seconds, float duration)
        {
            return (int)(Mathf.Repeat(seconds, duration) * MotionFrames / duration);
        }

        private void AddWaterAndWind(RawImage background)
        {
            Shader shader = Resources.Load<Shader>(Story + "RefugeMotion");
            if (shader == null) return;
            _refugeWater = new Material(shader) { name = "Aguas de Junco · olas y viento" };
            background.material = _refugeWater;
        }

        private void CreateRefugeMotes()
        {
            const int size = 32;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * 16) / 16;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(210 * Mathf.Pow(Mathf.Clamp01(1 - distance), 1.9f)));
                }
            }
            _mistTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            _mistTexture.SetPixels32(pixels);
            _mistTexture.Apply(false, true);
            for (int i = 0; i < _motes.Length; i++)
            {
                bool mist = i < 16;
                float seed = i * .6180339f;
                Vector2 at = mist
                    ? new Vector2(280 + (i % 7) * 32, -200 - (i % 3) * 40)
                    : new Vector2(-478 + (i % 11) * 91, 250 - (i * 137 % 780));
                float radius = mist ? 121 + 10 * (i % 8) : 12 + (i % 5) * 3;
                _motes[i] = new Drift
                {
                    Image = AddArt(Rect(mist ? "Vapor" : "Luciérnaga", _juncoScenery, at, Vector2.one * radius),
                        _mistTexture, Color.clear),
                    At = at,
                    Seed = seed,
                    Tint = mist ? new Color(.91f, 1, .94f, .41f) : new Color(1, .91f, .55f, .91f),
                    Mist = mist
                };
            }
        }

        private void AnimateRefugeMotes(float time)
        {
            foreach (Drift mote in _motes)
            {
                if (mote.Image == null) continue;
                float age = Mathf.Repeat(time * (mote.Mist ? .24f : .18f) + mote.Seed, 1);
                float ripple = Mathf.Sin(age * Mathf.PI);
                float drift = Mathf.Sin(time * .95f + mote.Seed * 6.28f);
                float rise = mote.Mist ? 142 : 48;
                mote.Image.rectTransform.anchoredPosition = mote.At + new Vector2(drift * 22 - age * 45, age * rise);
                mote.Image.rectTransform.localScale = Vector3.one * (mote.Mist ? .47f + age * 1.5f : .61f + ripple * .58f);
                Color tint = mote.Tint;
                tint.a *= ripple * (mote.Mist ? 1 - age * .4f : ripple);
                mote.Image.color = tint;
            }
        }

        private void CreateLoadingScreen()
        {
            _loading = Rect("Carga de Aguas de Junco", _stage, Vector2.zero, _stage.sizeDelta);
            Texture2D art = StoryImage("Loading") ?? StoryImage("Refuge");
            _loadingArt = AddArt(Rect("Ilustración de carga", _loading, Vector2.zero, _stage.sizeDelta), art, art != null ? Color.white : Ink);
            FillPortraitViewport(_loadingArt.rectTransform, _loadingArt);
            _loadingArt.raycastTarget = true;
            _loadingFade = _loading.gameObject.AddComponent<CanvasGroup>();
            var logo = V2Tex("UI/GameLogo");
            if (logo != null)
                AddArt(Rect("Marca del juego", _loading, new Vector2(0, 591), new Vector2(843, 490)), logo, Color.white);
            else
                OutlinedTitle("Título", _loading, "CAPY-BATTLE", new Vector2(0, 690), new Vector2(988, 152), 114, Cream);
            var track = FramedPlate("Progreso de carga", _loading, new Vector2(0, -695), new Vector2(831, 128), Ink, PlumTrim);
            Label("Zona", track, "RUMBO A AGUAS DE JUNCO", new Vector2(0, 23), new Vector2(770, 53), 35, Cream, true);
            var rail = Rect("Carril", track, new Vector2(0, -31), new Vector2(711, 13));
            Surface(rail, DeepTeal);
            _loadingProgress = Rect("Avance", rail, new Vector2(-355.5f, 0), new Vector2(0, 13));
            _loadingProgress.pivot = new Vector2(0, .5f);
            Surface(_loadingProgress, Saffron);
            _loading.gameObject.SetActive(false);
        }

        private void PreloadAnimationAtlases()
        {
            if (_loadedActors < _catalogOrder.Count)
            {
                string id = _catalogOrder[_loadedActors++].unit_id;
                _stripLib.Get(id + "_attack");
                _stripLib.Get(id + "_walk");
                return;
            }
            _stripLib.Get("mascot_walk");
            _stripLib.Get("mascot_sleep");
            _stripLib.Get("mascot_play");
        }

        private void ReleaseMotion()
        {
            Destroy(_refugeWater);
            Destroy(_mistTexture);
        }
    }
}
