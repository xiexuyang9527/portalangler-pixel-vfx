using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PortalAngler.PixelVfx.Editor
{
    public static class PixelVfxResourceBuilder
    {
        // Asset GUID survives moving the entire library to a different Assets folder.
        private const string AlphaShaderGuid = "f0e81176818f4ab6977fd35f243b5841";

        [MenuItem("PortalAngler/Ensure Chunky Pixel VFX Materials")]
        private static void Build() => EnsureMaterials();

        public static Material[] EnsureMaterials()
        {
            string shaderAsset = AssetDatabase.GUIDToAssetPath(AlphaShaderGuid);
            if (string.IsNullOrEmpty(shaderAsset))
                throw new InvalidOperationException("ChunkyPixelVfxAlpha.shader and its .meta must be imported together.");
            string shaders = Path.GetDirectoryName(shaderAsset).Replace('\\', '/');
            string resources = Path.GetDirectoryName(shaders).Replace('\\', '/') + "/Resources/PixelVfx/";
            var atlas = Require<Texture2D>(resources + "ChunkyPixelVfxAtlas.png");
            var beam = Require<Texture2D>(resources + "ChunkyPixelBeamTex.png");
            return new[]
            {
                Ensure(resources, "ChunkyPixelAlpha", Require<Shader>(shaderAsset), atlas),
                Ensure(resources, "ChunkyPixelAdditive", Require<Shader>(shaders + "/ChunkyPixelVfxAdditive.shader"), atlas),
                Ensure(resources, "ChunkyPixelBeam", Require<Shader>(shaders + "/ChunkyPixelBeam.shader"), beam)
            };
        }

        private static T Require<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing PixelVfx asset: " + path);

        private static Material Ensure(string folder, string name, Shader shader, Texture2D texture)
        {
            string path = folder + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat && mat.shader == shader && (!texture || mat.mainTexture == texture) && mat.enableInstancing) return mat;
            bool create = !mat;
            if (create) mat = new Material(shader) { name = name };
            else mat.shader = shader;
            if (texture) mat.mainTexture = texture;
            mat.enableInstancing = true;
            if (create) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }
    }
}
