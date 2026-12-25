// The swarmers of a breach: one static body for each kind, drawn many times in one call, and every movement made here in
// the vertex program from three numbers of four per swarmer (SwarmDraw fills them, SwarmFeelRules holds the same maths).
// Legs step by the metres walked so planted feet do not slide, bodies leap, crouch and glow before a bite, flinch, climb
// out of the ground, float, freeze, burn, and break along their shards when they die. No textures.
// The mesh is laid out as SwarmMesh says: colour (crystal share, crease shade, tone, shard number), uv0 (shard middle,
// random), uv1 (joint, moment in the step), uv2 (limb weight, part, side, way along the limb).
Shader "NeonSyndicate/Swarm URP"
{
    Properties
    {
        [MainColor] _BaseColor("Dark body", Color) = (0.055,0.045,0.045,1)
        _CrystalColor("Grown crystal", Color) = (0.55,0.10,0.03,1)
        [HDR] _GlowColor("Light of the crystal", Color) = (1.45,0.34,0.045,1)
        [HDR] _HotColor("Hottest light", Color) = (4.5,2.6,0.7,1)
        [HDR] _Fam0("Mark of Ember", Color) = (1.8,0.49,0.09,1)
        [HDR] _Fam1("Mark of Storm", Color) = (0.36,1.67,1.55,1)
        [HDR] _Fam2("Mark of Void", Color) = (1.0,0.4,1.8,1)
        [HDR] _Fam3("Mark of Glass", Color) = (1.22,1.62,1.8,1)
        _Gait("Step in metres, planted share, foot lift, body bob", Vector) = (0.55,0.5,0.07,0.014)
        _Shape("Height, floats above the ground, seconds of breaking, share of the dying it is thrown whole", Vector) = (0.85,0,0.35,0.5)
        _Foe("Foe rim bits, shifted down (LookFoeRules.SwarmFoe)", Float) = 0
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseColor, _CrystalColor, _GlowColor, _HotColor, _Fam0, _Fam1, _Fam2, _Fam3, _Gait, _Shape;
    float _Foe;
    CBUFFER_END
    // Per swarmer. A: metres walked, leap, wind-up, lift. B: number plus hurt, frozen, burning, dying. C: push, mark plus rise.
    UNITY_INSTANCING_BUFFER_START(SwarmProps)
        UNITY_DEFINE_INSTANCED_PROP(float4, _SwA)
        UNITY_DEFINE_INSTANCED_PROP(float4, _SwB)
        UNITY_DEFINE_INSTANCED_PROP(float4, _SwC)
    UNITY_INSTANCING_BUFFER_END(SwarmProps)

    struct SwarmIn
    {
        float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR;
        float4 shard:TEXCOORD0; float4 joint:TEXCOORD1; float4 limb:TEXCOORD2;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };
    struct SwarmMoved
    {
        float3 ws; float3 nw;
        float4 state;   // hurt, frozen, burning, dying
        float4 more;    // wind-up, rise, mark, a random number of this swarmer
        float4 fly;     // the place in the still body (cracks stay on it as it turns), and 1 once it is killed
        float3 at;      // height in the body (0 feet, 1 top), height above its own base in metres (for the cut of the rise), 0 or for the shade on the ground 1 in its middle to 2 at its rim
    };

    float3 SwarmTurn(float3 v, float3 axis, float angle)
    {
        float s, c;
        sincos(angle, s, c);
        return v * c + cross(axis, v) * s + axis * (dot(axis, v) * (1.0 - c));
    }

    // Call UNITY_SETUP_INSTANCE_ID before this. Every pass moves its corners with this one function.
    SwarmMoved SwarmMove(SwarmIn i)
    {
        float4 A = UNITY_ACCESS_INSTANCED_PROP(SwarmProps, _SwA);
        float4 B = UNITY_ACCESS_INSTANCED_PROP(SwarmProps, _SwB);
        float4 C = UNITY_ACCESS_INSTANCED_PROP(SwarmProps, _SwC);
        float phase = A.x, leap = saturate(A.y), wind = saturate(A.z), lift = max(A.w, 0.0);
        float seed = frac(floor(B.x) * 0.6180339), hurt = saturate(frac(B.x) / 0.9);
        float frozen = saturate(B.y), burn = saturate(B.z), dying = saturate(B.w);
        float mark = floor(C.w), rise = saturate(frac(C.w) / 0.49);
        float3 push = C.xyz;
        // A killed body is thrown whole for the first share of its dying and breaks in the rest.
        float thrownShare = clamp(_Shape.w, 0.0, 0.9);
        float flying = saturate(dying / max(thrownShare, 0.001)) * step(0.0001, dying);
        float breaking = saturate((dying - thrownShare) / (1.0 - thrownShare));
        float whole = step(dying, 0.0001);
        float size = max(length(UNITY_MATRIX_M._m00_m10_m20), 0.01);
        float stride = max(_Gait.x, 0.05), planted = clamp(_Gait.y, 0.1, 0.9), tall = max(_Shape.x, 0.05), floats = _Shape.y;
        float alive = 1.0 - frozen, time = _Time.y;
        float air = saturate(lift * 5.0), ground = 1.0 - air;
        float part = i.limb.y, side = i.limb.z;
        float carried = saturate(i.limb.x) * saturate(i.limb.w) * step(0.5, part) * step(part, 1.5);

        float3 p = i.p.xyz, n = i.n;
        float3 from = p;

        // Jaws, claws and thumbs open as the bite is wound up, and snap a little all the time.
        if (part > 1.5 && part < 2.5)
        {
            float open = wind * 0.75 + (0.10 + 0.08 * sin(time * 6.0 + seed * 31.0)) * alive * (1.0 - wind);
            // Side 2 or -2 is a lid or a tail that turns about x: wide open (reared up) as the bite is wound up, shut (dropped) when hit.
            float lid = step(1.5, abs(side));
            float lidOpen = wind * 0.6 - hurt * 0.63 * (1.0 - wind) + 0.05 * sin(time * 2.3 + seed * 31.0) * alive * (1.0 - wind) * (1.0 - hurt);
            float3 axis = (abs(side) > 0.5 && lid < 0.5) ? float3(0, 1, 0) : float3(1, 0, 0);
            float angle = lid > 0.5 ? -sign(side) * lidOpen : (abs(side) > 0.5 ? side * open : open);
            p = i.joint.xyz + SwarmTurn(p - i.joint.xyz, axis, angle);
            n = SwarmTurn(n, axis, angle);
        }
        // The head or iris looks about.
        else if (part > 2.5 && part < 3.5)
        {
            float look = sin(time * 1.3 + seed * 20.0) * 0.14 * alive * (1.0 - wind);
            p = i.joint.xyz + SwarmTurn(p - i.joint.xyz, float3(0, 1, 0), look);
            n = SwarmTurn(n, float3(0, 1, 0), look);
        }
        // Loose stones circle their joint and are drawn in before a throw.
        else if (part > 3.5 && part < 4.5)
        {
            float orbit = (time * (0.7 + i.shard.w * 0.9) + seed * 6.283) * alive;
            p = i.joint.xyz + SwarmTurn(p - i.joint.xyz, float3(0, 1, 0), orbit);
            n = SwarmTurn(n, float3(0, 1, 0), orbit);
            p.y += sin(time * 2.1 + i.shard.w * 6.283) * 0.035 * alive;
            p = lerp(p, i.joint.xyz, 0.4 * wind);
        }

        // The step. While a foot stands it moves back exactly as fast as the body moves on: it does not slide.
        float cycle = frac(phase / stride + i.joint.w);
        float reach = planted * stride, along, up;
        if (cycle < planted)
        {
            along = (0.5 - cycle / planted) * reach;
            up = 0.0;
        }
        else
        {
            float u = (cycle - planted) / (1.0 - planted);
            along = (u * u * (3.0 - 2.0 * u) - 0.5) * reach;
            up = sin(u * 3.14159265) * _Gait.z;
        }
        // In the air the legs are tucked back and twitch.
        // In a leap the front limbs reach for the prey.
        along = lerp(along, (step(0.001, leap) * step(0.0, i.joint.z) * 0.43 - 0.18) * tall, air);
        up = lerp(up, 0.10 * tall, air) + sin(time * 9.0 + i.joint.w * 6.283 + seed * 17.0) * 0.025 * air * alive;
        p.z += along / size * carried;
        p.y += up * carried;

        // The body: bob of the walk, crouch of the wind-up, stretch and nose of the leap, squash of the landing.
        float fly = sin(leap * 3.14159265), land = saturate(1.0 - abs(leap - 0.9) / 0.1) * step(0.001, leap);
        float sy = (1.0 - 0.36 * wind) * (1.0 - 0.12 * fly) * (1.0 - 0.16 * land), sz = 1.0 + 0.30 * fly;
        float3 q = p;
        q.y *= sy;
        q.z = q.z * sz - 0.22 * tall * wind;
        // Weight: at every footfall the body drops fast and comes up slowly.
        float beat = frac(phase / stride * 2.0 + seed);
        float dip = min(beat * 4.0, (1.0 - beat) * 1.3333);
        q.y -= _Gait.w * dip * ground;
        q.x += sin(time * 55.0 + seed * 40.0) * 0.012 * wind * wind * alive;
        // It leans into its turn and forward with its speed (C holds the speed while it lives and is not flinching).
        float3 right = normalize(UNITY_MATRIX_M._m00_m10_m20), ahead = normalize(UNITY_MATRIX_M._m02_m12_m22);
        float moving = whole * alive * ground * step(hurt, 0.001) * (1.0 - rise);
        float bank = clamp(dot(push, right) * 0.10, -0.38, 0.38) * moving;
        float stoop = (clamp(dot(push, ahead) * 0.03, 0.0, 0.2) + (dip - 0.4) * 0.05 * saturate(dot(push, ahead) * 0.5)) * moving;
        float nose = -0.45 * sin(leap * 6.2831853) + stoop;
        float3 middle = float3(0, tall * 0.45, 0);
        q = middle + SwarmTurn(q - middle, float3(1, 0, 0), nose);
        q = SwarmTurn(q, float3(0, 0, 1), bank);
        float body = 1.0 - carried * ground;
        p = lerp(p, q, body);
        n = SwarmTurn(SwarmTurn(n, float3(1, 0, 0), nose * body), float3(0, 0, 1), bank * body);

        // Without weight (thrown up by a Void mark) the whole body turns slowly; the floating kind does so only a little.
        float drift = air * (1.0 - step(0.001, leap)) * alive;
        float yaw = drift * 1.5 * sin(time * 0.7 + seed * 6.283), tilt = drift * 0.4 * sin(time * 0.9 + seed * 9.0);
        p = middle + SwarmTurn(SwarmTurn(p - middle, float3(0, 1, 0), yaw), float3(1, 0, 0), tilt);
        n = SwarmTurn(SwarmTurn(n, float3(0, 1, 0), yaw), float3(1, 0, 0), tilt);

        // Thrown by the blow that killed it: it goes over backwards as it flies.
        float tumble = -flying * (3.5 + 3.0 * seed);
        p = middle + SwarmTurn(p - middle, float3(1, 0, 0), tumble);
        n = SwarmTurn(n, float3(1, 0, 0), tumble);
        // Climbing out of the tear or the ground: sunk, thin and wriggling; the part below its own base is cut away.
        p.y -= rise * tall * 1.15;
        p.xz *= 1.0 - 0.35 * rise;
        p.x += sin(time * 14.0 + p.y * 9.0 + seed * 12.0) * 0.03 * rise;
        float above = p.y;

        // Dying: every shard turns about its own middle and shrinks at the end of its flight.
        float r = saturate(i.shard.w), start = r * 0.2;
        float t = saturate((breaking - start) / (1.0 - start)) * step(0.0001, breaking);
        float3 centre = i.shard.xyz + (p - from);
        float3 spin = normalize(float3(r - 0.5, frac(r * 5.3) - 0.5, frac(r * 9.7) - 0.5) + 1e-4);
        float turned = t * (5.0 + 9.0 * r), gone = smoothstep(0.7, 1.0, t);
        p = centre + SwarmTurn(p - centre, spin, turned) * (1.0 - gone);
        n = SwarmTurn(n, spin, turned);

        float3 ws = TransformObjectToWorld(p), own = ws - TransformObjectToWorld(centre);
        float base = UNITY_MATRIX_M._m13;
        // The shards fly away from the push, out from the middle and up, then fall to the ground under the body.
        float seconds = t * _Shape.z;
        float pushed = length(push);
        float3 pushSafe = push * (min(pushed, 12.0) / max(pushed, 1e-4));
        float3 outward = TransformObjectToWorldDir(i.shard.xyz - middle + float3(0, 0.02, 0), true);
        float3 speed = pushSafe * (0.35 + 0.5 * r) + outward * (1.6 + 2.2 * frac(r * 7.13)) + float3(0, 2.0 + 2.5 * frac(r * 13.7), 0);
        ws += speed * seconds;
        ws.y -= 11.0 * seconds * seconds;
        // Lift, the height the floating kind keeps, its slow bob, and the flinch along the push.
        float hover = floats * (1.0 - rise) + (floats > 0.01 ? sin(time * 1.7 + seed * 6.283) * 0.07 * alive * (1.0 - rise) : 0.0);
        ws.y += lift + hover;
        ws += pushSafe / max(min(pushed, 12.0), 1.0) * (0.20 * hurt * step(dying, 0.0001));
        if (t > 0.0)
        {
            ws.y = max(ws.y, base + 0.02);
            // A shard that flies at the camera shrinks away instead of covering the picture.
            ws -= own * (1.0 - smoothstep(1.0, 3.4, distance(GetCameraPositionWS(), ws - own)));
        }

        // The shade of a floating body lies on the ground under it and shrinks as the body leaves or breaks.
        float shade = step(4.5, part);
        if (shade > 0.5)
        {
            float keep = (1.0 - breaking) * (1.0 - rise) * saturate(1.0 - lift * 0.4);
            ws = TransformObjectToWorld(float3(i.p.x * keep, i.p.y, i.p.z * keep));
            n = float3(0, 1, 0);
        }
        SwarmMoved o;
        o.ws = ws;
        o.nw = TransformObjectToWorldNormal(n);
        // The blow that throws it flashes and fades over the flight; the fourth number is the breaking.
        // The blow that kills flashes only for the first fifth of the flight, and only on crystal and outline (see Frag).
        o.state = float4(max(hurt * whole, saturate(1.0 - flying * 5.0) * (1.0 - whole)), frozen, burn, breaking);
        o.fly = float4(from, 1.0 - whole);
        o.more = float4(wind, rise, mark, seed);
        o.at = float3(saturate(from.y / tall), (rise > 0.001 && shade < 0.5) ? above : 1.0, shade * (1.0 + step(1e-5, dot(i.p.xz, i.p.xz))));
        return o;
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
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
            #define LOOK_FOE_WORD (((uint)(_Foe + 0.5)) << 24)
            #include "LookCommon.hlsl"
            struct V
            {
                float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float4 c:TEXCOORD2;
                float4 state:TEXCOORD3; float4 more:TEXCOORD4; float3 at:TEXCOORD5; float fog:TEXCOORD6; float4 fly:TEXCOORD7;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            V Vert(SwarmIn i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                SwarmMoved m = SwarmMove(i);
                o.ws = m.ws;
                o.pos = TransformWorldToHClip(m.ws);
                o.nw = m.nw;
                o.c = i.c;
                o.state = m.state;
                o.more = m.more;
                o.at = m.at;
                o.fly = m.fly;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                clip(i.at.y);
                // The soft shade under a floating body: dark in the middle, thinned out in dots towards the rim, weaker at night.
                if (i.at.z > 0.5)
                {
                    float soft = saturate(2.0 - i.at.z);
                    float cover = soft * (0.35 + 0.65 * soft) * 0.62 * (1.0 - 0.6 * saturate(_LookWeather.y));
                    clip(cover - InterleavedGradientNoise(i.pos.xy, 0));
                    return half4(MixFog(float3(0.012, 0.014, 0.02), i.fog), 1);
                }
                float hurt = i.state.x, frozen = i.state.y, burn = i.state.z, dying = i.state.w;
                float wind = i.more.x, rise = i.more.y, mark = i.more.z, seed = i.more.w, h = i.at.x;
                float crystal = i.c.r, crease = i.c.g, tone = i.c.b;
                float3 n = normalize(i.nw);
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                float nv = saturate(dot(n, v)), rim = pow(1.0 - nv, 3.0);
                // A matt dark body with grown crystal that glows from inside and breathes.
                float3 dark = _BaseColor.rgb * (0.8 + 0.4 * tone) * lerp(0.5, 1.0, crease);
                // Crystal is clear: deep where one looks into it, bright where the face turns away.
                float3 stone = _CrystalColor.rgb * (0.75 + 0.5 * tone) * lerp(0.6, 1.25, pow(1.0 - nv, 1.5));
                float3 col = lerp(dark, stone, crystal);
                float breath = lerp(0.72 + 0.28 * sin(_Time.y * 3.1 + seed * 6.283 + h * 5.0), 0.35, frozen);
                float night = lerp(1.0, 1.6, saturate(_LookWeather.y));
                // By day crystal is lit stone with a little light of its own, so the dark body stays dark and nothing blooms over it;
                // by night it glows. The faces marked hottest (belly, iris rim, palm light, eyes) always shine.
                float nightShare = saturate(_LookWeather.y);
                float hotFace = crystal * step(0.95, tone);
                float3 e = _GlowColor.rgb * (crystal * breath * (0.16 + 0.55 * nightShare) * (0.55 + 0.45 * crease)) + _GlowColor.rgb * (hotFace * (0.9 + 0.5 * nightShare) * (0.8 + 0.2 * breath)) + _HotColor.rgb * (hotFace * 0.10 + crystal * rim * 0.12);
                // The wind-up of a bite lights the crystal and the whole outline: the moment to answer.
                e += lerp(_GlowColor.rgb, _HotColor.rgb, wind) * (wind * wind * (crystal * 1.2 + 0.04 + rim * 0.22));
                // Burning: the glow runs up the body, the part behind the front is charred.
                float front = burn * 1.35, lick = 0.5 + 0.5 * sin(_Time.y * 17.0 + i.ws.x * 9.0 + i.ws.z * 7.0 + h * 13.0);
                float under = step(h, front + 0.06 * lick);
                float fire = saturate(1.0 - (front - h) * 2.6) * under;
                // Thin bright veins that wander over the body: fire and breaking light live in them, never on the whole skin.
                float3 q = i.ws * 9.0 + seed * 17.0;
                float vein = sin(q.x + 1.7 * sin(q.y * 0.9 + _Time.y * 3.0)) + sin(q.z + 1.3 * sin(q.x * 0.8)) + sin(q.y * 1.3 + 1.1 * sin(q.z * 0.7));
                vein = pow(saturate(1.0 - abs(vein) * 1.15), 2.0);
                e += float3(2.9, 0.72, 0.08) * ((fire * (0.10 + 1.0 * vein) * (0.55 + 0.45 * lick) + 0.05 * vein) * saturate(burn * 4.0));
                col *= 1.0 - 0.55 * under * saturate(burn * 2.0);
                // Frozen: pale, still, the light inside almost out, a bright cold rim.
                col = lerp(col, float3(0.16, 0.42, 0.72), frozen * 0.78);
                e *= 1.0 - 0.75 * frozen;
                e += float3(0.55, 0.85, 1.25) * (frozen * (pow(1.0 - nv, 2.2) * 1.0 + 0.04));
                // A crystal mark shows as an outline in the colour of its family.
                float3 fam = mark < 1.5 ? _Fam0.rgb : mark < 2.5 ? _Fam1.rgb : mark < 3.5 ? _Fam2.rgb : _Fam3.rgb;
                e += fam * (step(0.5, mark) * (rim * 0.9 + 0.05) * (0.7 + 0.3 * sin(_Time.y * 7.0 + seed * 30.0)));
                // A hit flashes in the light of its family (white made a crowd of husks); a body that breaks is lit from its
                // cracks; the cut of the rise glows.
                float dead = step(0.5, i.fly.w), whole = 1.0 - dead;
                col = lerp(col, saturate(_GlowColor.rgb * 0.55 + 0.01), hurt * (0.10 + 0.30 * rim) * whole);
                e += lerp(_GlowColor.rgb * 0.95, _HotColor.rgb * 0.5, 0.10) * (hurt * (0.10 + 0.70 * rim + 0.45 * crystal) * whole);
                // Thrown and breaking: the body keeps its own colours, goes dark towards its outline and carries a few thin hot
                // cracks that stay on it as it turns; its pieces are its own crystal. Never a pale flash over the whole skin.
                if (dead > 0.5)
                {
                    float3 k = i.fly.xyz * 7.0 + seed * 17.0;
                    float wave = sin(k.x + 1.7 * sin(k.y * 0.9)) + sin(k.z + 1.3 * sin(k.x * 0.8)) + sin(k.y * 1.3 + 1.1 * sin(k.z * 0.7));
                    float crack = pow(saturate(1.0 - abs(wave) * 3.2), 2.0);
                    col = lerp(col, _CrystalColor.rgb * (0.7 + 0.5 * tone), saturate(dying * 4.0) * 0.6);
                    col *= 1.0 - 0.6 * saturate(rim * 1.6 + 0.15);
                    e = e * 0.5 + _GlowColor.rgb * (hurt * (0.25 * crystal + 0.45 * rim)) + (_GlowColor.rgb * 2.2 + _HotColor.rgb * 0.12) * (crack * (1.0 - 0.7 * dying));
                }
                e += _GlowColor.rgb * (rise * saturate(1.0 - i.at.y * 6.0) * 1.5);
                LookSurfaceData s;
                s.col = col;
                s.n = n;
                s.smooth = lerp(lerp(0.38, 0.86, crystal), 0.92, frozen);
                s.metal = 0.0;
                s.ao = lerp(0.6, 1.0, crease);
                s.height = 0.8;
                s.emission = e * LookEyeDim(0.75);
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
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct V { float4 pos:SV_POSITION; float cut:TEXCOORD0; };
            V Vert(SwarmIn i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                SwarmMoved m = SwarmMove(i);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 l = normalize(_LightPosition - m.ws);
                #else
                    float3 l = _LightDirection;
                #endif
                o.pos = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(m.ws, m.nw, l)));
                o.cut = m.at.z > 0.5 ? -1.0 : m.at.y;
                return o;
            }
            half4 Frag(V i):SV_Target { clip(i.cut); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct V { float4 pos:SV_POSITION; float cut:TEXCOORD0; };
            V Vert(SwarmIn i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                SwarmMoved m = SwarmMove(i);
                o.pos = TransformWorldToHClip(m.ws);
                o.cut = m.at.z > 0.5 ? -1.0 : m.at.y;
                return o;
            }
            half4 Frag(V i):SV_Target { clip(i.cut); return i.pos.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct V { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float cut:TEXCOORD1; };
            V Vert(SwarmIn i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                SwarmMoved m = SwarmMove(i);
                o.pos = TransformWorldToHClip(m.ws);
                o.n = m.nw;
                o.cut = m.at.z > 0.5 ? -1.0 : m.at.y;
                return o;
            }
            half4 Frag(V i):SV_Target { clip(i.cut); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
