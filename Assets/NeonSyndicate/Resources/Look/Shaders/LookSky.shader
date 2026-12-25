// Look Revamp sky: the same atmosphere model and inputs as the older NeonSky dome (Atmosphere.Sky.cs drives both), with
// a softer hazy air, a warm glow round the sun, sculpted clouds lit from the sun's side, thin high wisps and a horizon
// that melts into the scene's haze. Also what the reflections see. F4 adds two slow ribbons of light (teal and violet,
// gold at dusk, driven by the global _LookSkySights), a dark rolling rain ceiling with far curtains of rain, and a
// fine dither so the long gradients do not band.
Shader "NeonSyndicate/Look Sky"
{
    Properties
    {
        _SunDir ("Sun Direction", Vector) = (0, 1, 0, 0)
        _SunIrradiance ("Sun Irradiance", Float) = 4.5
        _SunDisc ("Sun Disc Radiance", Float) = 40
        _SunSize ("Sun Angular Radius", Float) = 0.009
        _Haze ("Haze", Float) = 1
        _MieTint ("Mie Tint", Color) = (1, 1, 1, 1)
        _CamHeight ("Camera Height", Float) = 2
        _MoonDir ("Moon Direction", Vector) = (0, -1, 0, 0)
        _MoonPhase ("Moon Phase", Float) = 0.5
        _MoonDisc ("Moon Disc Radiance", Float) = 2
        _Night ("Night Glow", Float) = 0
        _Dark ("Astronomical Night", Float) = 0
        _NightZenith ("Night Zenith", Vector) = (0.02, 0.02, 0.05, 1)
        _NightHorizon ("Night Horizon Glow", Vector) = (0.13, 0.12, 0.24, 1)
        _Stars ("Stars", Float) = 1
        _StarRotation ("Star Rotation", Float) = 0
        _Cloud ("Cloud Cover", Float) = 0
        _CloudColor ("Cloud Lit", Vector) = (0.8, 0.8, 0.8, 1)
        _CloudShade ("Cloud Shade", Vector) = (0.3, 0.3, 0.32, 1)
        _CloudOctaves ("Cloud Octaves", Float) = 4
        _Wind ("Wind", Float) = 1
        _GroundColor ("Ground Radiance", Vector) = (0.3, 0.26, 0.2, 1)
        _HazeBlend ("Horizon Fog Blend", Float) = 0.6
        _Veil ("Veil", Float) = 0
        _VeilTint ("Veil Tint", Vector) = (0.62, 0.12, 0.4, 1)
        _VeilHorizon ("Veil Horizon", Vector) = (0.3, 0.07, 0.3, 1)
        _VeilGround ("Veil Ground", Vector) = (0.12, 0.02, 0.1, 1)
        _Flash ("Lightning", Float) = 0
        _Exposure ("Exposure", Float) = 1
        _BaseCover ("Cloud cover on a clear day", Range(0,1)) = 0.40
        _Milk ("Milky air", Range(0,1)) = 0.06
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            sampler2D _LookClouds;
            float4 _LookAir;
            float4 _LookDusk;   // x how strongly the rim of the sky burns after sunset and before sunrise (Atmosphere.Look.cs)
            float4 _LookBolt;   // xyz where the last lightning stood, w 1 while LookRain gives it a place
            float4 _LookSkySights;   // x ribbons of light 0 to 1 (LookSkyDrift sets it, 0 when "Sky sights" is off), y their slow clock in seconds
            float4 _SunDir, _MieTint, _MoonDir, _NightZenith, _NightHorizon, _CloudColor, _CloudShade, _GroundColor, _VeilTint, _VeilHorizon, _VeilGround;
            float _SunIrradiance, _SunDisc, _SunSize, _Haze, _CamHeight, _MoonPhase, _MoonDisc, _Night, _Dark, _Stars, _StarRotation, _Cloud, _CloudOctaves, _Wind, _HazeBlend, _Veil, _Flash, _Exposure, _BaseCover, _Milk;

            static const float PlanetRadius = 6371000.0, AtmosphereTop = 6451000.0, RayleighScaleHeight = 8000.0, MieScaleHeight = 1200.0;
            static const float3 RayleighBeta = float3(5.8e-6, 13.5e-6, 33.1e-6);
            static const float MieBeta = 2.1e-5, MieG = 0.76, MultiScatterGain = 3.0, Blocked = 1e9;
            static const int ViewSamples = 8;

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.dir = mul((float3x3)unity_ObjectToWorld, vertex.xyz);
                return o;
            }

            float Chapman(float X, float h, float cosChi)
            {
                float c = sqrt(1.5707963 * (X + h));
                if (cosChi >= 0.0) return c / (c * cosChi + 1.0) * exp(-h);
                float x0 = sqrt(max(0.0, 1.0 - cosChi * cosChi)) * (X + h);
                if (x0 < X) return Blocked;
                float c0 = sqrt(1.5707963 * x0);
                return 2.0 * c0 * exp(X - x0) - c / (1.0 - c * cosChi) * exp(-h);
            }
            float RayleighPhase(float cosT) { return 3.0 / (16.0 * UNITY_PI) * (1.0 + cosT * cosT); }
            float MiePhase(float cosT, float g)
            {
                float g2 = g * g, d = 1.0 + g2 - 2.0 * g * cosT;
                return 3.0 / (8.0 * UNITY_PI) * (1.0 - g2) * (1.0 + cosT * cosT) / ((2.0 + g2) * d * sqrt(max(1e-6, d)));
            }
            float3 Transmittance(float cosChi)
            {
                float h = max(0.0, _CamHeight);
                float tR = RayleighScaleHeight * Chapman(PlanetRadius / RayleighScaleHeight, h / RayleighScaleHeight, cosChi);
                float tM = MieScaleHeight * Chapman(PlanetRadius / MieScaleHeight, h / MieScaleHeight, cosChi);
                if (tR >= Blocked || tM >= Blocked) return 0.0;
                return exp(-(RayleighBeta * tR + MieBeta * _Haze * tM));
            }
            float3 Scatter(float3 view, float3 sun)
            {
                float r0 = PlanetRadius + max(1.0, _CamHeight), b = r0 * view.y;
                float disc = b * b - (r0 * r0 - AtmosphereTop * AtmosphereTop);
                float ds = (-b + sqrt(max(0.0, disc))) / ViewSamples;
                float XR = PlanetRadius / RayleighScaleHeight, XM = PlanetRadius / MieScaleHeight, mie = MieBeta * _Haze;
                float tvR = 0.0, tvM = 0.0;
                float3 sumR = 0.0, sumM = 0.0;
                [loop] for (int i = 0; i < ViewSamples; i++)
                {
                    float t = (i + 0.5) * ds;
                    float3 p = float3(view.x * t, r0 + view.y * t, view.z * t);
                    float r = length(p), h = max(0.0, r - PlanetRadius);
                    float rhoR = exp(-h / RayleighScaleHeight), rhoM = exp(-h / MieScaleHeight);
                    tvR += rhoR * ds * 0.5; tvM += rhoM * ds * 0.5;
                    float cs = dot(p, sun) / r;
                    float tsR = RayleighScaleHeight * Chapman(XR, h / RayleighScaleHeight, cs), tsM = MieScaleHeight * Chapman(XM, h / MieScaleHeight, cs);
                    if (tsR < Blocked && tsM < Blocked)
                    {
                        float3 T = exp(-(RayleighBeta * (tvR + tsR) + mie * (tvM + tsM)));
                        sumR += T * (rhoR * ds); sumM += T * (rhoM * ds);
                    }
                    tvR += rhoR * ds * 0.5; tvM += rhoM * ds * 0.5;
                }
                float cosT = dot(view, sun);
                return (RayleighBeta * RayleighPhase(cosT) * sumR + mie * MiePhase(cosT, MieG) * sumM * _MieTint.rgb) * MultiScatterGain;
            }

            float Hash31(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
            float3 Hash33(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.xxy + p.yxx) * p.zyx); }
            float3 RotateAxis(float3 v, float3 axis, float angle) { float s = sin(angle), c = cos(angle); return v * c + cross(axis, v) * s + axis * dot(axis, v) * (1.0 - c); }

            float3 Stars(float3 d, float visibility)
            {
                if (visibility <= 0.001) return 0.0;
                float3 sd = RotateAxis(d, normalize(float3(0.0, 0.64, 0.77)), _StarRotation);
                float3 stars = 0;
                for (int k = 0; k < 2; k++)
                {
                    float3 p = sd * (k == 0 ? 95.0 : 190.0), cell = floor(p), f = frac(p);
                    float h = Hash31(cell + k * 31.0), mag = frac(h * 57.0);
                    float dist = length(f - (Hash33(cell + 7.0) * 0.6 + 0.2));
                    float core = (1.0 - smoothstep(0.0, k == 0 ? 0.085 : 0.12, dist)) * lerp(0.12, 1.0, pow(mag, 5.0)) * (k == 0 ? 1.0 : 0.35);
                    float twinkle = 0.8 + 0.2 * sin(_Time.y * (2.0 + mag * 4.0) + h * 40.0);
                    stars += core * step(0.80, h) * twinkle * lerp(float3(0.75, 0.85, 1.0), float3(1.0, 0.92, 0.8), frac(h * 13.0));
                }
                float along = dot(sd, normalize(float3(0.3, 0.55, -0.78)));
                float grain = tex2Dlod(_LookClouds, float4(atan2(sd.x, sd.z) * 0.55, sd.y * 0.9, 0, 1)).r;
                float3 galaxy = exp(-along * along * 26.0) * (0.15 + 0.85 * grain * grain) * float3(0.24, 0.22, 0.34) * 0.10;
                return (stars * 1.5 + galaxy) * visibility;
            }
            float3 MoonDisc(float3 d, float3 moon, float3 sun)
            {
                float cosA = dot(d, moon), size = 0.013, ang = acos(clamp(cosA, -1.0, 1.0));
                float glow = pow(saturate(cosA), 900.0) * 0.10 + pow(saturate(cosA), 60.0) * 0.018;
                float3 halo = float3(0.7, 0.8, 1.0) * glow * _MoonDisc;
                if (ang > size * 1.2) return halo;
                float rr = saturate(ang / size), disc = 1.0 - smoothstep(0.94, 1.0, rr);
                float3 offset = d - moon * cosA;
                float lit = dot(normalize(offset + 1e-5), normalize(sun - moon * dot(sun, moon) + 1e-5));
                float shade = saturate((lit * sqrt(max(0.0, 1.0 - rr * rr)) * 1.3 + cos(_MoonPhase * 6.2831853)) * 0.5 + 0.5);
                float sea = tex2Dlod(_LookClouds, float4(offset.xy * 9.0 + 0.3, 0, 0)).r;
                float3 face = float3(0.95, 0.94, 0.90) * lerp(0.62, 1.0, 1.0 - sea) * (1.0 - 0.3 * (1.0 - sqrt(max(0.0, 1.0 - rr * rr)))) * lerp(0.03, 1.0, shade);
                return face * disc * _MoonDisc + halo;
            }

            // ---------------------------------------------------------------- clouds
            float CloudAt(float2 uv, float2 gx, float2 gy, float cover)
            {
                float4 m = tex2Dgrad(_LookClouds, uv, gx, gy);
                float broad = tex2Dgrad(_LookClouds, uv * 0.31 + 0.37, gx * 0.31, gy * 0.31).a;
                float c = saturate(cover + (broad - 0.5) * 0.85 * (1.0 - cover * 0.8));
                float d = saturate((m.r - (1.0 - c)) / max(c, 0.12));
                float fine = tex2Dgrad(_LookClouds, uv * 2.7 + 0.11, gx * 2.7, gy * 2.7).g;
                return saturate(d - (1.0 - fine) * 0.42 * (1.0 - d));
            }
            float4 Clouds(float3 d, float3 sun, float3 airGlow)
            {
                if (d.y <= 0.004) return 0.0;
                float cover = saturate(_BaseCover + _Cloud * (1.0 - _BaseCover) * 1.05);
                float2 wind = float2(0.0021, 0.0013) * _Time.y * _Wind;
                float2 uv = d.xz / (d.y + 0.13) * 0.155 + wind;
                float2 gx = ddx(uv), gy = ddy(uv);
                float lim = 0.02;
                gx = clamp(gx, -lim, lim); gy = clamp(gy, -lim, lim);
                float dens = CloudAt(uv, gx, gy, cover);
                float4 o = 0;
                if (dens > 0.002)
                {
                    // Walk towards the sun through the same map: thick cloud between here and the sun means shade.
                    float2 sd = normalize(sun.xz + 1e-4) * lerp(0.016, 0.006, saturate(sun.y));
                    float sum = 0;
                    for (int i = 1; i <= 5; i++) sum += CloudAt(uv + sd * i, gx * 1.6, gy * 1.6, cover) * (1.2 - i * 0.12);
                    float lit = lerp(exp(-sum * 0.95), exp(-sum * 0.28) * 0.62, 0.45);
                    lit *= 1.0 - 0.55 * exp(-dens * 7.0) * (1.0 - saturate(dot(d, sun)));
                    float cosT = dot(d, sun);
                    float3 col = lerp(_CloudShade.rgb * 1.35 + airGlow * 0.35, _CloudColor.rgb * 1.12, saturate(lit * 1.35));
                    col += _CloudColor.rgb * MiePhase(cosT, 0.72) * (1.0 - dens) * saturate(sun.y * 4.0 + 0.3) * 0.55;
                    o = float4(col, smoothstep(0.0, 0.42, dens) * 0.96);
                }
                // High wisps above everything, thin and white.
                float2 hu = d.xz / (d.y + 0.3) * 0.085 + wind * 0.45;
                float wisp = tex2Dgrad(_LookClouds, hu, clamp(ddx(hu), -lim, lim), clamp(ddy(hu), -lim, lim)).b;
                float wa = smoothstep(0.05, 1.0, wisp) * 0.17 * (1.0 - _Cloud);
                float3 wc = lerp(_CloudColor.rgb, airGlow, 0.35);
                o.rgb = (o.rgb * o.a + wc * wa * (1.0 - o.a)) / max(o.a + wa * (1.0 - o.a), 1e-4);
                o.a = o.a + wa * (1.0 - o.a);
                o.a *= smoothstep(0.015, 0.20, d.y);
                return o;
            }

            // ---------------------------------------------------------------- ribbons of light
            // One ribbon: a curtain of light that hangs along a tilted circle of the sky. pole is the axis of that circle,
            // lift how far the curtain stands off it, t its slow clock. A sharp bright hem below, folds of rays of uneven
            // height above it. One tap of the cloud map. Gives the light (x) and how far up the rays the point is (y).
            float2 Ribbon(float3 d, float3 pole, float lift, float width, float t, float seed)
            {
                float3 ax = normalize(cross(pole, float3(0.0, 0.0, 1.0))), az = cross(pole, ax);
                float lon = atan2(dot(d, az), dot(d, ax));
                float lat = dot(d, pole) - lift;
                float sway = 0.050 * sin(lon * 3.0 + t * 0.021 + seed) + 0.028 * sin(lon * 7.0 - t * 0.034 + seed * 2.7) + 0.012 * sin(lon * 16.0 + t * 0.055 + seed * 5.1);
                float x = (lat - sway) / width;
                if (x < -0.5 || x > 6.0) return 0.0;
                // The map tiles four times round the circle (no seam) and is stretched along the rays.
                float4 m = tex2Dlod(_LookClouds, float4(x * 0.030 + t * 0.0006 + seed * 0.31, lon * 0.63661977 + t * 0.0009 + seed * 0.17, 0, 1.0));
                float rays = smoothstep(0.12, 0.80, m.b * 0.85 + m.g * 0.30);
                float blot = 0.25 + 0.75 * smoothstep(0.22, 0.66, m.a);
                float hem = smoothstep(-0.40, 0.0, x) * exp(-max(x, 0.0) * lerp(2.6, 0.75, rays));
                float edge = exp(-x * x * 14.0) * 0.40;
                return float2((hem * (0.22 + 0.78 * rays) + edge) * blot, saturate(x * 0.30));
            }
            float3 Ribbons(float3 d, float3 sun, float day, float skyLum)
            {
                float on = _LookSkySights.x * smoothstep(0.02, 0.20, d.y);
                if (on <= 0.001) return 0.0;
                float t = _LookSkySights.y;
                float dusk = saturate(1.0 - abs(sun.y - 0.03) * 4.5);
                float3 teal = lerp(float3(0.08, 0.95, 0.74), float3(1.00, 0.46, 0.07), dusk * 0.92);
                float3 violet = lerp(float3(0.50, 0.22, 1.00), float3(1.00, 0.26, 0.34), dusk * 0.85);
                float2 a = Ribbon(d, normalize(float3(0.15, 0.83, -0.54)), 0.02, 0.060, t, 0.0);
                float2 b = Ribbon(d, normalize(float3(-0.45, 0.62, 0.64)), -0.04, 0.050, t * 0.8 + 40.0, 3.1);
                // Each ribbon runs from its own colour at the hem to the other's at the top of its rays.
                float3 light = lerp(teal, violet, a.y * 0.85) * a.x + lerp(violet, teal, b.y * 0.7) * b.x * 0.9;
                // Full at night, a hint by day (15 percent, carried by the brightness of the day sky so it is still seen).
                float gain = lerp(0.40, 0.15 * (0.25 + skyLum * 1.6), day) + dusk * 0.24;
                return light * gain * on;
            }
            float Dither(float2 px) { return frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715)))) - 0.5; }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir), sun = normalize(_SunDir.xyz), moon = normalize(_MoonDir.xyz), lum = float3(0.2126, 0.7152, 0.0722);
                float3 skyDir = normalize(float3(d.x, max(d.y, 0.002), d.z));
                float day = saturate(sun.y * 5.0 + 0.35);
                float3 sky = Scatter(skyDir, sun) * _SunIrradiance;
                // Real summer air is milky: pull the deep blue towards a bright, slightly green grey.
                float sl = dot(sky, lum);
                sky = lerp(sky, sl * float3(1.03, 1.03, 0.98) * 1.12, _Milk * day);
                float horizonness = pow(1.0 - saturate(d.y), 3.0);
                float3 night = lerp(_NightZenith.rgb, _NightHorizon.rgb, horizonness) * (1.0 + _Cloud * 0.6);
                sky += night * _Night;
                float skyLum = dot(sky, lum);
                sky += Stars(d, _Stars * _Dark * saturate(1.0 - skyLum * 6.0) * (1.0 - _Cloud) * smoothstep(-0.02, 0.1, d.y));
                float cosSun = dot(d, sun);
                float3 through = sun.y > -0.05 ? Transmittance(max(sun.y, 0.01)) : 0.0;
                sky += through * day * (pow(saturate(cosSun), 700.0) * 1.8 + pow(saturate(cosSun), 40.0) * 0.30 + pow(saturate(cosSun), 6.0) * 0.10) * float3(1.0, 0.90, 0.74);
                float angSun = acos(clamp(cosSun, -1.0, 1.0));
                if (angSun < _SunSize && sun.y > -0.02)
                {
                    float rr = angSun / _SunSize, mu = sqrt(max(0.0, 1.0 - rr * rr));
                    sky += through * _SunDisc * (1.0 - 0.6 * (1.0 - mu)) * (1.0 - smoothstep(0.9, 1.0, rr));
                }
                if (moon.y > -0.05) sky += MoonDisc(d, moon, sun) * Transmittance(max(moon.y, 0.0)) * _Dark;
                // Rain clouds close the sky: one dark ceiling, two layers that roll against each other, a paler hem at
                // the horizon, a pale break where the sun stands and far curtains of rain hanging under it.
                float lid = smoothstep(0.45, 0.80, _Cloud) * (1.0 - _Veil);
                if (lid < 0.999) sky += Ribbons(d, sun, day, dot(sky, lum));
                float4 cloud = Clouds(d, sun, sky);
                float belly = 0.5;
                if (lid > 0.001)
                {
                    float2 lw = float2(0.0021, 0.0013) * _Time.y * _Wind;
                    float2 lu = d.xz / (max(d.y, 0.0) + 0.24) * 0.075;
                    float low = tex2Dlod(_LookClouds, float4(lu + lw * 0.8, 0, 2)).a * 0.60 + tex2Dlod(_LookClouds, float4(lu * 2.6 + 0.31 + lw * 1.7, 0, 1)).r * 0.40;
                    float high = tex2Dlod(_LookClouds, float4(lu * 1.45 + 0.53 - lw.yx * 1.15, 0, 2)).r;
                    belly = saturate(low * 0.66 + high * 0.34);
                    // Relief: where the lower layer hangs under the upper one it is in its own shade.
                    float roll = smoothstep(0.30, 0.70, belly) * (0.72 + 0.28 * smoothstep(-0.25, 0.25, high - low));
                    // A storm ceiling is slate, a little colder than the light that reaches it.
                    float3 dark = _CloudShade.rgb * float3(0.76, 0.84, 0.98), mid = _CloudColor.rgb * float3(0.31, 0.34, 0.38), pale = _CloudColor.rgb * 0.58;
                    float3 grey = lerp(dark, mid, roll);
                    // Bellies read darkest in the middle distance, then the ceiling ends in a lighter hem.
                    float hem = smoothstep(0.80, 1.0, 1.0 - saturate(d.y));
                    grey *= 1.0 - 0.22 * smoothstep(0.55, 0.85, 1.0 - saturate(d.y)) * (1.0 - hem);
                    grey = lerp(grey, pale, hem * hem * 0.35);
                    float gap = pow(saturate(cosSun), 5.0) * saturate(sun.y * 6.0 + 0.2) * smoothstep(0.30, 0.80, belly);
                    grey = lerp(grey, _CloudColor.rgb * 0.82, gap * 0.55);
                    // Far rain: three soft curtains (each seen on both sides of the sky) that hang from the ceiling to the
                    // ground and wander round the horizon.
                    // The wind leans them: higher up the curtain stands further round.
                    float2 hd = normalize(d.xz + 1e-5);
                    hd = normalize(hd + float2(hd.y, -hd.x) * d.y * 0.7);
                    float turn = _Time.y * 0.0035 * _Wind;
                    float3 side = float3(dot(hd, float2(sin(turn + 0.6), cos(turn + 0.6))), dot(hd, float2(sin(1.65 - turn * 0.7), cos(1.65 - turn * 0.7))), dot(hd, float2(sin(turn * 0.5 + 2.69), cos(turn * 0.5 + 2.69))));
                    float3 band = pow(abs(side), float3(22.0, 34.0, 16.0)) * float3(1.0, 0.85, 0.7);
                    float streak = tex2Dlod(_LookClouds, float4(atan2(hd.x, hd.y) * 1.2732395 + d.y * 0.9, d.y * 0.35 - _Time.y * 0.004, 0, 1)).b;
                    float rain = saturate(band.x + band.y + band.z) * smoothstep(0.44, 0.14, d.y) * (0.50 + 0.50 * streak);
                    grey = lerp(grey, dark * 0.72, rain * 0.78);
                    sky = lerp(sky, grey, lid * smoothstep(-0.02, 0.06, d.y));
                }
                sky = lerp(sky, cloud.rgb, cloud.a * (1.0 - _Veil) * (1.0 - lid * 0.88));
                // The horizon melts into the same haze the city fades into, warmer on the sun's side.
                float3 fog = unity_FogColor.rgb * lerp(1.0, _LookAir.rgb, _LookAir.w * pow(saturate(cosSun), 4.0));
                // Under the rain ceiling the pale band of haze stays low, so the dark reaches down to a lighter edge at the horizon.
                float haze = saturate(pow(1.0 - saturate(d.y * lerp(1.35, 2.0, lid)), 5.0) * (_HazeBlend + 0.28));
                sky = lerp(sky, fog, haze);
                // The hour after sunset and before sunrise: where the sun went down the rim of the sky still burns, gold at the
                // ground, rose above it and violet higher up. Opposite, a faint rose belt stands over the blue shadow of the world.
                float after = _LookDusk.x * (1.0 - _Veil) * (1.0 - 0.85 * lid);
                if (after > 0.001)
                {
                    float h = max(d.y, 0.0), side = 0.5 + 0.5 * dot(normalize(d.xz + 1e-5), normalize(sun.xz + 1e-5)), near = pow(side, 3.0);
                    float3 rim = float3(1.00, 0.47, 0.11) * exp(-h * 8.5) * near * 0.80 + float3(0.95, 0.21, 0.18) * exp(-h * 5.0) * lerp(0.03, 0.34, near) + float3(0.34, 0.14, 0.46) * exp(-h * 2.4) * lerp(0.05, 0.17, side);
                    float belt = exp(-pow((h - 0.20) / 0.085, 2.0)) * (1.0 - side) * 0.13;
                    sky += (rim + float3(0.80, 0.36, 0.42) * belt) * after * (1.0 - 0.75 * cloud.a);
                }
                float3 ground = lerp(_GroundColor.rgb, fog, 0.5 * _HazeBlend);
                float below = smoothstep(0.0, 0.08, -d.y);
                float3 col = lerp(sky, ground, below);
                // A bruised violet sky: the hue leans over, the light and dark of the real sky stay.
                float veilLum = dot(col, lum); float3 veilTone = lerp(float3(0.62, 0.60, 0.92), float3(1.10, 0.66, 0.86), saturate(horizonness));
                float3 veilSky = min(veilLum, 1.2) * 0.46 * veilTone + horizonness * float3(0.060, 0.026, 0.050);
                veilSky = lerp(veilSky, veilSky * 1.55 + float3(0.030, 0.012, 0.024), cloud.a * 0.6);
                if (angSun < _SunSize * 1.6) veilSky += float3(1.0, 0.2, 0.26) * _SunDisc * 0.5 * (1.0 - smoothstep(0.7, 1.0, angSun / (_SunSize * 1.6)));
                col = lerp(col, lerp(veilSky, float3(0.055, 0.032, 0.060), below), _Veil);
                // Lightning lights the clouds where it stands, the rest of the sky only a little.
                float at = pow(saturate(dot(d, normalize(_LookBolt.xyz + float3(0, 1e-4, 0))) * 0.5 + 0.5), 14.0);
                col += float3(0.6, 0.65, 0.8) * _Flash * lerp(1.0, 0.22 + at * (0.7 + 2.2 * belly), saturate(_LookBolt.w));
                // One step of an 8 bit screen is about this much light at this brightness: break the long gradients with it.
                col += Dither(i.pos.xy) * (0.0086 * pow(max(dot(col, lum), 0.0), 0.55) + 0.0004);
                return float4(max(col * _Exposure, 0.0), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
