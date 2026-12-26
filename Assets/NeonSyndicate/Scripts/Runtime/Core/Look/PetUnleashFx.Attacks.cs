using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;

namespace NeonSyndicate
{
    public static partial class PetUnleashFx
    {
        /// <summary>
        /// One of the twenty field attacks: pet 0 Aurel's rain of lances, 1 Torrak's quake, 2 Maelis's crown, 3 Vantor's
        /// howl (a cone along dir from centre), 4 Ysmere's fall. The heart changes the pieces, not the layout. Reach 0
        /// takes the reach of the design (18, 16, 14, 24, 12 m); seconds is the time until the last piece has landed.
        /// </summary>
        public static void Attack(int pet, WarFamily f, Vector3 centre, Vector3 dir, float reach, float seconds)
        {
            if (BattleFx.Root == null) return;
            pet = Mathf.Clamp(pet, 0, 4);
            if (!(reach > 0f)) reach = Reach[pet];
            if (!(seconds > 0f)) seconds = 1.2f;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
            dir.Normalize();
            centre = K.G(centre);
            K.Owner = 2;
            try
            {
                switch (pet)
                {
                    case 0: Rain(f, centre, reach, seconds); break;
                    case 1: Quake(f, centre, reach, seconds); break;
                    case 2: Crown(f, centre, reach, seconds); break;
                    case 3: Howl(f, centre, dir, reach, seconds); break;
                    default: Dive(f, centre, dir, reach, seconds); break;
                }
            }
            catch (System.Exception e) { Log.Warn("Unleash attack failed: " + e.Message); }
        }

        // ------------------------------------------------------------------ Aurel: forty lances on a disc

