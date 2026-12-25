#ifndef LOOK_GROUND_INCLUDED
#define LOOK_GROUND_INCLUDED
// What wind and sun make of bare ground: ripples of sand, and plates of dried mud with cracks between them. Both lie only on
// flat open ground near the eye, in fields of their own, and fade before they are finer than a pixel. Needs LookCommon.hlsl.

// One set of ripples across the wind: a long gentle side and a short steep one. x height (0 to 1), y slope, z how much is seen.
float3 LookRipple(float a)
{
    float f = frac(a), crest = 0.70, up = f / crest, down = (f - crest) / (1.0 - crest), seen = saturate(1.5 - fwidth(a) * 3.2);
    return f < crest ? float3(smoothstep(0.0, 1.0, up), 6.0 * up * (1.0 - up) / crest, seen)
        : float3(1.0 - smoothstep(0.0, 1.0, down), -6.0 * down * (1.0 - down) / (1.0 - crest), seen);
}

// Plates: how far the nearest crack is, a number of the plate, and the direction towards the crack.
void LookPlates(float2 p, out float edge, out float own, out float2 away)
{
    float2 low = floor(p), part = p - low, to1 = 9.0, to2 = 9.0;
    float d1 = 99.0, d2 = 99.0;
    own = 0;
    [unroll] for (int k = 0; k < 9; k++)
    {
        float2 g = float2(k % 3 - 1, k / 3 - 1), c = low + g;
        float2 r = g + float2(LookHash(c + 1.7), LookHash(c.yx + 9.2)) * 0.86 + 0.07 - part;
        float d = dot(r, r);
        if (d < d1) { d2 = d1; to2 = to1; d1 = d; to1 = r; own = LookHash(c + 4.4); }
        else if (d < d2) { d2 = d; to2 = r; }
    }
    away = normalize(to2 - to1 + 1e-5);
    edge = dot(0.5 * (to1 + to2), away);
}

// ripple 0 to 1: how strongly the wind draws. cracked 0 to 1.5: share of the ground that dried to plates (1.4 all of it).
void LookDryGround(inout LookSurfaceData s, float3 ws, float3 ng, float bare, float ripple, float cracked)
{
    float away = distance(ws, _WorldSpaceCameraPos), level = smoothstep(0.86, 0.97, ng.y) * bare;
    UNITY_BRANCH if (level > 0.01 && away < 140.0)
    {
        float4 broad = LookN(float3(ws.x * 0.0131, 0.37, ws.z * 0.0131)), middle = LookN(float3(ws.x * 0.083, 0.11, ws.z * 0.083));
        float dry = cracked > 0.01 ? smoothstep(0.45 - cracked, 0.57 - cracked, broad.g + middle.b * 0.12) * level : 0.0;
        float field = ripple * level * (1.0 - dry) * smoothstep(-0.30, 0.12, broad.r + broad.b * 0.4);
        UNITY_BRANCH if (field > 0.01)
        {
            // The wind turns a little from field to field, so no line runs straight to the horizon.
            float turn = 0.55 + broad.a * 0.8;
            float2 wind = float2(cos(turn), sin(turn));
            float along = dot(ws.xz, float2(0.8525, 0.5227));
            float3 fine = LookRipple(along * 3.3 + middle.r * 3.1 + middle.g * 1.3), wide = LookRipple(along * 0.37 + middle.r * 0.75 + broad.g * 2.6);
            float slope = fine.y * 0.085 * fine.z + wide.y * 0.045 * wide.z;
            s.n = normalize(s.n - float3(wind.x, 0, wind.y) * slope * field);
            s.col *= 1.0 + field * ((fine.x - 0.5) * 0.20 * fine.z + (wide.x - 0.5) * 0.16 * wide.z);
            s.ao *= 1.0 - field * 0.25 * (1.0 - fine.x) * fine.z;
        }
        UNITY_BRANCH if (dry > 0.01 && away < 70.0)
        {
            float2 p = ws.xz / 0.62 + middle.rg * 0.55;
            float edge, own;
            float2 to;
            LookPlates(p, edge, own, to);
            float pixel = max(fwidth(ws.x), fwidth(ws.z)) / 0.62, seen = dry * saturate(1.45 - pixel * 6.0);
            float crack = 1.0 - smoothstep(0.018, 0.050 + pixel, edge), curl = smoothstep(0.24, 0.05, edge) * (1.0 - crack);
            // The rim of a plate curls up as it dries: it leans back towards the middle and is worn pale.
            s.n = normalize(s.n - float3(to.x, 0, to.y) * curl * 0.34 * seen + float3(own - 0.5, 0, frac(own * 7.3) - 0.5) * 0.10 * seen);
            s.col *= lerp(1.0, (0.90 + 0.22 * own) * (1.0 + 0.14 * curl) * lerp(1.0, 0.26, crack), seen);
            s.ao *= 1.0 - 0.65 * crack * seen;
            s.smooth *= 1.0 - 0.6 * crack * seen;
        }
    }
}
#endif
