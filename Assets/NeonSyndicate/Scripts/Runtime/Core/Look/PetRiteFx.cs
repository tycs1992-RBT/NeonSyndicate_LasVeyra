using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;

namespace NeonSyndicate
{
    /// <summary>
    /// The rite in which a pet grows up: long shards of crystal rise round it and close like a bud, the bud beats three
    /// times with glowing cracks, breaks in a flash (the body is exchanged inside it), the shards are thrown off, bounce
    /// and lie glowing. Looks only. Times are shares of the given seconds (the design counts ten).
    /// </summary>
    public static class PetRiteFx
    {
        private const int Owner = 1;
        private static bool _playing;
        private static float _ends;
        private static WarFamily _family;
        private static readonly System.Action _flash = Flash;

        /// <summary>True from Play until the rite is over or cancelled.</summary>
        public static bool Playing { get { return _playing; } }

        /// <summary>Destroys the pieces and forgets the rite (the pool is shared with PetUnleashFx; resetting twice is harmless).</summary>
        public static void ResetStatics()
        {
            K.ResetStatics();
            BigMats.ResetStatics();
            _playing = false;
            _ends = 0f;
        }

        /// <summary>One frame. Call it once per frame.</summary>
        public static void Step(float dt)
        {
            K.Step(dt);
            if (_playing && K.Now >= _ends) _playing = false;
        }

        /// <summary>Removes the rite at once (reset, load). Neither swap nor done is called any more.</summary>
        public static void Cancel()
        {
            K.Clear(Owner);
            _playing = false;
        }

        private static void Flash()
        {
            BattleFx.ScreenFlash(BattleFx.Hot(_family), Color.white, 0.4f);
        }

