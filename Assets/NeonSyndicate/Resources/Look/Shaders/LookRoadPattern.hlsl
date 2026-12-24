#ifndef NS_LOOK_ROAD_PATTERN
#define NS_LOOK_ROAD_PATTERN
// The stone pattern of the roads (LookRoad.shader). Everything is in metres. The same maths, with the same names and
// numbers, stands in tools/look/proof/road_pattern.py, which draws the proof pictures without the game. Change both.
// Needs LookHash from LookCommon.hlsl.

struct RoadCell { float joint; float mean; float h; float su; float sv; };

struct RoadStone
{
    float tone;      // how light the stone is (1 = the plain sett)
    float joint;     // 1 in a joint
    float mean;      // what joints too small to see still darken
    float su, sv;    // slope of the stone's edge across and along
    float gloss;
    float h;         // one number per stone
    float brass;
    float crystal;
    float facet;     // which cut face of a lozenge
    float track;     // 1 on the polished slabs of a wheel track
    float gone;      // country road: the sett is missing, sand and grass lie there
    float dish;      // 1 in the hollow of the gutter
};

// Share of a pixel of width fw that lies inside an edge at signed distance d (positive is inside).
float RoadCover(float d, float fw) { return saturate(d / max(fw, 1e-5) + 0.5); }

// Stones in courses: courses run along u, each shifted by its own amount and cut to its own stone length (jit), so no
// two courses match. Joints fade out before they are smaller than a pixel, so the road never shimmers at speed.
RoadCell RoadBond(float u, float v, float cu, float cv, float fwu, float fwv, float seed, float jw, float jit)
{
    RoadCell c;
    float j = floor(v / cv);
    float hj = LookHash(float2(j + seed, j * 0.37 + 1.7));
    cu *= 1.0 + jit * (LookHash(float2(j * 1.3 + 7.7, seed)) - 0.5);
    float uu = u / cu + hj * 7.0, i = floor(uu);
    float fu = (uu - i - 0.5) * cu, fv = (v / cv - j - 0.5) * cv;
    c.h = LookHash(float2(i + seed * 3.1, j + 17.0 + seed));
    float du = cu * 0.5 - abs(fu), dv = cv * 0.5 - abs(fv);
    float jw2 = jw + 0.012 * saturate(1.0 - max(du, dv) / 0.035);     // worn corners
    float visu = saturate(1.6 - fwu / (cu * 0.5)), visv = saturate(1.6 - fwv / (cv * 0.5));
    c.joint = max((1.0 - RoadCover(du - jw2, fwu)) * visu, (1.0 - RoadCover(dv - jw2, fwv)) * visv);
    c.mean = (1.0 - visu) * (2.0 * jw / cu) + (1.0 - visv) * (2.0 * jw / cv);
    float bev = 0.03;
    c.su = ((du < dv && du < jw + bev) ? -sign(fu) : 0.0) * visu + (c.h - 0.5) * 0.14 * visu;
    c.sv = ((dv <= du && dv < jw + bev) ? -sign(fv) : 0.0) * visv + (frac(c.h * 7.3) - 0.5) * 0.14 * visv;
    return c;
}

// A flat cut crystal lozenge with a brass collar: x crystal, y brass, z which facet.
float3 RoadLozenge(float dx, float dz, float ax, float az, float fw)
{
    float r = abs(dx) / ax + abs(dz) / az, k = fw / min(ax, az);
    float cr = RoadCover(1.0 - r, k);
    return float3(cr, saturate(RoadCover(1.28 - r, k) - cr), (dx > 0 ? 1.0 : 0.0) + (dz > 0 ? 2.0 : 0.0));
}

void RoadTake(inout RoadStone o, RoadCell c) { o.joint = c.joint; o.mean = c.mean; o.su = c.su; o.sv = c.sv; o.h = c.h; }