        private static void Rain(WarFamily f, Vector3 c, float reach, float sec)
        {
            int n = BattleFx.Calm ? 20 : 40;
            Material stone = Stone(f), lit = Lit(f), light = Light;
            Vector3 up = Vector3.up, lens = c + up * 10f;
            Wave(f, c, 2f, reach, 0f, 0.5f, false);
            K.At(sec * 0.4f, K.CueGlint, f, c + up * 4f, Vector3.zero, reach * 1.3f, 6);
            // The strongest moment: in the middle of the rain the ground under it lights up and a column stands 30 m high.
            Peak(f, c, reach * 0.6f, 30f, sec * (f == WarFamily.Void ? 0.75f : 0.5f));
            if (f == WarFamily.Void)
            {
                // The lances rise into a dark lens with a violet rim, then drop out of it.
                K.Add(S.Ball(), stone, 0f, K.Stay, lens, lens, sec * 0.4f, sec * 0.65f, 0.2f, K.Shrink, new Vector3(3.4f, 2.2f, 3.4f), Quaternion.identity, Color.white);
                K.From(Vector3.one * 0.3f);
                K.Spin(up, 40f);
                K.Add(S.Crown(), lit, 0.05f, K.Stay, lens, lens, sec * 0.4f, sec * 0.6f, 0.2f, K.Shrink, Vector3.one * 5f, Quaternion.Euler(16f, 0f, 9f), Color.white);
                K.From(Vector3.one * 0.5f);
                K.Spin(up, 160f);
                K.At(0.05f, K.CueInward, f, lens, Vector3.zero, 7f, 24);
            }
            if (f == WarFamily.Glass) Cracks(f, c, reach * 0.9f, 0.1f, sec, 2f, 0.5f);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.39996f, r = reach * Mathf.Sqrt((i + 0.5f) / n);
                Vector3 b = K.G(c + Dir(a) * r);
                float t = sec * 0.82f * K.Rnd(i * 7 + 3), fall = 0.2f, land = t + fall;
                Vector3 from = b + up * 24f + new Vector3(K.Rnd(i + 11) - 0.5f, 0f, K.Rnd(i + 23) - 0.5f) * 9f;
                Vector3 way = (b - from).normalized, tip = b + way * 0.5f;
                Quaternion rot = K.Along(-way);
                Vector3 size = Vector3.one * 5.5f;
                _spots[i] = b;
                _times[i] = land;
                switch (f)
                {
                    case WarFamily.Ember:
                        // Red lances with a tail of flame; the stumps burn for three seconds.
                        K.Add(S.Lance(), lit, t, K.Fall, from, tip, fall, 3f, 0.4f, K.Sink, size, rot, Color.white);
                        K.Add(S.Flame(), BigMats.Fire(false), t, K.Fall, from, tip, fall, 0f, 0.12f, K.Thin, new Vector3(0.8f, 7f, 0.8f), rot, K.Light(f, 0.5f, true));
                        K.Add(S.Flame(), BigMats.Fire(false), land, K.Stay, b, b, 0.1f, 2.7f, 0.3f, K.Thin, new Vector3(1.6f, 4.2f, 1.6f), Quaternion.Euler(0f, i * 50f, 0f), K.Light(f, 0.55f, false));
                        K.From(new Vector3(1.8f, 0.4f, 1.8f));
                        K.Flicker(0.5f);
                        K.At(land, K.CueShards, f, b, up * 7f, 0.22f, 3);
                        if (i % 3 == 0) K.At(land, K.CueMotes, f, b, up * 3f, 0.12f, 6);
                        if ((i & 1) == 0)
                        {
                            // Molten cracks round every second stump.
                            K.Add(S.Crack(), light, land, K.Stay, b, b, 0.15f, 2.6f, 0.5f, K.Fade, new Vector3(3.2f, 1f, 3.2f), Quaternion.Euler(0f, i * 40f, 0f), K.Light(f, 0.85f, i % 4 == 0));
                            K.From(new Vector3(0.3f, 1f, 0.3f));
                        }
                        break;
                    case WarFamily.Storm:
                        // Each lance is a bolt from the sky; a prong stays where it struck.
                        K.Add(S.Bolt(), light, t, K.Stay, tip, tip, 0.04f, 0.16f, 0.12f, K.Thin, new Vector3(4f, 24f, 4f), rot, K.Light(f, 0.95f, true));
                        K.Flicker(0.6f);
                        K.Add(S.Prong(), stone, t + 0.03f, K.Rise, b - up * 2.6f, b - up * 0.15f, 0.1f, 1.5f, 0.4f, K.Sink, Vector3.one * 2.6f, K.Along(up - way * 0.3f), Color.white);
                        K.At(land, K.CueShards, f, b, up * 7f, 0.18f, 3);
                        if (i % 3 == 0) K.At(land, K.CueMotes, f, b + up, up * 6f, 0.10f, 6);
                        break;
                    case WarFamily.Void:
                        float lift = sec * 0.12f * K.Rnd(i + 31), t2 = sec * 0.5f + sec * 0.45f * K.Rnd(i * 7 + 3);
                        K.Add(S.Lance(), lit, lift, K.Fly, b + up * 0.5f, lens, sec * 0.33f, 0f, 0.05f, K.Hide, size * 0.8f, K.Along(b - lens), Color.white);
                        K.Add(S.Lance(), lit, t2, K.Fall, lens, tip, 0.18f, 0.9f, 0.3f, K.Sink, size, K.Along(lens - b), Color.white);
                        _times[i] = t2 + 0.18f;
                        K.At(t2 + 0.18f, K.CueShards, f, b, up * 5f, 0.26f, 3);
                        if ((i & 1) == 0) K.At(t2 + 0.18f, K.CueInward, f, b + up, Vector3.zero, 2.2f, 6);
                        break;
                    default:
                        // Clear lances that burst; a pane in a rainbow colour stands up where each one lands.
                        K.Add(S.Lance(), stone, t, K.Fall, from, tip, fall, 0.6f, 0.03f, K.Hide, size, rot, Color.white);
                        Color hue = Color.HSVToRGB(K.Rnd(i + 5), 0.6f, 1f);
                        K.Add(S.Pane(), light, land, K.Rise, b - up * 1.5f, b, 0.1f, 0.45f, 0.25f, K.Swell, new Vector3(2.2f, 2.6f, 2.2f), Quaternion.Euler(0f, i * 77f, 0f), new Color(hue.r, hue.g, hue.b, 0.42f));
                        K.At(land, K.CueShards, f, b, up * 6f, 0.2f, 2);
                        K.At(land + 0.6f, K.CueShards, f, b + up * 1.5f, up * 6f, 0.3f, 4);
                        if (i % 3 == 0)
                        {
                            K.Add(S.Crack(), light, land, K.Stay, b, b, 0.15f, 2f, 0.5f, K.Fade, new Vector3(2.8f, 1f, 2.8f), Quaternion.Euler(0f, i * 40f, 0f), K.Light(f, 0.55f, false));
                            K.From(new Vector3(0.3f, 1f, 0.3f));
                        }
                        break;
                }
            }
            if (f != WarFamily.Storm) return;
            // Forks join the stumps: each to a neighbour (in this layout the lance eight places back lies next to it).
            for (int i = 8; i < n; i += 2)
            {
                Vector3 p = _spots[i] + up * 1.7f, q = _spots[i - 8] + up * 1.4f;
                K.Add(S.Bolt(), light, Mathf.Max(_times[i], _times[i - 8]) + 0.05f, K.Stay, p, p, 0.04f, 0.28f, 0.15f, K.Thin, new Vector3(2.5f, (q - p).magnitude, 2.5f), K.Along(q - p), K.Light(f, 0.8f, false));
                K.Flicker(0.7f);
            }
            for (int i = 13; i < n; i += 8) K.At(_times[i], K.CueArc, f, _spots[i] + up * 2f, _spots[i - 13] + up * 2f, 0.3f, 0);
        }

