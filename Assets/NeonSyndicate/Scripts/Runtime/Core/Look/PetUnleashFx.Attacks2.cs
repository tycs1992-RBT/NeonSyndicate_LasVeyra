using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;

namespace NeonSyndicate
{
    public static partial class PetUnleashFx
    {
        // ------------------------------------------------------------------ Maelis: a crown overhead and twelve pillars

        private static void Crown(WarFamily f, Vector3 c, float reach, float sec)
        {
            Material stone = Stone(f), lit = Lit(f), light = Light;
            Vector3 up = Vector3.up, top = c + up * 12f;
            float open = sec * 0.3f, life = sec + 0.6f;
            int n = BattleFx.Calm ? 6 : 12;
            K.Add(S.Crown(), f == WarFamily.Ember || f == WarFamily.Void ? lit : stone, 0f, K.Stay, top, top, open, life - open, 0.3f, K.Shrink, new Vector3(reach, reach * 0.7f, reach), Quaternion.identity, Color.white);
            K.From(Vector3.one * (reach * 0.12f));
            K.Spin(up, 50f);
            if (f == WarFamily.Void)
            {
                // The eclipse: a dark disc inside the violet rim.
                K.Add(S.Ball(), stone, 0f, K.Stay, top, top, open, life - open, 0.3f, K.Shrink, new Vector3(reach * 0.93f, 0.6f, reach * 0.93f), Quaternion.identity, Color.white);
                K.From(new Vector3(reach * 0.1f, 0.6f, reach * 0.1f));
            }
            Wave(f, c, 2f, reach, 0f, 0.5f, false);
            K.At(sec * 0.5f, K.CueGlint, f, c + up * 5f, Vector3.zero, reach * 1.5f, 7);
            for (int k = 0; k < n; k++)
            {
                int j = (k * 5) % n;
                float a = j * Mathf.PI * 2f / n, tk = sec * (0.3f + 0.55f * k / n), land = tk + 0.22f;
                Vector3 d = Dir(a), head = top + d * reach, b = K.G(c + d * (reach * 0.8f)), way = (b - head).normalized;
                Quaternion yaw = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
                _spots[j] = b;
                _times[j] = land;
                switch (f)
                {
                    case WarFamily.Ember:
                        // A ring of fire; comets with tails of flame fall from it.
                        K.Add(S.Flame(), BigMats.Fire(false), open * 0.5f, K.Stay, head, head, 0.15f, life - open, 0.3f, K.Thin, new Vector3(3f, 5f, 3f), yaw, K.Light(f, 0.5f, false));
                        K.Flicker(0.5f);
                        K.Add(S.Lance(), lit, tk, K.Fall, head, b + way * 0.6f, 0.22f, 0.8f, 0.3f, K.Sink, Vector3.one * 5f, K.Along(-way), Color.white);
                        K.Add(S.Flame(), BigMats.Fire(false), tk, K.Fall, head, b, 0.22f, 0f, 0.15f, K.Thin, new Vector3(2f, 9f, 2f), K.Along(-way), K.Light(f, 0.6f, true));
                        Column(f, b, 1f, 12f, land, 0.2f, 0.45f, false);
                        K.Add(S.Flame(), BigMats.Fire(false), land, K.Stay, b, b, 0.1f, 0.8f, 0.3f, K.Thin, new Vector3(1.7f, 3.6f, 1.7f), yaw, K.Light(f, 0.55f, false));
                        K.Flicker(0.5f);
                        K.At(land, K.CueShards, f, b, up * 8f, 0.3f, 5);
                        K.At(land, K.CueMotes, f, b + up, up * 4f, 0.14f, 8);
                        break;
                    case WarFamily.Storm:
                        // Pillars of lightning from the ring to the ground, a prong where each strikes.
                        K.Add(S.Bolt(), light, tk, K.Stay, b, b, 0.04f, 0.35f, 0.15f, K.Thin, new Vector3(5f, (head - b).magnitude, 5f), K.Along(head - b), K.Light(f, 1f, true));
                        K.Flicker(0.6f);
                        Column(f, b, 0.8f, 12f, tk, 0.3f, 0.4f, false);
                        K.Add(S.Prong(), stone, tk + 0.03f, K.Rise, b - up * 3f, b - up * 0.2f, 0.1f, 0.9f, 0.4f, K.Sink, Vector3.one * 3f, yaw, Color.white);
                        K.At(tk + 0.05f, K.CueShards, f, b, up * 8f, 0.2f, 4);
                        K.At(tk + 0.05f, K.CueMotes, f, b + up, up * 7f, 0.10f, 8);
                        if (k % 3 == 0) K.At(tk, K.CueArc, f, head, b, 0.3f, 0);
                        break;
                    case WarFamily.Void:
                        // Violet beams under the dark disc; a block of black stone falls down each.
                        Column(f, b, 0.55f, 12f, tk, 0.6f, 0.6f, false);
                        Column(f, b, 0.2f, 12f, tk, 0.6f, 0.5f, true);
                        K.Add(S.Block(), stone, tk, K.Fall, head, b + up * 0.5f, 0.25f, 0.6f, 0.3f, K.Shrink, Vector3.one * 1.7f, yaw, Color.white);
                        K.Spin(new Vector3(0.6f, 0.3f, 1f), 140f);
                        K.At(tk + 0.25f, K.CueInward, f, b + up, Vector3.zero, 3f, 8);
                        K.At(tk + 0.25f, K.CueShards, f, b, up * 5f, 0.3f, 4);
                        break;
                    default:
                        // A ring of hanging panes, pale shafts, a pane that lands and bursts.
                        K.Add(S.Pane(), stone, open * 0.6f, K.Stay, head - up * 4f, head - up * 4f, 0.15f, life - open, 0.02f, K.Hide, new Vector3(3f, 4f, 3f), yaw, Color.white);
                        K.From(new Vector3(3f, 0.2f, 3f));
                        K.At(open * 0.6f + 0.15f + life - open, K.CueShards, f, head - up * 2f, -up * 3f, 0.35f, 4);
                        Column(f, b, 0.45f, 12f, tk, 0.5f, 0.5f, false);
                        K.Add(S.Pane(), stone, tk, K.Fall, head, b - up * 0.2f, 0.22f, 0.4f, 0.02f, K.Hide, new Vector3(2.2f, 3f, 2.2f), yaw, Color.white);
                        K.At(land + 0.42f, K.CueShards, f, b + up * 1.5f, (up + d) * 6f, 0.3f, 5);
                        K.Add(S.Crack(), light, land, K.Stay, b, b, 0.15f, 1.5f, 0.5f, K.Fade, new Vector3(3f, 1f, 3f), yaw, K.Light(f, 0.55f, false));
                        K.From(new Vector3(0.3f, 1f, 0.3f));
                        break;
                }
            }
            // The chain between all twelve, once the last has landed: the strongest moment, light from the floor up to the crown.
            float chain = sec * 0.9f;
            Peak(f, c, reach * 0.8f, 13f, chain);
            for (int j = 0; j < n; j++)
            {
                Vector3 p = _spots[j] + up * 1.2f, q = _spots[(j + 1) % n] + up * 1.2f;
                K.Add(S.Bolt(), light, chain + 0.015f * j, K.Stay, p, p, 0.04f, 0.3f, 0.15f, K.Thin, new Vector3(3.2f, (q - p).magnitude, 3.2f), K.Along(q - p), K.Light(f, 0.8f, f == WarFamily.Storm));
                K.Flicker(0.7f);
                if (f == WarFamily.Storm)
                {
                    Vector3 hp = top + Dir(j * Mathf.PI * 2f / n) * reach, hq = top + Dir((j + 1) * Mathf.PI * 2f / n) * reach;
                    K.Add(S.Bolt(), light, open, K.Stay, hp, hp, 0.04f, life - open, 0.15f, K.Thin, new Vector3(3.2f, (hq - hp).magnitude, 3.2f), K.Along(hq - hp), K.Light(f, 0.7f, true));
                    K.Flicker(0.8f);
                }
            }
        }

