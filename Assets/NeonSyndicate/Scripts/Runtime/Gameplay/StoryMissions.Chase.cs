using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The chases of the story: the van of The Long Switch, the tribute wagon of Crownless Mile, the courier of Nocturne
    /// Market, the false king's car and the ambulance clock. Every one of them ends, whatever the player does to the car.
    /// </summary>
    public static partial class StoryMissions
    {
        private static readonly Color MissionYellow = new Color(1f, 0.85f, 0.2f);
        private static readonly Color FoeRed = new Color(1f, 0.25f, 0.2f);

        // ------------------------------------------------------------------ shared

        /// <summary>One look at a chased car.</summary>
        private static ChaseSight See(Vehicle car, NpcController driver, Vector3 goal)
        {
            ChaseSight s = new ChaseSight { ToGoal = float.MaxValue };
            s.DriverDown = driver == null || driver.IsDead;
            if (car == null) { s.DriverOut = true; return s; }
            s.At = car.transform.position;
            s.Speed = car.Speed;
            s.ToGoal = MathUtil.FlatDistance(s.At, goal);
            s.DriverOut = !s.DriverDown && (!driver.InVehicle || driver.CurrentVehicle != car);
            s.PlayerInside = Game.Player != null && Game.Player.InVehicle && Game.Player.CurrentVehicle == car;
            s.Flipped = car.IsUpsideDown;
            return s;
        }

        private static Vector3 Nose(Vehicle car)
        {
            Vector3 f = car != null ? MathUtil.Flat(car.transform.forward) : Vector3.forward;
            return f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
        }

        /// <summary>Open ground beside a car that stopped somewhere on the way (side in meters, negative is left).</summary>
        private static Vector3 Beside(MissionContext c, Vehicle car, Vector3 otherwise, float side)
        {
            if (car == null) return otherwise;
            Vector3 at = car.transform.position;
            return OpenGround(c, at + MathUtil.RightOf(Nose(car)) * side, at);
        }

        /// <summary>Puts a car that lies on its roof back on its wheels.</summary>
        private static void PutUpright(Vehicle car)
        {
            if (car == null || car.IsDestroyed || !car.IsUpsideDown || car.Body == null) return;
            car.Body.position += Vector3.up * 1.2f;
            car.Body.rotation = Quaternion.LookRotation(Nose(car), Vector3.up);
            car.Body.linearVelocity = Vector3.zero;
            car.Body.angularVelocity = Vector3.zero;
        }

        /// <summary>The driver of a stopped car gets out and fights.</summary>
        private static void OutAndFight(NpcController who)
        {
            if (who == null || who.IsDead) return;
            if (who.InVehicle) who.ExitVehicleImmediate(false);
            who.Attack(Game.Player);
        }

        // ------------------------------------------------------------------ The Long Switch: the van

        /// <summary>The player hunts the van. It ends at the airstrip, or wherever the van stops for any other reason.</summary>
        private static IEnumerator ChaseVan(MissionContext c, Vehicle van, NpcController driver, TrafficDriver ai, ChaseWatch watch)
        {
            c.Objective("Stay close. The van will stop at the airstrip. Do not destroy it, Luma is inside!");
            c.Waits(StepKind.Chase, ai.Destination, 25f, false, van);
            float lost = 0f, t = 0f;
            while (watch.Tick(See(van, driver, ai.Destination), Time.deltaTime) == ChaseEnd.None)
            {
                float d = MathUtil.FlatDistance(Game.PlayerPosition, van.transform.position);
                t += Time.deltaTime;
                lost = d > StoryRules.LoseDistance && t > StoryRules.LoseGrace ? lost + Time.deltaTime : 0f;
                string line = StoryRules.ChaseLine("the van", d, lost);
                if (Game.Hud != null && line.Length > 0) Game.Hud.SetProgress(line, StoryRules.ChaseBar(d, lost));
                if (lost > StoryRules.LoseSeconds)
                {
                    c.M.Fail("The Shard Wolves got away with Luma. Stay within 300 meters of the van.");
                    yield break;
                }
                c.Target(van.transform.position);
                yield return null;
            }
            c.ClearTarget();
            if (watch.End != ChaseEnd.Arrived && Game.Hud != null) Game.Hud.Notify("The van has stopped here. Its crew is coming!", 5f);
        }

        // ------------------------------------------------------------------ Crownless Mile: the tribute wagon (StoryMissions.TributeWagon.cs)

        private static int TiresGone(Vehicle car)
        {
            int n = 0;
            for (int i = 0; car != null && i < car.TirePopped.Length; i++) if (car.TirePopped[i]) n++;
            return n;
        }

        // ------------------------------------------------------------------ Nocturne Market: the courier

        /// <summary>True when the courier can drive off. When his car is gone or taken he turns and fights instead.</summary>
        private static bool CourierDrivesOff(NpcController courier, Vehicle getaway)
        {
            if (courier == null || courier.IsDead) return false;
            if (getaway != null && !getaway.IsDestroyed && !getaway.HasPlayer && getaway.Driver == null) return true;
            CourierStands(courier);
            return false;
        }

        private static void CourierStands(NpcController courier)
        {
            courier.Courage = 1f;
            OutAndFight(courier);
        }

        /// <summary>
        /// Stop the courier: he runs to his car and flees, but not for ever. After about a minute (or when the car is stuck,
        /// flipped, shot up or taken) he gets out and fights. A yellow marker and the route line follow him all the time.
        /// </summary>
        private static IEnumerator StopCourier(MissionContext c, NpcController courier, Vehicle getaway)
        {
            Blip b = c.BlipOn(courier.transform, MissionYellow, "Red Moth courier", BlipKind.VehicleTarget);
            List<NpcController> one = new List<NpcController> { courier };
            ChaseWatch watch = new ChaseWatch { ArriveWithin = 0f, StillFor = 8f, WedgedFor = 20f };
            float ran = 0f, drove = 0f;
            bool stands = false, told = false;
            c.Objective("Stop the courier! Follow the yellow marker.");
            c.WaitsKill(one);
            while (courier != null && !courier.IsDead)
            {
                float d = MathUtil.FlatDistance(Game.PlayerPosition, courier.transform.position);
                c.Target(courier.transform.position);
                if (!stands && courier.InVehicle)
                {
                    drove += Time.deltaTime;
                    Vehicle car = courier.CurrentVehicle;
                    ChaseEnd end = watch.Tick(See(car, courier, Vector3.one * 99999f), Time.deltaTime);
                    if (StoryRules.CourierGivesUp(drove, TiresGone(car), car.Health / car.Def.Health, end))
                    {
                        TrafficDriver ai = car.GetComponent<TrafficDriver>();
                        if (ai != null) ai.Mode = DriveMode.Stopped;
                        if (car.Speed < 4f || end == ChaseEnd.Flipped || drove > StoryRules.CourierDrives + 6f) stands = true;
                    }
                }
                else if (!stands)
                {
                    ran += Time.deltaTime;
                    // Out of the car again after driving, or he cannot reach it.
                    stands = drove > 0f || ran > StoryRules.CourierRuns || courier.State == NpcState.Fight;
                }
                if (stands && !told)
                {
                    told = true;
                    c.Objective("The courier has stopped running. Take him down!");
                }
                if (stands && (courier.InVehicle || courier.State != NpcState.Fight)) CourierStands(courier);
                string far = StoryRules.ChaseLine("the courier", d, 0f);
                if (Game.Hud != null && far.Length > 0) Game.Hud.SetProgress(far, StoryRules.ChaseBar(d, 0f));
                yield return null;
            }
            c.RemoveBlip(b);
            c.ClearTarget();
        }

        /// <summary>Where the data drive falls: on open ground beside the courier, never inside a car or a wall.</summary>
        private static Vector3 DrivePlace(MissionContext c, NpcController courier, Vector3 market)
        {
            if (courier == null) return OpenGround(c, market, Game.PlayerPosition);
            if (courier.InVehicle) return Beside(c, courier.CurrentVehicle, market, 2.5f);
            Vector3 at = courier.IsRagdolled && courier.Ragdoll != null ? courier.Ragdoll.HipsPosition : courier.transform.position;
            return OpenGround(c, at, Game.PlayerPosition);
        }

        // ------------------------------------------------------------------ The Flooded Grid: the ambulance clock

        /// <summary>
        /// A fair clock: the real way out of the canal and to the clinic at a careful speed plus a minute, never below five
        /// minutes. It holds while the player is out of the ambulance or is pinned down by the Choir.
        /// </summary>
        private static void StartAmbulanceClock(MissionContext c, Vehicle amb, List<NpcController> foes, Vector3 site, Vector3 clinic)
        {
            float way = float.MaxValue;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 end = new Vector3(side * 900f, 0f, CityLayout.CanalZ);
                List<Vector3> road = c.L != null ? c.L.FindRoute(end, clinic) : null;
                float meters = road != null && road.Count > 1 ? StoryRules.Length(road) : MathUtil.FlatDistance(end, clinic) * 1.4f;
                way = Mathf.Min(way, StoryRules.CanalWay(site.x, end.x, meters));
            }
            c.FairTimer(StoryRules.CanalSeconds(way), "BLEEDING OUT", "The couriers didn't make it.",
                () => StoryRules.ClockHolds(c.Player != null && c.Player.InVehicle && c.Player.CurrentVehicle == amb, amb != null ? amb.Speed : 0f, MissionContext.FoeNear(foes, 45f)));
        }
    }
}