// One road strip. p.x across (0 in the middle), p.y along; w world xz (for variation); fw pixel size of p in metres;
// n = (3 m noise, 1.6 m noise, 15 m noise, long scuff noise). kind: 0 street, 1 avenue, 2 boulevard, 3 highway, 4 country.
RoadStone RoadStrip(float2 p, float2 w, float2 fw, float4 n, float hw, float lanes, float med, float lw, float kind)
{
    RoadStone o = (RoadStone)0;
    bool rural = kind > 3.5;
    float big = kind > 3.5 ? 1.2 : kind > 2.5 ? 1.6 : 1.0;
    float x = p.x, z = p.y, ax = abs(x);
    // Setts between and beside the tracks: courses across the road, hand laid, so they wander a little.
    RoadCell s = RoadBond(x + 0.03 * n.y, z + 0.05 * n.x + 0.02 * n.y, 0.26 * big, 0.17 * big, fw.x, fw.y, 1.0, 0.007, 0.35);
    RoadTake(o, s);
    o.tone = 0.80 + 0.34 * s.h * s.h + 0.12 * step(0.93, s.h) - 0.14 * step(s.h, 0.06);
    o.gloss = 0.22 + 0.1 * s.h;
    // A repair every now and then: a field of other, darker or paler setts.
    float mend = smoothstep(0.42, 0.5, n.z * 0.6 + n.x * 0.25 + 0.18);
    o.tone *= lerp(1.0, 0.86 + 0.2 * LookHash(floor(w / 7.0)), mend);
    // The standing strip of a street: the same setts laid on the slant.
    if (kind < 0.5 && ax > lw + 0.09 && ax < hw - 0.95)
    {
        float r2 = 0.70710678, fd = (fw.x + fw.y) * r2;
        RoadCell d = RoadBond((x + z) * r2, (x - z) * r2 + 0.04 * n.x, 0.26, 0.17, fd, fd, 7.0, 0.007, 0.35);
        o.tone = 0.82 + 0.24 * d.h; o.joint = d.joint; o.mean = d.mean; o.h = d.h;
        o.su = (d.su + d.sv) * r2; o.sv = (d.su - d.sv) * r2;
    }
    float lane = clamp(floor((ax - med * 0.5) / lw), 0.0, lanes - 1.0);
    float tx = ax - (med * 0.5 + (lane + 0.5) * lw);
    if (!rural)
    {
        // The wheel tracks: one per lane, two rows of long slabs polished dark by hover keels.
        if (abs(tx) < 0.62)
        {
            RoadCell t = RoadBond(z, tx + 0.62, 2.1 * big, 0.62, fw.y, fw.x, 3.0 + lane, 0.006, 0.5);
            float keel = 0.5 + 0.5 * n.w;
            o.tone = (0.50 + 0.12 * t.h) * (0.93 + 0.14 * keel) * (1.0 - 0.10 * smoothstep(0.45, 0.0, abs(tx)));
            o.joint = t.joint; o.mean = t.mean; o.h = t.h; o.su = t.sv * sign(x); o.sv = t.su;
            o.gloss = 0.50 + 0.14 * keel; o.track = 1.0;
        }
    }
    else
    {
        // Country road: ruts in place of slabs, setts missing, sand and grass between them, a ragged edge.
        float rut = smoothstep(0.20, 0.05, abs(abs(tx) - 0.62) + 0.05 * n.y);
        float ragged = hw - 0.9 - 0.8 * (n.x * 0.5 + 0.5) - 0.3 * n.y;
        o.gone = saturate((n.z * 0.7 + n.x * 0.5 + (o.h - 0.5) * 0.7 + rut * 0.55 + smoothstep(ragged - 0.9, ragged, ax) * 1.4 - 0.52) * 10.0);
        o.gone = max(o.gone, step(ragged, ax));
        o.tone *= (1.0 - 0.25 * rut) * 0.94;
    }
    // Lane courses: one pale stretcher course between two lanes of a side (and beside a street's standing strip), with a
    // small square crystal stud every 7 m.
    float stud = 0.0;
    if (lanes > 1.5 || kind < 0.5)
    {
        float k = clamp(round((ax - med * 0.5) / lw), 1.0, kind < 0.5 ? lanes : lanes - 1.0);
        float dv = ax - (med * 0.5 + k * lw);
        if (abs(dv) < 0.085)
        {
            RoadCell c = RoadBond(z, dv + 0.085, 0.62, 0.17, fw.y, fw.x, 11.0, 0.007, 0.3);
            o.tone = 1.14 + 0.12 * c.h; o.joint = c.joint; o.mean = c.mean; o.su = 0.0; o.sv = c.su; o.gloss = 0.3; o.track = 0.0;
        }
        float zc = (floor(z / 7.0) + 0.5) * 7.0;
        stud = RoadCover(0.055 - max(abs(dv), abs(z - zc)), max(fw.x, fw.y));
    }
    // The middle: a pale band of long stones, a brass strip, a cut crystal lozenge every 9 m.
    float mid = max(med * 0.5, 0.20);
    if (ax < mid)
    {
        RoadCell c = RoadBond(z, x + mid, 0.78, max(mid * 2.0 / max(1.0, round(mid * 2.0 / 0.3)), 0.2), fw.y, fw.x, 13.0, 0.007, 0.3);
        o.tone = (rural ? 1.0 : 1.16) + 0.12 * c.h; o.joint = c.joint; o.mean = c.mean; o.su = c.sv; o.sv = c.su; o.gloss = 0.3; o.track = 0.0;
    }
    float sx = med < 0.5 ? 0.0 : med * 0.5 - 0.07;                   // one strip in the middle, or one on each rim of a median
    float brass = RoadCover(0.028 - abs(ax - sx), fw.x);
    float step9 = rural ? 18.0 : 9.0;
    float zl = (floor(z / step9) + 0.5) * step9;
    float3 loz = RoadLozenge(x, z - zl, 0.13, 0.42, max(fw.x, fw.y * 0.31));
    if (med > 1.5) loz.xy = 0.0;                                     // a wide median is planted or walled: nothing to inlay
    if (rural)
    {
        float left = smoothstep(-0.1, 0.25, n.z + 0.3 * n.x);        // most of the old brass is gone
        brass *= left; loz.y *= left; loz.x *= step(0.45, LookHash(float2(floor(z / step9), 3.0)));
        stud = 0.0; o.joint *= 1.0 - o.gone; brass *= 1.0 - o.gone; loz.y *= 1.0 - o.gone;
    }
    else
    {
        // The gutter: three courses of long stones along the kerb, dished and damp.
        float e = hw - ax;
        if (e < 0.95)
        {
            RoadCell g = RoadBond(z, e, 0.95, 0.3167, fw.y, fw.x, 19.0, 0.007, 0.3);
            o.dish = smoothstep(0.95, 0.3, e);
            o.tone = (0.60 + 0.14 * g.h) * (1.0 - 0.18 * o.dish); o.joint = g.joint; o.mean = g.mean; o.h = g.h;
            o.su = -g.sv * sign(x); o.sv = g.su; o.gloss = 0.34; o.track = 0.0;
        }
    }
    o.brass = saturate(brass + loz.y); o.crystal = saturate(loz.x + stud); o.facet = loz.z;
    return o;
}