        // ------------------------------------------------------------------ Vantor: three great waves down a cone

        private static void Howl(WarFamily f, Vector3 c, Vector3 dir, float reach, float sec)
        {
            Material stone = Stone(f), lit = Lit(f), light = Light;
            Vector3 up = Vector3.up, side = Vector3.Cross(up, dir).normalized;
            Quaternion face = Quaternion.LookRotation(dir, up);
            bool calm = BattleFx.Calm;
            float roll = sec * 0.55f, endWide = Mathf.Max(20f, reach * 0.92f);
            Vector3 a = K.G(c + dir * 2.5f), b = K.G(c + dir * reach);
            Wave(f, c, 1f, 6f, 0f, 0.3f, false);
            K.At(sec * 0.5f, K.CueGlint, f, c + dir * (reach * 0.5f) + up * 4f, Vector3.zero, reach, 8);
            // The strongest moment: the first wave reaches the end and the whole lane lights up; the next two roll through it.
            Peak(f, K.G(c + dir * (reach * 0.6f)), reach * 0.45f, 22f, roll);
            for (int w = 0; w < 3; w++)
            {
                float t0 = sec * 0.2f * w;
                // The crest: a crescent of blades 5 m high that flies over the rows and grows to the full width.
                K.Add(S.Crescent(), w == 1 ? lit : stone, t0, K.Fly, a, b, roll, 0f, 0.2f, K.Shrink, new Vector3(endWide, 5f, endWide * 0.6f), face, Color.white);
                K.From(new Vector3(5f, 2f, 4f));
                K.At(t0 + roll, K.CueShards, f, b + up * 2f, dir * 9f + up * 5f, 0.4f, 8);
                // Five rows of crystal break out of the ground one after the other, 3 m high near the sire, 5 m at the end.
                for (int row = 0; row < 5; row++)
                {
                    float share = (row + 1) / 5f, wide = Mathf.Lerp(6f, endWide, share), high = Mathf.Lerp(3f, 5f, share), tr = Mathf.Max(0f, t0 + roll * share - 0.1f);
                    int count = (5 + 2 * row) / (calm ? 2 : 1);
                    Vector3 mid = K.G(c + dir * (reach * share));
                    for (int k = 0; k < count; k++)
                    {
                        int seed = w * 200 + row * 20 + k;
                        float x = count > 1 ? k / (float)(count - 1) - 0.5f : 0f, h = high * (0.8f + 0.4f * K.Rnd(seed)), tk = tr + 0.08f * Mathf.Abs(x) + 0.04f * K.Rnd(seed + 1);
                        Vector3 p = K.G(mid + side * (x * wide + (K.Rnd(seed + 2) - 0.5f) * 0.8f) - dir * (wide * 0.5f * x * x + w * 0.9f));
                        Vector3 lean = (up + dir * 0.55f + side * (x * 0.3f)).normalized;
                        Quaternion rot = K.Along(lean) * face;
                        switch (f)
                        {
                            case WarFamily.Ember:
                                K.Add(S.Blade(), k % 3 == 1 ? lit : stone, tk, K.Rise, p - lean * (h * 1.05f), p - lean * (h * 0.06f), 0.14f, 0.4f, 0.4f, K.Sink, Vector3.one * h, rot, Color.white);
                                if ((k & 1) == 0)
                                {
                                    K.Add(S.Flame(), BigMats.Fire(false), tk + 0.05f, K.Stay, p, p, 0.1f, 0.7f, 0.3f, K.Thin, new Vector3(1.8f, h * 1.3f, 1.8f), rot, K.Light(f, 0.55f, k % 4 == 0));
                                    K.Flicker(0.5f);
                                }
                                break;
                            case WarFamily.Storm:
                                K.Add(S.Prong(), k % 3 == 1 ? lit : stone, tk, K.Rise, p - lean * (h * 1.05f), p - lean * (h * 0.06f), 0.14f, 0.4f, 0.4f, K.Sink, Vector3.one * (h * 1.1f), rot, Color.white);
                                break;
                            case WarFamily.Void:
                                K.Add(S.Block(), stone, tk, K.Rise, p - up * (h * 0.6f), p + lean * (h * 0.45f), 0.16f, 0.45f, 0.25f, K.Drop, new Vector3(2.2f, h, 2.2f), rot, Color.white);
                                break;
                            default:
                                Vector3 size = new Vector3(h * 0.8f, h, h * 0.8f);
                                Color hue = Color.HSVToRGB(K.Rnd(seed + 5), 0.6f, 1f);
                                K.Add(S.Pane(), stone, tk, K.Rise, p - lean * (h * 1.05f), p - lean * (h * 0.06f), 0.12f, 0.4f, 0.02f, K.Hide, size, rot, Color.white);
                                K.Add(S.Pane(), light, tk + 0.42f, K.Stay, p, p, 0.03f, 0f, 0.22f, K.Swell, size, rot, new Color(hue.r, hue.g, hue.b, 0.42f));
                                if ((k & 1) == 0) K.At(tk + 0.54f, K.CueShards, f, p + up * (h * 0.5f), dir * 7f + up * 4f, 0.3f, 3);
                                break;
                        }
                        if (k % 3 == 0) K.At(tk, K.CueShards, f, p, lean * 8f, 0.26f, 3);
                    }
                    // What each row leaves on the lane.
                    Quaternion turn = Quaternion.Euler(0f, row * 70f + w * 30f, 0f);
                    if (w != 1 || f == WarFamily.Ember)
                    {
                        // Molten cracks (Ember: the scorched lane stays two seconds), violet seams, frost.
                        K.Add(S.Crack(), light, tr, K.Stay, mid, mid, 0.18f, f == WarFamily.Ember ? 2f : 1.2f, 0.6f, K.Fade, new Vector3(wide * 0.5f, 1f, wide * 0.5f), turn, K.Light(f, 0.8f, f == WarFamily.Ember && w == 0));
                        K.From(new Vector3(wide * 0.05f, 1f, wide * 0.05f));
                    }
                    if (f == WarFamily.Ember) K.At(tr + 0.1f, K.CueMotes, f, mid + up, up * 4f, 0.16f, 6);
                    else if (f == WarFamily.Storm)
                    {
                        Vector3 from = mid - side * (wide * 0.5f) + up * (high * 0.7f);
                        K.Add(S.Bolt(), light, tr + 0.1f, K.Stay, from, from, 0.04f, 0.3f, 0.15f, K.Thin, new Vector3(4f, wide, 4f), K.Along(side), K.Light(f, 0.9f, (row & 1) == 0));
                        K.Flicker(0.7f);
                        if (w == 1 && (row & 1) == 0) K.At(tr + 0.1f, K.CueArc, f, mid + up * (high + 3f), mid + side * (wide * 0.3f), 0.3f, 0);
                    }
                    else if (f == WarFamily.Void) K.At(tr + 0.1f, K.CueInward, f, mid + up * 2f, Vector3.zero, wide * 0.4f, 8);
                }
            }
        }

