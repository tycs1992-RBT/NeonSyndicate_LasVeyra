using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The phone's contacts. Everybody has one clearly named service (PhoneRules.Services) with a price or a waiting time
    /// that fits who they are, and most of them also just talk.
    /// </summary>
    public sealed partial class Phone
    {
        private sealed class Contact
        {
            public string Name;
            public int UnlockAt;
            public string Hello;
            public string Talk;
        }

        /// <summary>The contacts with the story step that brings their number, the message they send then, and what they say.</summary>
        private static readonly Contact[] AllContacts =
        {
            new Contact { Name = "Luma", UnlockAt = 0, Hello = "Dad, if you want to find a chest, call me. I can hear them hum.", Talk = "Dad, the stones are not bad. They are scared too. Come home soon, okay?" },
            new Contact { Name = "Mara Solane", UnlockAt = 1, Hello = "Out of tonics? Call me, my runner is fast.", Talk = "If you're bleeding, the clinic in Sunken Row is free for family. Don't make me come find you." },
            new Contact { Name = "Ion Solane", UnlockAt = 1, Hello = "I pack boxes of parts for the Forge now. Call me when you need one.", Talk = "I can build a little moon if you give me enough broken lights. Also, the far crystal masts in Grave Frequency hate us." },
            new Contact { Name = "Jax Calder", UnlockAt = 2, Hello = "Need a ride, or yours fixed where it stands? Call me. And the blue rings are your ride hall: ride in and it is yours.", Talk = "I don't take rides. I mend them, and I forge what goes on your fists. The fire remembers you." },
            new Contact { Name = "Nico Ash", UnlockAt = 3, Hello = "I owe you. Call me and I drive you to any place you know.", Talk = "Rider's races are open. Find the white F flags on your map and bring something fast." },
            new Contact { Name = "Dante Rook", UnlockAt = 4, Hello = "If a fight gets too big, call me. Two of my people, ninety seconds.", Talk = "One last impossible job, I said. I lied. There's always another one." },
            new Contact { Name = "June Pyre", UnlockAt = 6, Hello = "Empty? I can fill your power. It costs something, of course.", Talk = "Power always costs something, Malik. Make sure you're the one deciding the price." },
            new Contact { Name = "Iris Moon", UnlockAt = 7, Hello = "I know which calling stones sing. Ask me when you want a contract.", Talk = "Every secret is currency. You still owe me two." },
            new Contact { Name = "Officer Valez", UnlockAt = 8, Hello = "Wardens on your back? Call me. I can lose a file, for a price.", Talk = "We never had this conversation. We never have any conversation." },
            new Contact { Name = "Sable Knox", UnlockAt = 10, Hello = "I buy guns nobody asks about. Call me before you throw them away.", Talk = "No hard feelings about the wagon. You freed forty hearts and broke mine. Okay, some hard feelings." },
            new Contact { Name = "The Collector", UnlockAt = 1, Hello = "Satchels are hidden all over this city. Find some, then call me.", Talk = "" },
        };

        /// <summary>How many people can be in the phone.</summary>
        internal static int ContactCount { get { return AllContacts.Length; } }

        private readonly Dictionary<PhoneJob, float> _ready = new Dictionary<PhoneJob, float>();
        private string _contact = "";
        private bool _driving;

        /// <summary>How far the story is for the phone: Free Roam knows everybody.</summary>
        internal static int StoryStep()
        {
            if (Game.Root != null && Game.Root.FreeRoam) return 99;
            return Game.Missions != null ? Game.Missions.StoryProgress : 0;
        }

        /// <summary>The message a contact sends when the number is new, by place in the list; false past the end or while locked.</summary>
        internal static bool HelloOf(int i, out string who, out string text)
        {
            who = "";
            text = "";
            if (i < 0 || i >= AllContacts.Length || AllContacts[i].UnlockAt > StoryStep()) return false;
            who = AllContacts[i].Name;
            text = AllContacts[i].Hello;
            return true;
        }

        /// <summary>True when this contact's number is in the phone.</summary>
        internal static bool HasNumber(string who)
        {
            foreach (Contact c in AllContacts) if (c.Name == who) return c.UnlockAt <= StoryStep();
            return false;
        }

        // ------------------------------------------------------------------ pages

        private void ContactListRows()
        {
            foreach (Contact c in AllContacts)
            {
                if (c.UnlockAt > StoryStep()) continue;
                string name = c.Name, what = "";
                foreach (PhoneService s in PhoneRules.Services)
                    if (s.Who == name) what += (what.Length > 0 ? ". " : "") + s.Title;
                AddRow(name, what, () =>
                {
                    _contact = name;
                    GoPage(App.Contact);
                });
            }
        }

        private void ContactRows()
        {
            foreach (PhoneService s in PhoneRules.Services)
            {
                if (s.Who != _contact) continue;
                PhoneService job = s;
                float wait = WaitLeft(job.Job);
                string small = wait > 0f ? "Busy. Ready again in " + Clock(wait) + "." : job.Small;
                if (job.Job == PhoneJob.SellGuns && Asking("sell guns"))
                {
                    int count, sum;
                    SpareGuns(out count, out sum);
                    small = "Sell " + count + (count == 1 ? " gun" : " guns") + " for " + MathUtil.Money(sum) + "? Press again.";
                }
                AddRow(job.Title + (job.Price > 0 ? "  " + MathUtil.Money(job.Price) : ""), small, () => Serve(job));
            }
            foreach (Contact c in AllContacts)
            {
                if (c.Name != _contact || c.Talk.Length == 0) continue;
                Contact who = c;
                AddRow("Just talk", "Hear what is on their mind.", () => Say(who.Name, who.Talk));
            }
        }

        private static string Clock(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            return s / 60 + ":" + (s % 60).ToString("00");
        }

        private float WaitLeft(PhoneJob job)
        {
            float at;
            return _ready.TryGetValue(job, out at) ? Mathf.Max(0f, at - Time.time) : 0f;
        }

        // ------------------------------------------------------------------ services

        private void Serve(PhoneService s)
        {
            float wait = WaitLeft(s.Job);
            if (wait > 0f) { Tell("Not yet. Try again in " + Clock(wait) + "."); return; }
            bool done = false;
            switch (s.Job)
            {
                case PhoneJob.FindChest: done = FindChest(); break;
                case PhoneJob.Tonics: done = Tonics(); break;
                case PhoneJob.Parts: done = Parts(s.Price); break;
                case PhoneJob.Car: done = BringCar(s.Price); break;
                case PhoneJob.Repair: done = RepairHere(); break;
                case PhoneJob.Taxi: AskForDrive(); break;
                case PhoneJob.Helpers: done = Helpers(s.Price); break;
                case PhoneJob.Energy: done = Energy(s.Price); break;
                case PhoneJob.Contract: done = IrisContract(); break;
                case PhoneJob.Bribe: done = ValezBribe(); break;
                case PhoneJob.SellGuns: done = SellGuns(); break;
                case PhoneJob.Satchels: done = CollectorCall(); break;
            }
            if (done) _ready[s.Job] = Time.time + s.Wait;
        }

        /// <summary>Takes the money, or says on the page that there is not enough.</summary>
        private bool Pay(int price, string what)
        {
            if (price <= 0) return true;
            if (Game.Economy != null && Game.Economy.CanAfford(price) && Game.Economy.Spend(price, what)) return true;
            Tell("Not enough money. That costs " + MathUtil.Money(price) + ".");
            return false;
        }

        private bool FindChest()
        {
            Vector3 pos;
            LootChestKind kind;
            float dist;
            if (Game.LootWorld == null || Game.Gps == null || !Game.LootWorld.NearestUnopened(Game.PlayerPosition, out pos, out kind, out dist))
            {
                Say("Luma", "I can't hear any right now, Dad. Maybe you found them all?");
                return false;
            }
            Game.Gps.SetWaypoint(pos);
            Say("Luma", "I hear one, Dad! A " + LootWorldRules.KindName(kind).ToLowerInvariant() + ", " + Meters(pos) + " from you. I put it on your map.");
            return true;
        }

        private bool Tonics()
        {
            PlayerCombat c = Game.Player != null ? Game.Player.Combat : null;
            int missing = c != null ? c.MaxTonics - c.Tonics : 0;
            if (missing <= 0) { Say("Mara Solane", "You still have all of yours. Drink them, don't collect them."); return false; }
            if (!Pay(missing * PhoneRules.TonicPrice, "Tonics")) return false;
            c.RefillTonics();
            Say("Mara Solane", "My runner just dropped " + missing + (missing == 1 ? " tonic" : " tonics") + " in your bag. Stay in one piece.");
            return true;
        }

        private static readonly string[] CommonParts = { "glass_chitin", "mite_dust", "jackal_fang", "shard_chunk", "hollow_essence", "rime_pelt", "frost_essence", "coolant_salt" };
        private static readonly string[] RareParts = { "neon_hide", "shade_essence", "void_thread", "ember_crystal", "ash_resin", "regulator_cog" };

        private bool Parts(int price)
        {
            if (Game.Materials == null || !Pay(price, "Box of parts")) return false;
            int from = Random.Range(0, CommonParts.Length);
            for (int i = 0; i < 3; i++) Game.Materials.Add(CommonParts[(from + i * 3) % CommonParts.Length], Random.Range(4, 7), true);
            Game.Materials.Add(RareParts[Random.Range(0, RareParts.Length)], 2, true);
            Say("Ion Solane", "One box, thrown out of a moving hover van. I drew a moon on it so you know it's mine.");
            return true;
        }

        private bool BringCar(int price)
        {
            if (Game.Missions != null && Game.Missions.Active != null) { Say("Jax Calder", "You're working. Call me when the heat's off."); return false; }
            if (Game.Player.InVehicle) { Say("Jax Calder", "You've already got wheels, genius."); return false; }
            if (Game.Traffic == null || Game.Layout == null) return false;
            VehicleDef[] picks = { VehicleDb.Find("Vanta Arrow"), VehicleDb.Find("Torque Falcon"), VehicleDb.Find("Mistral Comet"), VehicleDb.Find("Anvil Ridge") };
            VehicleDef d = picks[Random.Range(0, picks.Length)] ?? VehicleDb.All[0];
            // A free place first, then the money: in a room, underground or in front of a wall the car would stand on a roof or in a house.
            Vector3 here = Game.Player.transform.position, spot = here;
            float yaw = 0f;
            bool outside = (Game.Inner == null || !Game.Inner.IsInner) && WorldContext.RegionAt(here, true) == WorldRegion.Surface;
            if (!outside || !Game.Traffic.FindRidePlace(here, d, out spot, out yaw))
            {
                Say("Jax Calder", "I can't get a ride to you there. Go out to a street and call again.");
                return false;
            }
            if (!Pay(price, "Delivery")) return false;
            Vehicle v = Game.Traffic.SpawnParkedAt(d, spot, yaw, null);
            v.Parked = false;
            v.Locked = false;
            v.StolenByPlayer = true;
            Game.Traffic.MarkRide(v);
            Say("Jax Calder", "One " + d.Name + ", " + Mathf.RoundToInt(MathUtil.FlatDistance(spot, here)) + " m from you, blue marker. Like it? Drive it onto a blue ring and keep it.");
            return true;
        }

        private bool RepairHere()
        {
            Vehicle v = RideBeside();
            if (v == null) { Say("Jax Calder", "Fix what? Stand beside your ride first, then call me."); return false; }
            int price = PersonalGarage.RepairPriceOf(v);
            if (price <= 0) { Say("Jax Calder", "There's nothing wrong with it. The noise is you."); return false; }
            if (!Pay(price, "Repair")) return false;
            v.Repair();
            Say("Jax Calder", "One of my people was just around the corner. " + MathUtil.Money(price) + ", and your " + v.Def.Name + " is like new.");
            return true;
        }

        private static Vehicle RideBeside()
        {
            PlayerController p = Game.Player;
            if (p == null) return null;
            if (p.InVehicle) return p.CurrentVehicle != null && !p.CurrentVehicle.IsDestroyed ? p.CurrentVehicle : null;
            Vehicle best = null;
            float near = 12f;
            for (int i = 0; i < Vehicle.All.Count; i++)
            {
                Vehicle v = Vehicle.All[i];
                if (v == null || v.IsDestroyed || v.OccupantCount() > 0) continue;
                bool own = v.StolenByPlayer || (Game.Garage != null && (Game.Garage.IsKept(v) || Game.Garage.IsPersonal(v)));
                float d = Vector3.Distance(v.transform.position, p.transform.position);
                if (!own || d >= near) continue;
                near = d;
                best = v;
            }
            return best;
        }

        private bool Helpers(int price)
        {
            HiredHelpers team = GetComponent<HiredHelpers>();
            string line = "My people are asleep.";
            if (team == null || !team.CanCome(out line)) { Say("Dante Rook", line); return false; }
            if (!Pay(price, "Dante's people")) return false;
            team.Send(out line);
            Say("Dante Rook", line);
            return true;
        }

        private bool Energy(int price)
        {
            Abilities a = Game.Abilities;
            if (a == null) return false;
            if (a.Energy >= a.MaxEnergy - 1f) { Say("June Pyre", "You're full already. Don't get greedy, that's my job."); return false; }
            if (!Pay(price, "Power from June")) return false;
            a.AddEnergy(a.MaxEnergy);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.Power, 0.6f, 1.2f);
            Say("June Pyre", "There. Every bit of it. The stones will remember who asked.");
            return true;
        }

        private bool IrisContract()
        {
            if (Game.Activities == null) return false;
            bool ok = Game.Activities.RequestContract();
            Say("Iris Moon", ok ? "A calling stone near you is about to sing. Every secret is currency, Malik. Spend wisely." : "No contracts right now. Finish what you're doing.");
            return ok;
        }

        private bool ValezBribe()
        {
            int stars = Game.Wanted != null ? Game.Wanted.Stars : 0;
            if (stars == 0) { Say("Officer Valez", "Your record's clean. For now."); return false; }
            int price = stars * 1000;
            if (!Pay(price, "Bribe")) return false;
            Game.Wanted.ClearAll();
            if (Game.Police != null) Game.Police.ClearAll();
            Say("Officer Valez", "Dispatch just lost your file. That's " + MathUtil.Money(price) + " you never gave me.");
            return true;
        }

        /// <summary>The Collector: rewards for hidden satchels found, and the day's bounty board.</summary>
        private bool CollectorCall()
        {
            string line = TurfSystem.PhoneLine() + (Game.LootWorld != null ? Game.LootWorld.CallCollector() : "Not now. Call me when the city settles.");
            if (Game.Hud != null) Game.Hud.Subtitle("The Collector", line, 9f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.PhoneRing, 0.3f, 1.1f);
            Close();
            return true;
        }

        private static bool Spare(LootGun g)
        {
            return g != null && !g.Favorite && g.Rarity <= Rarity.Rare && !CrystalForgeRules.NeedsGrantedOnceConfirm(g);
        }

        private static void SpareGuns(out int count, out int sum)
        {
            count = 0;
            sum = 0;
            if (Game.Loot == null) return;
            foreach (LootGun g in Game.Loot.Backpack)
            {
                if (!Spare(g)) continue;
                count++;
                sum += LootEconomy.SellValue(g);
            }
        }

        private bool SellGuns()
        {
            int count, sum;
            SpareGuns(out count, out sum);
            if (count == 0) { Say("Sable Knox", "Your bag has nothing I'd touch. Bring me spare guns, Rare or below."); return false; }
            if (!Sure("sell guns")) return false;
            List<LootGun> all = new List<LootGun>(Game.Loot.Backpack);
            foreach (LootGun g in all) if (Spare(g)) Game.Loot.Sell(g);
            Say("Sable Knox", count + (count == 1 ? " gun, " : " guns, ") + MathUtil.Money(sum) + ". I never saw you, you never saw me. Like old times.");
            return true;
        }

        // ------------------------------------------------------------------ Nico's drive

        private struct Place
        {
            public string Name;
            public Vector3 At;
        }

        private readonly List<Place> _places = new List<Place>();

        private string WhyNoDrive()
        {
            PlayerController p = Game.Player;
            if (p == null || p.IsDead || _driving) return "Not now.";
            Vector3 at = p.transform.position;
            bool outside = (Game.Inner == null || !Game.Inner.IsInner) && WorldContext.RegionAt(at, true) == WorldRegion.Surface;
            RaycastHit hit;
            bool ground = Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out hit, 2.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            return PhoneRules.WhyNoTaxi(Game.Missions != null && Game.Missions.Active != null, CombatDirector.InCombat, Game.Wanted != null ? Game.Wanted.Stars : 0, p.InVehicle, outside, !ground);
        }

        private void AskForDrive()
        {
            string no = WhyNoDrive();
            if (no.Length > 0) Say("Nico Ash", no);
            else GoPage(App.Taxi);
        }

        private void FindPlaces()
        {
            _places.Clear();
            if (Game.Layout == null) return;
            foreach (Poi poi in Game.Layout.Pois)
            {
                bool known = poi.Type == PoiType.Safehouse || poi.Type == PoiType.Garage || poi.Type == PoiType.Clinic || poi.Type == PoiType.Hospital || poi.Type == PoiType.GunShop
                    || (poi.Type == PoiType.Contact && HasNumber(poi.Name));
                if (!known || MathUtil.FlatDistance(poi.Position, Game.PlayerPosition) < 60f) continue;
                Vector3 f = poi.Facing.sqrMagnitude > 0.01f ? poi.Facing.normalized : Vector3.zero;
                _places.Add(new Place { Name = poi.Name, At = poi.Position + f * 2.5f });
            }
            Vector3 here = Game.PlayerPosition;
            _places.Sort((a, b) => MathUtil.FlatDistance(a.At, here).CompareTo(MathUtil.FlatDistance(b.At, here)));
        }

        private void TaxiRows()
        {
            FindPlaces();
            foreach (Place p in _places)
            {
                Place to = p;
                int fare = PhoneRules.Fare(MathUtil.FlatDistance(to.At, Game.PlayerPosition));
                AddRow(to.Name, Meters(to.At) + ", " + MathUtil.Money(fare), () => TakeDrive(to, fare));
            }
            if (_places.Count == 0) AddRow("No places", "There is nowhere to go right now.", null);
        }

        private void TakeDrive(Place to, int fare)
        {
            string no = WhyNoDrive();
            if (no.Length > 0) { Say("Nico Ash", no); return; }
            if (!Pay(fare, "Ride with Nico")) return;
            _ready[PhoneJob.Taxi] = Time.time + 60f;
            Say("Nico Ash", "Get in. " + to.Name + ", and we're not stopping for lights.");
            StartCoroutine(Drive(to, fare));
        }

        /// <summary>The drive itself: a fade, the new place, and the picture comes back. It never leaves the screen dark.</summary>
        private IEnumerator Drive(Place to, int fare)
        {
            _driving = true;
            PlayerController p = Game.Player;
            if (Game.Hud != null) Game.Hud.FadeTo(1f, 0.5f);
            p.ControlsEnabled = false;
            yield return new WaitForSecondsRealtime(0.8f);
            bool stopped = p == null || p.IsDead || p.InVehicle || (Game.Missions != null && Game.Missions.Active != null) || !Game.IsPlaying;
            if (!stopped && Game.Root != null)
            {
                if (Game.Audio != null) Game.Audio.Play2D(SfxId.Whoosh, 0.5f, 0.7f);
                Game.Root.TeleportPlayer(to.At);
            }
            else if (Game.Economy != null) Game.Economy.Earn(fare, "Nico gives the fare back");
            yield return new WaitForSecondsRealtime(0.7f);
            if (p != null && (Game.Cam == null || !Game.Cam.InCinematic)) p.ControlsEnabled = true;
            if (Game.Hud != null) Game.Hud.FadeTo(0f, 0.7f);
            _driving = false;
        }

        // ------------------------------------------------------------------ Play mode checks

        /// <summary>Play mode check: calls a service by its job name without the menu ("Helpers", "Taxi" goes to the first place).</summary>
        public static string DebugService(string job)
        {
            Phone p = Game.Phone;
            if (p == null) return "No slate.";
            if (!p.IsOpen) p.Open();
            foreach (PhoneService s in PhoneRules.Services)
            {
                if (s.Job.ToString() != job) continue;
                p._ready.Remove(s.Job);
                p._contact = s.Who;
                p.GoPage(App.Contact);
                p.Serve(s);
                if (s.Job == PhoneJob.SellGuns) p.Serve(s);
                if (s.Job == PhoneJob.Taxi && p._app == App.Taxi && p.Rows().Count > 0) p.PressRow(0);
                return s.Who + ": " + s.Title;
            }
            return "No service called " + job + ".";
        }
    }
}
