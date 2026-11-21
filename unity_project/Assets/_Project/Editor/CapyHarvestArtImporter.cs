using UnityEditor;
using UnityEngine;

namespace CapyMergeDefense.EditorTools
{
    internal sealed class CapyHarvestArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/_Project/Resources/CapyHarvest/PixelFrog/", System.StringComparison.Ordinal) ||
                assetImporter is not TextureImporter texture)
                return;

            texture.mipmapEnabled = false;
            texture.filterMode = FilterMode.Point;
            texture.npotScale = TextureImporterNPOTScale.None;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.alphaIsTransparency = true;
        }
    }
}
