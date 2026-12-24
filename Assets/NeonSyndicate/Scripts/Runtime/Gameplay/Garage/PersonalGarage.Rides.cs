using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The rides the player keeps, besides the bike chassis: a list in the save, and for each one at most one body in the
    /// world. A body that traffic cleans up, or that a load removes, simply stands in the garage again; one that burns out is
    /// kept as a wreck that costs money to repair. Bring, send back, repair and sell are used by the phone (My rides).
    /// </summary>
    public sealed partial class PersonalGarage
    {
        private readonly Dictionary<int, Vehicle> _rideBodies = new Dictionary<int, Vehicle>();
        private readonly List<int> _rideGone = new List<int>();
        private float _rideReadyAt = -999f;

        /// <summary>The kept rides, in the order they came in.</summary>
        public IList<RideRecord> Rides { get { return _save.Rides; } }

        /// <summary>The record with this number, or null.</summary>
        public RideRecord FindRide(int uid)
        {
            for (int i = 0; i < _save.Rides.Count; i++) if (_save.Rides[i] != null && _save.Rides[i].Uid == uid) return _save.Rides[i];
            return null;
        }

        /// <summary>The ride's body in the world, or null when it stands in the garage.</summary>
        public Vehicle RideBody(int uid)
        {
            Vehicle v;
            return _rideBodies.TryGetValue(uid, out v) && v != null && !v.IsDestroyed ? v : null;
        }

        /// <summary>The record a vehicle belongs to, or null when it is not a kept ride.</summary>
        public RideRecord RideOf(Vehicle v)
        {
            if (v == null) return null;
            foreach (KeyValuePair<int, Vehicle> kv in _rideBodies) if (kv.Value == v) return FindRide(kv.Key);
            return null;
        }

        /// <summary>True for the live body of a kept ride (traffic never clears those away near the player).</summary>
        public bool IsKept(Vehicle v) { return RideOf(v) != null; }

        /// <summary>The model of a record, or null.</summary>
        public static VehicleDef ModelOf(RideRecord r)
        {
            return r == null ? null : VehicleDb.Find(r.Model);
        }

        /// <summary>Why this vehicle cannot be put away now ("" when it can). The player in the driver's seat does not count as a passenger.</summary>
        public string WhyNotKeep(Vehicle v)
        {
            if (v == null || v.Def == null) return "There is no ride here.";
            int riders = v.OccupantCount() - (v.HasPlayer ? 1 : 0);
            if (Game.Fusion != null && FusionRules.Engaged(Game.Fusion.State) && Game.Fusion.Owns(v)) return "Separate from your companion first.";
            bool job = v.MissionCritical || (Game.Missions != null && Game.Missions.ProtectsVehicle(v));
            return RideRules.WhyNotKeep(v.IsPolice, job, v.IsDestroyed, riders > 0, v.Speed, Game.Missions != null && Game.Missions.Active != null,
                Game.Wanted != null ? Game.Wanted.Stars : 0, IsKept(v) || IsPersonal(v), _save.Rides.Count, v.Def.Price);
        }

        /// <summary>
        /// Puts a vehicle into the garage: the player gets out first, its state is written down and the body goes away. A
        /// vehicle that was not kept before gets a new place. The chassis from Jax keeps its own record.
        /// </summary>
        public bool PutAway(Vehicle v, out string line)
        {
            line = WhyNotKeep(v);
            if (line.Length > 0) return false;
            PlayerController p = Game.Player;
            if (v.HasPlayer && p != null) p.ExitVehicleImmediate(false);
            if (v.HasPlayer || v.OccupantCount() > 0)
            {
                line = "Somebody is still sitting in it.";
                return false;
            }
            string name = v.Def.Name;
            if (IsPersonal(v))
            {
                SyncFromBodies();
                line = "Your " + name + "is in the ride hall. Slate, Bring my bike.";
            }
            else
            {
                RideRecord r = RideOf(v);
                if (r == null)
                {
                    r = new RideRecord { Uid = RideRules.NextUid(_save), Model = name };
                    _save.Rides.Add(r);
                }
                WriteDown(r, v);
                _rideBodies.Remove(r.Uid);
                line = "Your " + name + "is in the ride hall: " + _save.Rides.Count + " of " + RideRules.Places + " places. Slate, My rides brings it to you.";
            }
            Vector3 at = v.transform.position;
            if (Game.Traffic != null) Game.Traffic.TakeAway(v);
            else Destroy(v.gameObject);
            Puff(at);
            return true;
        }

        /// <summary>The courier brings a kept ride to a free place near the player. Returns true when it stands there; line says what happened.</summary>
        public bool BringRide(int uid, out string line)
        {
            RideRecord r = FindRide(uid);
            VehicleDef def = ModelOf(r);
            PlayerController p = Game.Player;
            line = "Can't reach you right now.";
            if (r == null || def == null || p == null || p.IsDead || Game.Traffic == null || Game.Layout == null) return false;
            MissionContext m = Game.Missions != null ? Game.Missions.Active : null;
            if (m != null && m.ForbidVehicles) { line = "Not during this job. Call me when it's done."; return false; }
            if (p.InVehicle) { line = "You are already sitting in something."; return false; }
            Vehicle v = RideBody(uid);
            if (v != null && v.OccupantCount() > 0) { line = "Somebody is driving your " + def.Name + " right now."; return false; }
            Vector3 here = p.transform.position;
            if (v != null && (v.transform.position - here).sqrMagnitude < 40f * 40f)
            {
                Game.Traffic.MarkRide(v);
                line = "Your " + def.Name + " is right there. Blue marker.";
                return false;
            }
            if (r.Wrecked) { line = "Your " + def.Name + " is burnt out. Have it repaired first."; return false; }
            float wait = _rideReadyAt - Time.unscaledTime;
            if (wait > 0f) { line = "Still on my way back. Try again in " + Mathf.CeilToInt(wait) + " seconds."; return false; }
            Vector3 spot;
            float yaw;
            if (!Game.Traffic.FindRidePlace(here, def, out spot, out yaw)) { line = "I can't get it to you here. Try somewhere more open."; return false; }
            if (v != null) Game.Traffic.MoveRide(v, spot, yaw);
            else
            {
                v = Game.Traffic.SpawnParkedAt(def, spot, yaw, r.Paint);
                SetUp(r, v);
                _rideBodies[r.Uid] = v;
            }
            v.Parked = false;
            v.Locked = false;
            v.StolenByPlayer = true;
            _rideReadyAt = Time.unscaledTime + RideRules.BringWait;
            Puff(spot);
            Game.Traffic.MarkRide(v);
            line = "Your " + def.Name + " is parked " + Mathf.RoundToInt(MathUtil.FlatDistance(spot, here)) + " m away. Follow the blue marker.";
            return true;
        }

        /// <summary>Sends a ride that stands somewhere in the city back into the garage.</summary>
        public bool SendRideBack(int uid, out string line)
        {
            RideRecord r = FindRide(uid);
            Vehicle v = RideBody(uid);
            line = "It is in the ride hall already.";
            if (r == null || v == null) return false;
            if (v.OccupantCount() > 0) { line = "Somebody is sitting in it."; return false; }
            WriteDown(r, v);
            _rideBodies.Remove(uid);
            Puff(v.transform.position);
            if (Game.Traffic != null) Game.Traffic.TakeAway(v);
            else Destroy(v.gameObject);
            line = "Your " + r.Model + " is back in the ride hall.";
            return true;
        }

        /// <summary>What a repair of any vehicle costs as it stands there now (0 when nothing is wrong).</summary>
        public static int RepairPriceOf(Vehicle v)
        {
            if (v == null || v.Def == null || v.IsDestroyed) return 0;
            RideRecord r = new RideRecord { Model = v.Def.Name };
            WriteDown(r, v);
            return RideRules.RepairPrice(r, v.Def.Price);
        }

        /// <summary>Repairs a kept ride for money, in the garage or where it stands.</summary>
        public bool RepairRide(int uid, out string line)
        {
            RideRecord r = FindRide(uid);
            VehicleDef def = ModelOf(r);
            line = "Nothing to repair.";
            if (def == null) return false;
            SyncRides();
            int price = RideRules.RepairPrice(r, def.Price);
            if (price <= 0) return false;
            line = "Not enough money. The repair costs " + MathUtil.Money(price) + ".";
            if (Game.Economy == null || !Game.Economy.Spend(price, "Repair")) return false;
            r.Health01 = 1f;
            r.Flat = 0;
            r.Wrecked = false;
            Vehicle v = RideBody(uid);
            if (v != null) v.Repair();
            line = "Your " + def.Name + " is like new.";
            return true;
        }

        /// <summary>Sells a kept ride. Never the one the player sits in.</summary>
        public bool SellRide(int uid, out string line)
        {
            RideRecord r = FindRide(uid);
            VehicleDef def = ModelOf(r);
            line = "It is gone already.";
            if (def == null) return false;
            Vehicle v = RideBody(uid);
            if (v != null && v.OccupantCount() > 0) { line = "Somebody is sitting in it."; return false; }
            SyncRides();
            int sale = RideRules.SalePrice(r, def.Price);
            _save.Rides.Remove(r);
            _rideBodies.Remove(uid);
            if (v != null)
            {
                Puff(v.transform.position);
                if (Game.Traffic != null) Game.Traffic.TakeAway(v);
                else Destroy(v.gameObject);
            }
            if (Game.Economy != null) Game.Economy.Earn(sale, "Ride sold");
            line = "Sold: " + def.Name + " for " + MathUtil.Money(sale) + ".";
            return true;
        }

        /// <summary>Copies every live body into its record. Bodies that are gone stand in the garage again; burnt ones become wrecks.</summary>
        public void SyncRides()
        {
            _rideGone.Clear();
            foreach (KeyValuePair<int, Vehicle> kv in _rideBodies)
            {
                RideRecord r = FindRide(kv.Key);
                if (r == null || kv.Value == null) { _rideGone.Add(kv.Key); continue; }
                if (kv.Value.IsDestroyed)
                {
                    r.Wrecked = true;
                    r.Health01 = 0f;
                    _rideGone.Add(kv.Key);
                    if (Game.Hud != null) Game.Hud.Notify("Your " + r.Model + " burnt out. Slate, My rides: have it repaired.", 5f);
                    continue;
                }
                WriteDown(r, kv.Value);
            }
            for (int i = 0; i < _rideGone.Count; i++) _rideBodies.Remove(_rideGone[i]);
        }

        private void ForgetRideBodies()
        {
            _rideBodies.Clear();
            _rideReadyAt = -999f;
        }

        private static void WriteDown(RideRecord r, Vehicle v)
        {
            r.PaintR = Mathf.Clamp01(v.PaintColor.r);
            r.PaintG = Mathf.Clamp01(v.PaintColor.g);
            r.PaintB = Mathf.Clamp01(v.PaintColor.b);
            r.Health01 = v.Def.Health > 0f ? Mathf.Clamp01(v.Health / v.Def.Health) : 1f;
            r.EngineUpgrade = Mathf.Clamp(v.EngineUpgrade, 0, (int)GarageRules.EngineUpgradeMax);
            r.ArmorUpgrade = Mathf.Clamp(v.ArmorUpgrade, 0, 3);
            r.Nitro = Mathf.Clamp(v.NitroCharges, 0, RideRules.MaxNitro);
            r.HardTires = v.BulletproofTires;
            r.Flat = 0;
            for (int i = 0; i < 4; i++) if (v.TirePopped[i]) r.Flat |= 1 << i;
        }

        private static void SetUp(RideRecord r, Vehicle v)
        {
            v.EngineUpgrade = r.EngineUpgrade;
            v.ArmorUpgrade = r.ArmorUpgrade;
            v.NitroCharges = r.Nitro;
            v.BulletproofTires = r.HardTires;
            v.Health = v.Def.Health * Mathf.Clamp(r.Health01, 0.3f, 1f);
            for (int i = 0; i < 4; i++) v.TirePopped[i] = (r.Flat & (1 << i)) != 0;
        }

        private static void Puff(Vector3 at)
        {
            if (Game.Fx != null) Game.Fx.Flash(at + Vector3.up * 0.6f, new Color(0.3f, 0.8f, 1f), 3f, 8f, 0.4f);
            if (Game.Audio != null) Game.Audio.PlayAt(SfxId.Whoosh, at, 0.8f, 1.1f, 60f);
        }
    }
}
