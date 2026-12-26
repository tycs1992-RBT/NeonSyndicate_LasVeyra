using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Crownless Mile (m09): the Shard Warden's tribute wagon crosses the city with a cage of bound heart shards. Malik stops
    /// it, holds off the crew that comes for it, rips the three lock plates off with his hands (charged fist, ground pound,
    /// giant hand, in any order) and the shards rise and fly home to the heart. Sable Knox wanted them for herself.
    /// Checkpoints as before: 1 the wagon stands, 2 the wagon is open.
    /// </summary>
    public static partial class StoryMissions
    {
        private const string WagonName = "Anvil Sentinel Armored Truck";

        private static IEnumerator M09(MissionContext c)
        {
            if (c.From.Number < 1) yield return c.Talk("Sable Knox", "Every night the Warden's tribute wagon rolls the Crownless Mile. No coin in it. Heart shards, taken from people who still needed them.",
                "Sable Knox", "He drinks them, Malik. One a night. That is how a dead king keeps walking.",
                "Malik", "Then tonight he goes thirsty. What holds the cage shut?",
                "Sable Knox", "Three lock plates, each sealed by a hand. A fist, a hammer blow, and one hand bigger than any man has. Good thing you brought yours.");
            Vector3 sable = MissionManager.PoiPos("Sable Knox", new Vector3(380f, 0f, 0f));
            GangDef lotus = Gangs.Get(2);
            Vector3 fight = c.From.Number >= 2 ? c.From.At : Game.PlayerPosition;
            if (c.From.Number < 2)
            {
                WagonSpot spot = new WagonSpot();
                yield return WagonJob(c, sable, lotus, spot);
                fight = spot.At;
            }
            c.PartDone(2, Game.PlayerPosition);
            c.ReleaseStagedContact04L("Sable Knox");
            NpcController sableNpc = c.Enemy(OpenGround(c, fight + new Vector3(10f, 0f, 6f), fight), WeaponId.Fists, NamedLook(901, 4, 0, true), 260f);
            sableNpc.DisplayName = "Sable Knox";
            sableNpc.FightAs(CrewKind.Caster, WarFamily.Void, 2);
            List<NpcController> betray = Squad(c, fight, 5, 16f, new[] { WeaponId.Fists }, 100f, r => Gangs.Look(lotus, r), 95);
            for (int i = 0; i < betray.Count; i++) betray[i].FightAs((CrewKind)(i & 3), WarFamily.Void, 0);
            betray.Add(sableNpc);
            yield return c.Talk("Sable Knox", "You let them go. All of them. Do you know what the Warden pays for one heart shard?",
                "Malik", "I know what it costs the one who loses it.",
                "Sable Knox", "Then I will take yours to him instead, bearer. It is worth the whole wagon.");
            yield return c.KillAll(betray, "Sable Knox has turned on you. Break her oathbreakers.", "Oathbreakers");
            c.KeepVehiclesOnPass = false;
            yield return c.Talk("Jax Calder (phone)", "I watched them go over my roof. A whole river of lights, heading for the Manor. My forge has not sung like that in years.",
                "Jax Calder (phone)", "Bring me those lock plates some time. I will hammer you a pair of gauntlets out of the Warden's own iron. He will hate that.");
            StoryHands.Pay(c.Def.Id, 909);
        }

        /// <summary>Where the tribute wagon is bound: the Warden's sky dock at the old airstrip (the same road as before).</summary>
        public static Vector3 WardenGate() { return MissionManager.SitePos("Airstrip", new Vector3(1340f, 0f, 750f)); }

        /// <summary>Where the wagon was opened (handed back from the job to the script).</summary>
        private sealed class WagonSpot { public Vector3 At; }

        /// <summary>The wagon from the first blow to the open cage. A new try can start at the stopped wagon.</summary>
        private static IEnumerator WagonJob(MissionContext c, Vector3 sable, GangDef lotus, WagonSpot spot)
        {
            bool fresh = c.From.Number < 1;
            Vector3 wagonPos = fresh ? MissionManager.RoadNear(sable + new Vector3(0f, 0f, 70f)) : c.From.Car;
            float yaw = fresh ? MissionManager.RoadYawNear(wagonPos) : c.From.CarYaw;
            Vehicle wagon = c.Car(VehicleDb.Find(WagonName), wagonPos, yaw, new Color(0.10f, 0.07f, 0.13f));
            c.Protected.Add(wagon);
            c.FailIfDestroyed(wagon, "The tribute wagon was destroyed. The heart shards went dark with it.");
            StoryHands.CheckKit(c.Def.Id);
            List<LockPlate> plates = DressWagon(c, wagon);
            List<NpcController> crew = new List<NpcController>();
            if (fresh) yield return StopWagon(c, wagon, wagonPos, yaw, lotus, crew);
            // From here the wagon is a thing for his hands: the screen no longer offers to get in.
            wagon.NoEntry = true;
            PutUpright(wagon);
            // Shot down to the last, it burned on and blew up in the middle of the next fight.
            if (wagon.OnFire) wagon.Repair();
            wagon.Invulnerable = true;
            TrafficDriver halt = wagon.GetComponent<TrafficDriver>();
            if (halt != null) halt.Mode = DriveMode.Stopped;
            c.PartDone(1, Beside(c, wagon, wagonPos, -5f), wagon);
            spot.At = wagon.transform.position;
            // The Warden's collectors come for their wagon: a crew of crystal fighters from up the road.
            Vector3 from = OpenGround(c, wagon.transform.position + Nose(wagon) * 26f, wagon.transform.position);
            List<NpcController> collectors = Squad(c, from, 4, 5f, new[] { WeaponId.Fists }, 100f, HunterLook, 96);
            for (int i = 0; i < collectors.Count; i++)
            {
                collectors[i].DisplayName = "Tribute Collector";
                collectors[i].FightAs((CrewKind)(i & 3), WarFamily.Glass, i == 0 ? 1 : 0);
                collectors[i].Attack(c.Player);
                crew.Add(collectors[i]);
            }
            Line("Sable Knox (radio)", "Collectors, coming down the Mile. Hold them off the wagon, then open it.", 4f);
            yield return c.KillAll(crew, "Hold off the Warden's collectors.", "Collectors");
            yield return RipPlates(c, wagon, plates);
            wagon.NoEntry = false;
        }

        /// <summary>The cage of heart shards on the back of the wagon and its three lock plates (left, right, back).</summary>
        private static List<LockPlate> DressWagon(MissionContext c, Vehicle wagon)
        {
            List<LockPlate> plates = new List<LockPlate>();
            if (wagon == null) return plates;
            float w = Mathf.Max(1.6f, wagon.Def.Width), l = Mathf.Max(3f, wagon.Def.Length), h = Mathf.Max(1.6f, wagon.Def.Height);
            Transform t = wagon.transform;
            GameObject cage = StoryHands.Cage(t, new Vector3(0f, h + 0.55f, -l * 0.12f), new Vector3(w * 0.8f, 1.1f, l * 0.55f), StoryHandRules.PlateMoves.Length * StoryHandRules.ShardsOfPlate, 909);
            c.Objects.Add(cage);
            StoryHands.Kit(cage.transform, "cluster_7", "violet", new Vector3(0f, 0.55f, 0f), 30f, 0.7f, true);
            Vector3[] at = { new Vector3(-w * 0.5f - 0.08f, h * 0.55f, -l * 0.12f), new Vector3(w * 0.5f + 0.08f, h * 0.55f, -l * 0.12f), new Vector3(0f, h * 0.55f, -l * 0.5f - 0.08f) };
            Vector3[] outward = { Vector3.left, Vector3.right, Vector3.back };
            List<GameObject> shards = new List<GameObject>();
            foreach (Transform child in cage.transform) if (child.name == "Heart shard") shards.Add(child.gameObject);
            for (int i = 0; i < StoryHandRules.PlateMoves.Length; i++)
            {
                LockPlate p = LockPlate.Create(t, at[i], outward[i], StoryHandRules.PlateMoves[i]);
                // A third of the cage belongs to each plate: the shards that stand together leave together.
                for (int k = i * StoryHandRules.ShardsOfPlate; k < (i + 1) * StoryHandRules.ShardsOfPlate && k < shards.Count; k++) p.Shards.Add(shards[k]);
                c.Objects.Add(p.gameObject);
                plates.Add(p);
            }
            return plates;
        }

        /// <summary>Three plates, three hand moves, any order. Each plate that comes off lets its shards fly home.</summary>
        private static IEnumerator RipPlates(MissionContext c, Vehicle wagon, List<LockPlate> plates)
        {
            HandWatch watch = new HandWatch();
            Vector3 home = StoryHands.Heart();
            c.WaitsBreak(plates);
            List<Blip> blips = new List<Blip>();
            foreach (LockPlate p in plates) blips.Add(c.BlipOn(p.transform, StoryHandRules.Tint(p.Needs), "Lock plate"));
            Interactable grab = null;
            GiantHand hand = null;
            LockPlate held = null;
            float heldT = 0f;
            int off = 0;
            bool hinted = false;
            while (true)
            {
                watch.Tick();
                off = 0;
                LockPlate giant = null, near = null;
                float best = float.MaxValue;
                for (int i = 0; i < plates.Count; i++)
                {
                    LockPlate p = plates[i];
                    if (p == null || !p.IsAlive)
                    {
                        off++;
                        if (p != null && p.Shards.Count > 0) FreeShards(c, p, home, Left(plates) == 0);
                        if (i < blips.Count && blips[i] != null) { c.RemoveBlip(blips[i]); blips[i] = null; }
                        continue;
                    }
                    float d = MathUtil.FlatDistance(p.transform.position, Game.PlayerPosition);
                    if (d < best) { best = d; near = p; }
                    if (p.Needs == HandMove.GiantHand) giant = p;
                    else if (watch.Did(p.Needs) && StoryHandRules.Rips(p.Needs, p.Needs, d)) p.Rip(p.transform.position - Game.PlayerPosition);
                    else if (!hinted && d < StoryHandRules.PlateReach && (watch.Did(HandMove.Fists) || watch.Did(HandMove.Palm)))
                    {
                        hinted = true;
                        if (Game.Hud != null) Game.Hud.Notify("The plate only gives to the hand it shows: " + StoryHands.How(p.Needs) + ".", 5f);
                    }
                }
                if (Game.Hud != null) Game.Hud.SetCounter("Lock plates", off, plates.Count);
                if (off >= plates.Count) break;
                // The giant hand has no swaying enemy here: the use button at the plate calls it.
                // Only while that plate is the nearest one, so that it never shows at a plate that wants another hand.
                if (grab != null && near != giant && held == null)
                {
                    Object.Destroy(grab.gameObject);
                    grab = null;
                }
                if (giant != null && near == giant && grab == null && held == null)
                {
                    LockPlate target = giant;
                    grab = Interactable.Create("Mission interact", target.transform.position, 3.4f, "Press E to tear the plate off with the Giant Hand", () => held = target, target.transform);
                    grab.Priority = Interactable.QuestPriority;
                    grab.HeightTolerance = 4f;
                    c.Objects.Add(grab.gameObject);
                }
                if (giant != null && watch.Did(HandMove.GiantHand) && MathUtil.FlatDistance(giant.transform.position, Game.PlayerPosition) <= StoryHandRules.PlateReach * 1.6f) held = giant;
                if (held != null)
                {
                    if (hand == null)
                    {
                        if (grab != null) { Object.Destroy(grab.gameObject); grab = null; }
                        hand = HandFx.Grab(ArmWeapons.Tone(Gauntlets.Main));
                        hand.Reach(ArmWeapons.HandPoint(c.Player, false), held.transform, 1.3f, StoryHandRules.GiantSeconds * 0.6f);
                        ArmWeapons.Did(HandMove.GiantHand, Gauntlets.Main);
                        heldT = 0f;
                    }
                    heldT += Time.deltaTime;
                    hand.Hold(held.transform.position, held.transform.rotation);
                    if (heldT >= StoryHandRules.GiantSeconds)
                    {
                        hand.Drop();
                        hand = null;
                        held.Rip(held.transform.forward);
                        held = null;
                    }
                }
                if (near != null)
                {
                    c.Target(near.transform.position);
                    c.Objective("Lock plate: " + (near.Needs == HandMove.GiantHand ? "Giant Hand (" + (PadWords.Active ? MoveBook.PadNames("Y") : "E") + " at the plate)" : StoryHands.How(near.Needs)));
                }
                yield return null;
            }
            if (hand != null) hand.Drop();
            if (grab != null) Object.Destroy(grab.gameObject);
            // With the last plate the cage itself bursts open.
            foreach (Transform child in wagon.transform)
            {
                if (child.name != "Shard cage") continue;
                StoryHands.BurstCage(child);
                // Empty and broken: nothing of crystal stays behind in it.
                foreach (Transform inside in child) if (inside.name != "Bar" && inside.name != "Cage roof" && inside.name != "Cage floor") Object.Destroy(inside.gameObject);
            }
            // One ring of light runs over the ground from under the wagon.
            Vector3 under = PedManager.Ground(wagon.transform.position) + Vector3.up * 0.08f;
            BattleFx.Ring(WarFamily.Void, under, Vector3.up, 1.5f, 11f, 0.55f, 0.9f, true);
            if (Game.Hud != null) Game.Hud.ClearCounter();
            c.ClearTarget();
            c.Objective("");
            Line("Malik", "Go home. All of you.", 3f);
            float seen = Time.time;
            yield return FreeingShot(c, wagon);
            yield return c.Wait(Mathf.Max(1f, 4.5f - (Time.time - seen)));
        }

        /// <summary>Plates that still hold.</summary>
        private static int Left(List<LockPlate> plates)
        {
            int n = 0;
            for (int i = 0; i < plates.Count; i++) if (plates[i] != null && plates[i].IsAlive) n++;
            return n;
        }

        /// <summary>
        /// The last freeing seen from the long side of the wagon: him, the open cage and the rising shards in one picture.
        /// Only when nobody fights him, never with Reduced Effects, and any press ends it. The camera is given back in every case.
        /// </summary>
        private static IEnumerator FreeingShot(MissionContext c, Vehicle wagon)
        {
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            if (calm || wagon == null || Game.Cam == null || Game.Cam.InCinematic || CombatDirector.InCombat || c.Player == null || c.Player.InVehicle) yield break;
            Transform t = wagon.transform;
            Vector3 right = MathUtil.Flat(t.right).normalized;
            // The side he stands on, or the side the camera is on when he stands behind the wagon.
            float his = Vector3.Dot(Game.PlayerPosition - t.position, right);
            Camera eye = Camera.main;
            if (Mathf.Abs(his) < 1.2f && eye != null) his = Vector3.Dot(eye.transform.position - t.position, right);
            float side = his < 0f ? -1f : 1f;
            Vector3 pos = PedManager.Ground(t.position + right * (side * 11f) - MathUtil.Flat(t.forward).normalized * 2.5f) + Vector3.up * 1.7f;
            Vector3 look = Vector3.Lerp(t.position, Game.PlayerPosition, 0.35f) + Vector3.up * 3.4f;
            Game.Cam.SetCinematic(pos, look, 58f);
            float until = Time.time + StoryHandRules.FreeingShot;
            yield return null;
            while (Time.time < until && !GInput.AnyKeyDown && !CombatDirector.InCombat && c.Player != null && !c.Player.IsDead) yield return null;
            if (Game.Cam != null && Game.Cam.InCinematic) Game.Cam.ClearCinematic();
        }

        private static void FreeShards(MissionContext c, LockPlate p, Vector3 home, bool last)
        {
            int n = p.Shards.Count;
            for (int i = 0; i < n; i++)
            {
                FreedShard f = StoryHands.Free(p.Shards[i], home, 0.1f + 0.24f * i, c);
                if (f == null) continue;
                // Each on its own trail, spread like an opening hand; the last ones circle him once first.
                f.Fan = n > 1 ? i / (float)(n - 1) * 2f - 1f : 0f;
                f.Round = last;
            }
            p.Shards.Clear();
            BattleSounds.Play(BattleSounds.Clip.WardBreak, StoryHands.Mine(), p.transform.position, 0.8f, 1.2f);
        }

        /// <summary>The wagon rolls with its driver and an escort until it stands: runner stones broken, rammed, or its driver down.</summary>
        private static IEnumerator StopWagon(MissionContext c, Vehicle wagon, Vector3 wagonPos, float yaw, GangDef lotus, List<NpcController> crew)
        {
            NpcController driver = c.Enemy(wagonPos, WeaponId.Fists, Gangs.Look(lotus, new System.Random(3)), 120f);
            driver.DisplayName = "Wagon driver";
            c.PutInDriverSeat(driver, wagon);
            TrafficDriver tai = wagon.GetComponent<TrafficDriver>();
            tai.Mode = DriveMode.GoTo;
            tai.Destination = WardenGate();
            tai.SpeedScale = 0.6f;
            Vector3 escortPos = wagonPos - Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 12f;
            Vehicle escort = c.Car(VehicleDb.Find("Anvil Ridge"), escortPos, yaw, new Color(0.22f, 0.08f, 0.30f));
            List<NpcController> guards = new List<NpcController>();
            for (int i = 0; i < 3; i++)
            {
                NpcController g = c.Enemy(escortPos, WeaponId.Fists, Gangs.Look(lotus, new System.Random(10 + i)), 100f);
                g.DisplayName = "Wagon escort";
                if (i == 0) c.PutInDriverSeat(g, escort); else g.EnterVehicleImmediate(escort, i);
                guards.Add(g);
            }
            TrafficDriver eai = escort.GetComponent<TrafficDriver>();
            eai.Mode = DriveMode.Pursuit;
            eai.PursuitTarget = driver;
            c.FailIf(() => MathUtil.FlatDistance(wagon.transform.position, tai.Destination) < 60f && wagon.Driver == driver && !driver.IsDead, "The tribute wagon reached the Warden's sky dock.");
            Blip tb = c.BlipOn(wagon.transform, MissionYellow, "Tribute wagon", BlipKind.VehicleTarget);
            Blip db = c.BlipOn(driver.transform, FoeRed, "Wagon driver", BlipKind.Enemy);
            List<Blip> gb = new List<Blip>();
            foreach (NpcController g in guards) gb.Add(c.BlipOn(g.transform, FoeRed, "Escort", BlipKind.Enemy));
            c.Objective("Stop the wagon: break two runner stones, or its driver.");
            c.Waits(StepKind.Stop, tai.Destination, 60f, false, wagon);
            ChaseWatch watch = new ChaseWatch { ArriveWithin = 0f, StillSpeed = 2f, WedgedFor = 30f };
            while (true)
            {
                ChaseSight s = See(wagon, driver, tai.Destination);
                int gone = TiresGone(wagon);
                float health = wagon.Health / wagon.Def.Health, d = MathUtil.FlatDistance(Game.PlayerPosition, s.At);
                bool crippled = StoryRules.Crippled(gone, health, s.DriverDown || s.DriverOut);
                if (crippled && tai.Mode != DriveMode.Stopped)
                {
                    // A crippled wagon grinds to a halt.
                    tai.SpeedScale = 0.25f;
                    tai.Mode = DriveMode.Stopped;
                }
                watch.StillFor = StoryRules.TruckStill(crippled);
                // Standing in traffic far away from the player is not "stopped".
                s.HoldStill = !crippled && d > 60f;
                if (watch.Tick(s, Time.deltaTime) != ChaseEnd.None) break;
                if (Game.Hud != null)
                {
                    string far = StoryRules.ChaseLine("the wagon", d, 0f);
                    if (far.Length > 0) Game.Hud.SetProgress(far, StoryRules.ChaseBar(d, 0f));
                    else Game.Hud.SetProgress(gone > 0 ? "One runner stone broken. One more!" : "Slow it down", Mathf.Max(gone * 0.5f, Mathf.Clamp01((1f - health) * 2f)));
                }
                c.Target(s.At);
                yield return null;
            }
            tai.Mode = DriveMode.Stopped;
            OutAndFight(driver);
            foreach (NpcController g in guards) if (g != null && !g.IsDead && (g.InVehicle || g.Target == null)) OutAndFight(g);
            crew.Add(driver);
            crew.AddRange(guards);
            c.RemoveBlip(tb);
            c.RemoveBlip(db);
            foreach (Blip b in gb) c.RemoveBlip(b);
            c.ClearTarget();
        }
    }
}