// Where ways meet: a rim course, rings of setts, a great ring of curved slabs, a star of polished slabs with a round cut
// crystal at its heart. p is metres from the middle, hs the half sizes of the square.
RoadStone RoadJunction(float2 p, float2 hs, float fw, float4 n)
{
    RoadStone o = (RoadStone)0;
    const float TAU = 6.2831853;
    float x = p.x, z = p.y, r = length(p) + 1e-5, a = atan2(z, x);
    float R = min(hs.x, hs.y) - 0.9;
    float ca = cos(a), sa = sin(a);
    if (r < R)
    {
        RoadCell c = RoadBond(a * floor(r / 0.17 + 1.0) * 0.17, r + 0.03 * n.x, 0.26, 0.17, fw, fw, 23.0, 0.007, 0.35);
        RoadTake(o, c);
        o.su = c.sv * ca - c.su * sa; o.sv = c.sv * sa + c.su * ca;
        o.tone = 0.84 + 0.30 * c.h;
    }
    else
    {
        RoadCell c = RoadBond(x, z + 0.05 * n.x, 0.26, 0.17, fw, fw, 29.0, 0.007, 0.35);
        RoadTake(o, c);
        o.tone = 0.82 + 0.30 * c.h;
    }
    o.gloss = 0.22 + 0.1 * o.h;
    // The great ring: a band of 24 long curved slabs with a brass strip inside it.
    if (r > R - 0.5 && r < R)
    {
        float t = a / TAU * 24.0, fa = (frac(t) - 0.5) * (TAU / 24.0) * r;
        float dj = (TAU / 24.0) * r * 0.5 - abs(fa);
        o.joint = max(1.0 - RoadCover(dj - 0.009, fw), 1.0 - RoadCover(min(r - (R - 0.5), R - r) - 0.009, fw));
        o.tone = 1.12 + 0.14 * LookHash(float2(floor(t) + 41.0, 5.0)); o.mean = 0.0; o.su = 0.0; o.sv = 0.0;
    }
    float brass = RoadCover(0.03 - abs(r - (R - 0.58)), fw);
    // The star: eight points of polished slabs, every second one longer, each split down its middle into a darker and
    // a paler half.
    float Rs = R - 0.9, t8 = a / TAU * 8.0 + 0.5;
    float wd = abs(frac(t8) - 0.5) * 2.0;                             // 0 on the axis of a point, 1 between two points
    float tip = (fmod(floor(t8) + 16.0, 2.0) < 0.5 ? 1.0 : 0.68) * Rs, inner = 0.30 * Rs;
    float edge = tip - (tip - inner) * wd;
    if (r < edge)
    {
        float halfSide = step(0.5, frac(t8));
        o.tone = (0.56 + 0.20 * halfSide) * (0.94 + 0.12 * LookHash(float2(floor(t8) + 3.0, halfSide)));
        float sj = max(1.0 - RoadCover(wd * r * 0.39 - 0.008, fw), 1.0 - RoadCover((edge - r) - 0.009, fw));
        float cj = 1.0 - RoadCover(abs(frac(r / 1.3 + 0.37 * floor(a / TAU * 16.0)) - 0.5) * 1.3 - 0.008, fw);
        o.joint = max(sj, cj * 0.8); o.mean = 0.0; o.su = 0.0; o.sv = 0.0; o.gloss = 0.56; o.track = 1.0;
    }
    brass = max(brass, RoadCover(0.02 - abs(edge - r), fw) * step(inner * 0.9, r));
    // The heart: a round cut crystal in a brass ring, and a small lozenge beyond each of the four long points.
    float cr = RoadCover(0.30 - r, fw);
    brass = max(brass, RoadCover(0.40 - r, fw) - cr);
    float a4 = floor(a / TAU * 4.0 + 0.5) * TAU / 4.0, c4 = cos(a4), s4 = sin(a4);
    float2 l = p - float2(c4, s4) * (Rs + 0.42);
    float3 loz = RoadLozenge(-l.x * s4 + l.y * c4, l.x * c4 + l.y * s4, 0.11, 0.30, fw);
    // A rim course of long stones along the square edge.
    float ex = hs.x - abs(x), ez = hs.y - abs(z), e = min(ex, ez);
    if (e < 0.32)
    {
        RoadCell g = RoadBond(ex < ez ? z : x, e, 0.95, 0.32, fw, fw, 37.0, 0.007, 0.3);
        o.tone = 1.04 + 0.14 * g.h; o.joint = g.joint; o.mean = g.mean; o.track = 0.0;
    }
    o.brass = saturate(brass + loz.y); o.crystal = saturate(cr + loz.x); o.facet = (x > 0 ? 1.0 : 0.0) + (z > 0 ? 2.0 : 0.0);
    return o;
}

// A place to cross: a band of long slabs laid across the road between two brass strips, with a row of lozenges in it.
// p.x across the road, p.y from 0 to width along it.
RoadStone RoadCrossing(float2 p, float width, float2 fw)
{
    RoadStone o = (RoadStone)0;
    RoadCell c = RoadBond(p.x, p.y, 1.25, width / 8.0, fw.x, fw.y, 43.0, 0.009, 0.4);
    RoadTake(o, c);
    o.tone = 1.10 + 0.14 * c.h; o.gloss = 0.30 + 0.1 * c.h;
    float brass = max(RoadCover(0.03 - abs(p.y - 0.09), fw.y), RoadCover(0.03 - abs(p.y - (width - 0.09)), fw.y));
    float xc = (floor(p.x / 1.75) + 0.5) * 1.75;
    float3 loz = RoadLozenge(p.x - xc, p.y - width * 0.5, 0.15, 0.52, max(fw.x, fw.y * 0.3));
    o.brass = saturate(brass + loz.y); o.crystal = loz.x; o.facet = loz.z;
    return o;
}
#endif