        /// <summary>
        /// The whole rite at the pet's feet: a bud of 16 long crystal shards (about 3 m for a Junior that becomes a Senior,
        /// 4.5 m for a Master). swap is called at 0.62 of seconds, inside the white flash; done at the end. A rite that
        /// still runs is taken away first. last points to where the camera stands: the shards on that side rise last.
        /// </summary>
        public static void Play(Vector3 feet, WarFamily f, float fromHeight, float toHeight, float seconds, System.Action swap, System.Action done, Vector3 last = default(Vector3))
        {
            if (BattleFx.Root == null)
            {
                if (swap != null) swap();
                if (done != null) done();
                return;
            }
            Cancel();
            try
            {
                K.Owner = Owner;
                _family = f;
                float sec = Mathf.Max(2f, seconds), u = sec / 10f, body = Mathf.Max(0.3f, Mathf.Max(toHeight, fromHeight));
                float h = Mathf.Clamp(1.2f * body + 0.9f, 1.6f, 6.5f), rad = Mathf.Max(0.42f * h, 0.45f * body + 0.4f);
                feet = K.G(feet);
                Vector3 up = Vector3.up, mid = feet + up * (h * 0.45f), tip = feet + up * h;
                Material stone = BigMats.Stone(f), lit = BigMats.Lit(f), light = BattleFx.LineMat;
                if (stone == null) stone = lit;
                if (lit == null) lit = stone;
                float burst = 6.2f * u, lieUntil = 9.5f * u;
                const int n = 16;

                // The light of the family lies on the ground from the first shard to the end.
                PetUnleashFx.Cracks(f, feet, rad * 2.4f, 0.5f * u, 1.5f * u, burst - 2f * u, 0.7f);
                PetUnleashFx.Cracks(f, feet, rad * 3.2f, burst, 0.3f, lieUntil - burst - 0.3f, 0.7f);
                K.At(0.6f * u, K.CueShards, f, feet + up * 0.1f, up * 5f, h * 0.05f, 8);

                // 0.6 to 3.1: sixteen shards rise out of the ground one after the other, lean inward and close like a bud.
                // Ten long ones meet over the pet; six shorter ones stand before the gaps. A lit layer shows in the seams.
                for (int k = 0; k < n; k++)
                {
                    bool tall = k < 10;
                    float a = Turn(k), ring = tall ? rad * 0.82f : rad * 1.02f;
                    int order = last.sqrMagnitude < 1e-4f ? (tall ? (k * 3) % 10 : k) : Later(k, last);
                    float t = 0.6f * u + order * (2.0f * u / n), rise = 0.5f * u;
                    Vector3 d = Dir(a), foot = K.G(feet + d * ring);
                    Vector3 aim = tall ? tip - d * (rad * 0.06f) : feet + up * (h * (0.50f + 0.25f * K.Rnd(k + 5))) + d * (ring * 0.45f);
                    Vector3 lean = (aim - foot).normalized;
                    float len = (aim - foot).magnitude * 1.03f, wide = (tall ? 6.2832f * rad / 10f * 1.3f : 6.2832f * rad / 6f * 0.60f), sx = wide / 0.352f;
                    Quaternion rot = K.Along(lean) * Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
                    Vector3 size = new Vector3(sx, len, sx);
                    K.Add(S.Husk(), stone, t, K.Rise, foot - lean * len, foot - lean * (len * 0.04f), rise, Mathf.Max(0f, burst - t - rise), 0.03f, K.Hide, size, rot, Color.white);
                    K.Add(S.Husk(), lit, t + 0.04f, K.Rise, foot - lean * len - d * 0.05f, foot - lean * (len * 0.04f) - d * (0.07f * sx), rise, Mathf.Max(0f, burst - t - rise - 0.04f), 0.03f, K.Hide, new Vector3(sx * 1.25f, len * 0.9f, sx * 0.7f), rot, Color.white);
                    K.At(t + 0.02f, K.CueShards, f, foot + up * 0.1f, lean * 5f, h * 0.045f, 3);
                    K.At(t + 0.05f, K.CueMotes, f, foot, up * 3f, h * 0.04f, 4);

                    // 6.2: the bud breaks. Each shard is thrown outward, tumbles, bounces once and lies glowing until 9.5.
                    float away = rad + 1.2f + 2.4f * K.Rnd(k + 31), turn = a + (K.Rnd(k + 37) - 0.5f) * 0.6f, flight = 0.55f + 0.15f * K.Rnd(k + 41);
                    Vector3 from = foot + lean * (len * 0.3f), land = K.G(feet + Dir(turn) * away) + up * 0.12f, rest = K.G(feet + Dir(turn) * (away + 0.9f)) + up * (0.1f * sx);
                    Vector3 lie = Dir(turn + 1.2f + K.Rnd(k + 43));
                    // What falls between the camera and the new shape does not stay there.
                    bool before = last.sqrMagnitude > 1e-4f && Vector3.Dot(Dir(turn), last.normalized) > 0.25f;
                    float stays = before ? 0.05f : Mathf.Max(0.2f, lieUntil - burst - flight - 0.3f);
                    Quaternion flat = K.Along(lie);
                    K.Add(S.Petal(), stone, burst, K.Arc, from, land, flight, 0f, 0.02f, K.Hide, size * 0.62f, flat, Color.white);
                    K.Via(Vector3.Lerp(from, land, 0.5f) + up * (h * 0.7f + 1.2f));
                    K.Tumble(Vector3.forward, 2f);
                    K.Add(S.Petal(), lit, burst + flight, K.Arc, land, rest, 0.3f, stays, 0.4f, K.Shrink, size * 0.62f, flat, Color.white);
                    K.Via(Vector3.Lerp(land, rest, 0.5f) + up * 0.7f);
                    K.Tumble(Vector3.forward, 1f);
                    K.At(burst + flight, K.CueShards, f, land, up * 4f, h * 0.05f, 3);
                    if ((k & 1) == 0) K.At(burst + flight + 0.3f, K.CueMotes, f, rest, up * 2f, h * 0.04f, 4);

                    // The beats: thin glowing cracks run over the shards, a few at 3.5, more at 4.5, on every shard at 5.5.
                    for (int beat = 0; beat < 3; beat++)
                    {
                        if (!tall && beat < 2) continue;
                        if (beat == 0 && k % 3 != 0) continue;
                        if (beat == 1 && (k & 1) != 0) continue;
                        float v0 = 0.10f + 0.22f * K.Rnd(k * 3 + beat), v1 = Mathf.Min(0.92f, v0 + 0.2f + 0.12f * K.Rnd(k * 5 + beat)), tc = (3.5f + beat) * u + 0.02f * k;
                        Vector3 off = d * (0.08f * sx + 0.03f) + Dir(a + 1.57f) * ((K.Rnd(k * 7 + beat) - 0.5f) * wide * 0.4f);
                        Vector3 p0 = foot + lean * (len * v0) + off + rot * Vector3.forward * (S.HuskSwell(v0) * sx), p1 = foot + lean * (len * v1) + off + rot * Vector3.forward * (S.HuskSwell(v1) * sx);
                        float thick = Mathf.Max(0.6f, h * 0.22f);
                        K.Add(S.Bolt(), light, tc, K.Stay, p0, p0, 0.12f, Mathf.Max(0f, burst - tc - 0.12f), 0.05f, K.Hide, new Vector3(thick, (p1 - p0).magnitude, thick), K.Along(p1 - p0), K.Light(f, 0.75f + 0.1f * beat, beat > 0));
                        K.From(new Vector3(thick, 0.05f, thick));
                        K.Flicker(0.25f);
                    }
                }

                // 3.5, 4.5, 5.5: the light inside pulses, each beat brighter (seen through the seams and out of the tip).
                for (int beat = 0; beat < 3; beat++)
                {
                    float tb = (3.5f + beat) * u, strong = 0.35f + 0.2f * beat;
                    K.Add(S.Ball(), light, tb, K.Stay, mid, mid, 0.08f, 0.1f, 0.5f, K.Fade, new Vector3(rad * 0.8f, h * 0.42f, rad * 0.8f), Quaternion.identity, K.Light(f, strong, beat == 2));
                    K.From(new Vector3(rad * 0.5f, h * 0.3f, rad * 0.5f));
                    PetUnleashFx.Column(f, tip - up * (h * 0.15f), rad * 0.22f, h * (0.7f + 0.5f * beat), tb, 0.15f, strong, beat == 2);
                    PetUnleashFx.Wave(f, feet, rad, rad * (1.8f + 0.5f * beat), tb, 0.35f, beat == 2);
                    K.At(tb, K.CueRing, f, mid, up, h * (0.8f + 0.25f * beat), beat == 2 ? 1 : 0);
                    K.At(tb, K.CueMotes, f, tip, up * 3f, h * 0.05f, 6 + 5 * beat);
                }

                // All the time until the break: motes of light are drawn in, small shards jump off the floor toward the bud.
                for (float t = 0.6f * u; t < 6f * u; t += 0.3f * u)
                {
                    Vector3 rim = feet + Dir(t * 9f) * (rad * 2.4f);
                    K.At(t, K.CueInward, f, mid, Vector3.zero, rad * 2.6f, 8);
                    if (t > 2f * u) K.At(t + 0.1f * u, K.CueShards, f, rim, (mid - rim).normalized * 3.5f + up * 4f, h * 0.04f, 2);
                }

                // 6.0 to 6.4: the white flash; the body is exchanged at 6.2; a ring of light runs out 8 m; a column 30 m high stands
                // for a moment and is gone before the title comes: nothing covers the new shape.
                K.Call(6f * u, _flash);
                K.Add(S.Ball(), light, 6f * u, K.Stay, mid, mid, 0.2f * u, 0f, 0.2f * u + 0.1f, K.Swell, new Vector3(rad * 1.1f, h * 0.6f, rad * 1.1f), Quaternion.identity, new Color(1f, 1f, 1f, 0.8f));
                K.From(new Vector3(rad * 0.6f, h * 0.35f, rad * 0.6f));
                K.Call(0.62f * sec, swap);
                PetUnleashFx.Column(f, feet, rad * 0.6f, 30f, burst, 0.7f * u, 0.35f, false);
                PetUnleashFx.Column(f, feet, rad * 0.2f, 30f, burst, 0.85f * u, 0.4f, true);
                PetUnleashFx.Wave(f, feet, 1f, 8f, burst, 0.5f, true);
                PetUnleashFx.Wave(f, feet, 0.6f, 5f, burst + 0.12f, 0.5f, false);
                K.At(burst, K.CueGlint, f, mid, Vector3.zero, 14f, 7);
                K.At(burst, K.CueRing, f, mid, up, h * 2f, 1);
                K.At(burst, K.CueMotes, f, mid, up * 4f, h * 0.06f, 20);
                for (int k = 0; k < 3; k++) K.At(burst, K.CueShards, f, feet + up * (h * (0.25f + 0.25f * k)), up * 7f, h * 0.07f, 10);

                // 6.4 to 9.5: small shards rain round the new shape, light rises from the lying shards.
                for (float t = 6.5f * u; t < 9.3f * u; t += 0.25f * u)
                {
                    Vector3 over = feet + Dir(t * 7f) * (rad * (0.6f + 1.4f * K.Rnd((int)(t * 50f)))) + up * (h * 1.6f);
                    K.At(t, K.CueShards, f, over, Vector3.down * 2f, h * 0.04f, 3);
                    K.At(t, K.CueMotes, f, feet + Dir(t * 5f) * (rad * 1.8f), up * 2.5f, h * 0.045f, 5);
                }
                K.Call(sec, done);
                _playing = true;
                _ends = K.Now + sec + 2f;
            }
            catch (System.Exception e)
            {
                Log.Warn("Pet rite effect failed: " + e.Message);
                Cancel();
                if (swap != null) swap();
                if (done != null) done();
            }
        }

