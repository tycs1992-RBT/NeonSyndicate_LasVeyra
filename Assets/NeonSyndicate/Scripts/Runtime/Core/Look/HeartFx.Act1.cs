using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using R = NeonSyndicate.HeartFxRules;

namespace NeonSyndicate
{
    /// <summary>Act 1, the Fall: the sky tears, the shard falls, the shock wall runs, the ward stands.</summary>
    public static partial class HeartFx
    {
        private static Vector3 _shardTo, _shardDir;

        /// <summary>
        /// A white line opens across the whole sky over this point, along this direction, in the given seconds. It stays as a
        /// violet wound (HeartSky keeps it, widens it in the last act and closes it) until HeartSky.End.
        /// </summary>
        public static void TearSky(Vector3 above, Vector3 along, float seconds)
        {
            if (Root == null) return;
            try
            {
                HeartSky.OpenWound(above, Flat(along), Mathf.Max(0.1f, seconds));
                // The light of the opening falls on the land once; no full flash, the shard's strike has that.
                BattleFx.ScreenVignette(Color.white, 0.18f, Mathf.Max(0.4f, seconds));
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: sky tear failed: " + e.Message); }
        }

        /// <summary>
        /// A burning piece of the Heart flies from one point to another in the given seconds, with a long tail of light and
        /// smoke behind it and splinters that fall off it, and strikes with a white frame, a pillar of light and a cloud.
        /// </summary>
        public static void FallingShard(Vector3 from, Vector3 to, float seconds)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                seconds = Mathf.Max(0.3f, seconds);
                Vector3 way = to - from;
                float len = way.magnitude;
                if (len < 1f) return;
                Vector3 dir = way / len, back = -dir;
                float size = R.ShardSize;
                Quaternion nose = K.Along(dir);
                // The shard itself, turning slowly about its own length, with a second smaller piece beside it.
                K.Add(BattleFx.HeartShard(1), BattleFx.HeartStone(), 0f, K.Fly, from, to, seconds, 0f, 0.02f, K.Hide, Vector3.one * size, nose, Color.white);
                K.Spin(Vector3.up, 50f);
                Vector3 off = Vector3.Cross(dir, Vector3.up).normalized * (size * 0.35f) + back * (size * 0.5f);
                K.Add(BattleFx.HeartShard(2), BattleFx.HeartStone(), 0f, K.Fly, from + off, to + off, seconds, 0f, 0.02f, K.Hide, Vector3.one * (size * 0.45f), nose * Quaternion.Euler(12f, 0f, 20f), Color.white);
                K.Spin(Vector3.up, -90f);
                // Its burning head and the tail: gold at the core, violet round it, dark smoke far behind.
                K.Add(HeartShapes.Glow(), Soft, 0f, K.Fly, from, to, seconds, 0f, 0.05f, K.Swell, Vector3.one * (size * 0.9f), Quaternion.identity, A(Color.Lerp(R.HeartGold, Color.white, 0.5f), 0.9f));
                K.Flicker(0.3f);
                Quaternion tail = K.Along(back);
                K.Add(S.Column(), BigMats.Fire(true), 0f, K.Fly, from, to, seconds, 0f, 0.3f, K.Thin, new Vector3(size * 0.16f, R.ShardTail * 0.7f, size * 0.16f), tail, A(Color.white, 1f));
                K.Flicker(0.25f);
                K.Add(S.Column(), BigMats.Fire(false), 0f, K.Fly, from, to, seconds, 0f, 0.5f, K.Thin, new Vector3(size * 0.40f, R.ShardTail, size * 0.40f), tail, A(R.HeartGold, 0.95f));
                K.Flicker(0.2f);
                K.Add(S.Column(), BigMats.Fire(false), 0f, K.Fly, from + back * 6f, to + back * 6f, seconds, 0f, 0.8f, K.Thin, new Vector3(size * 0.62f, R.ShardTail * 1.25f, size * 0.62f), tail * Quaternion.Euler(0f, 40f, 0f), A(R.HeartViolet, 0.8f));
                K.Flicker(0.3f);
                K.Add(S.Column(), BigMats.Fire(false), 0f, K.Fly, from + back * 14f, to + back * 14f, seconds, 0f, 1.6f, K.Thin, new Vector3(size * 0.95f, R.ShardSmoke, size * 0.95f), tail * Quaternion.Euler(0f, 80f, 0f), new Color(0.10f, 0.07f, 0.13f, 0.6f));
                // What it sheds on its way: splinters that fall, and its light that sweeps the land.
                int drops = BattleFx.Calm ? 4 : 8;
                for (int i = 0; i < drops; i++)
                {
                    float u = (i + 0.5f) / drops;
                    Vector3 p = from + way * u;
                    K.At(seconds * u, K.CueShards, WarFamily.Void, p, (Vector3.down + back * 0.6f).normalized * 14f, 0.5f, 4);
                    if (i % 2 == 0) K.At(seconds * u, K.CueMotes, WarFamily.Ember, p, back * 10f, 0.4f, 8);
                    if (i % 3 == 1) K.At(seconds * u, K.CueGlint, WarFamily.Void, p + Vector3.down * 18f, Vector3.zero, 90f, 8);
                }
                // It strikes.
                _shardTo = K.G(to);
                _shardDir = Flat(dir);
                Vector3 g = _shardTo;
                Ray(seconds, g, Vector3.up, 160f, 14f, 0.12f, 0.7f, 1.4f, A(R.HeartViolet, 0.9f), A(Color.white, 1f), 0.15f);
                Ray(seconds + 0.05f, g, (Vector3.up + back * 0.35f).normalized, 90f, 7f, 0.15f, 0.4f, 1.0f, A(R.HeartGold, 0.85f), A(Color.white, 0.9f), 0.25f);
                K.Add(HeartShapes.Glow(), Soft, seconds, K.Stay, g + Vector3.up * 8f, g + Vector3.up * 8f, 0.1f, 0.12f, 0.7f, K.Swell, Vector3.one * 42f, Quaternion.identity, A(Color.white, 0.8f));
                K.From(Vector3.one * 8f);
                PetUnleashFx.Cracks(WarFamily.Void, g, 42f, seconds, 0.4f, 6f, 0.9f);
                DustRing(g, 6f, 46f, 14f, seconds + 0.05f, 1.2f, A(R.HeartGold, 0.8f), 0.85f);
                K.At(seconds, K.CueShards, WarFamily.Void, g + Vector3.up * 2f, Vector3.up * 26f, 0.9f, BattleFx.Calm ? 8 : 16);
                K.At(seconds, K.CueGlint, WarFamily.Void, g + Vector3.up * 12f, Vector3.zero, 140f, 12);
                K.Call(seconds, _shardStrikes);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: falling shard failed: " + e.Message); }
        }

