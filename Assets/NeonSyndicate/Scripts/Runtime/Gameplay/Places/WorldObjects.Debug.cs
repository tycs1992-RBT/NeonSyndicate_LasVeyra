using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    // For testing the things of the world: F2 "Places", and one line of C# each. Everything answers in words; the console lines
    // start with [PLACE].
    public sealed partial class WorldObjects
    {
        private const string NotReady = "The world objects are not running (are you in the game?).";
        /// <summary>The things of the test row. They are not saved and leave with the next row.</summary>
        private const int RowFrom = 9001;

        /// <summary>One of each kind, shut, in three rows on the ground before him: walk along and strike them.</summary>
        public static string DebugRow()
        {
            WorldObjects me = Instance;
            PlayerController p = Game.Player;
            if (me == null || p == null) return NotReady;
            for (int i = me._all.Count - 1; i >= 0; i--) if (me._all[i].Spot.Id >= RowFrom) me.Drop(me._all[i]);
            Vector3 ahead = MathUtil.Flat(p.transform.forward).normalized, side = new Vector3(ahead.z, 0f, -ahead.x), from = p.transform.position + ahead * 9f;
            float yaw = MathUtil.YawOf(-ahead);
            int lockId = RowFrom + (int)ObjKind.BeamLock, chest = RowFrom + 40;
            for (int i = 0; i < WorldObjectTable.Kinds; i++)
            {
                ObjKind k = (ObjKind)i;
                Vector3 at = from + side * ((i % 9 - 4) * 11f) + ahead * (i / 9 * 26f);
                float y;
                at.y = CreatureDirector.GroundAt(at, 25f, out y) ? y : p.transform.position.y;
                WarFamily f;
                if (!WorldObjectTable.FamilyOf(k, out f)) f = (WarFamily)(i & 3);
                me.Put(new ObjSpot { Kind = k, Family = f, At = at, Yaw = yaw, Id = RowFrom + i, Link = k == ObjKind.Prism ? lockId : k == ObjKind.IcePlug || k == ObjKind.LightCage ? chest + i : -1 }, -1);
                if (k == ObjKind.IcePlug || k == ObjKind.LightCage) me.Put(new ObjSpot { Kind = ObjKind.EchoChest, Family = f, At = at, Yaw = yaw, Id = chest + i, Link = -1 }, -1);
            }
            for (int i = 0; i < me._all.Count; i++) if (me._all[i].Spot.Id >= RowFrom) me.Tie(me._all[i]);
            me._poll = 0f;
            return Say("One of each of the " + WorldObjectTable.Kinds + " kinds stands before him.");
        }

        /// <summary>Opens every shut thing this near to him, as if the right crystal had struck it.</summary>
        public static string DebugOpenNear(float radius)
        {
            WorldObjects me = Instance;
            PlayerController p = Game.Player;
            if (me == null || p == null) return NotReady;
            int n = 0;
            for (int i = 0; i < me._all.Count; i++)
            {
                WorldThing t = me._all[i];
                if (t.Open || t.Hidden || Vector3.Distance(t.Spot.At, p.transform.position) > radius) continue;
                if (t.Kind == ObjKind.BridgeSeed) t.Step = WorldObjectTable.BridgeForGood;
                WarFamily needs;
                me.Open(t, WorldObjectTable.Needs(t.Spot, out needs) ? needs : t.Spot.Family);
                if (t.Kind == ObjKind.Prism && t.Body != null) me.Dress(t.Body, t);
                n++;
            }
            return Say(n + " things opened within " + radius.ToString("0") + " m.");
        }

        /// <summary>Stands him before the n-th thing of a kind in the open world (0 the first), at its foot or, for what stands on a tower, beside it.</summary>
        public static string DebugGo(ObjKind kind, int n)
        {
            WorldObjects me = Instance;
            PlayerController p = Game.Player;
            if (me == null || p == null) return NotReady;
            for (int i = 0; i < me._all.Count; i++)
            {
                WorldThing t = me._all[i];
                if (t.Kind != kind || t.Place >= 0 || t.Spot.Id >= RowFrom || n-- > 0) continue;
                Vector3 front = MathUtil.DirFromYaw(t.Spot.Yaw), at = t.Spot.At + front * (Mathf.Max(3f, WorldObjectLook.Size(kind).z * 0.5f + 3f));
                float y;
                bool high = !t.Wild && t.Spot.At.y > 5f && kind != ObjKind.AnchorRing && kind != ObjKind.PullSlab;
                if (kind == ObjKind.BridgeSeed) at = t.Spot.At - front * 1.6f;
                else if (high) at = t.Spot.At + front * 1.9f;
                float yaw = kind == ObjKind.BridgeSeed ? t.Spot.Yaw : t.Spot.Yaw + 180f;
                // A slab is called from the tower on the other side of its gap.
                if (kind == ObjKind.PullSlab && t.To != null) at = t.To.Spot.At - front * 1.4f;
                at.y = CreatureDirector.GroundAt(at, 25f, out y) ? y : t.Spot.At.y;
                p.Teleport(at + Vector3.up * 0.1f, yaw);
                return Say(WorldObjectTable.Name(kind) + " " + t.Spot.Id + " at " + t.Spot.At.ToString("0.0") + " in " + WorldObjectPlanner.Lands[WorldObjectPlanner.LandOf(t.Spot.At)] + (t.Open ? ", open." : ", shut."));
            }
            return Say("There is no such " + WorldObjectTable.Name(kind) + ".");
        }

        /// <summary>Every thing of the open world and of the places that stand is shut again, for playing it once more.</summary>
        public static string DebugShutAll()
        {
            WorldObjects me = Instance;
            if (me == null) return NotReady;
            BattleSave book = PlaceSystem.Book;
            System.Array.Clear(book.ObjOpen, 0, book.ObjOpen.Length);
            book.PlaceTaught = 0;
            me.Again();
            return Say("All " + me._all.Count + " things are shut again.");
        }

        /// <summary>How many of each kind stand in each land, how many of them are open, and what wears a body now.</summary>
        public static string DebugCount()
        {
            WorldObjects me = Instance;
            if (me == null) return NotReady;
            int lands = WorldObjectPlanner.Lands.Length;
            int[] n = new int[WorldObjectTable.Kinds * (lands + 2)];
            int world = 0, places = 0;
            for (int i = 0; i < me._all.Count; i++)
            {
                WorldThing t = me._all[i];
                if (t.Spot.Id >= RowFrom) continue;
                int row = (int)t.Kind * (lands + 2);
                if (t.Place >= 0) { n[row + lands]++; places++; }
                else { n[row + WorldObjectPlanner.LandOf(t.Spot.At)]++; world++; }
                if (t.Open) n[row + lands + 1]++;
            }
            StringBuilder o = new StringBuilder();
            o.Append(world).Append(" things in the open world, ").Append(places).Append(" in places that stand. Kind:");
            for (int l = 0; l < lands; l++) o.Append(' ').Append(WorldObjectPlanner.Lands[l]).Append(',');
            o.AppendLine(" places, open");
            for (int k = 0; k < WorldObjectTable.Kinds; k++)
            {
                o.Append(WorldObjectTable.Name((ObjKind)k)).Append(':');
                for (int l = 0; l < lands + 2; l++) o.Append(' ').Append(n[k * (lands + 2) + l]);
                o.AppendLine();
            }
            return Say(o.ToString());
        }

        /// <summary>What the system costs a frame, how many bodies and draw calls it uses.</summary>
        public static string DebugCost() { return Say(CostLine()); }

        internal static string CostLine()
        {
            WorldObjects me = Instance;
            if (me == null) return NotReady;
            int worn = 0, far = 0;
            for (int i = 0; i < me._bodies.Count; i++) if (me._bodies[i].Of != null) worn++;
            for (int i = 0; i < me._batches; i++) far += me._batch[i].Count;
            return "Objects " + me._cost.ToString("0.000") + " ms a frame, " + worn + " of " + me._bodies.Count + " bodies worn, " + far + " far shapes in " + me._batches + " draws, " + me._all.Count + " things in all.";
        }

        private static string Say(string what)
        {
            Log.Info(LogPrefix + what);
            return what;
        }
    }
}
