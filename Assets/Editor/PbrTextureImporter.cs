using UnityEditor;
using UnityEngine;

namespace CozyCamper.Editor
{
    /// <summary>
    /// Automatically configures downloaded CC0 PBR textures under Assets/Resources/Realistic/Textures/
    /// so normal maps import as TextureImporterType.NormalMap with high-quality tiling & anisotropic filtering.
    /// </summary>
    public class PbrTextureImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("Resources/Realistic/Textures/")) return;

            var importer = (TextureImporter)assetImporter;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;

            if (assetPath.ToLowerInvariant().Contains("_normal"))
            {
                importer.textureType = TextureImporterType.NormalMap;
            }
            else
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
            }
        }
    }
}
