using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        // One nine-slice per finish. Window size and text length never stretch the corner inlay.
        private enum Finish { Hull, Brass, Tile, Glass, Sun, Lagoon, Coral, Sea }
        private readonly Dictionary<Finish, Sprite> _enamel = new();

        private Sprite Enamel(Finish finish)
        {
            if (_enamel.TryGetValue(finish, out var cached)) return cached;
            const int size = 112, inset = 29;
            bool key = finish >= Finish.Sun;
            bool gilded = finish is Finish.Sun or Finish.Brass or Finish.Hull or Finish.Coral;
            Color baseCoat = finish switch
            {
                Finish.Hull => new Color32(12, 31, 54, 255),
                Finish.Brass => new Color32(20, 64, 83, 255),
                Finish.Tile => new Color32(20, 48, 73, 255),
                Finish.Glass => new Color32(18, 41, 64, 255),
                Finish.Sun => new Color32(255, 186, 48, 255),
                Finish.Lagoon => new Color32(5, 117, 125, 255),
                Finish.Coral => new Color32(205, 61, 43, 255),
                _ => new Color32(27, 86, 135, 255)
            };
            Color metal = gilded ? new Color32(253, 199, 108, 255) : new Color32(107, 187, 210, 255);
            Color light = finish == Finish.Sun ? new Color32(255, 239, 148, 255) : new Color32(207, 250, 255, 255);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Min(x, size-1-x) + .5f;
                float v = Mathf.Min(y, size-1-y) + .5f;
                float t = y / (size-1f);
                float r = key ? 18 : 22;
                float dx = Mathf.Max(0, r-u), dy = Mathf.Max(0, r-v);
                float edge = Mathf.Min(Mathf.Min(u,v), r - Mathf.Sqrt(dx*dx + dy*dy));
                float depth = key ? 7 : 2;
                float ridge = Mathf.Min(edge, y + .5f - depth);
                Color pigment = Color.Lerp(baseCoat * .85f, baseCoat, Mathf.SmoothStep(0,1,t));
                pigment = Color.Lerp(pigment,light,(key ? .16f : .075f)*t*t);
                if (ridge < 1.5f) pigment = Color.Lerp(baseCoat,Color.black,.45f);
                else if (ridge < (key ? 5 : 4))
                    pigment = Color.Lerp(pigment,metal, (gilded ? .77f : .32f) + t*.22f);
                else if (ridge < 7) pigment = Color.Lerp(baseCoat,light, t > .5f ? .32f : .05f);
                if (!key && finish != Finish.Glass && Mathf.Abs(u-15)+Mathf.Abs(v-15) < 5)
                    pigment = Color.Lerp(baseCoat,metal,.86f);
                pigment.a = Mathf.Clamp01(edge) * (finish == Finish.Glass ? .90f : .99f);
                pixels[x+y*size] = pigment;
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Esmalte " + finish, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            var sprite = Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,100,0,
                SpriteMeshType.FullRect,Vector4.one * inset);
            _enamel.Add(finish,sprite);
            return sprite;
        }

        private void ReleaseEnamel()
        {
            foreach (var sprite in _enamel.Values)
            {
                Destroy(sprite.texture);
                Destroy(sprite);
            }
            _enamel.Clear();
        }

        private static Finish FinishFor(string key) => key switch
        {
            "BtnGold" => Finish.Sun, "BtnJade" => Finish.Lagoon,
            "BtnCoral" => Finish.Coral, "TabInactive" => Finish.Glass, _ => Finish.Sea
        };

        private Image Glaze(Image face, Finish finish)
        {
            face.sprite = Enamel(finish);
            face.type = Image.Type.Sliced;
            face.color = Color.white;
            return face;
        }

        private Image Plaque(RectTransform rect, Finish finish) => Glaze(Surface(rect,Color.white),finish);

        // Crop within one atlas cell even for narrow cards. A small bleed prevents a
        // neighboring scene from appearing when Unity downsamples the canvas.
        private RawImage Postcard(Transform parent, string sheet, int columns, int rows, int index,
            Vector2 at, Vector2 size, FlightWeather.Sky? climate = null)
        {
            var frame = Rect("Ventana " + sheet, parent, at, size);
            frame.gameObject.AddComponent<RectMask2D>();
            var texture = FlightArt(sheet);
            var art = AddArt(Rect("Ilustración",frame,Vector2.zero,size),texture,Color.white);
            float aspect = (float)texture.width * rows / (texture.height * columns);
            float scale = size.x / size.y / aspect;
            float w = .975f * Mathf.Min(1,scale);
            float h = .975f * Mathf.Min(1,1 / scale);
            art.uvRect = new Rect((index%columns + .5f - .5f*w)/columns,
                (rows - 1 - index/columns + .5f - .5f*h)/rows, w/columns, h/rows);
            if (climate.HasValue)
            {
                var weather = Weather(frame,climate.Value);
                weather.rectTransform.localScale = Vector3.one * size.x / 1080;
            }
            return art;
        }

        private void CompassMark(Transform parent, Vector2 at, float side)
        {
            var compass = Rect("Estrella polar",parent,at,Vector2.one*side);
            compass.localRotation = Quaternion.Euler(0,0,45);
            var lozenge = compass.gameObject.AddComponent<Image>();
            lozenge.raycastTarget = false;
            lozenge.color = FlightSun;
            var center = Rect("Esmalte",compass,Vector2.zero,Vector2.one*(side*.69f)).gameObject.AddComponent<Image>();
            center.color = FlightInk;
            center.raycastTarget = false;
            var glint = Rect("Destello",compass,Vector2.zero,Vector2.one*(side*.34f)).gameObject.AddComponent<Image>();
            glint.color = Cream;
            glint.raycastTarget = false;
        }
    }
}