        private static readonly System.Action _shardStrikes = ShardStrikes;

        private static void ShardStrikes()
        {
            Flash(Color.white, new Color(1f, 0.93f, 0.82f), 0.5f);
            Shake(1f);
        }

        /// <summary>
        /// A ring of dust and light, 12 m high, that runs outward from one radius to another in the given seconds.
        /// Ask HeartFxRules.RingRadius(fromRadius, toRadius, age / seconds) for where the wall stands (it slows as it runs).
        /// </summary>
        public static void ShockWall(Vector3 centre, float fromRadius, float toRadius, float seconds)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                seconds = Mathf.Max(0.1f, seconds);
                float from = Mathf.Max(0.5f, fromRadius), to = Mathf.Max(from + 0.5f, toRadius), h = R.WallHeight;
                Vector3 g = centre;
                // The wall: tongues of dust, a second lower row turned against it, a hot thin front of light at its foot
                // and a fainter tall veil of light over it.
                K.Add(S.Crest(), BigMats.Fire(false), 0f, K.Stay, g, g, seconds, 0f, 0.5f, K.Fade, new Vector3(to, h, to), Quaternion.identity, A(R.Dust, R.WallDust));
                K.From(new Vector3(from, h, from));
                K.Add(S.Crest(), BigMats.Fire(false), 0f, K.Stay, g, g, seconds, 0f, 0.6f, K.Fade, new Vector3(to * 0.985f, h * 0.6f, to * 0.985f), Quaternion.Euler(0f, 3.1f, 0f), A(R.Dust * 0.75f, R.WallDust));
                K.From(new Vector3(from * 0.985f, h * 0.6f, from * 0.985f));
                K.Add(S.Crest(), BigMats.Fire(true), 0f, K.Stay, g, g, seconds, 0f, 0.35f, K.Fade, new Vector3(to * 1.005f, h * 0.8f, to * 1.005f), Quaternion.Euler(0f, 1.7f, 0f), A(R.HeartGold, 0.55f));
                K.From(new Vector3(from * 1.005f, h * 0.8f, from * 1.005f));
                K.Add(S.Teeth(), Line, 0f, K.Stay, g + Vector3.up * 0.1f, g + Vector3.up * 0.1f, seconds, 0f, 0.3f, K.Fade, new Vector3(to, 1f, to), Quaternion.identity, A(Color.Lerp(R.HeartGold, Color.white, 0.5f), 1f));
                K.From(new Vector3(from, 1f, from));
                K.Add(S.Teeth(), Line, 0f, K.Stay, g + Vector3.up * (h * 0.5f), g + Vector3.up * (h * 0.5f), seconds, 0f, 0.3f, K.Fade, new Vector3(to * 0.99f, 1f, to * 0.99f), Quaternion.identity, A(R.HeartViolet, 0.5f));
                K.From(new Vector3(from * 0.99f, 1f, from * 0.99f));
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: shock wall failed: " + e.Message); }
        }

        /// <summary>
        /// The ward round the shard: a dome of three thin petals of pale glass light with a seal on each.
        /// Seam(i, whole) sets seal i (it sits where HeartfallRules puts it, turned with the field), Struck(point) answers a
        /// hit, Lance(from, to, warn) throws a lance, Open() lets the three petals fall outward, End() frees it.
        /// </summary>
        public static HeartDome Dome(Vector3 centre, float radius, float facing = 0f)
        {
            HeartDome x = null;
            try
            {
                x = Take(_domes, "Heart dome");
                if (x != null) x.Begin(centre, Mathf.Max(3f, radius), facing);
            }
            catch (System.Exception e) { Log.Warn("Heartfall effects: dome failed: " + e.Message); }
            return x;
        }
    }
}
