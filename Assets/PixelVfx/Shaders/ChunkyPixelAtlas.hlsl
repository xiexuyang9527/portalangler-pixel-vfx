#ifndef PORTAL_ANGLER_CHUNKY_PIXEL_ATLAS
#define PORTAL_ANGLER_CHUNKY_PIXEL_ATLAS
#include "ChunkyPixelDepth.hlsl"

TEXTURE2D(_MainTex);
SAMPLER(sampler_point_clamp);
SAMPLER(sampler_linear_clamp);
#if defined(UNITY_INSTANCING_ENABLED)
    UNITY_INSTANCING_BUFFER_START(PixelRows)
        UNITY_DEFINE_INSTANCED_PROP(float4, _PixelBand)
    UNITY_INSTANCING_BUFFER_END(PixelRows)
    #define PIXEL_BAND UNITY_ACCESS_INSTANCED_PROP(PixelRows, _PixelBand)
#else
    #define PIXEL_BAND _PixelBand
#endif
CBUFFER_START(UnityPerMaterial)
    float4 _PixelBand;
    float4 _HollowFoam;
    float _SoftDepthFade;
    float _FineParticle;
CBUFFER_END

struct AtlasInput
{
    float4 positionOS : POSITION;
    float2 uv : TEXCOORD0;
    half4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct AtlasOutput
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    half4 color : COLOR;
    half3 palette : TEXCOORD1;
    float eyeDepth : TEXCOORD2;
    UNITY_VERTEX_OUTPUT_STEREO
};

AtlasOutput AtlasVertex(AtlasInput IN)
{
    AtlasOutput o;
    UNITY_SETUP_INSTANCE_ID(IN);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 world = TransformObjectToWorld(IN.positionOS.xyz);
    o.positionCS = TransformWorldToHClip(world);
    o.eyeDepth = -TransformWorldToView(world).z;
    float2 band = PIXEL_BAND.xy;
    // Shuriken animates X. Keep both Y endpoints inside this renderer's row.
    o.uv = float2(IN.uv.x, (band.x + clamp(IN.uv.y, 0.001, 0.999)) * band.y);
    o.color = IN.color;
    // The hollow foam mesh marks its vertices with a negative V, outside the atlas.
    // Oil and mineral meshes retain their own atlas palette and alpha.
    o.palette.z = band.y > .99 && IN.uv.y < -.5 ? 1 : 0;
    o.palette.x = PIXEL_BAND.z;
    // White steam lifts the ash palette while dark oil smoke retains its charcoal ink.
    o.palette.y = PIXEL_BAND.w * smoothstep(0.72h, 0.92h, min(IN.color.r, min(IN.color.g, IN.color.b)));
    return o;
}

half4 AtlasFragment(AtlasOutput IN) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
    half4 texel = _FineParticle > .5 ? SAMPLE_TEXTURE2D(_MainTex, sampler_linear_clamp, IN.uv) :
        SAMPLE_TEXTURE2D(_MainTex, sampler_point_clamp, IN.uv);
    texel.rgb = lerp(texel.rgb, max(texel.r,max(texel.g,texel.b)).xxx, IN.palette.x);
    texel.rgb = lerp(texel.rgb, 0.70h + 0.30h * texel.rgb, IN.palette.y);
    texel = lerp(texel, _HollowFoam, IN.palette.z);
    clip(texel.a - .003h);
    texel.a *= PixelDepthFade(IN.positionCS, IN.eyeDepth, PIXEL_NEAR_START, _SoftDepthFade);
    return texel * IN.color;
}
#endif
