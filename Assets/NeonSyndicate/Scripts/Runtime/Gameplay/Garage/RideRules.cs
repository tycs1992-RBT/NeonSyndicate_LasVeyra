using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One car or bike the player keeps: what it is, its colour, its tuning and how damaged it is.</summary>
    [Serializable]
    public sealed class RideRecord
    {
        /// <summary>The number of this ride in the save (never used twice).</summary>
        public int Uid;
        /// <summary>The model's name in VehicleDb.</summary>
        public string Model = "";
        /// <summary>The body colour.</summary>
        public float PaintR = 0.5f, PaintG = 0.5f, PaintB = 0.5f;
        /// <summary>How whole the ride is, 0 (a wreck) to 1.</summary>
        public float Health01 = 1f;
        /// <summary>The tuning bought for this ride.</summary>
        public int EngineUpgrade, ArmorUpgrade, Nitro;
        /// <summary>Bulletproof tires (or pads).</summary>
        public bool HardTires;
        /// <summary>Which tires are flat, one bit for each (1, 2, 4, 8).</summary>
        public int Flat;
        /// <summary>Burnt out: it has to be repaired before anybody can bring it.</summary>
        public bool Wrecked;

        /// <summary>The body colour as one value.</summary>
        public Color Paint { get { return new Color(PaintR, PaintG, PaintB); } }
    }

    /// <summary>
    /// Pure rules of the garage list: which vehicles can be kept, what a repair costs, what the buyers pay, and the repair
    /// of old or broken save blocks. No engine calls.
    /// </summary>
    public static class RideRules
    {
        /// <summary>How many rides fit in the garage (the bike chassis from Jax has its own place besides these).</summary>
        public const int Places = 8;
        /// <summary>Seconds between two deliveries.</summary>
        public const float BringWait = 15f;
        /// <summary>How near to a garage door (metres, flat) a ride must stand to be put away.</summary>
        public const float DoorReach = 5.5f;
        /// <summary>The most a buyer pays. It is less than one car from Jax costs, so nobody gets rich by buying and selling.</summary>
        public const int MaxSale = 900;
        /// <summary>The most nitro charges a saved ride may hold.</summary>
        public const int MaxNitro = 9;

        /// <summary>The next free number (a number is never used twice).</summary>
        public static int NextUid(GarageSave s)
        {
            int max = 0;
            foreach (RideRecord r in s.Rides) if (r != null && r.Uid > max) max = r.Uid;
            int uid = Mathf.Max(s.NextRide, max + 1);
            s.NextRide = uid + 1;
            return uid;
        }

        /// <summary>Why a vehicle cannot be put into the garage right now ("" when it can).</summary>
        public static string WhyNotKeep(bool police, bool forJob, bool wrecked, bool othersInside, float speed, bool onJob, int stars,
            bool alreadyKept, int kept, int price)
        {
            if (onJob) return "Not during a job. Come back when it is done.";
            if (wrecked) return "This one is burnt out.";
            if (police) return "No garage hides a warden's vehicle.";
            if (forJob) return "This one belongs to a job.";
            if (price <= 0) return "Nobody wants to hide this one.";
            if (stars > 0) return "Lose the wardens first. They would follow you in.";
            if (othersInside) return "Somebody is still sitting in it.";
            if (speed > 2.5f) return "Stop first.";
            if (!alreadyKept && kept >= Places) return "Your ride hall is full (" + Places + " rides). Sell one on the slate: My rides.";
            return "";
        }

        /// <summary>How many tires are flat.</summary>
        public static int FlatCount(int flat)
        {
            int n = 0;
            for (int i = 0; i < 4; i++) if ((flat & (1 << i)) != 0) n++;
            return n;
        }

        /// <summary>True when there is something to repair.</summary>
        public static bool NeedsRepair(RideRecord r)
        {
            return r != null && (r.Wrecked || r.Health01 < 0.995f || r.Flat != 0);
        }

        /// <summary>What a full repair costs: more for missing health, for flat tires, for dear models and for a wreck.</summary>
        public static int RepairPrice(RideRecord r, int price)
        {
            if (!NeedsRepair(r)) return 0;
            float body = Mathf.Clamp(price * 0.02f, 200f, 1600f);
            float cost = body * (1f - Mathf.Clamp01(r.Wrecked ? 0f : r.Health01)) + 60f * FlatCount(r.Flat) + (r.Wrecked ? 400f : 0f);
            return Mathf.Max(50, Mathf.RoundToInt(cost / 10f) * 10);
        }

        /// <summary>What a buyer pays for a ride as it stands.</summary>
        public static int SalePrice(RideRecord r, int price)
        {
            if (r == null) return 0;
            float worth = price * 0.02f + 60f * r.EngineUpgrade + 60f * r.ArmorUpgrade;
            float sale = Mathf.Min(MaxSale, 100f + worth) * (r.Wrecked ? 0.15f : Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(r.Health01)));
            return Mathf.Max(40, Mathf.RoundToInt(sale / 10f) * 10);
        }

        /// <summary>One short word for how a ride looks: "like new", "dented", "badly damaged" or "burnt out".</summary>
        public static string StateWord(RideRecord r)
        {
            if (r == null) return "";
            if (r.Wrecked) return "burnt out";
            string s = r.Health01 >= 0.9f ? "like new" : (r.Health01 >= 0.55f ? "dented" : "badly damaged");
            int flat = FlatCount(r.Flat);
            return flat == 0 ? s : s + ", " + flat + (flat == 1 ? " flat tire" : " flat tires");
        }

        /// <summary>
        /// Repairs the garage list of a loaded block in place: missing lists become empty, records without a known model go
        /// away, numbers stay unique and every value stays in range. known may be null (every named model is kept then).
        /// </summary>
        public static void Normalize(GarageSave s, Func<string, bool> known)
        {
            if (s.Rides == null) s.Rides = new List<RideRecord>();
            List<RideRecord> kept = new List<RideRecord>();
            HashSet<int> seen = new HashSet<int>();
            int max = 0;
            foreach (RideRecord r in s.Rides) if (r != null && r.Uid > max) max = r.Uid;
            foreach (RideRecord r in s.Rides)
            {
                if (r == null || string.IsNullOrEmpty(r.Model) || (known != null && !known(r.Model)) || kept.Count >= Places) continue;
                if (r.Uid <= 0 || seen.Contains(r.Uid)) r.Uid = ++max;
                seen.Add(r.Uid);
                r.PaintR = Share(r.PaintR, 0.5f);
                r.PaintG = Share(r.PaintG, 0.5f);
                r.PaintB = Share(r.PaintB, 0.5f);
                r.Health01 = Share(r.Health01, 1f);
                r.EngineUpgrade = Mathf.Clamp(r.EngineUpgrade, 0, (int)GarageRules.EngineUpgradeMax);
                r.ArmorUpgrade = Mathf.Clamp(r.ArmorUpgrade, 0, 3);
                r.Nitro = Mathf.Clamp(r.Nitro, 0, MaxNitro);
                r.Flat &= 15;
                if (r.Wrecked) r.Health01 = 0f;
                kept.Add(r);
            }
            s.Rides = kept;
            s.NextRide = Mathf.Max(s.NextRide, max + 1);
            s.Notes = PhoneRules.Clean(s.Notes);
            s.BestTrick = Mathf.Max(0, s.BestTrick);
            if (s.BestTrickName == null) s.BestTrickName = "";
            if (s.Tricks == null) s.Tricks = new List<string>();
            s.Tricks.RemoveAll(t => string.IsNullOrEmpty(t));
        }

        /// <summary>Copies the rides, the phone messages and the trick scores of a save block into another one.</summary>
        public static void CopyAdded(GarageSave from, GarageSave to)
        {
            to.NextRide = from.NextRide;
            if (from.Rides != null) foreach (RideRecord r in from.Rides) if (r != null) to.Rides.Add(Copy(r));
            if (from.Notes != null) foreach (PhoneNote n in from.Notes) if (n != null) to.Notes.Add(PhoneRules.Copy(n));
            to.BestTrick = from.BestTrick;
            to.BestTrickName = from.BestTrickName;
            if (from.Tricks != null) to.Tricks.AddRange(from.Tricks);
        }

        /// <summary>A copy that shares nothing with the original.</summary>
        public static RideRecord Copy(RideRecord r)
        {
            return new RideRecord
            {
                Uid = r.Uid, Model = r.Model, PaintR = r.PaintR, PaintG = r.PaintG, PaintB = r.PaintB, Health01 = r.Health01,
                EngineUpgrade = r.EngineUpgrade, ArmorUpgrade = r.ArmorUpgrade, Nitro = r.Nitro, HardTires = r.HardTires, Flat = r.Flat, Wrecked = r.Wrecked
            };
        }

        private static float Share(float v, float fallback)
        {
            return float.IsNaN(v) || float.IsInfinity(v) ? fallback : Mathf.Clamp01(v);
        }
    }
}
