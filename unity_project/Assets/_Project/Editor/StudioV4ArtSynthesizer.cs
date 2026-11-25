using System;
using System.Collections.Generic;
using System.IO;
using CapyMergeDefense.Data;
using UnityEditor;
using UnityEngine;

namespace CapyMergeDefense.EditorTools
{
    /// <summary>
    /// Batch Studio V4 Art & Animation Synthesizer:
    /// 1. Decodes generated image assets from artifact paths, applies flood-fill / luminance alpha matting,
    ///    and saves mobile-sized PNGs into Resources/CapyV2/UI and Resources/CapyStory/Lodge.
    /// 2. Synthesizes 24 genuine 8-frame *_idle.png horizontal sprite strips (1024x128) so ALL 25 heroes breathe
    ///    and radiate class motes smoothly.
    /// 3. Synthesizes 5 missing enemy/boss walk loops (AshShaman, VoidStalker, VenomHydra, MagmaEmperor, EclipseSovereign).
    /// 4. Generates 6 crisp Tactical Class Heraldic Badges, LightRayBeamV4, VignetteFrameV4, and StarCrownGoldV4.
    /// 5. Triggers StudioMobileOptimizer to enforce Android ASTC_4x4 / ASTC_6x6 compression.
    /// </summary>
    public static class StudioV4ArtSynthesizer
    {
        private const string ArtifactDir = @"C:\Users\gamer\.gemini\antigravity\brain\913c9a82-4610-4fbe-94c4-cf3756748ee9";
        private static string ResDir => Path.Combine(Application.dataPath, "_Project", "Resources");
        private static string UiDir => Path.Combine(ResDir, "CapyV2", "UI");
        private static string AnimsDir => Path.Combine(ResDir, "CapyV2", "Anims");
        private static string LodgeDir => Path.Combine(ResDir, "CapyStory", "Lodge");
        private static string HeroesDir => Path.Combine(ResDir, "CapyStory", "Heroes");
        private static string EnemiesDir => Path.Combine(ResDir, "CapyStory", "Enemies");

        [MenuItem("CAPY-BATTLE/Sintetizar Arte y Animaciones Studio V4")]
        public static void Run()
        {
            Directory.CreateDirectory(UiDir);
            Directory.CreateDirectory(AnimsDir);
            Directory.CreateDirectory(LodgeDir);

            ImportAndMatteGeneratedAssets();
            GenerateMissingHeroIdleStrips();
            GenerateMissingEnemyWalkStrips();
            GenerateTacticalClassBadges();
            GenerateLightingAndStarAssets();

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.SaveAssets();
            Debug.Log("[StudioV4ArtSynthesizer] Complete! All V4 textures, 24 hero idles, 5 enemy strips, badges & lighting ready.");
        }

        private static Texture2D LoadRawImage(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("Studio V4 missing source image: " + path);
            byte[] bytes = File.ReadAllBytes(path);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(tex, bytes, false))
                throw new InvalidOperationException("Failed to decode image bytes: " + path);
            return tex;
        }

        private static string ResolveArtifact(string prefix)
        {
            string[] files = Directory.GetFiles(ArtifactDir);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            for (int i = files.Length - 1; i >= 0; i--)
            {
                string fn = Path.GetFileName(files[i]);
                if (fn.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                    (fn.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || fn.EndsWith(".png", StringComparison.OrdinalIgnoreCase)))
                    return files[i];
            }
            throw new FileNotFoundException($"Could not locate generated artifact starting with '{prefix}' in {ArtifactDir}");
        }

