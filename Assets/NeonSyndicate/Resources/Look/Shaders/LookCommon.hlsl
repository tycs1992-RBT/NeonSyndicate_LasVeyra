#ifndef NS_LOOK_COMMON
#define NS_LOOK_COMMON
// Shared parts of the Look Revamp shaders: noise, region (green, frost, dust, city), weather, scanned map sampling,
// moss, grime, snow, puddles and the lighting call. The globals are filled by LookWorld (Core/Look/LookWorld.cs).
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE3D(_LookNoise);   SAMPLER(sampler_LookNoise);
TEXTURE2D(_LookMossC);   SAMPLER(sampler_LookMossC);
TEXTURE2D(_LookMossN);
TEXTURE2D(_LookRegion);  SAMPLER(sampler_LookRegion);
float4 _LookRegionST;    // xy scale, zw offset from world xz to the region map
#ifndef NS_LOOK_WEATHER_DECLARED
float4 _LookWeather;     // x wetness, y night, z ripples (rain falling now), w game time in seconds
#endif
float _LookEye;          // how far the eye is open: 1 by day, about 3.5 on a dark night (NeonUrpPost)
// Lights that carry their own glow go down as the eye opens, so they keep their colour (share 0: not at all, 1: wholly).
float LookEyeDim(float share) { return pow(max(_LookEye, 1.0), -share); }
float4 _LookAir;         // rgb haze tint towards the sun, w strength
float4 _LookMist;        // x ground mist density, y how fast it thins with height, z the height it lies on
float _LookInside;       // 1 while the camera is under a roof: rooms near it stay dry and unmossed
float _LookPuddle;       // 0 to 1, how far the rain has filled the puddles (LookRain.cs)
// The night of LookNight.cs. All of it is zero while that code does not run, and then nothing here changes a picture.
float4 _LookMoon;        // rgb the cool light the moon lays on everything outdoors, w how much of it also draws a rim
float4 _LookMoonDir;     // xyz towards the moon
float4 _LookPool[8];     // xyz the foot of a crystal near the camera, w how far its light reaches over the ground (metres)
float4 _LookPoolTint[8]; // rgb the light it lays on the ground
float4 _LookSoot[4];     // xyz a fire near the camera, w how far its soot reaches (metres)
float4 _LookNightCount;  // x crystals in _LookPool, y fires in _LookSoot
// The foe rim of LookFoes.cs. All of it is zero while that code does not run or by day, and then nothing here changes a picture.
float4 _LookFoe;         // x strength now, y metres at which the rim is widest, z and w the metres between which it fades away
float4 _LookFoeTint[8];  // rgb by the code in a body's rendering layer bits: 1 Ember, 2 Storm, 3 Void, 4 Glass, 5 a warm neutral
// The bits of one body (LookFoeRules.cs): 24 to 26 the code, 27 locked, 28 and 29 the blow being wound up, 30 half strength.
// They come with the object, not with the material, so the batching stays whole. The swarm reads them from its material.
#ifndef LOOK_FOE_WORD
#define LOOK_FOE_WORD asuint(unity_RenderingLayer.x)
#endif
float3 LookFoeRim(float3 n, float3 v, float3 ws)
{
    if (_LookFoe.x < 0.001) return 0.0;
    uint word = LOOK_FOE_WORD;
    uint code = (word >> 24) & 7u;
    if (code == 0u) return 0.0;
    float metres = distance(ws, _WorldSpaceCameraPos);
    // Thin close by; wider on a small body far away, so that the edge is still two pixels at 25 metres.
    float edge = pow(max(1.0 - saturate(dot(n, v)), 1e-4), lerp(4.2, 1.15, saturate(metres / _LookFoe.y))) * lerp(0.55, 1.0, saturate(metres * 0.1));
    float gain = (word & (1u << 27)) != 0u ? 1.5 : 1.0;
    gain *= 1.0 + (float)((word >> 28) & 3u) * (1.0 / 3.0);
    if ((word & (1u << 30)) != 0u) gain *= 0.5;
    float away = 1.0 - smoothstep(_LookFoe.z, _LookFoe.w, metres);
    return _LookFoeTint[code].rgb * (edge * gain * away * _LookFoe.x * LookEyeDim(0.75));
}