        // ------------------------------------------------------------------ Ysmere: the dive

        private static void Dive(WarFamily f, Vector3 c, Vector3 dir, float reach, float sec)
        {
            Material stone = Stone(f), lit = Lit(f), light = Light;
            Vector3 up = Vector3.up, high = c + up * 13f - dir * 7f, way = (c - high).normalized;
            float dive = sec * 0.3f, fall = 0.2f, hit = dive + fall;
            // It rises: a thin streak upward.
            Column(f, c - dir, 0.7f, 10f, 0f, dive * 0.5f, 0.4f, false);
            K.At(0f, K.CueMotes, f, c + up, up * 8f, 0.15f, 10);
            // The landing, the same in every heart: column 20 m, cracks and a wave of teeth to the edge.
            Column(f, c, 3f, 26f, hit, 0.45f, 0.5f, false);
            Column(f, c, 0.9f, 26f, hit, 0.45f, 0.5f, true);
            Cracks(f, c, reach, hit, 0.3f, f == WarFamily.Glass ? 2.2f : 1.6f, 0.7f);
            Wave(f, c, 1.5f, reach, hit, 0.45f, true);
            K.At(hit, K.CueGlint, f, c + up * 3f, Vector3.zero, reach * 1.6f, 8);
            K.At(hit, K.CueShards, f, c + up * 0.5f, up * 12f, 0.4f, 16);
            K.At(hit, K.CueMotes, f, c + up, up * 6f, 0.18f, 20);
            switch (f)
            {
                case WarFamily.Ember:
                    // A comet with a tail of flame; a crater of blades.
                    K.Add(S.Spike(), lit, dive, K.Fall, high, c + way, fall, 0.1f, 0.1f, K.Hide, Vector3.one * 5f, K.Along(way), Color.white);
                    K.Add(S.Flame(), BigMats.Fire(false), dive, K.Fall, high, c, fall, 0f, 0.15f, K.Thin, new Vector3(3.5f, 11f, 3.5f), K.Along(-way), K.Light(f, 0.6f, true));
                    ToothRing(S.Blade(), stone, f, c, reach * 0.42f, 14, 4.5f, 0.7f, hit, 0.08f, 1.3f, K.Sink, 300);
                    ToothRing(S.Tooth(), lit, f, c, reach * 0.8f, 20, 2.6f, 0.5f, hit + 0.08f, 0.1f, 1.1f, K.Sink, 400);
                    for (int k = 0; k < 6; k++)
                    {
                        Vector3 p = K.G(c + Dir(k * 1.047f + 0.5f) * (reach * 0.3f));
                        K.Add(S.Flame(), BigMats.Fire(false), hit + 0.05f, K.Stay, p, p, 0.1f, 1.2f, 0.3f, K.Thin, new Vector3(2.6f, 6.5f, 2.6f), Quaternion.Euler(0f, k * 60f, 0f), K.Light(f, 0.5f, false));
                        K.Flicker(0.5f);
                    }
                    break;
                case WarFamily.Storm:
                    // The dive is one bolt; forks run 12 m over the ground.
                    for (int k = 0; k < 2; k++)
                    {
                        K.Add(S.Bolt(), light, dive + fall * 0.5f + 0.06f * k, K.Stay, c, c, 0.04f, 0.3f, 0.15f, K.Thin, new Vector3(7f, 24f, 7f), K.Along(-way + up) * Quaternion.Euler(0f, 90f * k, 0f), K.Light(f, 1f, true));
                        K.Flicker(0.5f);
                    }
                    for (int k = 0; k < 8; k++)
                    {
                        Vector3 d = Dir(k * 0.785f + 0.2f), from = c + up * 0.6f;
                        K.Add(S.Bolt(), light, hit + 0.02f * k, K.Stay, from, from, 0.04f, 0.3f, 0.15f, K.Thin, new Vector3(3.5f, reach, 3.5f), K.Along(d + up * 0.04f), K.Light(f, 0.9f, (k & 1) == 0));
                        K.Flicker(0.7f);
                        if ((k & 1) == 0) K.At(hit + 0.05f, K.CueArc, f, c + up * 2f, K.G(c + d * reach), 0.3f, 0);
                    }
                    ToothRing(S.Prong(), stone, f, c, reach * 0.5f, 12, 4.5f, 0.35f, hit, 0.08f, 1.1f, K.Sink, 500);
                    break;
                case WarFamily.Void:
                    // A dark sphere r 6 m with a ring; the stones of the field fall into it, then it closes.
                    Vector3 s = c + up * 5.5f;
                    Material night = Dark ?? stone;
                    K.Add(S.Spike(), stone, dive, K.Fall, high, c + way, fall, 0f, 0.05f, K.Hide, Vector3.one * 4f, K.Along(way), Color.white);
                    K.Add(Dark != null ? S.Globe() : S.Ball(), night, hit, K.Stay, s, s, 0.3f, 0.75f, 0.15f, K.Shrink, Vector3.one * 4.6f, Quaternion.identity, Color.white);
                    K.From(Vector3.one * 0.6f);
                    K.Spin(up, 30f);
                    K.Add(S.Crown(), lit, hit, K.Stay, s, s, 0.3f, 0.75f, 0.15f, K.Shrink, new Vector3(7.4f, 4f, 7.4f), Quaternion.Euler(20f, 0f, 12f), Color.white);
                    K.From(Vector3.one);
                    K.Spin(up, 150f);
                    int stones = BattleFx.Calm ? 12 : 24;
                    for (int k = 0; k < stones; k++)
                    {
                        float ang = k * 2.39996f;
                        Vector3 d = Dir(ang), p = K.G(c + d * (reach * (0.6f + 0.4f * K.Rnd(k + 60))));
                        K.Add(S.Block(), stone, hit + 0.1f + 0.35f * K.Rnd(k + 70), K.Arc, p, s, 0.55f, 0f, 0.08f, K.Shrink, Vector3.one * (0.8f + 0.8f * K.Rnd(k + 80)), Quaternion.Euler(k * 40f, k * 70f, 0f), Color.white);
                        K.Via(Vector3.Lerp(p, s, 0.5f) + up * (4f + 3f * K.Rnd(k + 90)) + Dir(ang + 1.57f) * 4f);
                        K.Spin(new Vector3(0.6f, 0.3f, 1f), 200f);
                    }
                    K.At(hit + 0.1f, K.CueInward, f, s, Vector3.zero, reach, 30);
                    K.At(hit + 0.6f, K.CueInward, f, s, Vector3.zero, reach * 0.7f, 24);
                    K.At(hit + 1.2f, K.CueRing, f, s, up, reach, 2);
                    K.At(hit + 1.2f, K.CueShards, f, s, up * 9f, 0.35f, 14);
                    break;
                default:
                    // A clear spike 8 m high stands two seconds, then bursts into panes.
                    float burst = hit + 2.14f;
                    K.Add(S.Spike(), stone, hit, K.Rise, c - up * 8f, c - up * 0.3f, 0.14f, 2f, 0.02f, K.Hide, Vector3.one * 8f, Quaternion.identity, Color.white);
                    K.Add(S.Spike(), lit, hit, K.Rise, c - up * 8f, c - up * 0.3f, 0.14f, 2f, 0.02f, K.Hide, new Vector3(4.5f, 7.4f, 4.5f), Quaternion.Euler(0f, 30f, 0f), Color.white);
                    ToothRing(S.Spike(), stone, f, c, 3.2f, 8, 3.2f, 0.6f, hit + 0.05f, 0.08f, 1.9f, K.Hide, 600);
                    Wave(f, c, 2f, reach, burst, 0.4f, true);
                    K.At(burst, K.CueRing, f, c + up * 4f, up, reach * 0.6f, 1);
                    K.At(burst, K.CueMotes, f, c + up * 4f, up * 3f, 0.14f, 20);
                    for (int k = 0; k < 3; k++) K.At(burst, K.CueShards, f, c + up * (2f + 2f * k), up * 8f, 0.45f, 14);
                    int panes = BattleFx.Calm ? 7 : 14;
                    for (int k = 0; k < panes; k++)
                    {
                        Vector3 d = Dir(k * 2.39996f), p = c + up * (1f + 6f * K.Rnd(k + 20)) + d * 0.5f;
                        K.Add(S.Pane(), stone, burst, K.Stay, p, p, 0.01f, 0f, 1.3f, K.Scatter, Vector3.one * (1.2f + K.Rnd(k + 30)), Quaternion.Euler(k * 50f, k * 80f, 0f), Color.white);
                        K.Via(d * (5f + 5f * K.Rnd(k + 40)) + up * (3f + 5f * K.Rnd(k + 50)));
                        K.Spin(new Vector3(1f, 0.4f, 0.2f), 300f);
                    }
                    break;
            }
        }
    }
}
