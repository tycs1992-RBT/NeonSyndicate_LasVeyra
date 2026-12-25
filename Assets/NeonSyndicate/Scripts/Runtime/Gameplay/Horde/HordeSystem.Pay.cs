using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    // What a breach pays: crystals that fly to him, the share of the boss, the chest with its things, and the streak from one
    // breach to the next.
    public sealed partial class HordeSystem
    {
        /// <summary>The chest of a won breach, from the moment it grows until it is empty.</summary>
        private sealed class Prize
        {
            public GameObject Chest;
            public Interactable Prompt;
            public Vector3 At;
            public int Tier, Things, Seed;
            public Rarity Rarity;
            public float Age, OpenFor;
            public bool Open, Paid;
        }

        /// <summary>One small crystal on its way to him.</summary>
        private sealed class Flying
        {
            public GameObject Go;
            public MeshRenderer Skin;
            public Vector3 From, Bend;
            public float Age, Time;
        }

        private const float ChestFar = 160f, ChestLongest = 300f, ThingsAfter = 0.7f, ChestStays = 7f, NearHome = 45f, Jump = 150f;
        private const int MostFlying = 12;

        private Prize _prize;
        private int _streak, _serial;
        private float _streakLeft, _lastHour = -1f, _nextChime;
        private Vector3 _lastSpot;
        private readonly List<Flying> _flying = new List<Flying>(MostFlying);
        private readonly Material[] _flySkins = new Material[FamilyCrystals.Families];
        private int _flyNext, _inAir;

        private static float GearShare(AffixType t) { return Game.Gear != null ? Mathf.Max(0f, Game.Gear.Total(t)) : 0f; }

        /// <summary>One more hop of a chain for every ten percent of the gear trait.</summary>
        private static int GearHops { get { return Mathf.FloorToInt(GearShare(AffixType.ChainReach) * 10f + 0.001f); } }

        // ================================================================== crystals

        /// <summary>A swarmer fell. Those that he, his pet or a chain killed may leave a crystal of their family.</summary>
        private void OnFallen(int kind, Vector3 at, bool mine)
        {
            Run r = _run;
            if (r == null || !mine) return;
            r.Kills++;
            if (r.Kind == HordeKind.Endless) return;
            Book.Kills++;
            if (UnityEngine.Random.value < HordeRules.CrystalChance) Give(r, (WarFamily)(kind & 3), 1, at, true);
        }

        /// <summary>Crystals for him, with his traits on them, and a few of them to be seen flying.</summary>
        private int Give(Run r, WarFamily family, int amount, Vector3 at, bool harvest)
        {
            if (amount <= 0) return 0;
            if (harvest) amount = LootGauntlets.Crystals(amount);
            float more = amount * GearShare(AffixType.CrystalFind);
            int extra = Mathf.FloorToInt(more);
            if (UnityEngine.Random.value < more - extra) extra++;
            amount += extra;
            FamilyCrystals.Give(family, amount, false);
            r.Crystals += amount;
            Fly(at, family, amount);
            return amount;
        }

        /// <summary>The streak counts for breaches of the map only.</summary>
        private int StreakOf(Run r) { return r.Kind == HordeKind.Breach ? _streak : 0; }

        /// <summary>After a wave: many crystals of the breach's own family, a few of each other one, less when much of it was left.</summary>
        private void PayWave(Run r, float share)
        {
            _payLine = "";
            if (r.Kind == HordeKind.Endless || share <= 0f) return;
            Vector3 from = r.At + Vector3.up * 3.5f;
            int own = 0, others = 0;
            for (int f = 0; f < FamilyCrystals.Families; f++)
            {
                bool mine = f == (int)r.Family;
                int got = Give(r, (WarFamily)f, Mathf.RoundToInt(HordeRules.WaveCrystals(r.Tier, mine, StreakOf(r)) * share) + (mine ? RelicMods.MoreCrystals : 0), from, false);
                if (mine) own = got;
                else others += got;
            }
            _payLine = "+" + own + " " + RingRules.FamilyNames[(int)r.Family] + (others > 0 ? ", +" + others + " of the others" : "");
        }

        /// <summary>The boss leaves its crystals, every second time a loot gauntlet, and rarely the named one of its family.</summary>
        private void PayBoss(Run r)
        {
            HordeTier t = HordeRules.Tier(r.Tier);
            Vector3 from = r.Leader != null && r.Leader.Body != null ? r.Leader.Body.ChestPosition : r.At + Vector3.up * 2f;
            int all = HordeRules.BossCrystals(r.Tier, StreakOf(r));
            // The Tear Itself is of all four families in turn, so it pays all four.
            if (r.Tier >= HordeRules.Tiers)
                for (int f = 0; f < FamilyCrystals.Families; f++) Give(r, (WarFamily)f, Mathf.CeilToInt(all / (float)FamilyCrystals.Families), from, false);
            else Give(r, t.BossFamily, all, from, false);
            _payLine = "";
            int seed = r.Rand.Range(1, int.MaxValue);
            float roll = r.Rand.Value();
            if (roll < HordeRules.BossNamed)
            {
                int named = NamedOf(t.BossFamily);
                if (named >= 0)
                {
                    LootGauntlets.Give(seed, r.Tier, named);
                    return;
                }
            }
            if (roll < HordeRules.BossNamed + HordeRules.BossShell) LootGauntlets.Give(seed, r.Tier, HordeRules.ChestRarity(r.Rand, r.Tier, StreakOf(r)));
        }

        /// <summary>A named gauntlet of a family for a form he has learned: one he never found if there is any. -1 when he knows no form of it.</summary>
        private static int NamedOf(WarFamily family)
        {
            int any = -1;
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                ArmKind k = (ArmKind)i;
                if (GauntletRules.Family(k) != family || !Gauntlets.Earned(k)) continue;
                if (!LootGauntlets.Found(k)) return i;
                any = i;
            }
            return any;
        }

        // ================================================================== the crystals in the air

        private void Fly(Vector3 at, WarFamily family, int amount)
        {
            if (Game.Player == null || _root == null) return;
            int n = Mathf.Clamp(amount, 1, 5);
            for (int i = 0; i < n; i++)
            {
                Flying c;
                if (_flying.Count < MostFlying)
                {
                    c = new Flying { Go = Shapes.MeshObject("Crystal on its way", LookMats.On ? BattleFx.WardShard(family) : ShrineMeshes.Crystal, new[] { Skin(family) }, _root, false) };
                    c.Skin = c.Go.GetComponent<MeshRenderer>();
                    c.Go.transform.localScale = Vector3.one * (LookMats.On ? 0.2f : 0.15f);
                    c.Go.SetActive(false);
                    _flying.Add(c);
                }
                else c = _flying[_flyNext++ % MostFlying];
                if (!c.Go.activeSelf)
                {
                    _inAir++;
                    c.Go.SetActive(true);
                }
                c.Skin.sharedMaterial = Skin(family);
                if (LookMats.On) c.Skin.GetComponent<MeshFilter>().sharedMesh = BattleFx.WardShard(family);
                c.From = at + UnityEngine.Random.insideUnitSphere * 0.4f;
                c.Bend = new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(1.5f, 3.5f), UnityEngine.Random.Range(-3f, 3f));
                c.Age = -0.05f * i;
                c.Time = UnityEngine.Random.Range(0.6f, 0.95f);
                c.Go.transform.position = c.From;
            }
        }

        private Material Skin(WarFamily f)
        {
            int i = Mathf.Clamp((int)f, 0, _flySkins.Length - 1);
            if (_flySkins[i] == null) _flySkins[i] = (LookMats.On ? BattleFx.Lit(f) : null) ?? Mats.Emissive(CrystalUi.Family(f), 2.2f);
            return _flySkins[i];
        }

        private void TickFlying(float dt)
        {
            if (_inAir <= 0) return;
            PlayerController p = Game.Player;
            if (p == null)
            {
                ClearFlying();
                return;
            }
            Vector3 to = p.ChestPosition;
            Quaternion turn = Quaternion.Euler(0f, Time.time * 420f, 25f);
            for (int i = 0; i < _flying.Count; i++)
            {
                Flying c = _flying[i];
                if (c.Go == null || !c.Go.activeSelf) continue;
                c.Age += dt;
                float k = Mathf.Clamp01(c.Age / c.Time);
                if (k >= 1f)
                {
                    c.Go.SetActive(false);
                    _inAir--;
                    if (Time.time < _nextChime || Game.Audio == null) continue;
                    _nextChime = Time.time + 0.09f;
                    Game.Audio.Play2D(SfxId.CrystalChime, 0.16f, 1.5f + 0.35f * Mathf.PingPong(Time.time * 3f, 1f));
                    continue;
                }
                // Slow at first, then drawn in: a curve through a point beside the straight way.
                float e = k * k;
                Vector3 mid = Vector3.Lerp(c.From, to, 0.35f) + c.Bend;
                c.Go.transform.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(c.From, mid, e), Vector3.Lerp(mid, to, e), e), turn);
            }
        }

        private void ClearFlying()
        {
            for (int i = 0; i < _flying.Count; i++) if (_flying[i].Go != null) _flying[i].Go.SetActive(false);
            _inAir = 0;
        }

        // ================================================================== the chest

        /// <summary>The tear has folded into a chest. The streak grows first, so that this chest already has it.</summary>
        private void PayWin(Run r)
        {
            HordeSave book = Book;
            int before = _streak;
            _streak = Mathf.Min(HordeRules.TopStreak, _streak + 1);
            _streakLeft = HordeRules.StreakSeconds;
            book.WinsByTier[r.Tier - 1]++;
            book.BestStreak = Mathf.Max(book.BestStreak, _streak);
            GRand rand = new GRand(unchecked(Environment.TickCount * 397 ^ ++_serial * 7919));
            Prize z = new Prize { At = r.At, Tier = r.Tier, Things = HordeRules.ChestThings(_streak), Rarity = HordeRules.ChestRarity(rand, r.Tier, _streak), Seed = rand.Range(1, int.MaxValue) };
            _prize = z;
            z.Chest = BreachLook.Chest(z.At, (int)Best(z));
            z.Prompt = Interactable.Create("Breach / chest", z.At + Vector3.up * 0.4f, 2.8f, "Open the chest", OpenPrize, _root);
            z.Prompt.Priority = 3;
            z.Prompt.HeightTolerance = 3f;
            if (Game.Hud != null)
            {
                string line = _streak > 1 ? "Breach " + _streak + " in a row. " : "";
                Game.Hud.Banner("BREACH CLOSED", line + "Crystals: " + r.Crystals + ". The chest is yours.", CrystalUi.Gold, 4f);
            }
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.Power, 0.5f, 1.4f);
            Pad.Rumble(0.4f, 0.4f, 0.4f);
            LeadToNext();
            Log.Info(LogPrefix + "Won tier " + r.Tier + ": " + z.Rarity + " chest with " + z.Things + (FirstOpen(r.Tier) ? " and the named gauntlet of a first win" : "") + ", streak " + before + " to " + _streak + ".");
        }

        /// <summary>True while the named gauntlet for the first win of this tier has not been paid.</summary>
        private static bool FirstOpen(int tier) { return (Book.FirstWins >> (tier - 1) & 1) == 0; }

        /// <summary>The best thing in the chest gives it its colour: a named gauntlet of a first win is legendary.</summary>
        private static Rarity Best(Prize z)
        {
            return z.Rarity < Rarity.Legendary && FirstOpen(z.Tier) && LootGauntlets.NextNamed() >= 0 ? Rarity.Legendary : z.Rarity;
        }

        private void OpenPrize()
        {
            Prize z = _prize;
            if (z == null || z.Open) return;
            z.Open = true;
            z.OpenFor = 0f;
            BreachLook.OpenChest(z.Chest, (int)Best(z));
            if (z.Prompt != null) Destroy(z.Prompt.gameObject);
            z.Prompt = null;
            BattleFx.Glint(z.At + Vector3.up * 0.8f, WarFamily.Glass, 6f, 14f, 0.6f);
            Pad.Rumble(0.3f, 0.5f, 0.35f);
        }

        private void TickPrize(float dt)
        {
            Prize z = _prize;
            if (z == null) return;
            z.Age += dt;
            if (z.Open)
            {
                z.OpenFor += dt;
                if (!z.Paid && z.OpenFor >= ThingsAfter) PayThings(z);
                if (z.OpenFor >= ChestStays) DropPrize();
                return;
            }
            // He never loses a chest that he won: when he goes on without it, it comes to him.
            string greater = Greater();
            if (greater == null && z.Age < ChestLongest && (Game.PlayerPosition - z.At).sqrMagnitude < ChestFar * ChestFar) return;
            PayPrizeNow("The chest you left behind opens by itself. What was in it is yours.");
        }

        /// <summary>Pays what the chest still holds at once and takes it away.</summary>
        private void PayPrizeNow(string note)
        {
            Prize z = _prize;
            if (z == null) return;
            bool owed = !z.Paid;
            if (owed) PayThings(z);
            DropPrize();
            if (owed) Note(note, 5f);
        }

        private void DropPrize()
        {
            Prize z = _prize;
            _prize = null;
            if (z == null) return;
            if (z.Prompt != null) Destroy(z.Prompt.gameObject);
            if (z.Chest != null) Destroy(z.Chest);
        }

        /// <summary>The things of a chest: a loot gauntlet or a piece of gear each, and for the first win of a tier a named gauntlet.</summary>
        private void PayThings(Prize z)
        {
            z.Paid = true;
            GRand r = new GRand(z.Seed);
            LootGauntletSave show = null;
            for (int i = 0; i < z.Things; i++)
            {
                try
                {
                    // The second thing of a streak chest is one step less rare, unless the chest is a small one.
                    Rarity rarity = i == 0 || z.Rarity <= Rarity.Uncommon ? z.Rarity : z.Rarity - 1;
                    int seed = r.Range(1, int.MaxValue);
                    if (HordeRules.ChestHoldsShell(r) || Game.Gear == null) show = LootGauntlets.Give(seed, z.Tier, rarity) ?? show;
                    else GiveGear(r, seed, z, rarity);
                }
                catch (Exception e)
                {
                    Log.Exception(LogPrefix + "A thing of the chest", e);
                }
            }
            // While he knows no form without its named gauntlet this stays open, and a later win of the tier pays it.
            int named = FirstOpen(z.Tier) ? LootGauntlets.NextNamed() : -1;
            if (named >= 0)
            {
                show = LootGauntlets.Give(r.Range(1, int.MaxValue), z.Tier, named) ?? show;
                Book.FirstWins |= 1 << (z.Tier - 1);
            }
            if (show != null && z.Open) BreachLook.ShowPrize(z.Chest, show.Form);
        }

        private static void GiveGear(GRand r, int seed, Prize z, Rarity rarity)
        {
            GearSystem gear = Game.Gear;
            AffixType trait = HordeRules.ChestTrait(r);
            AffixType[] forced = trait == AffixType.Count ? null : new[] { trait };
            int set = r.Chance(0.3f) ? r.Range(0, GearSystem.SetNames.Length) : -1;
            int power = gear.CurrentPower + 1 + z.Tier / 2 + GearScoreRules.GearPowerBonus(GearScore.Tier);
            GearItem it = GearSystem.GenerateSeeded((GearSlot)r.Range(0, GearSystem.SlotCount), rarity, power, seed, forced, Element.None, set);
            gear.AdoptUid(it);
            if (gear.FreeSpace > 0) gear.Add(it, true);
            else gear.SpawnDrop(z.At + Vector3.right * 1.6f, it, WeaponId.Count);
        }

        // ================================================================== the streak

        /// <summary>
        /// The clock from one breach to the next. It stands still while a breach runs and while something greater goes on. Home,
        /// a shop, the Forge, a fast travel, sleep and death end the streak.
        /// </summary>
        private void TickStreak(float dt, bool poll)
        {
            Vector3 at = Game.PlayerPosition;
            float hour = CrystalWarSystem.NowHours;
            bool known = _lastHour >= 0f;
            // Rooms stand far above their own house, so only the way along the ground counts as a journey.
            bool jumped = known && MathUtil.FlatSqrDistance(at, _lastSpot) > Jump * Jump;
            bool slept = known && hour - _lastHour > 1f;
            _lastSpot = at;
            _lastHour = hour;
            if (_streak <= 0 || _run != null) return;
            if (jumped || slept)
            {
                EndStreak("You took your time. The streak ends.");
                return;
            }
            if (Greater() != null) return;
            _streakLeft -= dt;
            if (_streakLeft <= 0f)
            {
                EndStreak("Too long without a breach. The streak ends.");
                return;
            }
            Vector3 core;
            if (poll && HomeStands(out core) && MathUtil.FlatSqrDistance(at, core) < NearHome * NearHome) EndStreak("Home. The streak ends, the chest things stay yours.");
        }

        /// <summary>He opened a shop or the Forge: the streak is for those who go on. Called by the shop menu.</summary>
        public static void WentShopping()
        {
            if (Instance != null && Instance._streak > 0 && Instance._run == null) Instance.EndStreak("You stopped to trade. The streak ends.");
        }

        private void EndStreak(string note)
        {
            bool had = _streak > 0;
            _streak = 0;
            _streakLeft = 0f;
            if (Game.Gps != null && Game.Gps.LeadKey == LeadKey) Game.Gps.ClearLead();
            if (had && note != null) Note(note, 4f);
        }

        private static bool HomeStands(out Vector3 core)
        {
            core = Vector3.zero;
            return Game.Strongholds != null && Game.Strongholds.CrystalWarHomeCore(out core);
        }
    }
}