// Four independent smooth noises, -1..1: r 4 cells, g 8 cells, b 4 cells, a 16 cells per period of 1.
float4 LookN(float3 p) { return SAMPLE_TEXTURE3D(_LookNoise, sampler_LookNoise, p) * 2.0 - 1.0; }
float4 LookNLod(float3 p) { return SAMPLE_TEXTURE3D_LOD(_LookNoise, sampler_LookNoise, p, 0) * 2.0 - 1.0; }

// r green (moss and grass), g frost, b dust, a city
float4 LookRegionAt(float3 ws)
{
    float4 r = SAMPLE_TEXTURE2D_LOD(_LookRegion, sampler_LookRegion, ws.xz * _LookRegionST.xy + _LookRegionST.zw, 0);
    // Rooms far above or below the street have no weather of their own.
    float outside = step(ws.y, 700.0) * step(-30.0, ws.y);
    return float4(r.rgb * outside, r.a);
}

float LookHash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

float3 LookScale()
{
    return float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
}

struct LookMaps { float3 col; float3 n; float3 mask; };

// One planar projection, optionally breaking the repeat with two offset copies blended by broad noise.
void LookPlane(TEXTURE2D_PARAM(cm, ss), TEXTURE2D(nm), TEXTURE2D(mm), float2 uv, float bump, bool vary, float k, out float3 c, out float3 t, out float3 m)
{
    c = 0; t = float3(0, 0, 1); m = 0;
    UNITY_BRANCH if (!vary)
    {
        c = SAMPLE_TEXTURE2D(cm, ss, uv).rgb;
        t = UnpackNormalScale(SAMPLE_TEXTURE2D(nm, ss, uv), bump);
        m = SAMPLE_TEXTURE2D(mm, ss, uv).rgb;
        return;
    }
    float l = (k * 0.5 + 0.5) * 9.0, i = floor(l), f = l - i;
    float2 o1 = sin(float2(3.0, 7.0) * i) * 0.5, o2 = sin(float2(3.0, 7.0) * (i + 1.0)) * 0.5;
    float2 dx = ddx(uv), dy = ddy(uv);
    float3 c1 = SAMPLE_TEXTURE2D_GRAD(cm, ss, uv + o1, dx, dy).rgb, c2 = SAMPLE_TEXTURE2D_GRAD(cm, ss, uv + o2, dx, dy).rgb;
    float w = smoothstep(0.2, 0.8, f - 0.15 * dot(c1 - c2, 1.0));
    c = lerp(c1, c2, w);
    t = lerp(UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(nm, ss, uv + o1, dx, dy), bump), UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(nm, ss, uv + o2, dx, dy), bump), w);
    m = lerp(SAMPLE_TEXTURE2D_GRAD(mm, ss, uv + o1, dx, dy).rgb, SAMPLE_TEXTURE2D_GRAD(mm, ss, uv + o2, dx, dy).rgb, w);
}

