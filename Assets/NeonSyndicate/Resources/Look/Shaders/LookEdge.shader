// Look Revamp: the old ward at the end of the world (LookEdgeWard.cs). Where someone comes near the border of the map,
// pointed scales of cut crystal grow up in the air before them, one after another, and sink again when they turn away.
// Everything is worked out here from metres on the wall, so the scales stand still while the sheet they are drawn on glides
// along with the player. The light is laid over the picture, never added to it, so it keeps its colour before a bright sky.
Shader "NeonSyndicate/Look Edge Ward"
{
    Properties
    {
        [MainColor] _BaseColor("Light", Color) = (0.2,0.93,0.86,1)
        _At("Nearest point of the wall, radius in metres", Vector) = (0,0,0,10)
        _Show("How far it has grown", Range(0,1)) = 0
        _Touch("Seconds since it was touched", Float) = 9
        _Half("Half the width of the map", Float) = 1600
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+4" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "EdgeWard"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _At;
            float _Show, _Touch, _Half;
            CBUFFER_END
            float _LookEye;
            struct A { float4 p : POSITION; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; };
            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                // One scale: metres wide, metres from row to row, and the circle its pointed arch is cut from.
                const float W = 2.3, H = 2.9, R = (H * H + W * W * 0.25) / W;
                float3 along = normalize(float3(UNITY_MATRIX_M._m00, 0.0, UNITY_MATRIX_M._m20));
                along *= along.x + along.z < 0.0 ? -1.0 : 1.0;
                float2 q = float2(dot(i.ws, along), i.ws.y);
                clip(_Half - abs(q.x));
                float px = max(fwidth(q.x), fwidth(q.y)) + 1e-5;
                // The row in front reaches up over the row behind it, half a scale beside it.
                float row = floor(q.y / H), fr = row - 1.0;
                float s0 = 0.5 * fmod(abs(fr), 2.0), s1 = 0.5 - s0;
                float c0 = floor(q.x / W + s0), c1 = floor(q.x / W + s1);
                float2 l0 = float2((q.x / W + s0 - c0 - 0.5) * W, q.y - fr * H), l1 = float2((q.x / W + s1 - c1 - 0.5) * W, q.y - row * H);
                float d = R - length(float2(abs(l0.x) + R - W * 0.5, l0.y - H)), e = abs(d);
                bool before = d > 0.0;
                float2 l = before ? l0 : l1, id = before ? float2(c0, fr) : float2(c1, row);
                float2 mid = float2((id.x + 0.5 - (before ? s0 : s1)) * W, (id.y + 1.1) * H);
                float roll = frac(sin(dot(id, float2(12.9898, 78.233))) * 43758.5453);
                // Every scale grows by itself, the ones next to the player first.
                float reach = length(mid - float2(dot(_At.xyz, along), _At.y)) / max(_At.w, 0.5);
                float grown = saturate((_Show * 1.3 - reach - (roll - 0.5) * 0.36) * 3.2);
                float wipe = grown * 1.2 - l.y / (2.0 * H);
                clip(min(wipe, grown - 0.004));
                // Cut faces: two sides that meet in a ridge and a bevel along the arch, each in one flat tone.
                float side = l.x > 0.0 ? 1.0 : 0.0, bevel = before && d < 0.30 ? 1.0 : 0.0;
                float face = lerp(lerp(0.55, 1.05, side), lerp(1.35, 0.35, side), bevel) * lerp(0.75, 1.2, roll);
                float rim = saturate((0.032 - e) / px + 0.5) * saturate(0.064 / px);
                float fold = saturate((0.011 - min(abs(l.x), before ? abs(d - 0.30) : 9.0)) / px + 0.5) * saturate(0.022 / px);
                float young = (1.0 - smoothstep(0.0, 0.05, wipe)) * step(grown, 0.98);
                float shade = before ? 0.0 : 1.0 - smoothstep(0.0, 0.45, e);
                // Light runs outwards from the player, slowly; a touch sends one quick ring.
                float wave = pow(saturate(0.5 + 0.5 * sin(reach * 9.0 - _Time.y * 1.9 + roll * 1.3)), 8.0) * saturate(1.25 - reach);
                float ring = _Touch < 1.4 ? exp(-pow((reach * _At.w - _Touch * 13.0) * 0.55, 2.0)) * saturate(1.0 - _Touch / 1.4) : 0.0;
                float gap = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)), _ZBufferParams) - i.pos.w;
                float foot = saturate(1.0 - gap / 0.45);
                float night = pow(max(_LookEye, 1.0), -0.75);
                float3 tint = _BaseColor.rgb;
                float body = saturate(0.17 + 0.17 * face + 0.30 * shade + 0.30 * wave + 0.45 * ring);
                float3 paint = tint * (0.30 * face * (1.0 - 0.75 * shade) + 0.85 * wave + 1.3 * ring);
                float light = saturate(max(max(rim, 0.55 * fold), max(young, foot)));
                float3 lit = lerp(tint, float3(1.0, 1.0, 1.0), 0.22) * (1.15 + 1.1 * ring + 0.5 * wave);
                float a = lerp(body, 0.92, light);
                float3 rgb = lerp(paint * body, lit * 0.92, light) * night;
                float keep = smoothstep(0.35, 1.4, length(_WorldSpaceCameraPos - i.ws)) * saturate(grown * 3.0);
                return half4(rgb * keep, a * keep);
            }
            ENDHLSL
        }
    }
}