        private static Vector3 Dir(float a) { return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }

        /// <summary>Where the shard of this number stands: ten tall ones, then six short ones before the gaps.</summary>
        private static float Turn(int k) { return k < 10 ? k * 0.6283f : (k - 10) * 1.0472f + 0.3f; }

        /// <summary>Its place in the row when the side the camera looks from closes last.</summary>
        private static int Later(int k, Vector3 last)
        {
            int from = k < 10 ? 0 : 10, to = k < 10 ? 10 : 16, n = from;
            float mine = Vector3.Dot(Dir(Turn(k)), last);
            for (int i = from; i < to; i++)
            {
                float other = Vector3.Dot(Dir(Turn(i)), last);
                if (other < mine - 1e-4f || (Mathf.Abs(other - mine) <= 1e-4f && i < k)) n++;
            }
            return n;
        }

        /// <summary>The rite 5 m ahead of the player (a Junior of 1.0 m that becomes a Senior of 1.8 m, ten seconds). family 0 to 3.</summary>
        public static void DebugShow(int family)
        {
            Vector3 at = Vector3.zero, fwd = Vector3.forward;
            if (Game.Player != null) { at = Game.Player.transform.position; fwd = Game.Player.transform.forward; }
            else if (Camera.main != null) { at = Camera.main.transform.position; fwd = Camera.main.transform.forward; }
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            Play(at + fwd.normalized * 5f, (WarFamily)(family & 3), 1f, 1.8f, 10f, null, null);
        }
    }
}