// Scanned maps projected along the three axes of p (metres divided by the tile size); n is the normal in the same space.
LookMaps LookTri(TEXTURE2D_PARAM(cm, ss), TEXTURE2D(nm), TEXTURE2D(mm), float3 p, float3 n, float bump, bool vary, float k)
{
    float3 w = pow(abs(n), 6.0);
    w /= w.x + w.y + w.z;
    LookMaps o;
    o.col = 0; o.n = 0; o.mask = 0;
    float3 c = 0, t = float3(0, 0, 1), m = 0;
    UNITY_BRANCH if (w.x > 0.02)
    {
        LookPlane(TEXTURE2D_ARGS(cm, ss), nm, mm, float2(p.z * (n.x < 0 ? -1 : 1), p.y), bump, vary, k, c, t, m);
        o.col += w.x * c; o.mask += w.x * m;
        o.n += w.x * float3(n.x, n.y + t.y, n.z + t.x * (n.x < 0 ? -1 : 1));
    }
    UNITY_BRANCH if (w.y > 0.02)
    {
        LookPlane(TEXTURE2D_ARGS(cm, ss), nm, mm, p.xz, bump, vary, k, c, t, m);
        o.col += w.y * c; o.mask += w.y * m;
        o.n += w.y * float3(n.x + t.x, n.y, n.z + t.y);
    }
    UNITY_BRANCH if (w.z > 0.02)
    {
        LookPlane(TEXTURE2D_ARGS(cm, ss), nm, mm, float2(p.x * (n.z > 0 ? -1 : 1), p.y), bump, vary, k, c, t, m);
        o.col += w.z * c; o.mask += w.z * m;
        o.n += w.z * float3(n.x + t.x * (n.z > 0 ? -1 : 1), n.y + t.y, n.z);
    }
    o.n = normalize(o.n);
    return o;
}

// The normal of a mesh-UV map without mesh tangents (many city meshes have none): the frame comes from the derivatives.
float3 LookUvNormal(float3 t, float3 n, float3 ws, float2 uv)
{
    float3 dpx = ddx(ws), dpy = ddy(ws);
    float2 dux = ddx(uv), duy = ddy(uv);
    float s = dux.x * duy.y - duy.x * dux.y < 0 ? -1.0 : 1.0;
    float3 T = (dpx * duy.y - dpy * dux.y) * s, B = (dpy * dux.x - dpx * duy.x) * s;
    T = normalize(T - n * dot(T, n) + 1e-6);
    B = normalize(B - n * dot(B, n) + 1e-6);
    return normalize(t.x * T + t.y * B + t.z * n);
}

struct LookSurfaceData
{
    float3 col;
    float3 n;        // world
    float smooth;
    float metal;
    float ao;
    float height;    // 0 deep in a joint, 1 on top
    float3 emission;
};

struct LookWear
{
    float macro;     // broad light and dark variation
    float grime;     // soot, rain streaks, dirt near the street
    float moss;
    float dust;
    float snow;
    float wet;       // how far rain changes it
    float puddle;    // pools on flat ground
};

// Small rings from falling rain on flat water.
float2 LookRipples(float2 p, float time)
{
    float2 sum = 0;
    for (int i = 0; i < 2; i++)
    {
        float2 q = p * (3.1 + i * 1.7) + i * 7.3, c = floor(q), f = q - c - 0.5;
        float h = LookHash(c), t = frac(time * 0.9 + h);
        float2 o = (float2(LookHash(c + 3.7), LookHash(c + 9.1)) - 0.5) * 0.4;
        float d = length(f - o), ring = sin((d - t * 0.55) * 42.0) * smoothstep(0.10, 0.0, abs(d - t * 0.5)) * (1.0 - t);
        sum += normalize(f - o + 1e-4) * ring;
    }
    return sum;
}

// Coloured light that the crystals near the camera lay on the ground and on the foot of walls: no real light, a short list.
float3 LookPools(float3 ws, float3 n)
{
    float3 sum = 0;
    int count = (int)min(_LookNightCount.x, 8.0);
    for (int i = 0; i < count; i++)
    {
        float4 q = _LookPool[i];
        // The light sits in the heart, a little above the foot, so the ground right beside the stone is lit from above.
        float3 to = float3(q.x, q.y + q.w * 0.16, q.z) - ws;
        float d2 = dot(to, to), r2 = q.w * q.w;
        if (d2 >= r2) continue;
        float fall = 1.0 - d2 / r2;
        sum += _LookPoolTint[i].rgb * (fall * fall * fall * saturate(dot(n, to * rsqrt(d2 + 1e-4)) * 0.7 + 0.3));
    }
    return sum;
}

