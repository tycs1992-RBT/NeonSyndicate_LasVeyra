using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    // Which land wants what. A land is one digit here: 0 Redspire, 1 Dune Sea, 2 Glasslight, 3 Steppe, 4 Rimewood, 5 the canal,
    // 6 the city. The place of a digit in a row is the number of the thing, so its id is the same in every game. A row may grow
    // at its end, never in the middle.
    public static partial class WorldObjectPlanner
    {
        /// <summary>The seven parts of the map a thing can stand in.</summary>
        public static readonly string[] Lands = { "Redspire", "Dune Sea", "Glasslight", "Steppe", "Rimewood", "Canal", "City" };
        public const int Canal = 5, City = 6;

        /// <summary>How many of each kind the world wants (in the order of the kinds).</summary>
        public static readonly int[] Wants = { 22, 30, 18, 16, 14, 16, 14, 12, 12, 0, 27, 12, 12, 24, 20, 18, 12, 12, 14, 14, 16, 84, 14, 60, 95 };

        private const string CrackedLands = "00000111112222333444666666", KeystoneLands = "000011133322", BeamLands = "001122334466", PostLands = "222226666601";
        private const string BoulderLands = "000000111112222233333444", BeaconLands = "012345666666", NodeLands = "0000000111111113333334422666", UrnLands = "001122334466";
        /// <summary>The land of each stele, in the order of the texts (SteleText).</summary>
        private const string SteleLands = "10214326036664";

        /// <summary>Echo chests by what holds them: the first number of each group. The last id is the one over the Underheart.</summary>
        private const int IceChests = 0, CageChests = 18, PostChests = 32, BeamChests = 44, WheelChests = 56, DoorChests = 72;
        /// <summary>Crystal nodes by where they stand, urns the same way.</summary>
        private const int RoomNodes = 0, TopNodes = 8, ArchNodes = 20, FreeNodes = 32, BoulderNodes = 60, RoomUrns = 0, FerryUrns = 48;

        /// <summary>The land of a point: the five wild lands, the canal with its quays, the city.</summary>
        public static int LandOf(Vector3 p)
        {
            if (WildsLayout.InWilds(p.x, p.z)) return (int)WildsLayout.BiomeAt(p.x, p.z);
            return Mathf.Abs(p.z - CityLayout.CanalZ) < CityLayout.CanalBandHalf + 6f && Mathf.Abs(p.x) < CityLayout.CoreHalf ? Canal : City;
        }

        private static int Digit(string row, int n) { return row[n] - '0'; }

        // ------------------------------------------------------------------ looking for ground

        /// <summary>Where a slot looks: anywhere in its land, round a named wild place, round a keep, at a street of the city, on the bed of the canal, round a point.</summary>
        private enum By { Land, Site, Keep, Street, Bed, Point }

        private const int Tries = 700;

        /// <summary>
        /// One slot: tries seeded points until what it builds there fits. The seed is the id of the slot, so no other slot moves
        /// it (only the ground another one took first).
        /// </summary>
        private static bool Seek(Work w, ObjKind k, int n, int land, By by, float room, Action<Draft, GRand, Vector3, float> build, int which = 0, Vector3 round = default(Vector3), float far = 0f)
        {
            GRand r = new GRand(w.Ask.City.Seed * 131 + FirstOf(k) + n);
            bool bed = by == By.Bed;
            for (int i = 0; i < Tries; i++)
            {
                Vector3 p, front;
                switch (by)
                {
                    case By.Site: if (!ByPlace(r, w.Ask.Wilds != null && w.Ask.Wilds.Sites.Count > 0 ? w.Ask.Wilds.Sites[r.Range(0, w.Ask.Wilds.Sites.Count)].Center : Vector3.zero, 86f, 150f, out p, out front)) continue; break;
                    case By.Keep: if (!ByPlace(r, PlacePlanner.Keeps[which % PlacePlanner.Keeps.Length], 92f, 175f, out p, out front)) continue; break;
                    case By.Point: if (!ByPlace(r, round, 3f, far * (0.35f + 0.65f * i / Tries), out p, out front)) continue; break;
                    case By.Bed:
                        float side = r.Chance(0.5f) ? 1f : -1f;
                        // Along the walls: cars drive through the middle.
                        p = new Vector3(r.Range(-780f, 780f), 0f, CityLayout.CanalZ + side * (room >= 3f ? r.Range(5f, 6.8f) : r.Range(8f, 13f)));
                        front = new Vector3(0f, 0f, -side);
                        break;
                    default:
                        float half = land < Canal ? WildsLayout.Outer - 12f : 826f;
                        p = new Vector3(r.Range(-half, half), 0f, r.Range(-half, half));
                        front = MathUtil.DirFromYaw(r.Range(0f, 360f));
                        break;
                }
                if (by != By.Site && by != By.Keep && by != By.Point && !bed && LandOf(p) != land) continue;
                if (land < Canal && by != By.Point && !WildsLayout.InWilds(p.x, p.z)) continue;
                if (!Apart(w, k, p) || !w.Ground.Free(p, room, bed)) continue;
                if (by == By.Street || land >= Canal && !bed)
                {
                    // It looks at the street, and he can see it from there.
                    Vector3 at;
                    if (AvenueRules.ToStreet(w.Streets, p, false, out at) > StreetNear) continue;
                    if (MathUtil.FlatSqrDistance(at, p) > 1f) front = MathUtil.Flat(at - p).normalized;
                }
                p.y = w.Ground.High(p, bed);
                Draft d = w.Draft;
                d.Clear();
                d.Bed = bed;
                build(d, r, p, MathUtil.YawOf(front));
                if (d.Bad || !Fits(w, d)) continue;
                Take(w, d);
                return true;
            }
            return false;
        }

        private const float StreetNear = 55f;

        /// <summary>A point round a named place that looks away from it, at him who comes there.</summary>
        private static bool ByPlace(GRand r, Vector3 c, float near, float far, out Vector3 p, out Vector3 front)
        {
            float a = r.Range(0f, 360f);
            front = MathUtil.DirFromYaw(a);
            p = MathUtil.Flat(c) + front * r.Range(near, far);
            front = MathUtil.DirFromYaw(a + r.Range(-40f, 40f));
            return Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) < WildsLayout.Outer - 12f;
        }

        // ------------------------------------------------------------------ quest points

        /// <summary>Every fixed point a quest, its giver or a fight sends him to, with the room it wants.</summary>
        public static void QuestPoints(CityLayout city, IList<QuestFile> files, List<WildsLayout.Reserved> into)
        {
            if (city == null || files == null) return;
            foreach (QuestFile f in files)
            {
                if (f == null) continue;
                Vector3 p;
                foreach (GiverDef g in f.Givers) if (QuestPlaces.GiverPosition(city, g.At, g.OffsetX, g.OffsetZ, out p)) into.Add(new WildsLayout.Reserved(p, NamedGap));
                foreach (QuestDef q in f.Quests)
                {
                    GiverDef by = null;
                    foreach (GiverDef g in f.Givers) if (g.Guild == q.Arc) by = g;
                    Vector3 giver = Vector3.zero, before = Vector3.zero;
                    bool known = by != null && QuestPlaces.GiverPosition(city, by.At, by.OffsetX, by.OffsetZ, out giver), has = known;
                    before = giver;
                    foreach (QuestPhase phase in q.Phases)
                        foreach (QuestStep s in phase.Steps)
                        {
                            bool leans = string.IsNullOrEmpty(s.At) || s.At == "Previous" || s.At == "Giver" || s.At == "Player";
                            if (leans && !has) continue;
                            if (!QuestPlaces.Resolve(city, s.At, s.OffsetX, s.OffsetZ, known ? giver : before, before, has, before, 0, out p)) continue;
                            before = p;
                            has = true;
                            into.Add(new WildsLayout.Reserved(p, NamedGap));
                        }
                }
            }
        }
    }
}
