#ifndef PORTAL_ANGLER_CHUNKY_PIXEL_DEPTH
#define PORTAL_ANGLER_CHUNKY_PIXEL_DEPTH
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

float PixelDepthFade(float4 positionCS, float eyeDepth, float nearStart, float softDepth)
{
    // A viewmodel emitter already depth-tests against its own overlay. World decals and particles keep their near fade.
    if (softDepth < 0.0) return 1.0;
    float visibility = smoothstep(nearStart, 1.25, eyeDepth);
    // Ground decals intentionally meet the floor. URP also binds a 1x1 clear
    // texture for cameras without depth. Both cases keep their original opacity.
    if (softDepth < 0.5 || _CameraDepthTexture_TexelSize.z <= 1 || _CameraDepthTexture_TexelSize.w <= 1)
        return visibility;
    float raw = SampleSceneDepth(GetNormalizedScreenSpaceUV(positionCS));
    if (!(raw > 0.000001 && raw < 1.0))
        return visibility;
    float sceneEye = unity_OrthoParams.w > 0.5 ? LinearDepthToEyeDepth(raw) : LinearEyeDepth(raw, _ZBufferParams);
    return visibility * smoothstep(0.0, 0.28, sceneEye - eyeDepth);
}
#endif