// Soot of the fires near the camera: a black tongue up the wall above a brazier, a dark ring on the ground around it.
float LookSootAt(float3 ws)
{
    float soot = 0;
    int count = (int)min(_LookNightCount.y, 4.0);
    for (int i = 0; i < count; i++)
    {
        float4 q = _LookSoot[i];
        float3 d = ws - q.xyz;
        d.y *= d.y > 0 ? 0.42 : 1.7;
        soot = max(soot, saturate(1.0 - dot(d, d) / max(q.w * q.w, 1e-3)));
    }
    return soot;
}

// The wide noises repeat after a few dozen metres. Seen from the air that read as mown stripes and as rows of equal patches,
// so every wide layer looks up a place that is bent along slow waves and then turned by an angle of its own.
float3 LookBent(float3 ws)
{
    ws.xz += 9.0 * float2(sin(ws.z * 0.0213 + 1.3) + 0.7 * sin(ws.z * 0.0087 + ws.x * 0.0049), sin(ws.x * 0.0171 + 0.4) + 0.7 * sin(ws.x * 0.0073 - ws.z * 0.0061 + 2.1));
    return ws;
}

// 1 while a mountain of the horizon is painted: its snow lies in broad fields and its haze ends much further out.
static float LookPeak = 0.0;
// x: where ordinary things end, y: where the far ranges end (metres, 0 until the player's camera has set them).
float4 _LookView;

