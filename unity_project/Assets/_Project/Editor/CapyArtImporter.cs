using UnityEditor;
using UnityEngine;

namespace CapyMergeDefense.EditorTools
{
    /// <summary>
    /// Enforces mobile-grade Android ASTC compression (ASTC_4x4 for crisp UI/heroes/VFX,
    /// ASTC_6x6 for large arenas/backdrops) and Android audio Streaming/Vorbis (BGM/Ambience)
    /// vs low-latency DecompressOnLoad/ADPCM (short SFX).
    /// </summary>
    internal sealed class CapyArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            bool v2 = assetPath.StartsWith("Assets/_Project/Resources/CapyV2/");
            bool story = assetPath.StartsWith("Assets/_Project/Resources/CapyStory/");
            bool legacy = assetPath.StartsWith("Assets/_Project/Resources/CapyArt/");
            if ((!v2 && !story && !legacy) || !(assetImporter is TextureImporter texture))
                return;

            texture.mipmapEnabled = false;
            texture.npotScale = TextureImporterNPOTScale.None;
            texture.wrapMode = TextureWrapMode.Clamp;

            bool highDetailAstc4x4 = false;

            if (story && assetPath.Contains("/Lodge/"))
            {
                bool background = assetPath.EndsWith("/Interior.png") || assetPath.EndsWith("/Winter.png") ||
                    assetPath.EndsWith("/FrostArena.png") || assetPath.EndsWith("/Jungle.png") || assetPath.EndsWith("/Desert.png") ||
                    assetPath.EndsWith("/ArenaFrost.png") || assetPath.EndsWith("/ArenaJungle.png") || assetPath.EndsWith("/ArenaDesert.png") ||
                    assetPath.EndsWith("/ArenaVolcano.png") || assetPath.EndsWith("/ArenaRuinsV4.png") || assetPath.EndsWith("/ArenaAstralV4.png") ||
                    assetPath.EndsWith("/TowersFrost.png") || assetPath.EndsWith("/TowersJungle.png");
                texture.alphaIsTransparency = !background;
                texture.maxTextureSize = background ? 2048 : 1024;
                texture.filterMode = FilterMode.Bilinear;
                highDetailAstc4x4 = !background;
            }
            else if (v2)
            {
                bool isArena = assetPath.Contains("/Arenas/");
                bool isFullBackdrop = assetPath.EndsWith("/HubBackdropV4.png") || assetPath.EndsWith("/HubBackdrop.png");
                bool isAnim = assetPath.Contains("/Anims/");
                bool isUiPanelOrBtn = assetPath.Contains("/UI/Panel") || assetPath.Contains("/UI/Btn") || assetPath.Contains("/UI/CardFrame");
                texture.alphaIsTransparency = !isArena && !isFullBackdrop;
                texture.maxTextureSize = isArena || isAnim || isFullBackdrop ? 2048 : 1024;
                highDetailAstc4x4 = !isArena && !isFullBackdrop;
                if (isUiPanelOrBtn)
                {
                    texture.textureType = TextureImporterType.Sprite;
                    texture.spriteImportMode = SpriteImportMode.Single;
                    texture.spritePixelsPerUnit = 100f;
                    texture.spriteBorder = assetPath.Contains("/UI/Btn")
                        ? new Vector4(44, 34, 44, 34)
                        : assetPath.Contains("/UI/CardFrame")
                            ? new Vector4(48, 48, 48, 48)
                            : new Vector4(52, 52, 52, 52);
                }
            }
            else
            {
                bool atlas = story && (assetPath.Contains("/Motion/") || assetPath.Contains("/Evolutions/"));
                bool animatedFrame = assetPath.Contains("/Units/") ||
                    (story && (assetPath.Contains("/Heroes/") || assetPath.Contains("/Enemies/")));
                bool isBrand = assetPath.Contains("/Brand/");
                texture.alphaIsTransparency = animatedFrame || atlas || isBrand;
                texture.maxTextureSize = atlas && assetPath.EndsWith("/mascot.png") ? 4096 : animatedFrame ? 512 : 2048;
                highDetailAstc4x4 = animatedFrame || isBrand;
            }

            TextureImporterPlatformSettings android = texture.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = texture.maxTextureSize;
            android.format = highDetailAstc4x4
                ? TextureImporterFormat.ASTC_4x4
                : TextureImporterFormat.ASTC_6x6;
            android.compressionQuality = 65;
            texture.SetPlatformTextureSettings(android);
        }

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/_Project/Resources/CapyAudio/") || !(assetImporter is AudioImporter audio))
                return;

            string file = System.IO.Path.GetFileName(assetPath).ToLowerInvariant();
            bool isLongLoop = file.StartsWith("bgm_") || file.StartsWith("amb_");

            audio.forceToMono = !isLongLoop;
            audio.loadInBackground = isLongLoop;

            AudioImporterSampleSettings settings = audio.defaultSampleSettings;
            if (isLongLoop)
            {
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.72f;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            }
            else
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.ADPCM;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            }
            audio.defaultSampleSettings = settings;

            AudioImporterSampleSettings androidSettings = settings;
            audio.SetOverrideSampleSettings("Android", androidSettings);
        }
    }
}
