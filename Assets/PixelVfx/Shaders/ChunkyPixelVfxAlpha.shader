Shader "PortalAngler/ChunkyPixelVfxAlpha"
{
    Properties
    {
        [MainTexture][NoScaleOffset] _MainTex ("Four-frame pixel atlas", 2D) = "white" {}
        _PixelBand ("Row from bottom / inverse row count", Vector) = (19,0.05,0,0)
        [HideInInspector] _HollowFoam ("Hollow foam tint and opacity", Vector) = (0.88,0.96,1.0,0.76)
        [HideInInspector] _SoftDepthFade ("Soft intersection", Float) = 1
        [HideInInspector] _FineParticle ("Sample feathered silhouette", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+40" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex AtlasVertex
            #pragma fragment AtlasFragment
            #pragma multi_compile_instancing
            #define PIXEL_NEAR_START 0.32
            #include "ChunkyPixelAtlas.hlsl"
            ENDHLSL
        }
    }
}