// Everything the world does to a surface over the years: applied after the scanned maps, the same way everywhere.
void LookWeathering(inout LookSurfaceData s, LookWear w, float3 ws, float3 ng, float4 region)
{
    float3 bent = LookBent(ws);
    float4 a = LookN(float3(bent.x * 0.825 - bent.z * 0.565, ws.y, bent.x * 0.565 + bent.z * 0.825) / 13.0);
    float4 b = LookN(float3(bent.x * 0.939 + bent.z * 0.343, ws.y, bent.z * 0.939 - bent.x * 0.343) / 61.0 + 0.37);
    // From far above the small stains melt together.
    a.r *= lerp(1.0, 0.45, smoothstep(120.0, 420.0, distance(ws, _WorldSpaceCameraPos)));
    // One fine tap (cells of 30 and 7 cm) breaks the edge of the damp band, the chips and the worn tops.
    float4 f = LookN(ws * 0.83 + 0.19);
    float up = saturate(ng.y), wall = saturate(1.0 - abs(ng.y) * 1.6);
    float cav = saturate(1.0 - s.ao * lerp(1.0, saturate(s.height * 1.5 + 0.2), 0.5));
    float lum = dot(s.col, float3(0.3, 0.6, 0.1));
    float sheltered = _LookInside * (1.0 - smoothstep(14.0, 26.0, distance(ws, _WorldSpaceCameraPos)));
    region.r *= 1.0 - sheltered;
    float open = step(ws.y, 700.0) * step(-30.0, ws.y) * (1.0 - sheltered);
    // Height over the ground: the street lies at zero, and a part that stands on a low terrace knows its own foot.
    float own = UNITY_MATRIX_M._m13, over = min(abs(ws.y), abs(ws.y - own) + step(1.2, abs(own)) * 1e3);
    // The foot of a wall or pillar, with an uneven upper edge: water stays here, so does moss.
    float foot = wall * open * (1.0 - smoothstep(0.09 + 0.07 * f.r + 0.04 * a.g, 0.24 + 0.09 * f.r + 0.06 * a.g, over));
    // Broad stains so no two metres match, with a slow drift between warm and cool.
    s.col *= 1.0 + w.macro * (a.r * 0.20 + b.r * 0.26 + a.a * 0.06);
    s.col *= lerp(float3(1, 1, 1), lerp(float3(0.93, 0.98, 1.05), float3(1.08, 1.0, 0.88), saturate(b.g * 0.7 + 0.5)), w.macro);
    // Rain streaks run down walls; soot and splashed dirt gather near the street and in the joints.
    if (w.grime > 0.001)
    {
        float2 along = float2(dot(ws.xz, normalize(float2(-ng.z, ng.x) + 1e-4)), ws.y);
        float4 st = LookN(float3(along.x * 0.21, along.y * 0.013, 0.43));
        float streak = saturate(st.g * 1.1 + 0.1) * saturate(st.r * 0.8 + 0.55);
        s.col *= 1.0 - streak * wall * w.grime * 0.55;
        float low = (1.0 - smoothstep(0.0, 1.9 + a.g * 1.1, ws.y)) * wall * region.a;
        float soot = smoothstep(-0.05, 0.75, a.b + b.r * 0.6 + wall * 0.12 + low * 0.7) * w.grime;
        s.col *= lerp(float3(1, 1, 1), float3(0.50, 0.49, 0.44), soot * 0.75);
        s.col *= lerp(1.0, 0.32, saturate(cav * 1.35 - 0.12) * saturate(w.grime * 1.4));
        // Small chips where a stone's edge was knocked: pale fresh stone, rough, a little of it on every edge.
        float chip = smoothstep(0.22, 0.36, s.height) * (1.0 - smoothstep(0.42, 0.60, s.height)) * smoothstep(0.30, 0.42, f.a) * saturate(f.r + 0.65) * saturate(w.grime * 2.0);
        s.col = lerp(s.col, s.col * 1.28 + 0.03, chip * 0.6);
        s.smooth *= 1.0 - chip * 0.45;
        // Feet polish the tops of the stones along winding lines: a pale worn track on paving and steps near the ground.
        float track = smoothstep(0.20, 0.02, abs(b.r + a.b * 0.16)) * smoothstep(0.90, 0.985, ng.y) * smoothstep(0.50, 0.78, s.height) * (1.0 - smoothstep(1.5, 4.0, over)) * step(0.001, w.puddle) * (1.0 - s.metal);
        s.col = lerp(s.col, s.col * 1.16 + lum * 0.10, track * 0.55);
        s.smooth += track * 0.09;
        // Soot under lamps and braziers.
        float fire = LookSootAt(ws) * open;
        s.col *= lerp(float3(1, 1, 1), float3(0.20, 0.185, 0.17), fire * fire * (0.62 + 0.30 * f.g) * saturate(w.grime * 2.0 + 0.3));
        s.smooth *= 1.0 - fire * 0.5;
    }
    // The damp band: dark stone up to a hand or a foot above the ground, where the wall drinks from the street.
    float soak = foot * saturate(w.wet * 2.0) * (1.0 - region.b * 0.65) * (1.0 - region.g) * (1.0 - s.metal);
    s.col *= lerp(float3(1, 1, 1), float3(0.56, 0.585, 0.57), soak * 0.85);
    s.smooth = lerp(s.smooth, max(s.smooth, 0.46), soak * 0.6);
    // Dust lies on ledges and in the open desert.
    float du = w.dust * region.b * saturate(up * 1.4 - 0.25 + a.g * 0.35 + cav * 0.3 - w.dust * 0.1);
    s.col = lerp(s.col, float3(0.46, 0.33, 0.22) * (0.8 + 0.35 * a.a), saturate(du) * 0.75);
    s.smooth *= 1.0 - saturate(du) * 0.7;
    // Moss only where water stays: in joints, at the foot of walls, on north sides, under ledges, and on tops nobody
    // walks on (sills, wall heads, boulders). Open paving keeps it in its joints and never grows round green stains.
    float mossy = w.moss * region.r;
    if (mossy > 0.01)
    {
        float shade = saturate(0.5 - dot(ng, _MainLightPosition.xyz) * 0.35), north = saturate(ng.z * 0.9 + 0.1);
        float ledge = saturate(s.n.y * 1.35 - 0.18) * smoothstep(0.25, 0.60, abs(ws.y)), under = saturate(0.5 - ng.y * 2.0) * wall;
        float high = smoothstep(0.25, 1.4, over);
        float seat = saturate(cav * (0.75 + 0.35 * up) * (1.0 - wall * high * 0.75) + foot * 0.6 + wall * ((north * 0.22 + shade * 0.12) * (1.0 - high) + under * 0.4) + ledge * 0.55);
        float m = mossy * seat * 1.15 + seat * (a.r * 0.35 + a.a * 0.20 + f.g * 0.10) - 0.30 - (lum - 0.3) * 0.25;
        float mk = smoothstep(0.03, 0.42, m) * saturate(mossy * 2.0);
        float2 mu = up > 0.6 ? ws.xz : (abs(ng.x) > abs(ng.z) ? ws.zy : ws.xy);
        float3 mc = SAMPLE_TEXTURE2D(_LookMossC, sampler_LookMossC, mu / 1.1).rgb;
        float3 mt = UnpackNormalScale(SAMPLE_TEXTURE2D(_LookMossN, sampler_LookMossC, mu / 1.1), 1.2);
        mc *= lerp(0.6, 1.15, saturate(a.g * 0.6 + 0.5)) * float3(0.50, 0.45, 0.37);
        mc = lerp(dot(mc, float3(0.3, 0.6, 0.1)), mc, 0.78);
        mc = lerp(mc, mc * float3(1.35, 1.15, 0.6), saturate(b.b * 0.7 + 0.2));
        s.col = lerp(lerp(s.col, s.col * float3(0.80, 0.93, 0.58), saturate(m * 2.0 + 0.25) * 0.4 * saturate(mossy * 2.0)), mc, mk);
        float3 mn = up > 0.6 ? float3(ng.x + mt.x, ng.y, ng.z + mt.y) : (abs(ng.x) > abs(ng.z) ? float3(ng.x, ng.y + mt.y, ng.z + mt.x) : float3(ng.x + mt.x, ng.y + mt.y, ng.z));
        s.n = normalize(lerp(s.n, normalize(mn), mk * 0.8));
        s.smooth *= 1.0 - mk * 0.75;
        s.metal *= 1.0 - mk;
    }
    // Snow settles on anything that faces the sky.
    float sn = w.snow * region.g;
    if (sn > 0.01)
    {
        // The field ends in patches. Any trace of frost in the coarse map used to make flat ground wholly white, up to a line.
        float lies = smoothstep(0.16, 0.50, region.g + a.g * 0.20 + b.a * 0.16 + f.r * 0.10 + (0.5 - s.height) * 0.12);
        float k = smoothstep(0.32, 0.62, up * 0.9 + s.n.y * 0.25 + a.g * 0.22 + sn * 0.35 - 0.42) * lies;
        if (LookPeak > 0.5)
        {
            // On a mountain the snow keeps to the gentle slopes and fills the gullies; ribs and walls are blown clean.
            float4 c = LookN(float3(bent.x, ws.y * 0.36, bent.z) / 52.0 + 0.11);
            float hold = up * 1.30 + c.r * 0.36 + b.g * 0.18 + a.g * 0.05 + (1.0 - s.ao) * 0.24 + saturate(region.g) * 0.55 - 0.74;
            k = smoothstep(0.50, 0.70, hold) * smoothstep(0.02, 0.30, region.g);
        }
        // Drifts: white on their backs, blue in their hollows, with a grain that shows close by. One flat white has no ground in it.
        float drift = saturate(0.55 + 0.50 * a.a + 0.34 * b.r + 0.16 * f.g);
        s.col = lerp(s.col, lerp(float3(0.37, 0.46, 0.61), float3(0.68, 0.725, 0.79), drift), k);
        s.n = normalize(lerp(s.n, normalize(ng + float3(a.a * 0.34 + f.r * 0.09, 0, b.a * 0.34 + f.b * 0.09)), k * 0.85));
        s.smooth = lerp(s.smooth, 0.30 + 0.22 * saturate(f.a), k);
        s.metal *= 1.0 - k;
        s.ao = lerp(s.ao, 1.0, k * 0.7);
    }
    // Rain darkens pores, fills joints and pools on flat ground.
    float wet = saturate(_LookWeather.x * w.wet) * open * (1.0 - region.g);
    float pool = 0, rim = 0;
    if (w.puddle > 0.001)
    {
        float hollow = b.a * 0.45 + a.r * 0.55 + (0.5 - s.height) * 0.55;
        // On a dry day only the deepest hollows still hold water, each inside a dark damp ring.
        float level = lerp(0.98 - 0.05 * w.puddle * region.a, 0.18, saturate(_LookPuddle * 1.1) * saturate(w.wet * 1.25) * open * (1.0 - region.g));
        float held = smoothstep(0.965, 0.992, ng.y) * w.puddle * open * (1.0 - region.g) * (1.0 - region.b * 0.9 * (1.0 - wet));
        pool = smoothstep(level, level + 0.16, hollow + 0.18) * held;
        rim = smoothstep(level - 0.20, level + 0.03, hollow + 0.18) * held;
    }
    float damp = saturate(wet * lerp(0.55, 1.0, up) + max(pool, rim * 0.6));
    s.col *= lerp(1.0, 0.52, damp * (1.0 - s.metal));
    s.smooth = lerp(s.smooth, lerp(max(s.smooth, 0.62), 0.93, pool), damp);
    if (pool > 0.01)
    {
        // Rings of falling drops near the eye; further away they would only shimmer.
        float close = saturate(1.35 - distance(ws, _WorldSpaceCameraPos) / 24.0);
        float2 r = _LookWeather.z * close > 0.01 ? LookRipples(ws.xz, _LookWeather.w) * 0.48 * _LookWeather.z * close : 0;
        s.n = normalize(lerp(s.n, normalize(float3(r.x, 1, r.y)), pool));
        s.ao = lerp(s.ao, 1, pool);
    }
}

