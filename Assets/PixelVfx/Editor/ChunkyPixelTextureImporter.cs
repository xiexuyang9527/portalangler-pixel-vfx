using System;
using UnityEditor;
using UnityEngine;

namespace PortalAngler.PixelVfx.Editor
{
    internal sealed class ChunkyPixelTextureImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (assetPath.IndexOf("/PixelVfx/Resources/PixelVfx/", StringComparison.OrdinalIgnoreCase) < 0 ||
                !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return;

            var texture = (TextureImporter)assetImporter;
            texture.textureType = TextureImporterType.Default;
            texture.filterMode = FilterMode.Point;
            texture.mipmapEnabled = false;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.npotScale = TextureImporterNPOTScale.None;
            texture.alphaSource = TextureImporterAlphaSource.FromInput;
            texture.alphaIsTransparency = true;
            texture.wrapMode = assetPath.EndsWith("/ChunkyPixelBeamTex.png", StringComparison.OrdinalIgnoreCase)
                ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        }
    }
}