        // ------------------------------------------------------------------ Torrak: three rings of teeth

        private static void Quake(WarFamily f, Vector3 c, float reach, float sec)
        {
            bool calm = BattleFx.Calm;
            Material stone = Stone(f), light = Light;
            Vector3 up = Vector3.up;
            // The stamp.
            Cracks(f, c, reach, 0f, sec * 0.9f, 1.4f, 0.7f);
            Column(f, c, 1.5f, 12f, 0f, 0.15f, 0.45f, false);
            // The strongest moment: the third ring breaks out, the whole field flashes and a column stands 26 m high.
            Peak(f, c, reach, 26f, sec * 0.6f + 0.14f);
            K.At(0f, K.CueShards, f, c + up * 0.3f, up * 10f, 0.35f, 14);
            K.At(0f, K.CueGlint, f, c + up * 3f, Vector3.zero, reach * 1.3f, 7);
            for (int ring = 0; ring < 3; ring++)
            {
                float radius = reach * (0.34f + 0.33f * ring), t = sec * 0.3f * ring;
                int count = (10 + 6 * ring) / (calm ? 2 : 1);
                Wave(f, c, radius * 0.55f, radius, t, 0.25f, ring == 2);
                for (int k = 0; k < count; k++)
                {
                    float a = (k + 0.5f * ring) * Mathf.PI * 2f / count;
                    _spots[k] = K.G(c + Dir(a) * radius);
                }
                for (int k = 0; k < count; k++)
                {
                    int seed = ring * 100 + k;
                    float a = (k + 0.5f * ring) * Mathf.PI * 2f / count, h = 3.8f * (0.8f + 0.45f * K.Rnd(seed)), tk = t + 0.1f * K.Rnd(seed + 7);
                    Vector3 d = Dir(a), p = _spots[k], lean = (up + d * 0.3f + Dir(a + 1.57f) * ((K.Rnd(seed + 3) - 0.5f) * 0.3f)).normalized;
                    Quaternion yaw = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f), rot = K.Along(lean) * yaw;
                    switch (f)
                    {
                        case WarFamily.Ember:
                            // Glowing teeth, lava seams between them, flames on every third.
                            K.Add((k & 1) == 0 ? S.Blade() : S.Tooth(), (k & 3) == 1 ? Lit(f) : stone, tk, K.Rise, p - lean * (h * 1.05f), p - lean * (h * 0.06f), 0.14f, 0.95f, 0.45f, K.Sink, Vector3.one * h, rot, Color.white);
                            if ((k & 1) == 0)
                            {
                                K.Add(S.Crack(), light, tk, K.Stay, p, p, 0.2f, 2f, 0.6f, K.Fade, new Vector3(4.5f, 1f, 4.5f), yaw, K.Light(f, 0.85f, true));
                                K.From(new Vector3(0.4f, 1f, 0.4f));
                            }
                            if ((k & 1) == 1)
                            {
                                K.Add(S.Flame(), BigMats.Fire(false), tk + 0.1f, K.Stay, p, p, 0.1f, 1.2f, 0.3f, K.Thin, new Vector3(2f, h * 1.4f, 2f), yaw, K.Light(f, 0.55f, k % 4 == 1));
                                K.Flicker(0.5f);
                            }
                            K.At(tk + 0.05f, K.CueShards, f, p, lean * 8f, 0.24f, 3);
                            if ((k & 1) == 1) K.At(tk + 0.1f, K.CueMotes, f, p + up, up * 4f, 0.12f, 5);
                            break;
                        case WarFamily.Storm:
                            // Prongs; an arc leaps from each to the next.
                            K.Add(S.Prong(), stone, tk, K.Rise, p - lean * (h * 1.05f), p - lean * (h * 0.06f), 0.14f, 0.95f, 0.45f, K.Sink, Vector3.one * h * 1.15f, rot, Color.white);
                            Vector3 top = p + lean * (h * 0.8f), next = _spots[(k + 1) % count] + up * (h * 0.75f);
                            K.Add(S.Bolt(), light, t + 0.2f + 0.02f * k, K.Stay, top, top, 0.04f, 0.3f, 0.15f, K.Thin, new Vector3(3f, (next - top).magnitude, 3f), K.Along(next - top), K.Light(f, 0.9f, true));
                            K.Flicker(0.7f);
                            K.At(tk + 0.05f, K.CueShards, f, p, lean * 8f, 0.18f, 3);
                            if (k == 0) K.At(t + 0.2f, K.CueArc, f, c + up * 6f, top, 0.3f, 0);
                            break;
                        case WarFamily.Void:
                            // Plates of the floor lift, hang a second and fall back.
                            float hang = 1.6f + K.Rnd(seed + 5);
                            K.Add(S.Block(), stone, tk, K.Rise, p - up * 0.5f, p + up * hang, 0.35f, 1f, 0.2f, K.Drop, new Vector3(2.6f, 0.8f, 2.6f), yaw * Quaternion.Euler(8f * (K.Rnd(seed + 9) - 0.5f), 0f, 10f * (K.Rnd(seed + 2) - 0.5f)), Color.white);
                            K.Spin(up, 25f);
                            if ((k & 1) == 0)
                            {
                                K.Add(S.Crack(), light, tk, K.Stay, p, p, 0.25f, 1.5f, 0.5f, K.Fade, new Vector3(2.6f, 1f, 2.6f), yaw, K.Light(f, 0.85f, false));
                                K.From(new Vector3(0.4f, 1f, 0.4f));
                            }
                            K.At(tk + 1.55f, K.CueShards, f, p + up * 0.3f, up * 5f, 0.3f, 4);
                            if (k % 3 == 0) K.At(tk + 0.4f, K.CueInward, f, p + up * (hang * 0.5f), Vector3.zero, 2.5f, 8);
                            break;
                        default:
                            // Rings of panes rise, flash and burst.
                            K.Add(S.Pane(), stone, tk, K.Rise, p - lean * (h * 1.05f), p - lean * (h * 0.06f), 0.12f, 0.45f, 0.02f, K.Hide, new Vector3(2.1f, h, 2.1f), rot, Color.white);
                            K.Add(S.Pane(), light, tk + 0.5f, K.Stay, p, p, 0.03f, 0f, 0.22f, K.Swell, new Vector3(2.1f, h, 2.1f), rot, K.Light(f, 0.5f, false));
                            K.At(tk + 0.57f, K.CueShards, f, p + up * (h * 0.5f), (up + d) * 6f, 0.3f, 5);
                            if ((k & 1) == 0) K.At(tk + 0.57f, K.CueMotes, f, p + up * (h * 0.5f), up * 2f, 0.10f, 4);
                            break;
                    }
                }
            }
        }
    }
}