// Distance haze plus a low ground mist, both warmer towards the sun. Every Look shader and the sky use the same air.
float3 LookFog(float3 c, float3 ws, float fogFactor)
{
#if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
    float3 to = ws - _WorldSpaceCameraPos;
    float dist = length(to);
    float3 d = to / max(dist, 1e-3);
#if defined(FOG_EXP2)
    // Haze lies low: a mountain or a high tower far away stands out of it as a pale shape long after the street at its foot
    // is gone. Close to the distance where things stop being drawn the haze is whole again, so nothing ends in plain sight.
    float ends = LookPeak > 0.5 ? _LookView.y : _LookView.x, clear = smoothstep(16.0, 150.0, ws.y) * (1.0 - smoothstep(0.72, 0.96, dist / max(ends, 1.0)));
    fogFactor = min(fogFactor, 0.72) + max(fogFactor - 0.72, 0.0) * lerp(1.0, 0.30, clear);
#endif
    float y0 = max(_WorldSpaceCameraPos.y - _LookMist.z, 0.0) * _LookMist.y, y1 = max(ws.y - _LookMist.z, 0.0) * _LookMist.y;
    float mean = abs(y1 - y0) > 1e-3 ? (exp(-y0) - exp(-y1)) / (y1 - y0) : exp(-y0);
    float keep = ComputeFogIntensity(fogFactor) * exp(-_LookMist.x * max(dist - 6.0, 0.0) * mean);
    float3 fog = unity_FogColor.rgb * lerp(float3(1, 1, 1), _LookAir.rgb, _LookAir.w * pow(saturate(dot(d, _MainLightPosition.xyz)), 4.0));
    c = lerp(fog, c, keep);
#endif
    return c;
}

