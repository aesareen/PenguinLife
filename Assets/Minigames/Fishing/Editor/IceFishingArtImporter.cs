using UnityEditor;
using UnityEngine;

namespace PenguinLife.IceFishing.EditorTools
{
    /// <summary>
    /// Makes every PNG in an "IceFishingArt" folder import as a crisp, transparent sprite
    /// (no compression, no mipmaps). Runs automatically when the art is imported.
    /// </summary>
    public class IceFishingArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/IceFishingArt/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = 2048;
        }

        [MenuItem("Penguin Life/Reimport Ice Fishing Art")]
        static void Reimport()
        {
            AssetDatabase.ImportAsset("Assets/PenguinLife/IceFishing/Resources/IceFishingArt",
                ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("Ice Fishing art reimported.");
        }
    }
}
