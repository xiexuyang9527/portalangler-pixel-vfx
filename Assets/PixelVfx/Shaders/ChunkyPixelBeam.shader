Shader "PortalAngler/ChunkyPixelBeam"
{
    Properties
    {
        [MainTexture][NoScaleOffset] _MainTex ("Tiling hot core", 2D) = "white" {}
        _PixelGrid ("Texels per tile", Vector) = (64,16,0,0)
        _ScrollSpeed ("Tiles per second", Float) = 0.75
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "ChunkyPixelDepth.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_point_repeat);
            CBUFFER_START(UnityPerMaterial)
                float4 _PixelGrid;
                float _ScrollSpeed;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float eyeDepth : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes IN)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = TransformObjectToWorld(IN.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.eyeDepth = -TransformWorldToView(world).z;
                o.uv = IN.uv;
                o.color = IN.color;
                return o;
            }
            half4 Frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                float2 grid = max(_PixelGrid.xy, 1.0);
                float2 uv = floor(IN.uv * grid) / grid;
                uv.x += floor(_Time.y * _ScrollSpeed * grid.x) / grid.x;
                uv.y = clamp(uv.y, 0.0, 1.0 - 1.0 / grid.y);
                // Sample the middle of the chosen texel, including at the tile seam.
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_point_repeat, uv + 0.5 / grid) * IN.color;
                color.a *= PixelDepthFade(IN.positionCS, IN.eyeDepth, 0.28, 1.0);
                return color;
            }
            ENDHLSL
        }
    }
}
