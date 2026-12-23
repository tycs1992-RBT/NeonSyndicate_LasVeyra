using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    public sealed partial class LookRoadStopView
    {
        private static readonly string[] CookLines =
        {
            "Hot broth, fresh bread. Sit down, the road can wait.", "The dust gets in everything. That is why I add pepper.",
            "Truckers say the ring road is quiet tonight. I say eat first.", "If you see my brother at the quarry, tell him he owes me a pot."
        };
        private static readonly string[] GuestLines =
        {
            "Best soup between the court and the sand.", "I walked here from the north road. My feet want to stay.",
            "Do not ask what is in it. Just eat."
        };
        private static readonly string[] WalkerLines =
        {
            "She carries more than a truck and never needs a battery.", "Slow is fine. Slow gets there.",
            "We bring salt out and stories back.", "Keep a hand free out here. Not everything on the road is friendly."
        };
        private static readonly string[] PilgrimLines =
        {
            "The fire burns without wood. The stone remembers the sun.", "We walk to every old spire once in our life.",
            "Sit. The night is long and the fire is free.", "When the crystals hum, something is near. Listen to them."
        };
        private static readonly string[] SignLines =
        {
            "These boards point true. I paint them again every spring.", "You look lost. That is a good start.",
            "Every road here ends in sand, sooner or later."
        };

        private LookPackBeast _beast;

        // ------------------------------------------------------------------ a food stand with a lamp

        private IEnumerator<int> Food()
        {
            MeshBuilder b = LookLifeProps.Builder();
            LookLifeProps.Canopy(b, new Vector3(0f, 0f, 0.1f), 0f, 3.9f, 2.9f, 2.5f, 2.15f, LifeMat.Red, LifeMat.Linen);
            // The counter with a cloth front, and a shelf behind the cook.
            b.Box((int)LifeMat.Wood, new Vector3(0f, 0.5f, 0.95f), new Vector3(3.1f, 1f, 0.5f), UVMode.World);
            b.Box((int)LifeMat.Wood, new Vector3(0f, 1.03f, 0.98f), new Vector3(3.35f, 0.06f, 0.68f), UVMode.World);
            LookLifeProps.Both(b, (int)LifeMat.Teal, new Vector3(-1.5f, 0.98f, 1.225f), new Vector3(1.5f, 0.98f, 1.225f), new Vector3(1.46f, 0.18f, 1.26f), new Vector3(-1.46f, 0.18f, 1.26f));
            b.Box((int)LifeMat.Wood, new Vector3(0f, 0.45f, -1.05f), new Vector3(2.7f, 0.9f, 0.4f), UVMode.World);
            b.Box((int)LifeMat.Wood, new Vector3(0f, 1.45f, -1.15f), new Vector3(2.7f, 0.04f, 0.3f), UVMode.World);
            for (int i = 0; i < 6; i++)
            {
                float x = -1.1f + i * 0.44f, h = 0.16f + 0.08f * ((i * 7) % 3);
                b.Cylinder((int)(i % 2 == 0 ? LifeMat.Metal : LifeMat.Stone), new Vector3(x, 1.47f, -1.15f), 0.09f, 0.075f, h, 9, Quaternion.identity, true);
                b.Cylinder((int)LifeMat.Linen, new Vector3(-1.1f + i * 0.4f, 1.06f, 1.12f - 0.05f * (i % 2)), 0.05f, 0.085f, 0.06f, 9, Quaternion.identity, true);
            }
            // The grill with coals and the big pot.
            b.Box((int)LifeMat.Iron, new Vector3(-0.95f, 1.12f, 0.95f), new Vector3(0.72f, 0.12f, 0.42f), UVMode.World);
            b.Box((int)LifeMat.Coals, new Vector3(-0.95f, 1.175f, 0.95f), new Vector3(0.62f, 0.05f, 0.34f), UVMode.World);
            for (int i = 0; i < 5; i++) b.Limb((int)LifeMat.Iron, new Vector3(-1.24f + i * 0.145f, 1.235f, 0.76f), new Vector3(-1.24f + i * 0.145f, 1.235f, 1.14f), 0.008f, 4);
            b.Cylinder((int)LifeMat.Metal, new Vector3(0.75f, 1.06f, 0.92f), 0.20f, 0.23f, 0.30f, 14, Quaternion.identity, false);
            b.Cylinder((int)LifeMat.Red, new Vector3(0.75f, 1.30f, 0.92f), 0.21f, 0.21f, 0.01f, 14, Quaternion.identity, true);
            LookLifeProps.Lantern(b, new Vector3(-1.72f, 2.02f, 1.32f), 0.27f);
            LookLifeProps.Lantern(b, new Vector3(1.72f, 2.02f, 1.32f), 0.27f);
            LookLifeProps.Lantern(b, new Vector3(0f, 1.92f, 0.1f), 0.22f);
            // A table for guests, goods and the sign.
            LookLifeProps.Table(b, new Vector3(-3.9f, 0f, 0.7f), 0f, 1.7f, 0.8f, 0.76f);
            LookLifeProps.Bench(b, new Vector3(-3.9f, 0f, -0.05f), 0f, 1.7f);
            LookLifeProps.Bench(b, new Vector3(-3.9f, 0f, 1.45f), 0f, 1.7f);
            b.Cylinder((int)LifeMat.Linen, new Vector3(-3.95f, 0.76f, 0.55f), 0.06f, 0.10f, 0.07f, 10, Quaternion.identity, true);
            LookLifeProps.Lantern(b, new Vector3(-3.4f, 0.90f, 0.72f), 0.22f);
            LookLifeProps.Crate(b, new Vector3(2.7f, 0f, -0.9f), 12f, 0.72f);
            LookLifeProps.Crate(b, new Vector3(2.75f, 0.72f, -0.92f), -9f, 0.5f);
            LookLifeProps.Crate(b, new Vector3(3.5f, 0f, -0.7f), 31f, 0.6f);
            LookLifeProps.Barrel(b, new Vector3(2.6f, 0f, 0.25f), 0.33f, 0.9f);
            b.Limb((int)LifeMat.Wood, new Vector3(3.5f, 0f, 2.0f), new Vector3(3.5f, 2.3f, 2.0f), 0.06f, 6);
            b.Box((int)LifeMat.Wood, new Vector3(3.5f, 1.85f, 2.06f), new Vector3(1.5f, 0.66f, 0.05f), UVMode.World);
            LookLifeProps.Finish(b, _root, "Food stand");
            yield return 0;
            Board(new Vector3(3.5f, 1.85f, 2.06f), 0f, 1.35f, "HOT BROTH", 0.032f, new Color(1f, 0.82f, 0.5f));
            LookLifeProps.Solid(_root, new Vector3(0f, 0.55f, 0.98f), new Vector3(3.35f, 1.1f, 0.68f));
            LookLifeProps.Solid(_root, new Vector3(0f, 0.75f, -1.1f), new Vector3(2.7f, 1.5f, 0.42f));
            LookLifeProps.Solid(_root, new Vector3(-3.9f, 0.4f, 0.7f), new Vector3(1.7f, 0.8f, 0.8f));
            LookLifeProps.Solid(_root, new Vector3(3f, 0.5f, -0.8f), new Vector3(1.6f, 1f, 1f));
            Lamp(new Vector3(0f, 1.9f, 1.5f), Warm, 11f, 2.2f);
            Lamp(new Vector3(-3.4f, 1.25f, 0.9f), Warm, 5f, 1f);
            _steam = true;
            _steamAt = new Vector3(0.75f, 1.42f, 0.92f);
            yield return 0;
            LookActor cook = Person(LookJob.Cook, new Vector3(0.45f, 0f, 0.25f), 0f, "Road cook", CookLines, LookTool.Ladle);
            if (cook != null) cook.Asked = a => GiveTonic(a, "On the house today. Take this, it keeps you standing.");
            yield return 0;
            LookActor guest = Person(LookJob.Sit, new Vector3(-3.6f, 0f, -0.05f), 0f, "Traveller", GuestLines);
            if (guest != null) { guest.Watches = true; guest.Watch = World(0.4f, 1.5f, 0.3f); }
        }

        // ------------------------------------------------------------------ travellers with a pack beast

        private IEnumerator<int> Travellers()
        {
            MeshBuilder b = LookLifeProps.Builder();
            // Their resting place: a ring of stones, a mat, water and a lamp on a pole.
            Vector3 lamp = LookLifeProps.LampPost(b, new Vector3(1.9f, 0f, -0.6f), -60f, 2.5f);
            b.Box((int)LifeMat.Red, new Vector3(-0.3f, 0.02f, -0.2f), new Vector3(2.1f, 0.035f, 1.5f), QMath.AY(12f), UVMode.World);
            b.Cylinder((int)LifeMat.Teal, new Vector3(-1.2f, 0.15f, -0.75f), 0.15f, 0.15f, 1.1f, 12, QMath.AY(12f) * QMath.AZ(-90f), true);
            b.Cylinder((int)LifeMat.Stone, new Vector3(0.95f, 0f, 0.35f), 0.13f, 0.20f, 0.34f, 10, Quaternion.identity, true);
            b.Cylinder((int)LifeMat.Stone, new Vector3(0.95f, 0.34f, 0.35f), 0.20f, 0.09f, 0.15f, 10, Quaternion.identity, true);
            LookLifeProps.Crate(b, new Vector3(-1.75f, 0f, 0.55f), 24f, 0.5f);
            LookLifeProps.Finish(b, _root, "Travellers' rest");
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f + 0.4f;
                LookLifeProps.Kit("rock_" + (1 + i % 8), "pale", _root, new Vector3(Mathf.Cos(a) * 2.6f, 0f, Mathf.Sin(a) * 2.1f - 0.2f), i * 67f, 0.24f + 0.09f * (i % 3), 0.2f);
            }
            Lamp(lamp, Warm, 8f, 1.5f);
            yield return 0;
            // They walk along the edge of the road, or along the path itself where no car can come.
            Vector3 side = MathUtil.Flat(Stop.Position - Stop.Road).normalized;
            float half = Stop.Path ? 11f : 32f, off = Stop.Path ? Stop.RoadWidth * 0.5f + 0.8f : Stop.RoadWidth * 0.5f + 2.4f;
            Vector3 middle = Stop.Road + side * off;
            GameObject go = new GameObject("Pack beast");
            _beast = go.AddComponent<LookPackBeast>();
            Vector3 from = middle - Stop.Along * half, to = middle + Stop.Along * half;
            from.y = to.y = _at.y;
            _beast.Init(from, to, Stop.Seed);
            yield return 0;
            LookActor left = Walker("Salt walker", LookTool.Staff, false);
            yield return 0;
            LookActor right = Walker("Drover", LookTool.None, true);
            float next = 0f;
            _tick = (dt, player, d) =>
            {
                if (Time.time < next || _beast == null) return;
                next = Time.time + 0.6f;
                Follow(left, -1.55f, 0.9f);
                Follow(right, 1.6f, -0.7f);
            };
        }

        private LookActor Walker(string who, LookTool tool, bool elder)
        {
            LookActor a = Person(LookJob.Walk, _root.InverseTransformPoint(_beast.transform.position + _beast.transform.right * (elder ? 1.6f : -1.55f)), 90f, who, WalkerLines, tool, elder);
            if (a == null) return null;
            a.Led = true;
            a.Asked = GiveHint;
            a.Npc.WalkSpeed = LookPackBeast.Speed * 1.08f;
            return a;
        }

        /// <summary>Keeps a walker beside the beast: a goal a little ahead while it walks, the place itself while it rests.</summary>
        private void Follow(LookActor a, float side, float ahead)
        {
            if (a == null || !a.Free) return;
            Transform t = _beast.transform;
            Vector3 goal = t.position + t.right * side + t.forward * ahead + _beast.Velocity * 1.7f;
            goal.y = a.transform.position.y;
            float d = MathUtil.FlatDistance(goal, a.transform.position);
            if (d > 0.7f) a.Npc.MoveTo(goal, d > 9f, null);
        }

        // ------------------------------------------------------------------ pilgrims round a crystal fire

        private IEnumerator<int> Pilgrims()
        {
            MeshBuilder b = LookLifeProps.Builder();
            b.Cylinder((int)LifeMat.Stone, new Vector3(0f, -0.05f, 0f), 0.98f, 0.92f, 0.14f, 18, Quaternion.identity, true);
            b.Cylinder((int)LifeMat.Coals, new Vector3(0f, 0.05f, 0f), 0.68f, 0.55f, 0.09f, 14, Quaternion.identity, true);
            LookLifeProps.Tent(b, new Vector3(-4.4f, 0f, -2.0f), 52f, 2.3f, 3f, 1.75f, LifeMat.Teal);
            LookLifeProps.Tent(b, new Vector3(4.3f, 0f, -2.4f), -44f, 2.2f, 2.8f, 1.65f, LifeMat.Linen);
            for (int i = -1; i <= 1; i += 2)
            {
                // Two banners behind the shrine stone.
                Vector3 p = new Vector3(i * 1.75f, 0f, -4.6f);
                b.Limb((int)LifeMat.Wood, p, p + Vector3.up * 3.6f, 0.045f, 6);
                b.Limb((int)LifeMat.Wood, p + new Vector3(-0.42f, 3.45f, 0f), p + new Vector3(0.42f, 3.45f, 0f), 0.025f, 5);
                LookLifeProps.Both(b, (int)LifeMat.Red, p + new Vector3(-0.38f, 3.42f, 0.04f), p + new Vector3(0.38f, 3.42f, 0.04f), p + new Vector3(0.34f, 1.55f, 0.16f), p + new Vector3(-0.34f, 1.55f, 0.16f));
                b.Box((int)LifeMat.Glow, p + new Vector3(0f, 2.7f, 0.085f), new Vector3(0.24f, 0.24f, 0.02f), QMath.AZ(45f), UVMode.World);
            }
            LookLifeProps.Crate(b, new Vector3(-2.6f, 0f, 1.9f), 18f, 0.46f);
            b.Cylinder((int)LifeMat.Metal, new Vector3(0.95f, 0.02f, 0.85f), 0.12f, 0.14f, 0.18f, 10, Quaternion.identity, true);
            b.Box((int)LifeMat.Linen, new Vector3(-1.95f, 0.025f, 0.8f), new Vector3(1f, 0.04f, 0.8f), QMath.AY(-25f), UVMode.World);
            b.Box((int)LifeMat.Red, new Vector3(1.95f, 0.025f, 0.7f), new Vector3(1f, 0.04f, 0.8f), QMath.AY(28f), UVMode.World);
            LookLifeProps.Finish(b, _root, "Pilgrim camp");
            yield return 0;
            LookLifeProps.Kit("cluster_2", "ember", _root, new Vector3(0f, 0.06f, 0f), 20f, 0.85f);
            LookLifeProps.Kit("solo_3", "ember", _root, new Vector3(0f, 0f, -4.9f), 0f, 2.9f, 0.06f);
            LookLifeProps.Kit("cluster_5", "ember", _root, new Vector3(0.9f, 0f, -5.2f), 130f, 1.0f, 0.06f);
            LookLifeProps.Kit("cluster_7", "ember", _root, new Vector3(-0.95f, 0f, -5.1f), 250f, 0.8f, 0.06f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2f / 9f;
                LookLifeProps.Kit("rock_" + (1 + i % 8), "dark", _root, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.02f, i * 53f, 0.22f, 0.2f);
            }
            Flame(_root, new Vector3(0f, 0.16f, 0f), 1f, new Color(1f, 0.86f, 0.72f));
            Lamp(new Vector3(0f, 0.95f, 0f), new Color(1f, 0.46f, 0.16f), 12f, 2.8f);
            LookLifeProps.Solid(_root, new Vector3(0f, 0.4f, 0f), new Vector3(1.3f, 0.8f, 1.3f));
            LookLifeProps.Solid(_root, new Vector3(-4.4f, 0.8f, -2f), new Vector3(1.8f, 1.6f, 2.8f), 52f);
            LookLifeProps.Solid(_root, new Vector3(4.3f, 0.8f, -2.4f), new Vector3(1.7f, 1.6f, 2.6f), -44f);
            LookLifeProps.Solid(_root, new Vector3(0f, 1.2f, -4.95f), new Vector3(1.8f, 2.4f, 1.1f));
            if (Game.Audio != null && Game.Audio.Ready)
            {
                GameObject crackle = new GameObject("Fire sound");
                crackle.transform.SetParent(_root, false);
                Game.Audio.CreateLoop(crackle.transform, SfxId.FireLoop, 0.28f, 22f);
            }
            float weight = _lamps.Count > 0 ? _power[0] : 1f;
            _tick = (dt, player, d) =>
            {
                // The fire light breathes; it burns by day as well.
                if (_lamps.Count > 0 && _lamps[0] != null) _lamps[0].intensity = weight * (0.45f + 0.55f * Mathf.Clamp01(_night)) * (0.88f + 0.12f * Mathf.PerlinNoise(Time.time * 3.1f, 0.3f));
            };
            yield return 0;
            LookActor one = Person(LookJob.SitGround, new Vector3(-1.95f, 0f, 0.8f), 112f, "Pilgrim", PilgrimLines);
            if (one != null) one.Asked = GiveHint;
            yield return 0;
            Person(LookJob.SitGround, new Vector3(1.95f, 0f, 0.7f), 250f, "Young pilgrim", PilgrimLines);
            yield return 0;
            LookActor elder = Person(LookJob.Stand, new Vector3(0.35f, 0f, -2.35f), 0f, "Lamp keeper", PilgrimLines, LookTool.Staff, true);
            if (elder != null) elder.Asked = GiveHint;
        }

        // ------------------------------------------------------------------ a cluster of road signs

        private IEnumerator<int> Signs()
        {
            MeshBuilder b = LookLifeProps.Builder();
            b.Cylinder((int)LifeMat.Stone, new Vector3(0f, -0.05f, 1f), 0.75f, 0.62f, 0.4f, 8, Quaternion.identity, true);
            b.Limb((int)LifeMat.Wood, new Vector3(0f, 0.3f, 1f), new Vector3(0f, 4.3f, 1f), 0.10f, 8);
            LookLifeProps.Lantern(b, new Vector3(0f, 4.6f, 1f), 0.42f);
            List<KeyValuePair<string, Vector3>> places = Places();
            int count = Mathf.Min(5, places.Count);
            float[] yaws = new float[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 to = _root.InverseTransformDirection(MathUtil.Flat(places[i].Value - _root.position));
                float way = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                // The board lies along its way; its face is turned to the road so it can be read from there.
                yaws[i] = Mathf.Abs(Mathf.DeltaAngle(way - 90f, 0f)) <= 90f ? way - 90f : way + 90f;
                bool points = Mathf.Abs(Mathf.DeltaAngle(way - 90f, 0f)) <= 90f;
                yaws[i] = Mathf.Clamp(Mathf.DeltaAngle(0f, yaws[i]), -55f, 55f);
                Quaternion q = QMath.AY(yaws[i]);
                Vector3 at = new Vector3(0f, 3.75f - i * 0.56f, 1f);
                float dir = points ? 1f : -1f;
                b.Box((int)(i % 2 == 0 ? LifeMat.Wood : LifeMat.Linen), at + q * new Vector3(dir * 0.72f, 0f, 0.12f), new Vector3(1.75f, 0.42f, 0.05f), q, UVMode.World);
                // The arrow tip.
                Vector3 tip = at + q * new Vector3(dir * 1.86f, 0f, 0.12f), up = at + q * new Vector3(dir * 1.58f, 0.21f, 0.12f), low = at + q * new Vector3(dir * 1.58f, -0.21f, 0.12f);
                Vector3 thick = q * new Vector3(0f, 0f, 0.025f);
                int sub = (int)(i % 2 == 0 ? LifeMat.Wood : LifeMat.Linen);
                b.Triangle(sub, dir > 0 ? up + thick : low + thick, dir > 0 ? low + thick : up + thick, tip + thick, q * Vector3.forward, Vector2.up, Vector2.zero, Vector2.right);
                b.Triangle(sub, dir > 0 ? low - thick : up - thick, dir > 0 ? up - thick : low - thick, tip - thick, q * Vector3.back, Vector2.up, Vector2.zero, Vector2.right);
            }
            LookLifeProps.Bench(b, new Vector3(-2.6f, 0f, 0.2f), 0f, 1.8f);
            LookLifeProps.Barrel(b, new Vector3(2.2f, 0f, 0.1f), 0.32f, 0.85f);
            b.Cylinder((int)LifeMat.Metal, new Vector3(2.2f, 0.85f, 0.1f), 0.09f, 0.10f, 0.12f, 10, Quaternion.identity, true);
            LookLifeProps.Finish(b, _root, "Road signs");
            yield return 0;
            for (int i = 0; i < count; i++)
            {
                Quaternion q = Quaternion.Euler(0f, yaws[i], 0f);
                Vector3 to = _root.InverseTransformDirection(MathUtil.Flat(places[i].Value - _root.position));
                float dir = Vector3.Dot(q * Vector3.right, to) >= 0f ? 1f : -1f;
                int metres = Mathf.RoundToInt(MathUtil.FlatDistance(places[i].Value, _root.position) / 50f) * 50;
                Board(new Vector3(0f, 3.75f - i * 0.56f, 1f) + q * new Vector3(dir * 0.72f, 0f, 0.12f), yaws[i], 1.55f, places[i].Key.ToUpperInvariant() + "  " + metres, 0.021f, i % 2 == 0 ? new Color(1f, 0.90f, 0.68f) : new Color(0.12f, 0.09f, 0.07f));
            }
            for (int i = 0; i < 6; i++) LookLifeProps.Kit("rock_" + (1 + i), "pale", _root, new Vector3(Mathf.Cos(i * 1.05f) * 1.05f, 0f, 1f + Mathf.Sin(i * 1.05f) * 0.95f), i * 71f, 0.3f + 0.1f * (i % 2), 0.2f);
            Lamp(new Vector3(0f, 4.3f, 1.5f), Warm, 10f, 2f);
            LookLifeProps.Solid(_root, new Vector3(0f, 1.5f, 1f), new Vector3(0.5f, 3f, 0.5f));
            yield return 0;
            LookActor painter = Person(LookJob.Sit, new Vector3(-2.6f, 0f, 0.2f), 8f, "Sign painter", SignLines, LookTool.None, true);
            if (painter != null) painter.Asked = GiveHint;
        }

        /// <summary>Real places for the boards: the court, the nearest sites and the nearest wild places.</summary>
        private List<KeyValuePair<string, Vector3>> Places()
        {
            List<KeyValuePair<string, Vector3>> all = new List<KeyValuePair<string, Vector3>>();
            CityLayout L = Game.Layout;
            if (L == null) return all;
            foreach (SpecialSite s in L.Sites) all.Add(new KeyValuePair<string, Vector3>(s.Name, s.Position));
            if (Game.Wilds != null && Game.Wilds.Plan != null) foreach (WildSite s in Game.Wilds.Plan.Sites) all.Add(new KeyValuePair<string, Vector3>(s.Name, s.Center));
            Vector3 here = _root.position;
            all.Sort((x, y) => MathUtil.FlatSqrDistance(x.Value, here).CompareTo(MathUtil.FlatSqrDistance(y.Value, here)));
            if (all.Count > 4) all.RemoveRange(4, all.Count - 4);
            all.Insert(0, new KeyValuePair<string, Vector3>("Home court", L.RealmCourt04OB));
            return all;
        }
    }
}