// How much of the light thrown back by the ground a surface takes (hair and skin ask for less).
#ifndef LOOK_BOUNCE
#define LOOK_BOUNCE 1.0
#endif

// Is the sun shining at this point? One tap of the shadow map, cheap enough to ask about the ground in front of a wall.
float LookSunAt(float3 p)
{
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    float4 c = TransformWorldToShadowCoord(p);
    return BEYOND_SHADOW_FAR(c) ? 1.0 : SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, c.xyz).r;
#else
    return 1.0;
#endif
}

// Sunlight thrown back by the ground. The shaded side of a wall, a kerb or a coat sees a bright warm floor before it, and
// the underside of an arch sees almost nothing else. Snow throws back more than earth does, and none of its warmth.
// Set by a surface that stands in snow of its own, beyond the edge of the snow land.
static float LookOnSnow = 0.0;
float3 LookBounce(float3 ws, float3 n)
{
    float down = saturate(0.5 - 0.5 * n.y);
    float3 sun = _MainLightColor.rgb * saturate(_MainLightPosition.y) * (1.0 - _LookInside);
    if (down < 0.12 || dot(sun, 1.0) < 0.02) return 0.0;
    float2 out2 = n.xz / max(length(n.xz), 0.25);
    float lit = LookSunAt(ws + float3(out2.x * 1.5, 0.35, out2.y * 1.5));
    float3 ground = lerp(float3(0.36, 0.31, 0.24), float3(0.46, 0.52, 0.60), saturate(max(LookRegionAt(ws).g * 1.5, LookOnSnow)));
    return sun * ground * down * lerp(0.22, 1.0, lit);
}