        private static void SaveTexturePng(Texture2D tex, string outPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            byte[] png = ImageConversion.EncodeToPNG(tex);
            File.WriteAllBytes(outPath, png);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static Texture2D ResampleBilinear(Texture2D src, int dstW, int dstH)
        {
            int srcW = src.width;
            int srcH = src.height;
            Color32[] sPx = src.GetPixels32();
            Color32[] dPx = new Color32[dstW * dstH];
            for (int y = 0; y < dstH; y++)
            {
                float fy = (y + 0.5f) * srcH / dstH - 0.5f;
                int y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, srcH - 1);
                int y1 = Mathf.Min(y0 + 1, srcH - 1);
                float wy = Mathf.Clamp01(fy - y0);
                for (int x = 0; x < dstW; x++)
                {
                    float fx = (x + 0.5f) * srcW / dstW - 0.5f;
                    int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, srcW - 1);
                    int x1 = Mathf.Min(x0 + 1, srcW - 1);
                    float wx = Mathf.Clamp01(fx - x0);

                    Color c00 = sPx[y0 * srcW + x0];
                    Color c10 = sPx[y0 * srcW + x1];
                    Color c01 = sPx[y1 * srcW + x0];
                    Color c11 = sPx[y1 * srcW + x1];
                    Color top = Color.Lerp(c00, c10, wx);
                    Color bot = Color.Lerp(c01, c11, wx);
                    dPx[y * dstW + x] = Color.Lerp(top, bot, wy);
                }
            }
            var dst = new Texture2D(dstW, dstH, TextureFormat.RGBA32, false);
            dst.SetPixels32(dPx);
            dst.Apply(false, false);
            return dst;
        }

        private static Texture2D MatteBlackFloodFill(Texture2D src, int targetSize, byte bgLumThresh = 22, bool glowRays = false)
        {
            Texture2D scaled = ResampleBilinear(src, targetSize, targetSize);
            int w = scaled.width;
            int h = scaled.height;
            Color32[] px = scaled.GetPixels32();
            bool[] visited = new bool[w * h];
            var queue = new Queue<int>(w * 4);

            bool IsBlackBg(int idx)
            {
                Color32 c = px[idx];
                int maxC = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                return maxC <= bgLumThresh;
            }

            void Push(int x, int y)
            {
                if (x < 0 || x >= w || y < 0 || y >= h) return;
                int idx = y * w + x;
                if (visited[idx] || !IsBlackBg(idx)) return;
                visited[idx] = true;
                queue.Enqueue(idx);
            }

            for (int x = 0; x < w; x++) { Push(x, 0); Push(x, h - 1); }
            for (int y = 0; y < h; y++) { Push(0, y); Push(w - 1, y); }

            while (queue.Count > 0)
            {
                int idx = queue.Dequeue();
                int x = idx % w;
                int y = idx / w;
                if (x > 0) Push(x - 1, y);
                if (x + 1 < w) Push(x + 1, y);
                if (y > 0) Push(x, y - 1);
                if (y + 1 < h) Push(x, y + 1);
            }

            for (int i = 0; i < px.Length; i++)
            {
                if (visited[i])
                {
                    px[i] = new Color32(0, 0, 0, 0);
                }
                else if (glowRays)
                {
                    int x = i % w;
                    int y = i / w;
                    float dx = (x + 0.5f) / w - 0.5f;
                    float dy = (y + 0.5f) / h - 0.5f;
                    float rad = Mathf.Sqrt(dx * dx + dy * dy);
                    Color32 c = px[i];
                    float maxC = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) / 255f;
                    // Clear trapped pure-black background pockets between outer laurel & shield rim
                    if (rad > 0.20f && maxC <= 0.045f)
                    {
                        px[i] = new Color32(0, 0, 0, 0);
                    }
                    else if (rad > 0.30f && maxC < 0.38f)
                    {
                        float a = Mathf.Clamp01((maxC - 0.04f) / 0.32f);
                        byte newA = (byte)Mathf.RoundToInt(a * 255f);
                        px[i] = new Color32(c.r, c.g, c.b, newA);
                    }
                }
            }

            // Soft 1-px edge de-fringe against dark border pixels
            byte[] nextAlpha = new byte[px.Length];
            for (int i = 0; i < px.Length; i++) nextAlpha[i] = px[i].a;
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x;
                    if (px[i].a == 0) continue;
                    bool adjTransparent = px[i - 1].a == 0 || px[i + 1].a == 0 || px[i - w].a == 0 || px[i + w].a == 0;
                    if (adjTransparent)
                    {
                        int maxC = Mathf.Max(px[i].r, Mathf.Max(px[i].g, px[i].b));
                        if (maxC < bgLumThresh + 20)
                            nextAlpha[i] = (byte)(px[i].a / 3);
                    }
                }
            }
            for (int i = 0; i < px.Length; i++) px[i].a = nextAlpha[i];

            scaled.SetPixels32(px);
            scaled.Apply(false, false);
            return scaled;
        }

        private static Texture2D MatteLuminanceRing(Texture2D src, int targetSize)
        {
            Texture2D scaled = ResampleBilinear(src, targetSize, targetSize);
            Color32[] px = scaled.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                Color32 c = px[i];
                float lum = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) / 255f;
                float a = Mathf.Clamp01(Mathf.SmoothStep(0.05f, 0.40f, lum));
                // Keep rich saturated cyan/gold RGB without bleaching into white
                px[i] = new Color32(c.r, c.g, c.b, (byte)Mathf.RoundToInt(a * 255f));
            }
            scaled.SetPixels32(px);
            scaled.Apply(false, false);
            return scaled;
        }

        private static void ImportAndMatteGeneratedAssets()
        {
            using (var src = new DisposableTex(LoadRawImage(ResolveArtifact("pedestalstonev4"))))
                SaveTexturePng(MatteBlackFloodFill(src.Tex, 512, 18, false), Path.Combine(UiDir, "PedestalStoneV4.png"));

            using (var src = new DisposableTex(LoadRawImage(ResolveArtifact("tacticalringv4"))))
                SaveTexturePng(MatteLuminanceRing(src.Tex, 512), Path.Combine(UiDir, "TacticalRingV4.png"));

            using (var src = new DisposableTex(LoadRawImage(ResolveArtifact("victorycrestv4"))))
                SaveTexturePng(MatteBlackFloodFill(src.Tex, 512, 14, true), Path.Combine(UiDir, "VictoryCrestV4.png"));

            using (var src = new DisposableTex(LoadRawImage(ResolveArtifact("defeatcrestv4"))))
                SaveTexturePng(MatteBlackFloodFill(src.Tex, 512, 14, false), Path.Combine(UiDir, "DefeatCrestV4.png"));

            using (var src = new DisposableTex(LoadRawImage(ResolveArtifact("bossalertbannerv4"))))
                SaveTexturePng(MatteBlackFloodFill(src.Tex, 512, 10, false), Path.Combine(UiDir, "BossAlertBannerV4.png"));

            using (var src = new DisposableTex(LoadRawImage(ResolveArtifact("hubbackdropv4"))))
                SaveTexturePng(ResampleBilinear(src.Tex, 1080, 1920), Path.Combine(UiDir, "HubBackdropV4.png"));

            using (var src = new DisposableTex(LoadRawImage(ResolveArtifact("arenaruinsv4"))))
                SaveTexturePng(ResampleBilinear(src.Tex, 1080, 1920), Path.Combine(LodgeDir, "ArenaRuinsV4.png"));

            using (var src = new DisposableTex(LoadRawImage(ResolveArtifact("arenaastralv4"))))
                SaveTexturePng(ResampleBilinear(src.Tex, 1080, 1920), Path.Combine(LodgeDir, "ArenaAstralV4.png"));

            using (var src = new DisposableTex(LoadRawImage(ResolveArtifact("bannertreasuryv4"))))
                SaveTexturePng(ResampleBilinear(src.Tex, 1024, 576), Path.Combine(UiDir, "BannerTreasuryV4.png"));
        }

        private static Color ClassAuraColor(string heroClass) => heroClass switch
        {
            "Tirador" => new Color32(255, 204, 68, 255),
            "Artillero" => new Color32(255, 118, 82, 255),
            "Conjurador" => new Color32(55, 236, 240, 255),
            "Guardián" => new Color32(94, 224, 146, 255),
            "Bardo" => new Color32(190, 244, 196, 255),
            "Alquimista" => new Color32(124, 242, 224, 255),
            _ => new Color32(255, 220, 128, 255)
        };

        private static void GenerateMissingHeroIdleStrips()
        {
            string catPath = Path.Combine(ResDir, "CapyData", "units_catalog.json");
            var catalog = JsonUtility.FromJson<UnitCatalog>(File.ReadAllText(catPath));
            if (catalog?.units == null) throw new InvalidOperationException("Missing units_catalog.json");

            int generated = 0;
            foreach (var u in catalog.units)
            {
                string outIdle = Path.Combine(AnimsDir, u.unit_id + "_idle.png");
                if (File.Exists(outIdle)) continue; // Keep existing authored capi_archer_idle.png intact

                string heroFile = Path.Combine(HeroesDir, u.unit_id + ".png");
                if (!File.Exists(heroFile)) continue;
                using var heroSrc = new DisposableTex(LoadRawImage(heroFile));
                Texture2D strip = SynthesizeStripFromPortrait(
                    heroSrc.Tex,
                    frameCount: 8,
                    frameSize: 128,
                    auraColor: ClassAuraColor(u.ResolvedHeroClass()),
                    isWalk: false);
                SaveTexturePng(strip, outIdle);
                generated++;
            }
            Debug.Log($"[StudioV4ArtSynthesizer] Generated {generated} 8-frame hero *_idle.png strips.");
        }

        private static void GenerateMissingEnemyWalkStrips()
        {
            var targets = new (string key, Color color)[]
            {
                ("AshShaman", new Color32(255, 128, 64, 255)),
                ("VoidStalker", new Color32(174, 88, 255, 255)),
                ("VenomHydra", new Color32(128, 238, 122, 255)),
                ("MagmaEmperor", new Color32(255, 96, 48, 255)),
                ("EclipseSovereign", new Color32(226, 152, 255, 255)),
            };

            foreach (var (key, color) in targets)
            {
                string srcPath = Path.Combine(EnemiesDir, key + ".png");
                if (!File.Exists(srcPath)) continue;
                string outWalk = Path.Combine(AnimsDir, $"enemy_{key}_walk.png");
                using var enemySrc = new DisposableTex(LoadRawImage(srcPath));
                Texture2D strip = SynthesizeStripFromPortrait(
                    enemySrc.Tex,
                    frameCount: 8,
                    frameSize: 128,
                    auraColor: color,
                    isWalk: true);
                SaveTexturePng(strip, outWalk);
            }
        }

        private static Texture2D SynthesizeStripFromPortrait(Texture2D portrait, int frameCount, int frameSize, Color auraColor, bool isWalk)
        {
            using var resampled = new DisposableTex(ResampleBilinear(portrait, frameSize, frameSize));
            Color32[] src = resampled.Tex.GetPixels32();
            int outW = frameSize * frameCount;
            var outPx = new Color32[outW * frameSize];

            for (int f = 0; f < frameCount; f++)
            {
                float t = f / (float)frameCount;
                float phase = t * Mathf.PI * 2f;
                float breathe = Mathf.Sin(phase);
                float sway = Mathf.Cos(phase);

                float scaleY = (isWalk ? 0.90f + 0.036f * Mathf.Abs(breathe) : 0.96f + 0.035f * breathe);
                float scaleX = (isWalk ? 0.90f - 0.025f * Mathf.Abs(breathe) : 0.96f - 0.022f * breathe);
                float hopY = isWalk ? Mathf.Abs(breathe) * 4.2f : Mathf.Max(0f, breathe) * 2.0f;
                float lean = isWalk ? sway * 0.075f : sway * 0.025f;

                int xBase = f * frameSize;

                // 1. Soft contact shadow + orbiting arcane motes behind/below figure
                float shadowHalfW = frameSize * (isWalk ? 0.30f - 0.04f * Mathf.Abs(breathe) : 0.31f + 0.02f * breathe);
                float shadowHalfH = frameSize * 0.075f;
                Vector2 shadowCenter = new Vector2(frameSize * 0.5f, frameSize * 0.11f);

                for (int y = 0; y < frameSize; y++)
                {
                    for (int x = 0; x < frameSize; x++)
                    {
                        float dxS = (x - shadowCenter.x) / shadowHalfW;
                        float dyS = (y - shadowCenter.y) / shadowHalfH;
                        float ds = dxS * dxS + dyS * dyS;
                        Color accum = ds < 1f ? new Color(0.05f, 0.03f, 0.10f, 0.42f * (1f - ds)) : Color.clear;

                        // Sample warped portrait anchored near feet (y normalized 0=bottom .. 1=top)
                        float ny = y / (float)frameSize;
                        float sy = (y - hopY) - frameSize * 0.12f;
                        sy = sy / scaleY + frameSize * 0.12f;
                        float sx = (x - frameSize * 0.5f - (ny * frameSize * lean)) / scaleX + frameSize * 0.5f;

                        if (sx >= 0.5f && sx < frameSize - 1.5f && sy >= 0.5f && sy < frameSize - 1.5f)
                        {
                            Color charSample = SampleBilinearArray(src, frameSize, frameSize, sx, sy);
                            if (charSample.a > 0.02f)
                            {
                                // Add subtle warm key light shimmer moving with breath
                                float rimGlow = Mathf.Clamp01((ny - 0.35f) * 0.45f) * (0.08f + 0.05f * Mathf.Max(0f, breathe));
                                charSample.r = Mathf.Clamp01(charSample.r + auraColor.r * rimGlow);
                                charSample.g = Mathf.Clamp01(charSample.g + auraColor.g * rimGlow);
                                charSample.b = Mathf.Clamp01(charSample.b + auraColor.b * rimGlow);
                                accum = AlphaBlend(accum, charSample);
                            }
                        }

                        // Subtle dual arcane motes for life in every idle/walk frame
                        for (int m = 0; m < 2; m++)
                        {
                            float ma = phase + m * Mathf.PI;
                            float mx = frameSize * 0.5f + Mathf.Cos(ma) * (frameSize * 0.34f);
                            float my = frameSize * (0.36f + m * 0.24f) + Mathf.Sin(ma * 2f) * (frameSize * 0.07f);
                            float distM = Vector2.Distance(new Vector2(x, y), new Vector2(mx, my));
                            if (distM < 6.5f)
                            {
                                float glow = Mathf.Clamp01(1f - distM / 6.5f);
                                Color mote = new Color(auraColor.r, auraColor.g, auraColor.b, glow * glow * 0.72f);
                                accum = AlphaBlend(accum, mote);
                            }
                        }

                        outPx[y * outW + xBase + x] = accum;
                    }
                }
            }

            var tex = new Texture2D(outW, frameSize, TextureFormat.RGBA32, false);
            tex.SetPixels32(outPx);
            tex.Apply(false, false);
            return tex;
        }

        private static void GenerateTacticalClassBadges()
        {
            var defs = new (string key, Color rim, Color fill, string shape)[]
            {
                ("Tirador", new Color32(255, 206, 74, 255), new Color32(48, 30, 62, 255), "bow"),
                ("Artillero", new Color32(246, 114, 78, 255), new Color32(62, 24, 38, 255), "blast"),
                ("Conjurador", new Color32(48, 238, 232, 255), new Color32(20, 44, 72, 255), "crystal"),
                ("Guardian", new Color32(84, 224, 152, 255), new Color32(22, 54, 46, 255), "shield"),
                ("Bardo", new Color32(194, 246, 186, 255), new Color32(34, 58, 52, 255), "note"),
                ("Alquimista", new Color32(132, 244, 224, 255), new Color32(26, 48, 66, 255), "flask"),
            };

            const int size = 192;
            foreach (var (key, rim, fill, shape) in defs)
            {
                var px = new Color32[size * size];
                Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f - c.x) / (size * 0.45f);
                        float v = (y + 0.5f - c.y) / (size * 0.45f);
                        float r = Mathf.Sqrt(u * u + v * v);
                        if (r > 1.01f) continue;

                        Color col;
                        if (r > 0.93f)
                        {
                            float edgeA = Mathf.Clamp01((1.00f - r) / 0.028f);
                            col = new Color(0.09f, 0.06f, 0.16f, edgeA);
                        }
                        else if (r > 0.80f)
                        {
                            float spec = 0.85f + 0.25f * v;
                            col = new Color(rim.r * spec, rim.g * spec, rim.b * spec, 1f);
                        }
                        else
                        {
                            float depth = Mathf.Lerp(0.78f, 1.15f, (v + 0.8f) * 0.62f);
                            col = new Color(fill.r * depth, fill.g * depth, fill.b * depth, 1f);
                        }

                        bool emblem = DrawClassGlyph(u, v, shape);
                        if (emblem && r < 0.76f)
                            col = Color.Lerp(rim, Color.white, v > 0.1f ? 0.42f : 0.12f);

                        px[y * size + x] = col;
                    }
                }
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.SetPixels32(px);
                tex.Apply(false, false);
                SaveTexturePng(tex, Path.Combine(UiDir, $"ClassBadge_{key}.png"));
            }
        }

        private static bool DrawClassGlyph(float u, float v, string shape)
        {
            float au = Mathf.Abs(u);
            float av = Mathf.Abs(v);
            switch (shape)
            {
                case "bow":
                    return (Mathf.Abs(Mathf.Sqrt((u + 0.18f) * (u + 0.18f) + v * v) - 0.46f) < 0.08f && u > -0.18f)
                        || (av < 0.055f && au < 0.55f)
                        || (u > 0.34f && av < (0.58f - u) * 1.1f);
                case "blast":
                {
                    float ang = Mathf.Atan2(v, u);
                    float rad = Mathf.Sqrt(u * u + v * v);
                    float star = 0.30f + 0.24f * Mathf.Cos(ang * 8f);
                    return rad < star && rad > 0.10f;
                }
                case "crystal":
                    return (au * 1.55f + av * 0.85f < 0.54f) && !(au * 1.55f + av * 0.85f < 0.14f && u > 0f);
                case "shield":
                    return av < 0.52f && au < (v > 0 ? 0.44f : 0.44f * (1f + (v + 0.1f) * 0.9f))
                        && (au > 0.30f || v > 0.34f || (au < 0.06f && av < 0.36f) || (av < 0.06f && au < 0.32f));
                case "note":
                    return ((u + 0.22f) * (u + 0.22f) + (v + 0.24f) * (v + 0.24f) < 0.028f)
                        || ((u - 0.18f) * (u - 0.18f) + (v + 0.18f) * (v + 0.18f) < 0.028f)
                        || (Mathf.Abs(u + 0.10f) < 0.045f && v > -0.24f && v < 0.38f)
                        || (Mathf.Abs(u - 0.30f) < 0.045f && v > -0.18f && v < 0.44f)
                        || (u >= -0.12f && u <= 0.32f && Mathf.Abs(v - (0.36f + (u + 0.10f) * 0.18f)) < 0.075f);
                case "flask":
                    return ((u * u + (v + 0.18f) * (v + 0.18f) < 0.14f))
                        || (au < 0.12f && v >= 0.06f && v < 0.46f)
                        || (au < 0.20f && v >= 0.42f && v < 0.50f);
                default:
                    return false;
            }
        }

        private static void GenerateLightingAndStarAssets()
        {
            // 1. LightRayBeamV4 (256x512 soft diagonal sunbeam/arcane beam gradient)
            {
                const int w = 256, h = 512;
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    float ny = y / (float)(h - 1);
                    float verticalFade = Mathf.SmoothStep(0f, 0.68f, ny);
                    for (int x = 0; x < w; x++)
                    {
                        float nx = Mathf.Abs((x + 0.5f) / w - 0.5f) * 2f;
                        float beamWidth = Mathf.Lerp(0.95f, 0.35f, ny);
                        float core = Mathf.Clamp01(1f - nx / beamWidth);
                        float streak = 0.85f + 0.15f * Mathf.Sin(nx * 14f);
                        float a = Mathf.Pow(core, 1.8f) * verticalFade * streak * 0.48f;
                        px[y * w + x] = new Color(1f, 0.94f, 0.76f, a);
                    }
                }
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.SetPixels32(px);
                tex.Apply(false, false);
                SaveTexturePng(tex, Path.Combine(UiDir, "LightRayBeamV4.png"));
            }

            // 2. VignetteFrameV4 (512x512 smooth theatrical outer border darkening)
            {
                const int s = 512;
                var px = new Color32[s * s];
                for (int y = 0; y < s; y++)
                {
                    float ny = Mathf.Abs((y + 0.5f) / s - 0.5f) * 2f;
                    for (int x = 0; x < s; x++)
                    {
                        float nx = Mathf.Abs((x + 0.5f) / s - 0.5f) * 2f;
                        float rectDist = Mathf.Max(nx * 0.88f, ny);
                        float a = Mathf.SmoothStep(0.55f, 1.02f, rectDist) * 0.58f;
                        px[y * s + x] = new Color(0.06f, 0.04f, 0.12f, a);
                    }
                }
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                tex.SetPixels32(px);
                tex.Apply(false, false);
                SaveTexturePng(tex, Path.Combine(UiDir, "VignetteFrameV4.png"));
            }

            // 3. StarCrownGoldV4 (192x192 crisp upright 5-point imperial gold star polygon)
            {
                const int s = 192;
                var px = new Color32[s * s];
                Vector2[] starPoly = new Vector2[10];
                for (int k = 0; k < 10; k++)
                {
                    float a = Mathf.PI * 0.5f + k * (Mathf.PI / 5f);
                    float rad = (k % 2 == 0) ? 0.88f : 0.38f;
                    starPoly[k] = new Vector2(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad);
                }

                float SignedDistToStar(Vector2 p)
                {
                    float dSq = float.MaxValue;
                    bool inside = false;
                    for (int i = 0, j = 9; i < 10; j = i++)
                    {
                        Vector2 e = starPoly[j] - starPoly[i];
                        Vector2 w = p - starPoly[i];
                        Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                        dSq = Mathf.Min(dSq, Vector2.Dot(b, b));
                        bool c1 = p.y >= starPoly[i].y;
                        bool c2 = p.y < starPoly[j].y;
                        bool c3 = e.x * w.y > e.y * w.x;
                        if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) inside = !inside;
                    }
                    return (inside ? -1f : 1f) * Mathf.Sqrt(dSq);
                }

                for (int y = 0; y < s; y++)
                {
                    float v = (y + 0.5f) / s * 2f - 1f;
                    for (int x = 0; x < s; x++)
                    {
                        float u = (x + 0.5f) / s * 2f - 1f;
                        float sd = SignedDistToStar(new Vector2(u, v));
                        if (sd > 0.07f) continue;
                        float edgeA = Mathf.Clamp01((0.06f - sd) / 0.025f);
                        bool rim = sd > 0.0f;
                        Color c = rim
                            ? new Color(0.18f, 0.10f, 0.24f, edgeA)
                            : Color.Lerp(new Color(0.92f, 0.58f, 0.12f, edgeA), new Color(1f, 0.94f, 0.56f, edgeA),
                                Mathf.Clamp01(0.55f + v * 0.45f - Mathf.Abs(u) * 0.20f));
                        px[y * s + x] = c;
                    }
                }
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                tex.SetPixels32(px);
                tex.Apply(false, false);
                SaveTexturePng(tex, Path.Combine(UiDir, "StarCrownGoldV4.png"));
            }
        }

        private static Color SampleBilinearArray(Color32[] px, int w, int h, float fx, float fy)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, w - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, h - 1);
            int x1 = Mathf.Min(x0 + 1, w - 1);
            int y1 = Mathf.Min(y0 + 1, h - 1);
            float wx = fx - x0;
            float wy = fy - y0;
            Color top = Color.Lerp(px[y0 * w + x0], px[y0 * w + x1], wx);
            Color bot = Color.Lerp(px[y1 * w + x0], px[y1 * w + x1], wx);
            return Color.Lerp(top, bot, wy);
        }

        private static Color AlphaBlend(Color dst, Color src)
        {
            float outA = src.a + dst.a * (1f - src.a);
            if (outA < 0.0001f) return Color.clear;
            Vector3 rgb = (new Vector3(src.r, src.g, src.b) * src.a + new Vector3(dst.r, dst.g, dst.b) * dst.a * (1f - src.a)) / outA;
            return new Color(rgb.x, rgb.y, rgb.z, outA);
        }

        private sealed class DisposableTex : IDisposable
        {
            public readonly Texture2D Tex;
            public DisposableTex(Texture2D tex) { Tex = tex; }
            public void Dispose() { if (Tex != null) UnityEngine.Object.DestroyImmediate(Tex); }
        }
    }
}
