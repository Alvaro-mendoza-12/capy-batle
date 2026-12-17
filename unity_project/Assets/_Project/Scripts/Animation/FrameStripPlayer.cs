using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Animation
{
    /// <summary>
    /// True frame-by-frame horizontal sprite strip loader and UV animator.
    /// Zero per-frame GC allocations; every strip holds N uniform square frames (N x 1).
    /// </summary>
    public sealed class FrameStripLibrary
    {
        private const string AnimRoot = "CapyV2/Anims/";

        public sealed class Strip
        {
            public Texture2D Texture;
            public int FrameCount;
            public bool PixelArt;
        }

        private readonly Dictionary<string, Strip> _strips = new Dictionary<string, Strip>(32);

        public Strip Get(string key)
        {
            if (_strips.TryGetValue(key, out Strip cached)) return cached;
            Texture2D tex = Resources.Load<Texture2D>("Flight/Oscar/" + key);
            bool pixel = tex != null;
            if (!pixel) tex = Resources.Load<Texture2D>(AnimRoot + key);
            if (tex == null || tex.height <= 0)
            {
                _strips[key] = null;
                return null;
            }
            int frames = Mathf.Max(1, Mathf.RoundToInt(tex.width / (float)tex.height));
            var strip = new Strip { Texture = tex, FrameCount = frames, PixelArt = pixel };
            _strips[key] = strip;
            return strip;
        }

        public static void ApplyFrame(RawImage target, Strip strip, int frameIndex)
        {
            if (target == null || strip == null || strip.Texture == null) return;
            int idx = ((frameIndex % strip.FrameCount) + strip.FrameCount) % strip.FrameCount;
            float inv = 1f / strip.FrameCount;
            float pad = strip.PixelArt ? 0 : 0.65f / strip.Texture.width;
            Rect uv = new Rect(idx * inv + pad, 0f, inv - pad * 2f, 1f);
            if (target.texture != strip.Texture) target.texture = strip.Texture;
            if (target.uvRect != uv) target.uvRect = uv;
        }

        public static void ApplyIdle(RawImage target, Strip idle, Strip fallback, float seconds)
        {
            float t = Mathf.Repeat(seconds, 3.2f);
            int frame = idle?.PixelArt == true
                ? (t < .95f ? 0 : t < 1.09f ? 1 : t < 1.49f ? 2 : t < 2.11f ? 3 : t < 2.62f ? 4 : 5)
                : (idle != null && t > 3.06f ? 1 : 0);
            ApplyFrame(target, idle ?? fallback, frame);
        }

        public static void ApplyNormalized(RawImage target, Strip strip, float normalized01)
        {
            if (strip == null) return;
            int idx = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(normalized01) * strip.FrameCount), 0, strip.FrameCount - 1);
            ApplyFrame(target, strip, idx);
        }

        public static void ApplyLoop(RawImage target, Strip strip, float timeSeconds, float fps)
        {
            if (strip == null) return;
            int idx = Mathf.FloorToInt(timeSeconds * fps) % strip.FrameCount;
            ApplyFrame(target, strip, idx);
        }
    }
}
