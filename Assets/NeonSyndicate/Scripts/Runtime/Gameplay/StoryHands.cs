using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Something of a story mission that the story walker can open without hands (QA only).</summary>
    public interface IStoryWalkThing
    {
        /// <summary>Opens or breaks it the way the right hand move would.</summary>
        void WalkBreak();
    }

    /// <summary>
    /// Tells a mission script which of the ten hand moves he has just done: it reads the counters of ArmWeapons once a frame.
    /// One watch belongs to one running script; it holds nothing static.
    /// </summary>
    public sealed class HandWatch
    {
        private readonly int[] _seen = new int[HandMoveRules.Moves];
        private readonly float[] _at = new float[HandMoveRules.Moves];
        private readonly bool[] _now = new bool[HandMoveRules.Moves];
        private int _frame = -1;

        public HandWatch()
        {
            for (int i = 0; i < _seen.Length; i++)
            {
                _seen[i] = ArmWeapons.DoneCount((HandMove)i);
                _at[i] = -99f;
            }
        }

        /// <summary>Looks at the counters (once a frame, however often it is asked).</summary>
        public void Tick()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            for (int i = 0; i < _seen.Length; i++)
            {
                int n = ArmWeapons.DoneCount((HandMove)i);
                _now[i] = n > _seen[i];
                if (_now[i]) _at[i] = Time.time;
                _seen[i] = n;
            }
            // The beam counts once when it starts and burns on: it stays "just done" while it burns.
            if (ArmWeapons.Instance != null && ArmWeapons.Instance.Beaming) _at[(int)HandMove.Beam] = Time.time;
        }

        /// <summary>True in the frame he did this move.</summary>
        public bool Did(HandMove m) { Tick(); return _now[(int)m]; }

        /// <summary>Seconds since he did this move the last time (a large number when never).</summary>
        public float Since(HandMove m) { Tick(); return Time.time - _at[(int)m]; }

        /// <summary>When he did this move the last time (long ago when never).</summary>
        public float DoneAt(HandMove m) { Tick(); return _at[(int)m]; }
    }

    /// <summary>
    /// The things the hand missions are built from: signs in the shape of a hand, crystal from the kit, a cage of dark iron,
    /// lock plates and heart shards that fly home. Everything hangs on the mission and goes with it; nothing has a collider,
    /// a real light or a script of its own that runs after the mission.
    /// </summary>
    public static class StoryHands
    {
        /// <summary>Says once per mission when the hand parts of the kit are missing (the signs are plain blocks then).</summary>
        public static void CheckKit(string mission)
        {
            if (!LookMats.On || LookGear.Get("hand_fist", 1) == null) Log.Warn("Story hands (" + mission + "): kit part hand_fist is missing (Resources/Look/Kit); the hand signs are plain blocks.");
        }

        /// <summary>Near black iron for cages and plates: the dark body beside the light.</summary>
        public static Material Iron() { return Mats.Solid(new Color(0.045f, 0.04f, 0.05f), 0.35f); }

        /// <summary>The colour of a sign, halved for reduced effects and dimmed while the night eye is wide open.</summary>
        public static Material Glow(Color c, float strength)
        {
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            float eye = Mathf.Max(1f, Shader.GetGlobalFloat("_LookEye"));
            return Mats.Emissive(c, strength * (calm ? 0.5f : 1f) * Mathf.Pow(eye, -0.75f));
        }

        /// <summary>
        /// A sign in the shape of a hand (fist, open palm, spread fingers, grip), this many metres long, glowing in a colour.
        /// The fingers point along up, the back of the hand looks along outward. Without the kit it is a plain block.
        /// </summary>
        public static GameObject Sign(Transform parent, HandShape shape, Vector3 localPos, Vector3 up, Vector3 outward, float size, Color c)
        {
            string instead;
            string part = HandLightRules.HandPart(shape, out instead);
            Material glow = Glow(c, 1.7f);
            GameObject go = null;
            GearPart gear = LookMats.On ? LookGear.Get(part, 1) : null;
            if (gear != null)
            {
                Mesh mesh = LookGear.Solid(part, 1);
                Material[] mats = new Material[Mathf.Max(1, mesh.subMeshCount)];
                for (int i = 0; i < mats.Length; i++) mats[i] = glow;
                go = Shapes.MeshObject("Hand sign " + shape, mesh, mats, parent, false);
                Vector3 e = mesh.bounds.size;
                float longest = Mathf.Max(0.01f, Mathf.Max(e.x, Mathf.Max(e.y, e.z)));
                go.transform.localScale = Vector3.one * (size / longest);
                go.transform.localRotation = Quaternion.LookRotation(up, outward);
                go.transform.localPosition = localPos - go.transform.localRotation * mesh.bounds.center * (size / longest);
                return go;
            }
            bool open = shape != HandShape.Fist;
            go = Shapes.Box("Hand sign " + shape, parent, localPos, new Vector3(size * (open ? 0.6f : 0.7f), size * (open ? 1f : 0.7f), size * 0.25f), glow, false);
            go.transform.localRotation = Quaternion.LookRotation(outward, up);
            return go;
        }

        /// <summary>A crystal from the kit in a style, this high, or null when the kit has none.</summary>
        public static GameObject Kit(Transform parent, string name, string style, Vector3 localPos, float yaw, float height)
        {
            return Kit(parent, name, style, localPos, yaw, height, false);
        }

        /// <summary>The same; whole gives the rock at its foot the skin of the crystal too, for crystal that grows on a body or a wagon.</summary>
        public static GameObject Kit(Transform parent, string name, string style, Vector3 localPos, float yaw, float height, bool whole)
        {
            LookPart part = LookKit.On ? LookKit.Get(name) : null;
            if (part == null || part.Levels == null || part.Levels.Length == 0 || part.Levels[0] == null) return null;
            string[] slots = part.Slots[0];
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++) mats[i] = whole ? LookMats.FightSurface(name, "crystal", style) : LookKit.Surface(name, slots[i], style);
            GameObject go = Shapes.MeshObject(name, part.Levels[0], mats, parent, false);
            float k = height / Mathf.Max(0.01f, part.Bounds.size.y);
            go.transform.localScale = Vector3.one * k;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localPosition = localPos - go.transform.localRotation * new Vector3(part.Bounds.center.x, part.Bounds.min.y, part.Bounds.center.z) * k;
            return go;
        }

        /// <summary>A heart shard: a clear violet crystal pointed at both ends, lit from inside, this high. No light, no collider.</summary>
        public static GameObject Shard(Transform parent, Vector3 localPos, int seed, float height)
        {
            GameObject go = Shapes.MeshObject("Heart shard", BattleFx.HeartShard(seed), new[] { BattleFx.HeartStone() }, parent, false);
            go.transform.localScale = Vector3.one * height;
            go.transform.localRotation = Quaternion.Euler(0f, seed * 47f, 0f);
            go.transform.localPosition = localPos;
            ShardLight.Put(go, height * Mathf.Max(0.01f, parent != null ? parent.lossyScale.y : 1f), seed);
            return go;
        }

        /// <summary>
        /// A cage of dark iron bars around a box (its middle and size in the space of the parent), with heart shards inside.
        /// Returns the root; the shards are its children named "Heart shard".
        /// </summary>
        public static GameObject Cage(Transform parent, Vector3 middle, Vector3 size, int shards, int seed)
        {
            GameObject root = new GameObject("Shard cage");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = middle;
            Material iron = Iron();
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f, bar = 0.07f;
            Shapes.Box("Cage floor", root.transform, new Vector3(0f, -hy, 0f), new Vector3(size.x + 0.1f, 0.08f, size.z + 0.1f), iron, false);
            Shapes.Box("Cage roof", root.transform, new Vector3(0f, hy, 0f), new Vector3(size.x + 0.1f, 0.08f, size.z + 0.1f), iron, false);
            int alongZ = Mathf.Max(2, Mathf.RoundToInt(size.z / 0.45f)), alongX = Mathf.Max(2, Mathf.RoundToInt(size.x / 0.45f));
            for (int i = 0; i <= alongZ; i++)
            {
                float z = Mathf.Lerp(-hz, hz, i / (float)alongZ);
                Shapes.Box("Bar", root.transform, new Vector3(-hx, 0f, z), new Vector3(bar, size.y, bar), iron, false);
                Shapes.Box("Bar", root.transform, new Vector3(hx, 0f, z), new Vector3(bar, size.y, bar), iron, false);
            }
            for (int i = 1; i < alongX; i++)
            {
                float x = Mathf.Lerp(-hx, hx, i / (float)alongX);
                Shapes.Box("Bar", root.transform, new Vector3(x, 0f, -hz), new Vector3(bar, size.y, bar), iron, false);
                Shapes.Box("Bar", root.transform, new Vector3(x, 0f, hz), new Vector3(bar, size.y, bar), iron, false);
            }
            for (int i = 0; i < shards; i++)
            {
                float t = shards > 1 ? i / (float)(shards - 1) : 0.5f;
                Vector3 at = new Vector3(((i * 37 + seed) % 5 - 2) * hx * 0.25f, -hy + 0.05f, Mathf.Lerp(-hz * 0.75f, hz * 0.75f, t));
                GameObject s = Shard(root.transform, at, seed + i, size.y * (shards == 1 ? 0.8f : 0.62f + 0.09f * (i % 3)));
                s.name = "Heart shard";
            }
            return root;
        }

        /// <summary>Lets a shard go: it shoots out, circles him once, then streams to the heart and is gone. It leaves its parent first.</summary>
        public static FreedShard Free(GameObject shard, Vector3 home, float wait, MissionContext c) { return Free(shard, home, wait, c, true); }

        /// <summary>Lets a shard go, with or without the round it flies about him first.</summary>
        public static FreedShard Free(GameObject shard, Vector3 home, float wait, MissionContext c, bool circle)
        {
            if (shard == null) return null;
            shard.transform.SetParent(c != null && c.M != null ? c.M.transform : null, true);
            if (c != null && !c.Objects.Contains(shard)) c.Objects.Add(shard);
            FreedShard f = shard.AddComponent<FreedShard>();
            f.Home = home;
            f.Wait = wait;
            f.Circle = circle;
            return f;
        }

        /// <summary>Bursts the roof and the bars of a cage open: they tumble away from the camera and lie on the road.</summary>
        public static void BurstCage(Transform cage)
        {
            if (cage == null) return;
            int n = 0;
            List<Transform> parts = new List<Transform>();
            foreach (Transform child in cage) if (child.name == "Bar" || child.name == "Cage roof") parts.Add(child);
            for (int i = 0; i < parts.Count; i++)
            {
                Vector3 side = cage.TransformDirection(new Vector3(parts[i].localPosition.x, 0f, parts[i].localPosition.z));
                TornPiece.Throw(parts[i].gameObject, side, 5f + (n % 3), parts[i].name == "Cage roof" ? 0f : 90f, n++);
            }
            BattleFx.Impact(cage.position, Vector3.up, Mine(), 1.2f);
        }

        /// <summary>Where the heart of the kingdom stands: the Crystal Manor.</summary>
        public static Vector3 Heart() { return MissionManager.SitePos("CrystalManor", new Vector3(470f, 0f, 1470f)) + Vector3.up * 30f; }

        /// <summary>The family of the style he wears, for bursts in his colour.</summary>
        public static WarFamily Mine() { return GauntletRules.Family(Gauntlets.Main); }

        /// <summary>What a hand mission pays instead of coin: shard chunks, mastery for the style he wears, a forged pair.</summary>
        public static void Pay(string id, int seed)
        {
            int chunks = StoryHandRules.Chunks(id), mastery = StoryHandRules.Mastery(id), rarity = StoryHandRules.PairRarity(id);
            if (chunks > 0 && Game.Materials != null) Game.Materials.Add("shard_chunk", chunks, true);
            if (mastery > 0) Gauntlets.Practise(Gauntlets.Main, mastery);
            string pair = "";
            if (rarity >= 0)
            {
                LootGauntletSave got = LootGauntlets.Give(seed, 2, (Rarity)rarity);
                if (got != null) pair = " A forged pair of gauntlets is in your bag.";
            }
            if (Game.Hud != null) Game.Hud.Notify("Earned: " + chunks + " shard chunks, mastery for your hands." + pair, 6f);
        }

        /// <summary>How a hand move is done on what he holds now: the keyboard words or the controller words.</summary>
        public static string How(HandMove m)
        {
            return HandMoveWords.Names[(int)m] + " (" + (PadWords.Active ? MoveBook.PadNames(HandMoveWords.Pads[(int)m]) : HandMoveWords.Keys[(int)m]) + ")";
        }
    }

    /// <summary>
    /// A lock plate on the Warden's tribute wagon. Only one hand move rips it off, and it wears the shape of that hand.
    /// Bullets and blasts do nothing to it. It has no collider: the mission script asks it every frame.
    /// </summary>
    public sealed class LockPlate : MonoBehaviour, IDamageable, IStoryWalkThing
    {
        /// <summary>The hand move that rips it off.</summary>
        public HandMove Needs;
        /// <summary>The shards behind it.</summary>
        public readonly List<GameObject> Shards = new List<GameObject>();

        private bool _gone;

        public bool IsAlive { get { return !_gone; } }

        /// <summary>Builds a plate on a parent: a dark slab that looks along outward, with the hand sign on it.</summary>
        public static LockPlate Create(Transform parent, Vector3 localPos, Vector3 outward, HandMove needs)
        {
            GameObject go = new GameObject("Lock plate " + needs);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.LookRotation(outward, Vector3.up);
            Shapes.Box("Slab", go.transform, Vector3.zero, new Vector3(1.25f, 1.25f, 0.12f), StoryHands.Iron(), false);
            Color c = StoryHandRules.Tint(needs);
            Material rim = StoryHands.Glow(c, 1.2f);
            Shapes.Box("Rim top", go.transform, new Vector3(0f, 0.66f, 0f), new Vector3(1.37f, 0.07f, 0.16f), rim, false);
            Shapes.Box("Rim bottom", go.transform, new Vector3(0f, -0.66f, 0f), new Vector3(1.37f, 0.07f, 0.16f), rim, false);
            HandShape shape = StoryHandRules.Shape(needs);
            if (needs == HandMove.Pound)
            {
                // Two fists coming down.
                StoryHands.Sign(go.transform, shape, new Vector3(-0.27f, 0f, 0.12f), Vector3.down, Vector3.forward, 0.62f, c);
                StoryHands.Sign(go.transform, shape, new Vector3(0.27f, 0f, 0.12f), Vector3.down, Vector3.forward, 0.62f, c);
            }
            else StoryHands.Sign(go.transform, shape, new Vector3(0f, 0f, 0.12f), Vector3.up, Vector3.forward, needs == HandMove.GiantHand ? 1.05f : 0.8f, c);
            LockPlate p = go.AddComponent<LockPlate>();
            p.Needs = needs;
            return p;
        }

        /// <summary>Nothing but the right hand move opens it.</summary>
        public void TakeDamage(DamageInfo info)
        {
            if (_gone || Game.Fx == null) return;
            Game.Fx.Sparks(transform.position, transform.forward * 3f, 4);
        }

        public void WalkBreak() { Rip(transform.forward); }

        /// <summary>The hand has it: it tears off and flies along way.</summary>
        public void Rip(Vector3 way)
        {
            if (_gone) return;
            _gone = true;
            Vector3 at = transform.position;
            Vector3 side = way.sqrMagnitude > 0.01f ? way.normalized : transform.forward;
            transform.SetParent(transform.parent != null ? transform.parent.parent : null, true);
            TornPiece.Throw(gameObject, side + transform.right * 0.6f, 6f, 90f, (int)Needs);
            // The burst of light at the plate: his colour, then the violet of the hearts behind it.
            BattleFx.Impact(at, transform.forward, StoryHands.Mine(), 1.3f);
            BattleFx.Impact(at - transform.forward * 0.2f, Vector3.up, WarFamily.Void, 0.8f);
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            CombatDirector.HitStop(calm ? 0.03f : 0.08f);
            if (Game.Cam != null) Game.Cam.Shake(calm ? 0.15f : 0.4f);
            Pad.Rumble(0.9f, 0.7f, 0.22f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.Notify, 0.6f, 0.7f);
        }

    }
}