half4 LookLight(LookSurfaceData s, float3 ws, float4 posCS, float fogCoord)
{
    InputData d = (InputData)0;
    d.positionWS = ws;
    d.positionCS = posCS;
    d.normalWS = s.n;
    d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(ws);
    d.shadowCoord = TransformWorldToShadowCoord(ws);
    d.fogCoord = InitializeInputDataFog(float4(ws, 1.0), fogCoord);
    d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(posCS);
    d.shadowMask = half4(1, 1, 1, 1);
    d.bakedGI = SampleSH(s.n);
    SurfaceData f = (SurfaceData)0;
    f.albedo = saturate(s.col);
    f.metallic = saturate(s.metal);
    f.smoothness = saturate(s.smooth);
    f.occlusion = saturate(s.ao);
    f.emission = s.emission;
    f.alpha = 1;
    f.normalTS = half3(0, 0, 1);
    half4 c = UniversalFragmentPBR(d, f);
    c.rgb += f.albedo * (1.0 - f.metallic * 0.6) * f.occlusion * LOOK_BOUNCE * LookBounce(ws, s.n);
    // The night: a cool moon over everything outdoors, so stone keeps its joints and a body its outline between the warm
    // lamps, and the coloured pools of the crystals. Both are laid on the surface's own colour and shade.
    float outdoors = step(ws.y, 700.0) * step(-30.0, ws.y) * (1.0 - _LookInside);
    if (_LookMoon.w * outdoors > 0.001)
    {
        float toMoon = dot(s.n, _LookMoonDir.xyz), nv = saturate(dot(s.n, d.viewDirectionWS));
        float rim = pow(1.0 - nv, 3.0) * saturate(toMoon * 0.6 + 0.5) * _LookMoon.w;
        c.rgb += (f.albedo * (1.0 - f.metallic * 0.6) * (saturate(toMoon * 0.55 + 0.45) + rim * 1.6) + rim * 0.05) * f.occlusion * _LookMoon.rgb * outdoors;
    }
    if (_LookNightCount.x > 0.5) c.rgb += f.albedo * (1.0 - f.metallic * 0.6) * lerp(0.55, 1.0, f.occlusion) * LookPools(ws, s.n) * LookEyeDim(0.75) * outdoors;
    c.rgb = LookFog(c.rgb, ws, d.fogCoord);
    // The foe rim lies over the fog: an enemy in the mist is the one that must be read.
    c.rgb += LookFoeRim(s.n, d.viewDirectionWS, ws);
    // The sun on something wet (an eye) can be brighter than the picture format holds; the camera's blur would smear that one
    // pixel into a black disc.
    return half4(min(max(c.rgb, 0.0), 60.0), 1);
}
#endif
