// The floor round a breach: one thin sheet over the land, one small pattern picture (made in code by BreachFloorRules),
// read two or three times. Family 0 Ember: cracked crust with glowing seams. 1 Storm: glassy sand with branching burn
// marks. 2 Void: dark slabs that float a hand high over their shade. 3 Glass: frozen puddles in frost. The edge is ragged
// and fades into the land. Kept calm and no darker than mid stone, so the dark bodies of the swarm read on it.
Shader "NeonSyndicate/Breach Floor URP"
{
    Properties
    {
        _Pat("Pattern", 2D) = "gray" {}
        _Fl("Reach in metres, family, seed", Vector) = (9,0,0,0)
        _Mid("Middle in the world", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Pat_ST, _Fl, _Mid;
            CBUFFER_END
            TEXTURE2D(_Pat); SAMPLER(sampler_Pat);
            #include "LookCommon.hlsl"
            struct A { float4 p:POSITION; float3 n:NORMAL; };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float fog:TEXCOORD2; };
            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float2 p = i.ws.xz - _Mid.xz + _Fl.z;
                float r = length(i.ws.xz - _Mid.xz) / max(_Fl.x, 0.5);
                float4 t1 = SAMPLE_TEXTURE2D(_Pat, sampler_Pat, p / 5.0);
                float4 t2 = SAMPLE_TEXTURE2D(_Pat, sampler_Pat, p / 1.7 + 0.37);
                float edge = 1.0 - smoothstep(0.55, 1.0, r + (t1.b - 0.5) * 0.5);
                float cell = smoothstep(0.0, 0.1, edge - t1.g * 0.7 + 0.05);
                float3 col, e = 0;
                float alpha, smooth = 0.3;
                if (_Fl.y < 0.5)
                {
                    float seam = 1.0 - smoothstep(0.0, 0.10, t1.r), fine = 1.0 - smoothstep(0.0, 0.08, t2.r);
                    col = float3(0.075, 0.055, 0.05) * ((0.75 + 0.5 * t1.g) * (1.0 - 0.45 * fine) * (1.0 - 0.7 * seam));
                    e = float3(1.9, 0.42, 0.05) * (seam * seam * smoothstep(0.35, 0.6, t2.b) * (0.7 + 0.3 * sin(_Time.y * 1.3 + t1.g * 6.0)));
                    alpha = cell * 0.92;
                }
                else if (_Fl.y < 1.5)
                {
                    float burn = saturate(t1.a * smoothstep(0.3, 0.6, t1.b) + t2.a * 0.5 * smoothstep(0.5, 0.7, t1.b));
                    col = lerp(float3(0.16, 0.25, 0.25) * (0.85 + 0.3 * t2.b), float3(0.015, 0.02, 0.02), burn);
                    e = float3(0.2, 1.2, 1.1) * (pow(burn, 4.0) * 0.25);
                    alpha = edge * (0.6 + 0.4 * t2.b) * 0.9;
                    smooth = 0.85 * (1.0 - burn);
                }
                else if (_Fl.y < 2.5)
                {
                    // The slabs are read a hand higher along the line of sight, so they float over their shade.
                    float3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                    float lift = 0.10 + 0.015 * sin(_Time.y * 1.1);
                    float4 s1 = SAMPLE_TEXTURE2D(_Pat, sampler_Pat, (p + v.xz / max(v.y, 0.2) * lift) / 5.0);
                    float slab = smoothstep(0.10, 0.16, s1.r) * smoothstep(0.0, 0.1, edge - s1.g * 0.7 + 0.05);
                    col = lerp(float3(0.01, 0.005, 0.02), float3(0.085, 0.07, 0.12) * (0.75 + 0.5 * s1.g), slab);
                    e = float3(0.55, 0.2, 1.2) * ((1.0 - smoothstep(0.0, 0.25, t1.r)) * 0.5 * (1.0 - slab) * cell);
                    alpha = max(0.55 * edge * cell, slab);
                    smooth = 0.45;
                }
                else
                {
                    float puddle = smoothstep(0.45, 0.55, t1.b + (t2.b - 0.5) * 0.2), frost = smoothstep(0.36, 0.47, t1.b) * (1.0 - puddle);
                    float fine = 1.0 - smoothstep(0.0, 0.05, t2.r);
                    col = float3(0.10, 0.24, 0.40) * (0.85 + 0.3 * t2.g) + float3(0.35, 0.5, 0.6) * (fine * 0.5 * puddle);
                    col = lerp(col, float3(0.55, 0.68, 0.78), frost);
                    alpha = edge * max(max(puddle * 0.9, frost * 0.7), 0.18);
                    smooth = lerp(0.3, 0.92, puddle);
                }
                clip(alpha - 0.004);
                LookSurfaceData s;
                s.col = col;
                s.n = normalize(i.nw);
                s.smooth = smooth;
                s.metal = 0.0;
                s.ao = 1.0;
                s.height = 0.8;
                s.emission = e * LookEyeDim(0.8);
                half4 lit = LookLight(s, i.ws, i.pos, i.fog);
                return half4(lit.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
