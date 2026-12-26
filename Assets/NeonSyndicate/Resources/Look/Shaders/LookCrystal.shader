// Look Revamp crystal: a mineral with depth. Growth bands run through the body and shift
// with the view, the skin is polished with cloudy patches, thin edges let sunlight through, and a low glow wakes at night.
Shader "NeonSyndicate/Look Crystal"
{
    Properties
    {
        [MainColor] _BaseColor("Body", Color) = (0.32,0.14,0.52,1)
        _DeepColor("Deep", Color) = (0.05,0.02,0.10,1)
        [HDR] _EmissionColor("Inner light", Color) = (0.35,0.12,0.7,1)
        _Smoothness("Smoothness", Range(0,1)) = 0.93
        _Metallic("Metallic", Range(0,1)) = 0
        _Scale("Band size in metres", Float) = 1.1
        _Frost("Cloudy surface", Range(0,1)) = 0.35
        _NightGlow("Glow gained at night", Range(0,4)) = 1.4
        // Void: at night the body stays dark and only the rim and the cracks carry light. 0 leaves a crystal as it always was.
        _NightDark("Dark body at night, light in rim and cracks only", Range(0,1)) = 0
        // What the night adds to a grown crystal of a family: Ember a crust with glowing cracks, Storm thin threads that flicker
        // slowly, every family a heart that burns stronger while the faces go dark, and light that fades towards the tip.
        _NightLook("Night: crust cracks, threads, heart gain, fade to the tip", Vector) = (0,0,1,0)
        // Thin edges and tips let the sky through nearly unstained: how much of the stone's own hue even the shortest way keeps.
        _Hue("Hue kept by the shortest way of light", Range(0,1)) = 0.5
        _Deep("How much longer the way of light is taken: dark tips by day", Range(0,4)) = 0
        // The four crystal families differ in what glows inside: a molten or violet heart, glowing cracks, lightning between tips.
        [HDR] _HeartColor("Light in the heart (alpha 0: none)", Color) = (0,0,0,0)
        [HDR] _HotColor("Hottest light of the heart", Color) = (0,0,0,1)
        [HDR] _ArcColor("Lightning", Color) = (2.2,5.2,6.4,1)
        _Heart("Heart: height, radius, glowing cracks, breathing", Vector) = (0.25,0.30,0,0)
        _Kit("Blender part (baked shade, edges, root at 0 and tip at 1)", Float) = 0
        // 1: many crystals lie in one mesh, so height and middle of each come from its corners, not from the mesh's origin.
        // 2: the same, and the first texture coordinate of each corner tells how tall its crystal is, in metres.
        _Joined("Many crystals in one mesh", Float) = 0
        // 1: its own light looks as strong at night as by day (lamps of a place), 0.45: it wins a little when the eye opens.
        _EyeOwn("How much its own light follows the eye", Range(0,1)) = 0.45
        // Older code asks every material for these maps and refuses its art without them; they are carried, not drawn.
        [HideInInspector] _MetallicGlossMap("Packed map of older materials", 2D) = "white" {}
        [HideInInspector] _DetailAlbedoMap("Detail of older materials", 2D) = "grey" {}
        [HideInInspector] _DetailNormalMap("Detail normal of older materials", 2D) = "bump" {}
        [HideInInspector][Normal] _BumpMap("Normal of older materials", 2D) = "bump" {}
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseColor, _DeepColor, _EmissionColor, _HeartColor, _HotColor, _ArcColor, _Heart, _NightLook;
    float _Smoothness, _Metallic, _Scale, _Frost, _NightGlow, _Cull, _Kit, _NightDark, _Hue, _Deep, _EyeOwn, _Joined;
    CBUFFER_END
    // Lightning is drawn in three sets (.1 .3 .5 in the spare vertex channel); each flashes up for a moment, the others fold away.
    #define LOOK_ARC 1
    float LookArcKeep(float a)
    {
        if (_Kit < 0.5 || a > 0.7) return 1.0;
        float2 q = frac(float2(floor(_Time.y * 13.0) * 0.1731, floor(a * 5.0) * 0.377 + UNITY_MATRIX_M._m03 * 0.13 + UNITY_MATRIX_M._m23 * 0.29));
        return step(0.80, frac(sin(dot(q, float2(12.9898, 78.233))) * 43758.547));
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "LookCommon.hlsl"
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float3 os:TEXCOORD2; float4 region:TEXCOORD3; float fog:TEXCOORD4; float4 c:TEXCOORD5; float3 up:TEXCOORD6; UNITY_VERTEX_INPUT_INSTANCE_ID };
            // How tall this one crystal is, in metres (0: its maker chose the grain himself). A slim one counts by its width.
            float LookTall(float told)
            {
                float3 size = LookScale();
                return _Kit < 0.5 || _Scale > 3.0 ? 0.0 : _Joined > 1.5 ? told : _Joined > 0.5 ? 0.0 : min(size.y, size.x * 3.0);
            }
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                i.p.xyz *= LookArcKeep(i.c.a);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.os = i.p.xyz * LookScale();
                o.c = _Kit > 0.5 ? i.c : float4(1, 0.5, 0.5, 0);
                // Height in the part, size of the pattern and size of the crystal. A crystal as tall as a house wears bands and
                // cracks of its own size: with those of a small one it looked like speckled noise.
                float tall = LookTall(i.uv.x);
                o.up = float3(_Joined > 1.5 ? saturate(i.c.a * 4.0 - 3.0) : i.p.y, max(_Scale, 0.05) * pow(max(tall / 2.4, 1.0), 0.8), tall);
                o.region = LookRegionAt(o.ws);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            // Growth bands of a mineral: broad quiet steps of depth, a few thin pale threads.
            float3 Bands(float3 p, float3 deep, float3 body, out float clear)
            {
                float4 a = LookN(p * 0.45), b = LookN(p * 1.35 + 0.41);
                float t = (a.r * 1.0 + a.b * 0.45 + b.g * 0.14 + dot(p, float3(0.22, 0.55, 0.31))) * 3.4;
                float id = floor(t), f = t - id, fade = saturate(1.25 - fwidth(t) * 1.6);
                float h0 = LookHash(float2(id, id * 1.7 + 3.1)), h1 = LookHash(float2(id + 1.0, (id + 1.0) * 1.7 + 3.1));
                float tone = lerp(h0, h1, smoothstep(0.35, 1.0, f));
                float thread = smoothstep(0.08, 0.0, abs(f - 0.5)) * step(0.78, frac(h0 * 7.3));
                clear = lerp(0.5, tone, fade);
                float3 c = lerp(deep, body, 0.52 + (tone - 0.5) * 0.42 * fade);
                return lerp(c, body * 1.4 + 0.10, thread * 0.25 * fade);
            }
            // What a facet sees of the world. The probe of the sky holds no land, so every facet drank the same pale haze and
            // the stone looked painted. Here the dark land lies below the horizon, the haze is brightest where they meet, and
            // quiet clouds break the blue: neighbouring facets differ, and they change as one walks past.
            float3 Seen(float3 d, float rough)
            {
                float3 sky = GlossyEnvironmentReflection(half3(d), half(rough), half(1));
                // Under a roof and at night the probe alone is right: the night has its own light in the stone.
                float open = (1.0 - _LookInside) * (1.0 - _LookWeather.y), soft = 0.05 + rough * 0.45;
                float4 q = LookNLod(d * float3(0.55, 0.95, 0.55) + float3(0.17, 0.31, 0.63));
                float3 land = (SampleSH(float3(0, 1, 0)) * 0.55 + _MainLightColor.rgb * saturate(_MainLightPosition.y) * 0.16) * float3(0.46, 0.38, 0.30) * (0.75 + 0.5 * saturate(q.g + 0.5));
                sky *= lerp(1.0, (0.62 + 0.95 * smoothstep(-0.35, 0.65, q.r + q.b * 0.4)) * (0.80 + 0.55 * exp(-max(d.y, 0.0) * 3.2)), open * (1.0 - rough * 0.6));
                return lerp(lerp(sky, land, open), sky, smoothstep(-soft, soft, d.y));
            }
            half4 Frag(V i, bool front:SV_IsFrontFace):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ng = normalize(i.nw) * (front ? 1 : -1);
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                bool kit = _Kit > 0.5, gear = _Scale < 0.3;
                if (kit && i.c.a < 0.7) return half4(MixFog(_ArcColor.rgb * (0.7 + 0.6 * i.c.b) * LookEyeDim(1.0), i.fog), 1);
                float grain = max(i.up.y, 0.05);
                float3 p = i.os / grain;
                // How much of a pattern one pixel spans. Cracks and inner faces fade out before they are only a few pixels wide,
                // and leave their mean light behind: from afar a crystal is a clear shape, not a heap of speckles.
                float span = length(fwidth(p));
                // In the body's own axes but in metres, so a crystal stretched tall is not bent out of shape.
                float3 size = LookScale();
                float3 rd = normalize(TransformWorldToObjectDir(normalize(refract(-v, ng, 0.65) + 1e-4), false) * size);
                float c0, c1;
                float3 top = Bands(p, _DeepColor.rgb, _BaseColor.rgb, c0);
                float3 inner = Bands(p + rd * 0.45 + 5.3, _DeepColor.rgb * 0.7, _BaseColor.rgb * 1.1, c1);
                float4 a = LookN(p * 0.8), g = LookN(p * 4.7);
                // Minerals grow milky and dark from the rock and end in a clear bright tip.
                float tip = kit ? smoothstep(0.06, 0.95, saturate(i.c.a * 4.0 - 3.0) * 0.72 + saturate(i.up.x) * 0.28) : 0.45, edge = saturate((i.c.g - 0.56) * 2.6), shade = lerp(0.55, 1.0, i.c.r);
                float cloudy = saturate(_Frost * (a.g * 0.9 + 0.45) + (kit ? ((0.30 - tip * 0.55) + (i.c.b - 0.5) * 0.25) * saturate(_Frost * 6.0 + 0.20) : 0.0));
                float3 body = lerp(inner, top, saturate(0.45 + cloudy * 0.5));
                body = lerp(body, dot(body, 0.33).xxx * 1.6 + 0.06, cloudy * 0.38);
                body *= kit ? lerp(0.62, 1.25, tip) * (0.86 + 0.28 * i.c.b) : 1.0;
                // Flat upright panes are leaded windows: small diamonds of old glass, each a little different, in dark cames.
                float3 on = normalize(TransformWorldToObjectNormal(ng));
                float pane = kit || gear || _Joined > 0.5 ? 0.0 : step(0.985, max(abs(on.x), abs(on.z)));
                float2 uv = abs(on.x) > abs(on.z) ? i.os.zy : i.os.xy;
                float2 q = float2(uv.x + uv.y * 0.62, uv.x - uv.y * 0.62) / 0.36, id = floor(q), dq = abs(frac(q) - 0.5);
                float aa = max(fwidth(q.x), fwidth(q.y)) + 1e-4;
                float lead = pane * smoothstep(0.455 - aa, 0.455 + aa * 0.5, max(dq.x, dq.y)) * saturate(1.6 - aa * 3.0);
                float h1 = LookHash(id + 3.7), h2 = LookHash(id.yx + 11.3);
                float3 glass = lerp(float3(0.62, 0.66, 1.18), float3(1.22, 0.70, 0.95), h1) * lerp(0.50, 1.45, h2);
                glass = lerp(1.0, h2 > 0.88 ? float3(1.75, 1.25, 0.62) : glass, pane);
                body *= glass;
                float3 n = normalize(ng + a.agb * 0.030 + g.rga * 0.012 + pane * (float3(h1, h2, frac(h1 * 7.1 + h2)) - 0.5) * 0.11);
                float nv = saturate(dot(n, v)), rim = pow(1.0 - nv, 4.0);
                // What stands behind shows through, bent by the facet and stained by the length of its way.
                float3 bent = normalize(refract(-v, n, 0.66) + a.rgb * 0.10 + 1e-4);
                float3 behind = Seen(bent, lerp(0.10, 0.6, cloudy));
                // Healed cracks and grown-in faces cross the body as flat planes: the view meets the nearest one and is mirrored
                // there to another piece of the sky, deeper and darker the longer its way.
                float depth = 0.35, seamline = 0.0;
                if (!gear && pane < 0.5)
                {
                    float near = 1e3, next = 1e3, turn = 0.5;
                    float3 face = float3(0, 1, 0), o = p + (a.rgb - 0.5) * 0.05;
                    const float3 cut[6] = { float3(0.86, 0.46, 0.22), float3(-0.52, 0.55, 0.65), float3(0.33, -0.42, 0.85), float3(-0.88, 0.34, -0.33), float3(0.17, 0.80, -0.58), float3(0.60, -0.30, -0.74) };
                    for (int j = 0; j < 6; j++)
                    {
                        float gap = 0.42 + 0.13 * j, along = dot(rd, cut[j]), cell = dot(o, cut[j]) / gap + 0.37 * j, low = floor(cell);
                        float t = (along > 0 ? low + 1.0 - cell : cell - low) * gap / max(abs(along), 0.02);
                        if (t >= near) next = min(next, t);
                        else { next = near; near = t; face = cut[j] * (along > 0 ? -1.0 : 1.0); turn = LookHash(float2(low + (along > 0 ? 1.0 : 0.0), j * 3.7 + 1.3)); }
                    }
                    float3 away = normalize(TransformObjectToWorldDir(normalize(reflect(rd, normalize(face + (turn - 0.5) * 0.35))) / size, false));
                    float mirror = saturate(0.35 + 0.75 * turn) * saturate(1.7 - span * 11.0);
                    behind = lerp(behind, Seen(away, lerp(0.05, 0.5, cloudy)) * (0.55 + 1.05 * turn), mirror);
                    depth = saturate(near * 0.9);
                    // Where two grown-in faces meet, the stone holds a thin bright seam.
                    float wide = 0.010 + span * 0.9;
                    seamline = saturate(1.0 - (next - near) / wide) * exp(-near * 1.6) * saturate(1.5 - span * 12.0) * (1.0 - cloudy * 0.7) * smoothstep(-0.25, 0.45, a.g + g.r * 0.5);
                }
                // The heart: light held deep in the body, seen through the facets that bend the view, with cracks that carry it outwards.
                float3 heart = 0;
                // How much of the light of whole faces is kept (1 by day and for every crystal that does not ask), and how much the rim gains.
                // Every kit crystal turns into dark stone with a heart after dark, also one whose maker never asked (floor 0.85):
                // left bright, the grey of its worn edges, a pale inner glow and cracks spread over the whole body add up to a flat
                // pale beige with speckles (the landmark of the Proving Ring). A negative _NightLook.w opts a material out.
                float night = _LookWeather.y, dark = saturate(max(_NightDark, kit && _NightLook.w >= 0.0 ? 0.85 : 0.0) * night), faces = 1.0 - 0.88 * dark, edges = 1.0 + 1.6 * dark;
                // A grown crystal at night: the heart burns (core), its cracks stay near it and grow thin, and all of its light
                // fades towards the tip (low), so the stone stands dark with a lit foot and middle.
                float grown = kit ? dark : 0.0, core = kit ? lerp(1.0, _NightLook.z, grown) : faces;
                float low = 1.0 - grown * (_NightLook.w == 0.0 ? 0.6 : max(_NightLook.w, 0.0)) * smoothstep(0.22, 0.92, tip);
                // After dark the inner glow takes the hue of the body as far as _Hue asks: amber glass glows amber, not ice blue.
                float3 glowTint = _EmissionColor.rgb * lerp(float3(1, 1, 1), saturate(_BaseColor.rgb / max(max(_BaseColor.r, max(_BaseColor.g, _BaseColor.b)), 0.02) + 0.04), _Hue * grown);
                if (_HeartColor.a > 0.01)
                {
                    float3 go = rd * (kit ? (_Joined > 1.5 ? i.up.z : min(size.y, size.x * 2.0)) * 0.060 : _Scale * 0.22);
                    float breath = 1.0 + _Heart.w * (0.15 * sin(_Time.y * 1.7 + i.ws.x * 0.31) + 0.09 * sin(_Time.y * 4.9 + i.ws.z)), far = saturate(1.75 - span * 20.0), fade = 0.42;
                    [unroll] for (int k = 0; k < 4; k++)
                    {
                        float3 at = i.os + go * (k + 0.35), u = at / size;
                        float wideH = _Heart.y * lerp(1.0, 0.58, grown), r2 = dot(u.xz, u.xz) / (wideH * wideH), y = (u.y - _Heart.x) / (wideH * 1.7);
                        if (_Joined > 0.5) { r2 = (1.0 - nv) * (1.0 - nv) * 1.6 + 0.10 * k; y = (saturate(i.c.a * 4.0 - 3.0) - _Heart.x) / (wideH * 2.4); }
                        float fall = kit ? exp(-(r2 + y * y)) : 0.20, wide = kit ? exp(-(r2 * 0.35 + y * y * 0.30)) : 0.45;
                        float4 q = LookNLod(at / grain * 0.85 + 7.1);
                        float reach = lerp(wide, kit ? exp(-(r2 * 0.95 + y * y * 0.80)) : wide, grown);
                        float crack = lerp(lerp(0.11, 0.065, grown), pow(saturate(1.0 - abs(q.r + q.b * 0.35) * lerp(5.0, 8.5, grown)), 3.0), far), g1 = fall * saturate(0.62 + q.g * 0.7);
                        heart += (_HeartColor.rgb * (g1 * core + crack * reach * _Heart.z) + _HotColor.rgb * (g1 * g1 * core + crack * fall * _Heart.z * 0.8)) * fade;
                        fade *= 0.78;
                    }
                    heart *= breath * (1.0 - rim * 0.75) * (1.0 - cloudy * 0.35) * lerp(0.75, 1.0, shade) * low;
                    // The great pieces of an attack burn all over: painted light from above keeps their facets apart, or they read as cut paper.
                    if (_Joined > 0.5 && !kit) heart *= 0.30 + 1.05 * saturate(0.5 + 0.44 * ng.y + 0.30 * ng.x + 0.14 * ng.z);
                }
                // Ember at night: a dark crust, and the fire shows in the cracks of the skin itself.
                float crust = grown * _NightLook.x, seam = 0;
                if (crust > 0.01)
                {
                    float4 k = LookN(p * 1.7 + 2.3);
                    seam = lerp(0.13, pow(saturate(1.0 - abs(k.r + g.b * 0.30) * 6.0), 2.0), saturate(1.7 - span * 16.0));
                    heart += (_HeartColor.rgb * 0.50 + _HotColor.rgb * 0.42 * seam) * seam * crust * low * lerp(0.75, 1.0, shade);
                }
                // Storm at night: thin bright threads wander through the body and flicker slowly.
                if (night * _NightLook.y > 0.01 && kit)
                {
                    float4 k = LookN(p * 0.9 + float3(0.0, _Time.y * 0.021, 0.0) + 3.7);
                    float thread = pow(saturate(1.0 - abs(k.g) * 11.0), 2.0) + 0.6 * pow(saturate(1.0 - abs(k.a + k.r * 0.5) * 9.0), 2.0);
                    heart += _ArcColor.rgb * (0.15 * thread * (0.55 + 0.45 * sin(_Time.y * 1.1 + k.b * 9.0 + i.ws.x)) * night * _NightLook.y * saturate(1.6 - span * 10.0) * lerp(1.0, 0.45, 1.0 - low));
                }
                float way = lerp(0.40, 1.10, nv) * lerp(1.35, 0.55, tip) * (gear ? 1.0 : 0.62 + depth * 1.3) * (1.0 + _Deep);
                float3 stain = pow(saturate(_BaseColor.rgb * glass * 1.25 + 0.10), way);
                stain *= lerp(1.0, saturate(_BaseColor.rgb / max(max(_BaseColor.r, max(_BaseColor.g, _BaseColor.b)), 0.02) + 0.04), _Hue);
                float see = saturate(lerp(0.42, 0.92, tip) * (1.0 - cloudy * 0.62)) * (1.0 - _Metallic);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float back = pow(saturate(dot(v, -normalize(sun.direction + n * 0.5))), 4.0);
                LookSurfaceData s;
                // On a grown crystal nearly every corner is an arris, so its whole faces carry the worn value: grey there made every
                // crystal of the world look like chalk by day. It keeps only a breath of grey and the light of its own colour.
                s.col = saturate(lerp(body, body * (kit ? lerp(0.20, 0.42, night) : 0.42), see) + edge * ((kit ? 0.035 : 0.16) * (1.0 - grown) + _BaseColor.rgb * (kit ? 0.30 : 0.40))) * lerp(0.75, 1.0, shade) * (1.0 - 0.55 * crust * (1.0 - seam)) * (1.0 - 0.82 * grown);
                s.n = n;
                s.smooth = _Smoothness - cloudy * 0.30 - saturate(g.a) * 0.05;
                s.metal = _Metallic;
                s.ao = lerp(0.8, 1.0, c0) * shade;
                s.height = 0.8;
                // Daylight comes through thin edges; a low inner glow wakes up at night.
                float3 flash = pow(saturate(dot(n, normalize(sun.direction + v))), 48.0) * (0.10 + _BaseColor.rgb * 0.5) * sun.color * sun.shadowAttenuation;
                // At night every facet keeps its own share of the little light that is left, the rim grows thin, and the
                // arrises catch the light from inside: facets can be told apart on a dark stone.
                float facet = lerp(1.0, 0.35 + 1.3 * i.c.b, grown), thin = lerp(rim, pow(1.0 - nv, 6.5), grown);
                s.emission = heart + behind * stain * see * shade * (gear ? 0.85 : 1.55) * faces * facet + (gear ? 0.0 : flash)
                    + glowTint * (gear ? 0.10 + 0.55 * c1 * c1 + 0.45 * rim + 0.35 * saturate(a.r) : ((0.02 + 0.07 * c1 + 0.05 * tip * (1.0 - grown)) * faces * facet + (0.10 * thin * edges + 0.045 * edge * grown) * low) * lerp(0.25, 1.0 + _NightGlow, night) * shade)
                    + _BaseColor.rgb * (back * 0.8 + rim * 0.10 + edge * 0.10) * sun.color * sun.shadowAttenuation * 0.45;
                if (!gear)
                {
                    float3 gloss = Seen(reflect(-v, n), lerp(0.03, 0.45, cloudy)) * (0.055 + 0.80 * pow(1.0 - nv, 5.0)) * shade * faces;
                    float3 own = _BaseColor.rgb / max(max(_BaseColor.r, max(_BaseColor.g, _BaseColor.b)), 0.02);
                    s.emission += gloss + seamline * (behind * 0.45 + 0.06) * (own * 0.8 + 0.2) * (1.0 - grown) * shade;
                }
                // Never plain white: at night no light of a grown crystal is paler than a pale tint of its own family.
                if (grown > 0.001)
                {
                    float3 fam = _HeartColor.rgb + glowTint;
                    fam = saturate(fam / max(max(fam.r, max(fam.g, fam.b)), 1e-3));
                    s.emission = min(s.emission, max(s.emission.r, max(s.emission.g, s.emission.b)) * lerp(float3(1, 1, 1), fam * 0.80 + 0.20, grown));
                }
                s.col = lerp(s.col, float3(0.055, 0.055, 0.060), lead); s.metal = lerp(s.metal, 0.55, lead); s.smooth = lerp(s.smooth, 0.42, lead); s.emission *= 1.0 - lead;
                // At night the eye opens: a crystal keeps its facets and its colour instead of burning out flat.
                s.emission *= LookEyeDim(_EyeOwn);
                LookWear w;
                w.macro = 0.18; w.grime = kit ? 0.30 : 0.18; w.moss = 0.12; w.dust = 0.40; w.snow = 0.8; w.wet = 0.5; w.puddle = 0;
                // After dark a kit crystal sheds most of its dust, soot and green: lit by the opened night eye those read as
                // blurry brown speckles on a pale body (seen on the landmark of the Proving Ring). By day nothing changes.
                float clean = kit ? lerp(1.0, 0.22, night) : 1.0;
                if (kit) clean *= lerp(1.0, 0.18, smoothstep(0.10, 0.55, tip) * (1.0 - night));
                w.grime *= clean; w.dust *= clean; w.moss *= clean;
                LookWeathering(s, w, i.ws, ng, i.region);
                return LookLight(s, i.ws, i.pos, i.fog);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex LookShadowVert
            #pragma fragment LookShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "LookPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex LookDepthVert
            #pragma fragment LookDepthFrag
            #pragma multi_compile_instancing
            #include "LookPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex LookDepthNormalsVert
            #pragma fragment LookDepthNormalsFrag
            #pragma multi_compile_instancing
            #include "LookPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            // Where every point stood a frame ago. Without it the smoothing of the picture looks in the wrong place and a quick
            // body tears into dots.
            Name "MotionVectors"
            Tags { "LightMode"="MotionVectors" }
            ColorMask RG
            HLSLPROGRAM
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ObjectMotionVectors.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
