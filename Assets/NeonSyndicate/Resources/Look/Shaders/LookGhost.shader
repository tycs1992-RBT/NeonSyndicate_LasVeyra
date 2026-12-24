// Look Revamp, crystal battle: the ghost a Slip leaves behind. His own body, frozen into dark crystal: a bright edge in
// the colour of his crystal where the body turns away from the eye, and inside a dark body cut into flat facets (the
// faces of the mesh, each in its own shade), so it reads against a bright street by day.
// _Fade takes it away. _LookEye is the opening of the picture's eye (1 by day, up to 3.5 at night): the light is turned
// down against it, as in LookTell, so the edge keeps its colour at night and does not burn out to white.
Shader "NeonSyndicate/Look Ghost"
{
    Properties
    {
        _Tint("Edge colour", Color) = (0.1, 0.62, 1, 1)
        _Fade("Left of it", Range(0,1)) = 1
        _Inside("Dark inside", Range(0,1)) = 0.1
        _Rim("Edge sharpness", Range(0.5,8)) = 2.6
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Ghost"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float _Fade, _Inside, _Rim;
            CBUFFER_END
            float _LookEye;
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(i.n);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 v = normalize(GetWorldSpaceViewDir(i.w));
                float rim = pow(saturate(1.0 - abs(dot(n, v))), _Rim);
                // A thin dark line just inside the bright edge, so the edge reads against a bright wall too.
                float under = saturate(rim * 3.0) * (1.0 - rim);
                float eye = _LookEye > 0.01 ? pow(_LookEye, -0.7) : 1.0;
                // Flat facets from the face itself: the after-image is cut crystal, not a soft shadow.
                float3 flat = normalize(cross(ddy(i.w), ddx(i.w)));
                float facet = saturate(dot(flat, normalize(float3(0.35, 0.8, 0.45))) * 0.5 + 0.5);
                float cover = saturate(_Inside * (0.75 + 0.25 * facet) + 0.35 * under + 0.9 * rim) * _Fade;
                float3 light = _Tint.rgb * (rim * 1.5 + 0.16 * _Inside * facet * facet) * _Fade * eye;
                return half4(light, cover);
            }
            ENDHLSL
        }
    }
}
