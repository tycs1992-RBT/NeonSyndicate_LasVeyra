#ifndef NS_LOOK_PASSES
#define NS_LOOK_PASSES
// The shadow, depth and depth-normal passes every solid Look shader shares (the shader declares its own material block).
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
float3 _LightDirection;
float3 _LightPosition;
struct LookPassIn { float4 p:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct LookPassOut { float4 p:SV_POSITION; float3 n:TEXCOORD0; };

float4 LookShadowVert(LookPassIn i):SV_POSITION
{
    UNITY_SETUP_INSTANCE_ID(i);
    float3 ws = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n);
    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
        float3 l = normalize(_LightPosition - ws);
    #else
        float3 l = _LightDirection;
    #endif
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, l)));
}
half4 LookShadowFrag():SV_Target { return 0; }

float4 LookDepthVert(LookPassIn i):SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.p.xyz); }
half4 LookDepthFrag(float4 p:SV_POSITION):SV_Target { return p.z; }

LookPassOut LookDepthNormalsVert(LookPassIn i)
{
    LookPassOut o;
    UNITY_SETUP_INSTANCE_ID(i);
    o.p = TransformObjectToHClip(i.p.xyz);
    o.n = TransformObjectToWorldNormal(i.n);
    return o;
}
half4 LookDepthNormalsFrag(LookPassOut i, bool front:SV_IsFrontFace):SV_Target { return half4(normalize(i.n) * (front ? 1 : -1), 0); }
#endif
