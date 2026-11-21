using UnityEditor;
using UnityEngine;

namespace CapyMergeDefense.EditorTools
{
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

            if (story && assetPath.Contains("/Lodge/"))
            {
                bool background = assetPath.EndsWith("/Interior.png") || assetPath.EndsWith("/Winter.png") ||
                    assetPath.EndsWith("/FrostArena.png") || assetPath.EndsWith("/Jungle.png") || assetPath.EndsWith("/Desert.png") ||
                    assetPath.EndsWith("/ArenaFrost.png") || assetPath.EndsWith("/ArenaJungle.png") || assetPath.EndsWith("/ArenaDesert.png") ||
                    assetPath.EndsWith("/TowersFrost.png") || assetPath.EndsWith("/TowersJungle.png");
                texture.alphaIsTransparency = !background;
                texture.maxTextureSize = background ? 2048 : 1024;
                texture.filterMode = FilterMode.Bilinear;
            }
            else if (v2)
            {
                bool isArena = assetPath.Contains("/Arenas/");
                bool isAnim = assetPath.Contains("/Anims/");
                bool isUiPanelOrBtn = assetPath.Contains("/UI/Panel") || assetPath.Contains("/UI/Btn") || assetPath.Contains("/UI/CardFrame");
                texture.alphaIsTransparency = !isArena;
                texture.maxTextureSize = isArena || isAnim ? 2048 : 1024;
                if (isUiPanelOrBtn)
                {
                    texture.textureType = TextureImporterType.Sprite;
                    texture.spriteImportMode = SpriteImportMode.Single;
                    texture.spritePixelsPerUnit = 100f;
                    // Clean 9-slice insets for our 256px panels, pill buttons, and card frames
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
                texture.alphaIsTransparency = animatedFrame || atlas || assetPath.Contains("/Brand/");
                texture.maxTextureSize = atlas && assetPath.EndsWith("/mascot.png") ? 4096 : animatedFrame ? 512 : 2048;
            }

            TextureImporterPlatformSettings android = texture.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = texture.maxTextureSize;
            android.format = TextureImporterFormat.ASTC_6x6;
            texture.SetPlatformTextureSettings(android);
        }
    }
}
