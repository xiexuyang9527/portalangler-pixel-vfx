using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PortalAngler.PixelVfx.Editor;

public static class BuildPixelVfxShowcase
{
    [MenuItem("PortalAngler/Build Standalone Showcase Scene")]
    public static void Run()
    {
        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        if (!rp) throw new InvalidOperationException("URP asset failed to load.");
        rp.supportsCameraDepthTexture = true;
        EditorUtility.SetDirty(rp);
        GraphicsSettings.defaultRenderPipeline = rp;
        QualitySettings.renderPipeline = rp;
        foreach (var m in PixelVfxResourceBuilder.EnsureMaterials())
            if (!m || !m.mainTexture || ShaderUtil.ShaderHasError(m.shader))
                throw new InvalidOperationException("Invalid VFX material, texture, or shader: " + m);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cameraRoot = new GameObject("Showcase camera");
        cameraRoot.tag = "MainCamera";
        var camera = cameraRoot.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.036f,.056f,.092f);
        camera.fieldOfView = 42f;
        cameraRoot.transform.position = new Vector3(3.1f, 2.6f, -6.5f);
        cameraRoot.transform.LookAt(new Vector3(0,.8f,0));
        var unit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        unit.name = "Neutral stage";
        unit.transform.localScale = new Vector3(4.5f,.08f,4.5f);
        unit.transform.position = new Vector3(0,-.085f,0);
        const string matPath = "Assets/Showcase/Stage.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!mat)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetColor("_BaseColor", new Color(.095f,.14f,.20f));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        unit.GetComponent<Renderer>().sharedMaterial = mat;
        new GameObject("Looped showcase").AddComponent<PixelVfxShowcase>();
        const string path = "Assets/Showcase/PixelVfxShowcase.unity";
        if (!EditorSceneManager.SaveScene(scene, path)) throw new InvalidOperationException("Scene save failed.");
        EditorBuildSettings.scenes = new[] {new EditorBuildSettingsScene(path, true)};
        AssetDatabase.SaveAssets();
        Debug.Log("PIXEL_VFX_SHOWCASE_IMPORT_OK");
    }
}
