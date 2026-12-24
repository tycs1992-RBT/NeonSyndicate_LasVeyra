// Look Revamp fire, smoke and dust: every puff is a small rolling cloud that tears open as it ages. Fire burns from
// yellow through orange into dark soot, smoke and dust are lit by the sun and the sky, and both melt softly into
// whatever they touch instead of being cut off flat at the ground.
Shader "NeonSyndicate/Look Flame"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (1,1,1,1)
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
        _Hot("Fire (1) or smoke (0)", Range(0,1)) = 1
        _Bright("Brightness of the fire", Range(0,8)) = 1.05
        _Soft("Softness against solid things in metres", Range(0.02,3)) = 0.7
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+30" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Flame"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _BaseMap_ST;
            float _Hot, _Bright, _Soft;
            CBUFFER_END
            #include "LookCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            // uv: the quad, how old the puff is (0 to 1), and a number of its own.
            struct A { float4 p : POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; float3 ws : TEXCOORD1; float fog : TEXCOORD2; };
            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.c = i.c;
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float2 q = i.uv.xy * 2.0 - 1.0;
                float age = saturate(i.uv.z), own = i.uv.w;
                // Fire stands upright and narrows to a tongue at the top; smoke and dust stay round.
                float taper = q.x * (1.0 + _Hot * 0.75 * saturate(q.y * 0.5 + 0.5));
                float r2 = taper * taper + q.y * q.y;
                clip(1.0 - r2);
                float s0, c0;
                sincos(own * 6.283 + age * (own - 0.5) * 2.0, s0, c0);
                float2 w = lerp(float2(q.x * c0 - q.y * s0, q.x * s0 + q.y * c0), float2(q.x * 1.25, q.y * 0.55 - age * 1.5), _Hot);
                float4 a = LookN(float3(w * 0.21 + own * 3.7, age * 0.22 + own * 5.1));
                float4 b = LookN(float3(w * 0.55 + a.rg * 0.10 + own * 9.3, age * 0.45 + own * 2.3));
                float rough = a.r * 0.62 + b.r * 0.42 + b.b * 0.18;
                float body = 1.0 - r2;
                float dens = saturate((body * 1.25 + rough * lerp(0.95, 1.35, _Hot) - lerp(0.28, 0.62, _Hot) - age * lerp(0.55, 0.80, _Hot)) * lerp(1.7, 1.45, _Hot)) * smoothstep(0.0, lerp(0.25, 0.7, _Hot), body);
                float dist = length(GetCameraPositionWS() - i.ws);
                float gap = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)), _ZBufferParams) - i.pos.w;
                float alpha = dens * saturate(i.c.a * _BaseColor.a) * saturate(gap / _Soft) * saturate((dist - 0.25) / 1.1);
                // The puff as a round thing: its own soft light and shade.
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz, back = UNITY_MATRIX_V[2].xyz;
                float3 n = normalize(right * (q.x + b.g * 0.5) + up * (q.y + b.a * 0.5) + back * sqrt(saturate(1.05 - r2)));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float wrap = saturate(dot(n, sun.direction) * 0.55 + 0.45), thru = pow(saturate(dot(-back, sun.direction)), 4.0) * (1.0 - dens) * 1.6;
                float3 light = SampleSH(n) * lerp(0.75, 1.0, saturate(n.y * 0.5 + 0.5)) + sun.color * sun.shadowAttenuation * (wrap * wrap + thru) * 0.62;
                float3 paint = i.c.rgb * _BaseColor.rgb;
                float3 smoke = paint * light * lerp(0.72, 1.12, saturate(0.5 + rough));
                // Fire: hot in the middle and when young, soot at the torn edge and when old.
                float heat = saturate(dens * 1.05 + rough * 0.40 - age * 1.05 - r2 * 0.22) * _Hot;
                float3 deep = paint * paint * float3(1.0, 0.45, 0.40), mid = paint * 1.15, core = lerp(paint, paint * float3(1.0, 1.55, 2.3), 0.62) * 1.75;
                float3 fire = lerp(deep * 0.6, mid, smoothstep(0.10, 0.48, heat));
                fire = lerp(fire, core, smoothstep(0.48, 0.95, heat)) * _Bright * smoothstep(0.02, 0.22, heat) * LookEyeDim(0.5);
                float3 soot = float3(0.045, 0.040, 0.038) * (light + 0.25);
                float3 col = lerp(smoke, soot + fire, _Hot);
                col = LookFog(col, i.ws, i.fog);
                // The hot middle covers what is behind it almost whole: over pale stone and a bright sky a thin fire came out as cream.
                float cover = alpha * lerp(1.0, lerp(0.70, 0.90, saturate(heat * 1.6)), _Hot);
                return half4(col * alpha, cover);
            }
            ENDHLSL
        }
    }
}
