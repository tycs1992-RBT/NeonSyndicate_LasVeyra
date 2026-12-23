// Look Revamp rain, all of it in one mesh and one draw: drops close to the eye with their own speed and slant, groups of
// drops further out, tall sheets of far rain that drift with the wind, splashes on whatever lies under the open sky, water
// running off roof edges, and the lightning bolt. Every quad finds its own place in the vertex shader. A small map of roof
// heights around the camera (LookRain.cs) keeps rooms and arches dry. Drops show the picture behind them and shine
// under street lamps.
Shader "NeonSyndicate/Look Rain"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (1,1,1,1)
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
        [NoScaleOffset] _RainMap("Heights around the camera", 2D) = "black" {}
        _Fall("Drops, storm, splashes, run off (0 to 1)", Vector) = (0,0,0,0)
        _Drop("Fall of a drop in metres per second, w seconds of blur", Vector) = (0,-8,0,0.028)
        _Eye("Movement of the camera in metres per second, w light of a strike", Vector) = (0,0,0,0)
        _MoveA("Distance the near drops fell", Vector) = (0,0,0,0)
        _MoveB("Distance the middle drops fell", Vector) = (0,0,0,0)
        _MoveC("Distance the far sheets drifted", Vector) = (0,0,0,0)
        _MapSize("Unused, one over the cell size, cells per side", Vector) = (0,0.8333,40,0)
        _BoltGlow("Light of the bolt", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+60" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Rain"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _BaseMap_ST, _Fall, _Drop, _Eye, _MoveA, _MoveB, _MoveC, _MapSize;
            float _BoltGlow;
            CBUFFER_END
            float4 _Drips[48];   // a point on a roof edge, w how far the water falls (0 unused)
            float4 _Bolt[26];    // the corners of the bolt, w the brightness of the stretch that starts there
            TEXTURE2D(_RainMap);
            #include "LookCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            // The mesh: p is a random place in the unit box (or a number for edges and the bolt), uv is the corner (x -1 to 1,
            // y 0 to 1), a random number of the quad and its kind.
            struct A { float4 p : POSITION; float4 uv : TEXCOORD0; };
            struct V
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;   // corner, own number, kind
                float4 k : TEXCOORD1;    // thickness or age, strength, fog, how far the eye looks down
                float3 ws : TEXCOORD2;
                float3 lamp : TEXCOORD3;
            };

            // The height a falling drop meets first at a place.
            float Roof(float2 xz)
            {
                int n = max(1, (int)_MapSize.z);
                int2 c = int2(floor(xz * _MapSize.y));
                c = c - n * int2(floor(float2(c) / n));
                return LOAD_TEXTURE2D_LOD(_RainMap, clamp(c, 0, n - 1), 0).r;
            }

            // The ground under a splash: smooth over gentle slopes, exact at walls and kerbs.
            float Floor(float2 xz)
            {
                float2 g = xz * _MapSize.y - 0.5, f = frac(g);
                float2 o = (floor(g) + 0.5) / _MapSize.y;
                float s = 1.0 / _MapSize.y, a = Roof(o), b = Roof(o + float2(s, 0)), c = Roof(o + float2(0, s)), d = Roof(o + s);
                float lo = min(min(a, b), min(c, d)), hi = max(max(a, b), max(c, d));
                return hi - lo < 0.9 ? lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y) : Roof(xz);
            }

            // Light of the street lamps in a drop: strongest when the lamp stands behind it.
            float3 Lamps(float3 ws, float4 clip, float3 look)
            {
                float3 sum = 0;
            #if USE_CLUSTER_LIGHT_LOOP
                InputData inputData = (InputData)0;
                inputData.positionWS = ws;
                float4 ndc = clip * 0.5;
                inputData.normalizedScreenSpaceUV = saturate((float2(ndc.x, ndc.y * _ProjectionParams.x) + ndc.w) / max(clip.w, 0.05));
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, ws);
                    float through = saturate(dot(look, l.direction) * 0.5 + 0.5);
                    sum += l.color * l.distanceAttenuation * (0.22 + 1.5 * through * through * through * through);
                LIGHT_LOOP_END
            #endif
                return min(sum, 3.0);
            }

            V Gone()
            {
                V o = (V)0;
                o.pos = float4(0, 0, -10, 1);
                return o;
            }

            V Vert(A i)
            {
                float own = i.uv.z, kind = i.uv.w, time = _LookWeather.w;
                float3 cam = GetCameraPositionWS(), ahead = -UNITY_MATRIX_V[2].xyz;
                ahead.y = 0;
                ahead /= max(length(ahead), 0.2);
                float pixel = 2.0 / (max(abs(UNITY_MATRIX_P._m11), 0.1) * max(_ScreenParams.y, 1.0));
                float3 ws = 0;
                float thick = 1, strength = 1, down = 0;
                UNITY_BRANCH if (kind < 1.5)
                {
                    // Drops: a box of them moves with the camera, each drop keeps its own line through the world.
                    bool far = kind > 0.5;
                    if (own > _Fall.x) return Gone();
                    float3 box = far ? float3(34, 18, 34) : float3(11, 8, 11);
                    float3 mid = cam + ahead * (far ? 6.0 : 2.8);
                    float3 rel = frac(i.p.xyz + ((far ? _MoveB.xyz : _MoveA.xyz) - mid) / box) - 0.5;
                    ws = mid + rel * box;
                    float3 to = ws - cam;
                    float dist = length(to), other = frac(own * 57.31);
                    if (dist < 0.45) return Gone();
                    float3 v = _Drop.xyz * (far ? 0.88 : 1.0) - _Eye.xyz;
                    float speed = max(length(v), 0.5);
                    float3 axis = v / speed;
                    float len = min(speed, 26.0) * _Drop.w * (0.75 + 0.6 * other) * (far ? 1.35 : 1.0);
                    if (ws.y - len * 0.5 < Roof(ws.xz)) return Gone();
                    float3 side = cross(axis, to / dist) + float3(1e-4, 0, 0);
                    side /= length(side);
                    float px = dist * pixel, wide, real = far ? 0.0026 : 0.0019;
                    if (far)
                    {
                        wide = 0.085;
                        thick = max(real, px * 0.7) / wide;
                        strength = clamp(real / max(real, px * 0.7), 0.30, 1.0) * 0.95;
                    }
                    else
                    {
                        wide = max(real, px * 0.85);
                        strength = clamp(real / wide, 0.35, 1.0);
                    }
                    strength *= saturate((0.5 - max(abs(rel.x), abs(rel.z))) * 7.0) * saturate((0.5 - abs(rel.y)) * 9.0) * saturate((dist - 0.45) * 1.6);
                    ws += axis * (0.5 - i.uv.y) * len + side * i.uv.x * wide;
                }
                else if (kind < 2.5)
                {
                    // Far sheets, only where the open land or the street lies.
                    float2 rel = (frac(i.p.xz + (_MoveC.xz - cam.xz) / 140.0) - 0.5) * 140.0;
                    float dist = max(length(rel), 0.1), other = frac(own * 57.31);
                    strength = smoothstep(17.0, 32.0, dist) * (1.0 - smoothstep(55.0, 69.0, dist)) * _Fall.x;
                    strength *= smoothstep(0.30, 0.62, LookNLod(float3((cam.xz + rel) / 170.0 - _MoveC.xz / 140.0, own * 0.2).xzy).r * 0.5 + 0.5 + _Fall.y * 0.18);
                    if (Roof(cam.xz) > cam.y + 0.4) strength *= 0.45;
                    if (strength < 0.01) return Gone();
                    float2 d = rel / dist;
                    float3 up = -_Drop.xyz / max(length(_Drop.xyz), 0.5);
                    ws = float3(cam.x + rel.x, cam.y - 6.0, cam.z + rel.y) + float3(d.y, 0, -d.x) * i.uv.x * lerp(4.5, 8.5, own) + up * i.uv.y * lerp(15.0, 23.0, other);
                }
                else if (kind < 3.5 || (kind > 4.5 && kind < 5.5))
                {
                    // Splashes: rain on open ground, or the foot of a run-off.
                    float age;
                    float3 foot;
                    if (kind < 3.5)
                    {
                        if (own > _Fall.z) return Gone();
                        float beat = time * 3.4 + own * 91.7, turn = floor(beat);
                        age = beat - turn;
                        float2 at = float2(LookHash(float2(own * 311.7, turn * 0.713)), LookHash(float2(turn * 1.319 + 5.0, own * 127.1)));
                        float box = frac(own * 7.0) < 0.45 ? 9.0 : 28.0;
                        float2 middle = cam.xz + ahead.xz * box * 0.3;
                        foot.xz = middle + (frac(at - middle / box) - 0.5) * box;
                        foot.y = Floor(foot.xz);
                    }
                    else
                    {
                        float4 d = _Drips[clamp((int)(i.p.x + 0.5), 0, 47)];
                        if (d.w < 0.05) return Gone();
                        float fall = sqrt(d.w / 4.9), period = fall + 0.45 + own * 1.3, beat = time / period + own * 9.0, turn = floor(beat);
                        age = ((beat - turn) * period - fall) / 0.30;
                        if (age < 0 || age > 1 || LookHash(float2(own * 91.0, turn)) > _Fall.w) return Gone();
                        foot = float3(d.x, d.y - d.w, d.z) + float3(LookHash(float2(own * 17.0, turn)) - 0.5, 0, LookHash(float2(turn, own * 29.0)) - 0.5) * 0.5;
                    }
                    float3 to = foot - cam;
                    float dist = length(to);
                    if (foot.y > cam.y + 2.5 || foot.y < cam.y - 22.0 || dist < 0.5) return Gone();
                    to /= dist;
                    float3 side = normalize(float3(to.z, 0, -to.x) + float3(1e-4, 0, 0)), up = cross(side, to);
                    up *= up.y < 0 ? -1.0 : 1.0;
                    down = saturate(-to.y);
                    float size = (kind < 3.5 ? 0.075 : 0.12) * (0.75 + 0.6 * frac(own * 57.31)) * (1.0 + saturate(dist / 14.0));
                    ws = foot + float3(0, 0.012, 0) + side * i.uv.x * size + up * (i.uv.y * 1.45 - 0.45) * size;
                    thick = age;
                    strength = saturate(1.4 - dist / 15.0);
                }
                else if (kind < 4.5)
                {
                    // Water running off an edge: single drops that speed up as they fall.
                    float4 d = _Drips[clamp((int)(i.p.x + 0.5), 0, 47)];
                    if (d.w < 0.05) return Gone();
                    float fall = sqrt(d.w / 4.9), period = fall + 0.45 + own * 1.3, beat = time / period + own * 9.0, turn = floor(beat), t = (beat - turn) * period;
                    if (t > fall || LookHash(float2(own * 91.0, turn)) > _Fall.w) return Gone();
                    ws = float3(d.x, d.y - 4.9 * t * t, d.z) + float3(LookHash(float2(own * 17.0, turn)) - 0.5, 0, LookHash(float2(turn, own * 29.0)) - 0.5) * 0.5;
                    float3 to = ws - cam;
                    float dist = max(length(to), 0.3), px = dist * pixel, wide = max(0.0042, px * 0.9), len = clamp(9.8 * t * 0.024, 0.03, 0.26);
                    strength = clamp(0.0042 / wide, 0.45, 1.0) * 1.5 * saturate((dist - 0.4) * 2.0);
                    ws += float3(0, (0.5 - i.uv.y) * len, 0) + normalize(float3(to.z, 0, -to.x) + float3(1e-4, 0, 0)) * i.uv.x * wide;
                }
                else
                {
                    // The bolt: a stretch between two corners, wide enough for its glow.
                    int n = clamp((int)(i.p.x + 0.5), 0, 24);
                    float4 a = _Bolt[n], b = _Bolt[n + 1];
                    strength = a.w * _BoltGlow;
                    if (strength < 0.01) return Gone();
                    float3 along = b.xyz - a.xyz, middle = (a.xyz + b.xyz) * 0.5;
                    float3 side = normalize(cross(along, middle - cam) + float3(1e-4, 0, 0));
                    float wide = distance(middle, cam) * pixel * 13.0;
                    ws = lerp(a.xyz, b.xyz, i.uv.y) + side * i.uv.x * wide;
                }
                V o;
                o.pos = TransformWorldToHClip(ws);
                o.uv = i.uv;
                o.ws = ws;
                o.k = float4(thick, strength, ComputeFogFactor(o.pos.z), down);
                float3 sight = ws - cam;
                o.lamp = kind < 5.5 ? Lamps(ws, o.pos, sight / max(length(sight), 0.1)) : 0;
                return o;
            }

            // The crown of a splash seen from any height: a ring that runs out and a few beads thrown up. q is -1..1 across
            // and -0.45..1 up from the foot, down how steeply the eye looks at it.
            float Splash(float2 q, float age, float own, float down)
            {
                float d = length(float2(q.x, q.y / max(down, 0.22)));
                float ring = smoothstep(0.22, 0.0, abs(d - age * 0.85)) * (1.0 - age);
                float beads = 0;
                [unroll] for (int n = 0; n < 4; n++)
                {
                    float r = frac(own * (37.0 + n * 11.0) + n * 0.37), t = age * 1.05;
                    float2 at = float2((r - 0.5) * 1.5 * t, (1.7 + r * 1.3) * t - 2.7 * t * t);
                    beads += smoothstep(0.17, 0.05, length(q - at)) * (at.y > -0.02 ? 1.0 : 0.0);
                }
                float jet = smoothstep(0.12, 0.02, abs(q.x)) * smoothstep(0.0, 0.05, q.y) * smoothstep(0.75 * sin(saturate(age * 1.7) * 3.1416), 0.0, q.y) * (1.0 - age);
                return saturate(ring * 0.75 + beads * (1.0 - age * age) + jet * 0.6);
            }

            half4 Frag(V i) : SV_Target
            {
                float kind = i.uv.w, own = i.uv.z, a;
                float2 q = i.uv.xy, suv = GetNormalizedScreenSpaceUV(i.pos);
                float3 sky = SampleSH(float3(0, 1, 0));
                float flash = _Eye.w;
                UNITY_BRANCH if (kind > 5.5)
                {
                    float x = abs(q.x);
                    float core = smoothstep(0.16, 0.05, x) * 5.0 + pow(saturate(1.0 - x), 3.0) * 0.55;
                    return half4(float3(0.72, 0.80, 1.0) * core * i.k.y, 0);
                }
                UNITY_BRANCH if (kind > 1.5 && kind < 2.5)
                {
                    // A sheet of far rain: long soft streaks that run down it.
                    float4 n = LookN(float3(q.x * 0.85 + own * 7.0, (i.ws.y - _MoveC.y) * 0.02, own));
                    float gap = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams) - i.pos.w;
                    float body = saturate(1.0 - q.x * q.x);
                    a = saturate(0.34 + n.a * 0.62 + n.g * 0.42) * body * body * smoothstep(0.0, 0.22, q.y) * smoothstep(1.0, 0.6, q.y);
                    a *= i.k.y * lerp(0.15, 0.27, _Fall.y) * saturate(gap / 2.5);
                    float3 c = lerp(unity_FogColor.rgb, sky, 0.45) * 1.12 + i.lamp * 0.35 + flash * float3(0.30, 0.33, 0.40);
                    c = LookFog(c, i.ws, i.k.z);
                    return half4(c * a, a);
                }
                if (kind < 0.5) a = smoothstep(1.0, 0.35, abs(q.x)) * smoothstep(0.0, 0.3, q.y) * smoothstep(1.0, 0.55, q.y) * 0.42;
                else if (kind < 1.5)
                {
                    // Three thin drops share this quad, each at its own height.
                    float cell = floor(saturate(q.x * 0.5 + 0.5) * 2.999), r = frac(own * 171.3 + cell * 0.371);
                    float x = q.x - (cell - 1.0) * 0.6667 - (r - 0.5) * 0.36, y = (q.y - r * 0.45) / 0.55;
                    a = smoothstep(i.k.x * 1.7, i.k.x * 0.5, abs(x)) * smoothstep(0.0, 0.3, y) * smoothstep(1.0, 0.55, y) * 0.34;
                }
                else if (kind > 3.5 && kind < 4.5) a = smoothstep(1.0, 0.3, abs(q.x)) * smoothstep(0.0, 0.2, q.y) * smoothstep(1.0, 0.7, q.y) * 0.45;
                else a = Splash(float2(q.x, q.y * 1.45 - 0.45), i.k.x, own, i.k.w) * 0.42;
                a *= saturate(i.k.y);
                clip(a - 0.004);
                // A drop is a tiny lens: it shows the picture from a little higher up, where the light comes from.
                float3 behind = min(SampleSceneColor(clamp(suv + float2(q.x * 0.012, 0.065), 0.003, 0.997)), 6.0);
                float3 col = sky * 0.42 + behind * 0.68 + i.lamp * 0.85 + flash * float3(0.55, 0.60, 0.75);
                col = LookFog(col, i.ws, i.k.z);
                return half4(col * a, a * 0.85);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
