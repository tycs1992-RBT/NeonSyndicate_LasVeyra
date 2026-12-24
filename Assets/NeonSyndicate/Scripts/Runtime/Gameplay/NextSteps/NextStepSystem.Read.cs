using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    // Reads the live game into NextFacts. Every area has its own guard: one that fails is left out and named once in the log.
    public sealed partial class NextStepSystem
    {
        /// <summary>A street event further away than this is not offered (metres).</summary>
        private const float EventReach = 900f;
        /// <summary>Days of tribute that make the trip to a keep worth it (the store holds three).</summary>
        private const float TributeWorth = 1.5f;

        private const string RaceLabel = Activities.RaceWord + ": ", RelayOpen = " / opt-in relay challenge", RelayOwned = " / owned tier ", ShrineOpen = " (ground shrine)", ShrineDone = " (attuned)";

        private readonly HashSet<string> _failed = new HashSet<string>();
        private readonly List<Activities.Spot> _spots = new List<Activities.Spot>();

        private NextFacts Read()
        {
            Vector3 p = Game.PlayerPosition;
            NextFacts f = new NextFacts { Here = new Vector3(p.x, 0f, p.z), FreeRoam = FreeRoam };
            for (int i = 0; i < NextAreas.Count; i++)
            {
                string gate = NextAreas.Gate((NextArea)i);
                f.Allowed[i] = gate.Length == 0 || NewPlayerGate.Allows(gate);
            }
            if (Game.Progress != null) f.PlayerLevel = Game.Progress.Level;
            Try("story", ReadStory, f);
            Try("quests", ReadQuests, f);
            Try("boards", ReadBoards, f);
            Try("keeps", ReadKeeps, f);
            Try("home", ReadHome, f);
            Try("streets", ReadStreets, f);
            Try("companions", ReadCompanions, f);
            Try("powers", ReadPowers, f);
            Try("guns", ReadGuns, f);
            Try("wilds", ReadWilds, f);
            Try("rooms", ReadRooms, f);
            Try("chests", ReadChests, f);
            Try("marks", ReadMarks, f);
            Try("rest", ReadRest, f);
            return f;
        }

        private void Try(string area, Action<NextFacts> read, NextFacts f)
        {
            try { read(f); }
            catch (Exception e) { if (_failed.Add(area)) Log.Exception("Next steps, " + area, e); }
        }

        private static void Set(NextFacts f, NextArea a, int done, int total)
        {
            f.Total[(int)a] = Mathf.Max(0, total);
            f.Done[(int)a] = Mathf.Clamp(done, 0, Mathf.Max(0, total));
        }

        private static float Far(NextFacts f, Vector3 at) { return MathUtil.FlatDistance(f.Here, at); }

        // ------------------------------------------------------------------ people

        private static void ReadStory(NextFacts f)
        {
            MissionManager m = Game.Missions;
            if (m == null) return;
            Set(f, NextArea.Story, m.StoryProgress, f.FreeRoam ? 0 : m.Story.Count);
            MissionDef next = f.FreeRoam ? null : m.NextStory;
            f.Busy = m.Active != null;
            f.StoryRuns = next != null && m.Active != null && m.Active.Def == next;
            f.Running = m.Active != null && !f.StoryRuns ? m.Active.Def.Title : "";
            if (next == null) return;
            string gives = next.Reward > 0 ? MathUtil.Money(next.Reward) : "";
            f.Story = next.StartPosition != null ? NextThing.There(next.Title, next.StartPosition(), next.Contact, gives) : NextThing.Of(next.Title, next.Contact, gives);
        }

        private static void ReadQuests(NextFacts f)
        {
            QuestBook book = Game.Quests;
            if (book == null) return;
            QuestProgress p = book.Progress();
            HashSet<string> guilds = new HashSet<string>();
            int quests = 0, done = 0, under = 0, underDone = 0;
            float nearest = float.MaxValue;
            QuestDef best = null, main = null, side = null;
            foreach (QuestDef q in book.Quests)
            {
                // Quests of another world revision can never be done here, so they do not count.
                if (q == null || !QuestLogic.WorldMatches(q.Requires, p.WorldRevision)) continue;
                bool below = QuestBook.IsCampaign(q), over = book.IsDone(q.Id);
                if (below) { under++; if (over) underDone++; }
                else { quests++; if (over) done++; }
                if (over) continue;
                if (below)
                {
                    bool first = q.Kind == "Main";
                    if ((first ? main : side) != null || book.WhyLocked(q, p) != null) continue;
                    if (first) main = q; else side = q;
                    continue;
                }
                // A guild's giver offers one quest at a time: the first open one in the order of the list.
                string guild = string.IsNullOrEmpty(q.VenueGiver) ? QuestBook.GuildOf(q) : "";
                if ((guild.Length > 0 && guilds.Contains(guild)) || book.WhyLocked(q, p) != null) continue;
                if (guild.Length > 0) guilds.Add(guild);
                float m = Far(f, book.StartPosition(q));
                if (m >= nearest) continue;
                nearest = m;
                best = q;
            }
            Set(f, NextArea.Quests, done, quests);
            Set(f, NextArea.Underheart, underDone, under);
            if (best != null) f.Quest = Of(book, best);
            if (main != null || side != null) f.Under = Of(book, main ?? side);
        }

        private static NextThing Of(QuestBook book, QuestDef q)
        {
            return NextThing.There(q.Title, book.StartPosition(q), book.GiverName(q), QuestLogic.RewardText(q.Reward), 0, q.Id);
        }

        private static void ReadBoards(NextFacts f)
        {
            if (Game.Quests == null) return;
            int done = 0;
            float nearest = float.MaxValue;
            foreach (QuestBook.GiverSpot s in Game.Quests.Spots)
            {
                if (s == null || s.Def == null) continue;
                done += s.Done;
                if (!s.BoardOpen || !s.Placed || !Array.Exists(s.Offers, o => o != null)) continue;
                float m = Far(f, s.BoardPos);
                if (m >= nearest) continue;
                nearest = m;
                f.Contract = NextThing.There(QuestBook.BoardTitle(s), s.BoardPos, QuestWorld.FactionName(s.Def.Guild));
            }
            Set(f, NextArea.Contracts, Mathf.Min(done, NextAreas.ContractsGoal), NextAreas.ContractsGoal);
        }

        // ------------------------------------------------------------------ keeps, home and streets

        private static void ReadKeeps(NextFacts f)
        {
            CrystalWarSystem war = CrystalWarSystem.Instance;
            if (war == null || war.Book == null || !war.KeepsBuilt) return;
            int won = 0, all = 0;
            float best = float.MaxValue, store = float.MaxValue;
            for (int i = 0; i < war.Book.Count; i++)
            {
                string id = war.Book.IdAt(i);
                KeepStatus s = war.Book.Status(id);
                KeepDefinition d = war.Book.Definition(id);
                KeepView v = war.View(id);
                // A keep that found no room in this world does not count.
                if (s == null || d == null || v == null) continue;
                all++;
                Vector3 at = v.GateWorld;
                bool mine = s.State == SiegeState.Claimed;
                string who = QuestWorld.FactionName(d.faction);
                int level = Mathf.Max(1, s.Level > 0 ? s.Level : d.level);
                if (s.FirstSiphonDone || mine) won++;
                if (s.AwaitingChoice) f.Choice = NextThing.There(d.title, at, who);
                else if (mine)
                {
                    if (s.Announced || s.AttackRunning) f.Attack = NextThing.There(d.title, at, who);
                    else if (s.TributeDays >= TributeWorth && Far(f, at) < store)
                    {
                        store = Far(f, at);
                        string gives = MathUtil.Money(WarClockRules.Money(s.TributeDays, d.tributeMoney));
                        int crystals = WarClockRules.Material(s.TributeDays, d.tributeMaterialCount);
                        if (crystals > 0 && !string.IsNullOrEmpty(d.tributeMaterial)) gives += " and " + crystals + " " + MaterialDb.NameOf(d.tributeMaterial);
                        f.Tribute = NextThing.There(d.title, at, who, gives);
                    }
                }
                else if (!s.FirstSiphonDone && (s.State <= SiegeState.Siphoning) && NextStepRules.KeepFits(level, f.PlayerLevel) && level * 500f + Far(f, at) < best)
                {
                    // The easy ones first, and among equals the near one.
                    best = level * 500f + Far(f, at);
                    f.Keep = NextThing.There(d.title, at, who, StrainRules.NameOf(d.strain), level);
                }
            }
            Set(f, NextArea.Keeps, won, all);
            if (!CrystalWarSystem.WarOpen) f.Keep = f.Attack = default(NextThing);
        }

        private static void ReadHome(NextFacts f)
        {
            StrongholdSystem forts = Game.Strongholds;
            Vector3 core;
            if (forts == null || forts.Book == null || !forts.CrystalWarHomeCore(out core)) return;
            CrystalWarSystem war = CrystalWarSystem.Instance;
            HearthSystem home = HearthSystem.Instance;
            bool mine = forts.Book.Tier > 0;
            int level = war != null ? war.CoreLevel : 1;
            int full = 1 + ResonatorRules.MaxCore + HearthRules.Modules * HearthRules.MaxLevel;
            int built = 0;
            for (int m = 0; home != null && m < HearthRules.Modules; m++) built += home.Book.Built((HearthModule)m);
            Set(f, NextArea.Home, mine ? 1 + level + built : 0, full);
            if (!mine)
            {
                f.Home = NextThing.There("Hearthspire", core);
                return;
            }
            if (home != null)
            {
                if (home.Book.Stage == NightStage.Announced) f.Night = NextThing.There("Hearthspire", core);
                if (home.Book.Chest >= 0) f.NightChest = NextThing.There(GearSystem.RarityName((Rarity)home.Book.Chest), core);
                for (int m = 0; m < HearthRules.Modules && !f.Module.Open; m++)
                    if (home.PriceProblem((HearthModule)m) == null)
                    {
                        string name = HearthRules.NameOf((HearthModule)m);
                        f.Module = NextThing.There(name, core, "", name + " level " + (home.Book.Built((HearthModule)m) + 1));
                    }
            }
            if (war == null || war.Book == null) return;
            if (war.Book.PendingEchoes.Count > 0) f.Echo = NextThing.There(StrainRules.NameOf(war.Book.PendingEchoes[0]), core);
            else if (forts.CrystalWarHomeFree && CanPay(ResonatorRules.CostFrom(level))) f.Core = NextThing.There("Hearthspire", core, "", ResonatorRules.NextGives(level), level + 1);
        }

        private static bool CanPay(CoreCost cost)
        {
            if (cost == null || Game.Economy == null || Game.Materials == null || !Game.Economy.CanAfford(cost.Money)) return false;
            foreach (KeyValuePair<string, int> m in cost.Materials) if (!Game.Materials.Has(m.Key, m.Value)) return false;
            return true;
        }

        private static void ReadStreets(NextFacts f)
        {
            TurfSystem t = TurfSystem.Instance;
            if (t == null || t.Book == null) return;
            Set(f, NextArea.Streets, Mathf.Min(t.Book.LandsOf(TurfRules.Player), NextAreas.LandsGoal), NextAreas.LandsGoal);
            // The Collector answers the phone after the prologue.
            if (CrystalWarSystem.WarOpen) f.StreetMoney = Mathf.FloorToInt(t.Book.Pot);
            if (!CrystalWarSystem.WarOpen || Game.Layout == null) return;
            int best = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < t.Book.Count && i < TurfMap.All.Length; i++)
            {
                // Only the street of a gang is won by beating its people.
                int owner = t.Book.Owner(i);
                float m = Far(f, TurfMap.All[i].Middle);
                if (owner < 0 || owner >= TurfRules.Gangs || m >= nearest) continue;
                nearest = m;
                best = i;
            }
            if (best >= 0) f.Land = NextThing.There(TurfMap.All[best].Name, TurfRoads.Heart(Game.Layout, best), TurfBook.Name(t.Book.Owner(best)), MathUtil.Money(TurfMap.All[best].Income) + " a day");
        }

        // ------------------------------------------------------------------ the player

        private static void ReadCompanions(NextFacts f)
        {
            BondSystem b = Game.Bonds;
            if (b == null) return;
            int have = 0, kinds = BondIds.Archetypes.Length + BondIds.Wild.Length;
            foreach (string id in BondIds.Archetypes) if (b.Owns(id)) have++;
            foreach (string id in BondIds.Wild) if (b.Owns(id)) have++;
            WarFamily[] hearts = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };
            foreach (WarFamily h in hearts)
                foreach (CompanionRecord r in b.Roster)
                    if (BondSystem.HeartOf(r) == h || PetHeartRules.HasOwned(r.Aspects, h)) { have++; break; }
            Set(f, NextArea.Companions, have, kinds + hearts.Length);
            CompanionRecord pet = b.Active;
            if (pet != null)
                foreach (WarFamily h in hearts)
                {
                    if (b.OwnsHeart(pet, h) || !BondSystem.CanCraftHeart(h)) continue;
                    f.Heart = NextThing.Of(pet.Name, "", PetHeartRules.Effect(h));
                    break;
                }
            Vector3 at;
            if (!b.Owns(BondIds.NeonJackal) && StarterHabitat.Instance != null && StarterHabitat.Instance.VisitPoint(out at)) f.Tame = NextThing.There(BondIds.Title(BondIds.NeonJackal), at);
        }

        private static void ReadPowers(NextFacts f)
        {
            int done = 0, total = NextAreas.SkillsGoal + ArmRules.Count + Abilities.Spells.Length;
            if (Game.Skills != null)
            {
                done += Mathf.Min(Game.Skills.Book.LearnedCount, NextAreas.SkillsGoal);
                f.SkillPoints = Mathf.Max(0, Game.Skills.Available);
            }
            if (Game.Abilities != null) foreach (bool open in Game.Abilities.Unlocked) if (open) done++;
            done += ArmRules.Owned(StoryDone, FreeRoam);
            Progression pr = Game.Progress;
            if (pr != null)
            {
                float nearest = float.MaxValue;
                foreach (Shrine s in pr.Shrines)
                {
                    total++;
                    if (s.Lit) { done++; continue; }
                    float m = Far(f, s.Position);
                    if (m >= nearest) continue;
                    nearest = m;
                    f.Rune = NextThing.There(s.Name, s.Position);
                }
                bool room = false;
                for (int a = 0; a < 4 && !room; a++) room = pr.CanLevel(a);
                Shrine rest = room ? pr.NearestShrine(Game.PlayerPosition, false) : null;
                if (rest != null) f.LevelUp = NextThing.There(rest.Name, rest.Position, "", "", pr.Level + 1);
            }
            Set(f, NextArea.Powers, done, total);
        }

        private static void ReadGuns(NextFacts f)
        {
            if (Game.Arsenal != null) f.GunsWaiting = Game.Arsenal.PendingCount;
            if (Game.Builds != null && Game.Builds.Ledger != null) f.RewardsWaiting = Game.Builds.Ledger.PendingCount;
            f.PackFull = Game.Loot != null && Game.Loot.BackpackFull;
            Set(f, NextArea.Guns, GearScore.Tier, GearScoreRules.TierCount);
            if (Game.Garage == null) return;
            int rides = Game.Garage.Owned.Count + Game.Garage.Rides.Count;
            Set(f, NextArea.Garage, Mathf.Min(rides, GarageRules.MaxOwned), GarageRules.MaxOwned);
            Vector3 at;
            string name;
            if (rides < GarageRules.MaxOwned && Game.Garage.Rides.Count < RideRules.Places && GarageDoors.Nearest(Game.PlayerPosition, out at, out name)) f.Ride = NextThing.There(name, at);
        }

        // ------------------------------------------------------------------ the world

        private static void ReadWilds(NextFacts f)
        {
            PlaceSite light = PlaceSystem.SiteOf(PlaceId.Kiln);
            if (light != null && !PlaceRules.Has(PlaceSystem.State(PlaceId.Kiln), PlaceRules.Entered)) f.Light = NextThing.There(light.Name, PlacePlanner.ToWorld(light.Origin, light.Yaw, new Vector3(0f, 0f, -30f)));
            WildsSystem w = Game.Wilds;
            if (w == null || w.Plan == null) return;
            int done = w.FoundCount, total = w.Plan.Sites.Count;
            float nearest = float.MaxValue;
            foreach (WildSite s in w.Plan.Sites)
            {
                float m = Far(f, s.Center);
                if (w.Found(s) || m >= nearest) continue;
                nearest = m;
                f.Wild = NextThing.There(s.Name, s.Center + Vector3.back * (s.Radius + 12f), WildsLayout.BiomeName(s.Biome), MathUtil.Money(WildsSystem.CashPerSite) + " and " + WildsSystem.LumenPerSite + " Lumen");
            }
            OutlandSystem o = OutlandSystem.Instance;
            if (o != null && o.Plan != null)
            {
                nearest = float.MaxValue;
                foreach (OutlandSpot s in o.Plan.Spots)
                {
                    total++;
                    if (o.IsDone(s.Id)) { done++; continue; }
                    float m = Far(f, s.At);
                    if (!w.Found(s.Site) || m >= nearest) continue;
                    nearest = m;
                    f.WildTask = NextThing.There(s.Task.Title, OutlandSystem.Front(s), s.Site.Name, MathUtil.Money(s.Task.Money) + (s.Task.Lumen > 0 ? " and " + s.Task.Lumen + " Lumen" : ""));
                }
                foreach (OutlandCampSpot c in o.Plan.Camps) { total++; if (o.CampFound(c.Id)) done++; }
                foreach (FrostSpot c in o.Plan.Frost) { total++; if (o.FrostFound(c.Id)) done++; }
            }
            Set(f, NextArea.Wilds, done, total);
        }

        private static void ReadRooms(NextFacts f)
        {
            CityInteriors c = Game.Interiors;
            if (c == null || c.DoorCount == 0) return;
            Set(f, NextArea.Rooms, c.VisitedCount, c.DoorCount);
            float nearest = float.MaxValue;
            foreach (InteriorSite s in c.Sites)
            {
                float m = Far(f, s.Outside);
                if (c.Visited(s) || m >= nearest || !c.HasDoor(s)) continue;
                nearest = m;
                f.Room = NextThing.There(s.Name, s.Outside);
            }
        }

        private static void ReadChests(NextFacts f)
        {
            LootWorld w = Game.LootWorld;
            if (w == null) return;
            Set(f, NextArea.Chests, w.ChestsOpened + w.CachesFound, w.ChestTotal + w.CacheTotal);
            f.Gift = StoryDone + (f.FreeRoam ? 1 : 0) > 0 && LootWorldRules.CollectorEarned(w.CachesFound) > w.CollectorClaimed;
            Vector3 at;
            LootChestKind kind;
            float far;
            if (w.NearestUnopened(Game.PlayerPosition, out at, out kind, out far)) f.Chest = NextThing.There("Chest", at, "", "", kind == LootChestKind.Sealed ? 1 : 0);
        }

        /// <summary>Races, relays and ground shrines tell about themselves with their marks on the map.</summary>
        private void ReadMarks(NextFacts f)
        {
            int races = 0, won = 0, relays = 0, owned = 0, shrines = 0, solved = 0;
            float relay = float.MaxValue, shrine = float.MaxValue;
            foreach (Blip b in Blip.All)
            {
                if (b == null || string.IsNullOrEmpty(b.Label)) continue;
                Vector3 at = b.WorldPosition;
                if (b.Label.StartsWith(RaceLabel, StringComparison.Ordinal)) { races++; if (b.Label.IndexOf("(won", StringComparison.Ordinal) > 0) won++; }
                else if (b.Label.IndexOf(RelayOwned, StringComparison.Ordinal) > 0) { relays++; owned++; }
                else if (b.Label.EndsWith(ShrineDone, StringComparison.Ordinal)) { shrines++; solved++; }
                else if (b.Label.EndsWith(RelayOpen, StringComparison.Ordinal))
                {
                    relays++;
                    if (Far(f, at) >= relay) continue;
                    relay = Far(f, at);
                    f.Relay = NextThing.There(b.Label.Substring(0, b.Label.Length - RelayOpen.Length), at);
                }
                else if (b.Label.EndsWith(ShrineOpen, StringComparison.Ordinal))
                {
                    shrines++;
                    if (Far(f, at) >= shrine) continue;
                    shrine = Far(f, at);
                    f.Ground = NextThing.There(b.Label.Substring(0, b.Label.Length - ShrineOpen.Length), at);
                }
            }
            Set(f, NextArea.Relays, owned, relays);
            Set(f, NextArea.Shrines, solved, shrines);
            if (Game.Activities == null) return;
            string[] rampages = { "rampage_ember", "rampage_brass", "rampage_static" };
            foreach (string id in rampages) if (Game.Activities.Completed.Contains(id)) won++;
            Set(f, NextArea.Games, won, races + rampages.Length);
            _spots.Clear();
            Game.Activities.Spots(Game.PlayerPosition, _spots);
            foreach (Activities.Spot s in _spots)
            {
                if (s.Title == "Calling stone") f.Payphone = NextThing.There(s.Title, s.At);
                else if (s.Small == Activities.RaceWord && !f.Race.Open) f.Race = NextThing.There(s.Title, s.At, "", Prize(s.Title));
                else if (s.Small == "Rout" && !f.Rampage.Open) f.Rampage = NextThing.There(s.Title, s.At);
            }
        }

        /// <summary>The prize of a race, from its mark: "Rider's race: Strip Sprint (4,000 vey)".</summary>
        private static string Prize(string race)
        {
            foreach (Blip b in Blip.All)
            {
                if (b == null || b.Label == null || !b.Label.StartsWith(RaceLabel + race, StringComparison.Ordinal)) continue;
                int open = b.Label.LastIndexOf('('), close = b.Label.LastIndexOf(')');
                if (open > 0 && close > open + 1) return b.Label.Substring(open + 1, close - open - 1);
            }
            return "The full prize";
        }

        private static void ReadRest(NextFacts f)
        {
            if (Game.Events != null)
            {
                int seen = 0;
                foreach (EventTemplate t in Game.Events.Templates) if (Game.Events.SeenCount(t.Id) > 0) seen++;
                Set(f, NextArea.Events, seen, Game.Events.Templates.Count);
                foreach (EventInstance e in Game.Events.Active)
                    if (e != null && !e.Inner && Far(f, e.Pos) < EventReach) { f.Event = NextThing.There(e.T.Title, e.Pos); break; }
            }
            if (Game.Compendium != null)
            {
                Set(f, NextArea.Beasts, Game.Compendium.ScannedCount, CreatureSpeciesDb.All.Length);
                f.BeastLeft = Game.Compendium.ScannedCount < CreatureSpeciesDb.All.Length && Game.Abilities != null && Game.Abilities.ThirdEyeUnlocked;
            }
            if (Game.Collectibles != null)
            {
                int found = 0, all = 0;
                foreach (CollectibleKind k in new[] { CollectibleKind.DataChip, CollectibleKind.CrystalShard, CollectibleKind.SpellStone, CollectibleKind.Relic })
                {
                    found += Game.Collectibles.Count(k);
                    all += Game.Collectibles.Total(k);
                }
                Set(f, NextArea.Finds, found, all);
            }
            if (Game.Economy == null) return;
            Set(f, NextArea.Property, Game.Economy.OwnedProperties.Count, Economy.Properties.Length);
            float nearest = float.MaxValue;
            foreach (PropertyDef d in Economy.Properties)
            {
                Poi poi = Game.Layout != null ? Game.Layout.FindPoi(d.Name) : null;
                if (poi == null || Game.Economy.OwnedProperties.Contains(d.Name) || !Game.Economy.CanAfford(d.Price) || Far(f, poi.Position) >= nearest) continue;
                nearest = Far(f, poi.Position);
                f.Business = NextThing.There(d.Name, poi.Position, "", MathUtil.Money(d.DailyIncome) + " a day");
            }
        }
    }
}
