using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The crystal hearts of the pets: which one a pet carries, which ones the player has won (his first claimed keep of a
    /// family, or crafted from materials on the BONDS page; Free Roam has all four), changing them, and the pet's colours,
    /// light and texts that follow the heart. A heart is saved in the pet's own record (CompanionRecord.Aspects).
    /// </summary>
    public sealed partial class BondSystem
    {
        private static CompanionProfile[] _heartProfiles;

        private PetHeartLook _heartLook;
        private WarFamily _heartWorn;
        private CompanionController _heartWornBy;
        private float _heartScan;
        private int _heartKeeps = -1, _heartRoster = -1;

        /// <summary>Forgets the cached texts and the listeners (called from BondStatics.ResetStatics).</summary>
        public static void ResetHeartStatics()
        {
            _heartProfiles = null;
            PetSounds.ResetStatics();
            ResonanceSystem.ResetPlayerMarks();
            PetDebug.ResetStatics();
            TamingSounds.ResetStatics();
        }

        /// <summary>Starts the hearts and the link: sounds, listeners, the overlay, the debug page and the move book.</summary>
        private void InitHearts()
        {
            try { PetSounds.Init(transform); }
            catch (System.Exception e) { Log.Exception("Pet sounds", e); }
            _heartLook = new PetHeartLook();
            InitTaming();
            ResonanceSystem.PlayerMarked += OnPlayerMarked;
            ResonanceSystem.BurstFired += OnBurstForLink;
            BattleHooks.SetOff += OnSetOffForLink;
            BattleHooks.Hit += OnFormHit;
            PlayerDamageHooks.Register("pet_ride", 18, SaddleShield);
            PlayerDamageHooks.Register("pet_step_in", 20, StepIn);
            HudOverlays.Register("pet_hearts", DrawHeartWheel);
            DebugPages.Register(new MenuPage { Title = "Pets", Order = 57, Draw = PetDebug.Draw });
            MoveBook.Add("pet.spark", "Pets", "Big spark (baby)", "C (or U)", "Y in a fight", "A baby sits on your shoulder and throws small sparks. Your button makes it throw a big one that leaves its mark. Nothing can hurt a baby.");
            MoveBook.Add("pet.grow", "Pets", "It grows up", "E at a Veyari stone", "Y at a Veyari stone", "Baby, junior, senior, master. When your pet has done enough, bring it to one of the four stones and lay your hand on it. Pause > BONDS says what is missing and marks the nearest stone.");
            MoveBook.Add("pet.fold", "Pets", "It folds into a light", "Hold N calls it out", "Hold LB + D-pad down", "A senior or a master is too big for doors and rooms. It waits as a light at your shoulder, fights on from there and comes out where there is room.");
            MoveBook.Add("pet.ride", "Pets", "Ride it (senior)", "E beside it, F gets off", "Y beside it, Y gets off", "A senior or a master carries you. Shift (B) gallops and rams whoever stands in the way. Left mouse (RB) bites, held left mouse (RT) is its breath, C (LB + D-pad up) its tag move. Your palms, volleys and beams work from its back.");
            MoveBook.Add("pet.fly", "Pets", "Fly on it", "Space in the saddle", "A in the saddle", "Glint, Skein and the wyvern take off. Space (A) climbs, Ctrl (L3) sinks, Shift (B) races. A heavy attack in the air dives onto the ground. Hob and the jackal leap instead.");
            MoveBook.Add("sky.fight", "Pets", "Fights in the air", "Left mouse, hold it, Shift + side", "RB, RT, B + side", "Wyverns and griffins hunt a flying pair. Light in the air shows where the blow lands: tap Shift (B) to roll through it, bite as it comes, strike while it hangs open. A tap bites, holding (RT) breathes at a flyer or dives on one below. Z (R3) locks on and your pet follows it.");
            MoveBook.Add("pet.unleash", "Pets", "Unleash (master)", "Hold right mouse, tap C", "Hold LT, tap Y", "With a full bond your master takes the shape of its ancient sire for ten seconds, three times its size. Then it rests.");
            MoveBook.Add("pet.assist", "Pets", "Tag move", "C (or U)", "Y in a fight", "One press in the middle of your combo and the pet does its big move: lances hold an enemy in the air, a taunt draws them all, or lightning runs through them.");
            MoveBook.Add("pet.heart", "Pets", "Crystal hearts", "Hold C (or U)", "Hold LB + D-pad up", "Pick another heart. It changes the pet's colours, the mark it leaves and what its bite does.");
            MoveBook.Add("pet.link", "Pets", "Link Strike", "Hit with any power", "Hit with any power", "Mark an enemy with a power. If your pet carries another crystal, it dives at him and both burst.");
            MoveBook.Add("pet.line", "Pets", "The Link (junior)", "Hold right mouse, press C", "Hold LT, press Y", "A line of light joins your hand and your pet. Walk round them with your pet on the far side: whoever the line sweeps through is cut and marked, and your pet repeats every move of your hands. It burns the bond bar. With a master and a full bar hold the second button, because a tap is Unleash.");
            MoveBook.Add("pet.trade", "Pets", "Trade places (linked)", "C", "Y", "While the line holds, one press swaps you and your pet along it. Whoever stands on the line takes a full cut, and nothing hurts you for a blink. Your guard covers both of you. Hold right mouse and C (LT and Y) to let go.");
            MoveBook.Add("pet.together", "Pets", "Strike together", "C when the bond is full", "Y when the bond is full", "Good answers, marks and pet attacks fill the bond. When it is full, a tap lets you and your pet strike at the same moment.");
            MoveBook.Add("pet.form", "Pets", "Bond Form", "Hold C when the bond is full", "Hold Y when the bond is full", "Your pet melts into your gauntlets for 15 seconds: Glint gives you wings and lances, Hob kiln armour and eruptions, Skein a storm coil that carries you from enemy to enemy.");
            MoveBook.Add("pet.one", "Pets", "Become one (master)", "Hold C, again to part", "Hold LB + D-pad up, in a fight hold Y", "You and your master melt into one being whenever you like: your whole body changes, you run and leap like the pet, and wings carry you (Space, A in the air). A tap lets the pet strike out of you. A fight burns the bond bar.");
            MoveBook.Add("pet.great", "Pets", "One great attack", "As one: hold right mouse, tap C", "As one: hold LT, tap Y", "While you are one, a single attack burns all that is left of the bond. The ancient sire rises over you and nothing can hurt you until it is over: a ray that cuts the field, a burning rift, a storm, a hunt of light or a night with one blow, one for each pet. Then you part and your pet rests. The fuller the bar, the harder it hits.");
            MoveBook.Add("pet.aerie", "Pets", "Three aeries", "E in the nest", "Y in the nest", "Three islands hang in the sky (N on the map). Fly up on your pet, as one with it, or by yourself. Each nest holds one gift for all your pets: a faster ride, a stronger breath, a longer time as one.");
            MoveBook.Add("pet.guard", "Pets", "It steps in", "By itself", "By itself", "Once in a while your pet throws itself in front of a blow that would knock you down. A stronger bond lets it do that more often.");
            MoveBook.Add("pet.up", "Pets", "Help it up", "Stand by it", "Stand by it", "A fallen pet gets up by itself after a while. Stand close to it for a moment and it is up at once.");
        }

        private void CloseHearts()
        {
            CloseWheel(false);
            ResonanceSystem.PlayerMarked -= OnPlayerMarked;
            ResonanceSystem.BurstFired -= OnBurstForLink;
            BattleHooks.SetOff -= OnSetOffForLink;
            BattleHooks.Hit -= OnFormHit;
            PlayerDamageHooks.Unregister("pet_step_in");
            ClearFight();
            HudOverlays.Unregister("pet_hearts");
            CloseTaming();
            if (_heartLook != null) _heartLook.Clear();
        }

        /// <summary>One frame, after the assists: the button, the link, the keeps and the colours.</summary>
        private void TickHearts(float dt)
        {
            TickPetButton();
            TickLink(dt);
            TickHeartEffects(dt);
            TickHeartLook(dt);
            TickTaming(dt);
            TickFight(dt);
            _heartScan -= Time.unscaledDeltaTime;
            if (_heartScan > 0f || Game.State != GameState.Playing) return;
            _heartScan = 1.5f;
            ScanKeeps();
            TeachPets();
        }

        /// <summary>The move cards: the pet's attack in the first fight at its side, the hearts once there is a choice.</summary>
        private void TeachPets()
        {
            CompanionRecord r = Active;
            if (r == null || _body == null || _body.Hidden) return;
            if (CombatDirector.InCombat)
            {
                MoveBook.Teach(StageOf(r) == PetStageRules.Baby ? "pet.spark" : "pet.assist");
                return;
            }
            if (!Partner(r)) return;
            if (MoveBook.Known("pet.heart")) return;
            for (int i = 0; i < PetHeartRules.Families; i++)
                if ((WarFamily)i != PetHeartRules.Natural(r.Archetype) && OwnsHeart(r, (WarFamily)i))
                {
                    MoveBook.Teach("pet.heart");
                    return;
                }
        }

        /// <summary>A new game or a loaded one: nothing of the old fight is left.</summary>
        private void ClearHearts()
        {
            CloseWheel(false);
            ClearLink();
            ClearHeartEffects();
            ClearTaming();
            _heartKeeps = -1;
            _heartRoster = -1;
            _heartScan = 2f;
        }

        // ------------------------------------------------------------------ reading

        /// <summary>The heart a pet carries (its natural one when none was chosen).</summary>
        public static WarFamily HeartOf(CompanionRecord r)
        {
            return r != null ? PetHeartRules.HeartOf(r.Archetype, r.Aspects) : WarFamily.Glass;
        }

        /// <summary>The name of the mark this pet leaves ("Kindled"), for menus and the HUD.</summary>
        public static string HeartMark(CompanionRecord r) { return PetHeartRules.MarkName(HeartOf(r)); }

        /// <summary>True when this pet may carry that heart now.</summary>
        public bool OwnsHeart(CompanionRecord r, WarFamily f)
        {
            if (r == null) return false;
            bool won = false;
            List<CompanionRecord> list = _data.Companions;
            for (int i = 0; i < list.Count && !won; i++) won = list[i] != null && PetHeartRules.HasOwned(list[i].Aspects, f);
            return PetHeartRules.MayCarry(r.Archetype, won, f, Game.Root != null && Game.Root.FreeRoam);
        }

        /// <summary>The profile of a pet with the colour and the text of the heart it carries. Its natural heart changes nothing.</summary>
        private static CompanionProfile WithHeart(CompanionProfile own, CompanionRecord r)
        {
            if (own == null || r == null) return own;
            WarFamily f = HeartOf(r);
            if (f == PetHeartRules.Natural(own.Archetype)) return own;
            int kind = System.Array.IndexOf(CompanionArchetypes.Every, own);
            if (kind < 0) return own;
            if (_heartProfiles == null) _heartProfiles = new CompanionProfile[CompanionArchetypes.Every.Length * PetHeartRules.Families];
            int at = kind * PetHeartRules.Families + (int)f;
            CompanionProfile p = _heartProfiles[at];
            if (p == null) _heartProfiles[at] = p = PetHeartProfile.For(own, f);
            return p;
        }

        // ------------------------------------------------------------------ choosing

        /// <summary>Gives a pet another heart. It works in a fight too. False with the reason when it may not carry it.</summary>
        public bool SetHeart(int uid, WarFamily f, out string message)
        {
            CompanionRecord r = Find(uid);
            if (r == null || !BondIds.Has(r.Archetype))
            {
                message = "That companion is not in your roster.";
                return false;
            }
            if (!OwnsHeart(r, f))
            {
                message = "You do not have the " + PetHeartRules.Title(f) + " heart yet. Claim " + PetHeartRules.Named(f) + " keep, or craft it on the BONDS page.";
                return false;
            }
            if (HeartOf(r) == f)
            {
                message = NameOf(r) + " already carries the " + PetHeartRules.Title(f) + " heart.";
                return true;
            }
            if (r.Aspects == null) r.Aspects = new List<string>();
            PetHeartRules.SetHeart(r.Aspects, f);
            _autosaveWanted = true;
            message = NameOf(r) + " carries the " + PetHeartRules.Title(f) + " heart now. Its bite leaves " + PetHeartRules.MarkName(f) + ".";
            _cardRefreshH8S = 0f;
            PetSounds.Play2D(PetSounds.Clip.HeartSet, 0.7f, 1f + 0.05f * (int)f);
            if (r == Active && _body != null && !_body.Hidden)
            {
                if (Game.Fx != null)
                {
                    Game.Fx.CrystalBurst(_body.ChestPosition, PetHeartRules.Crystal(f), ReducedEffectsH8S ? 6 : 18, 0.45f);
                    Game.Fx.Flash(_body.ChestPosition, PetHeartRules.Crystal(f), 2.5f, 5f, 0.3f);
                }
                _heartLook.Flare(1f);
                _body.Glow(1.6f);
            }
            MoveBook.Used("pet.heart");
            return true;
        }

        /// <summary>A heart is won: every pet the player has may carry it from now on. True when it is new.</summary>
        public bool GiveHeart(WarFamily f, string how)
        {
            bool fresh = false;
            for (int i = 0; i < _data.Companions.Count; i++)
            {
                CompanionRecord c = _data.Companions[i];
                if (c == null) continue;
                if (c.Aspects == null) c.Aspects = new List<string>();
                fresh |= PetHeartRules.AddOwned(c.Aspects, f);
            }
            if (!fresh) return false;
            _autosaveWanted = true;
            Log.Info("Pets: the " + PetHeartRules.Title(f) + " heart is won (" + how + ").");
            return true;
        }

        /// <summary>True when the satchel holds what a heart costs.</summary>
        public static bool CanCraftHeart(WarFamily f)
        {
            return Game.Materials != null && Game.Materials.Has(PetHeartRules.CostMaterial(f), PetHeartRules.CostCount(f)) && Game.Materials.Has(PetHeartRules.BaseMaterial, PetHeartRules.BaseCount);
        }

        /// <summary>Makes a heart out of materials (spent once), out of a fight.</summary>
        public bool TryCraftHeart(WarFamily f, out string message)
        {
            CompanionRecord r = Active ?? (_data.Companions.Count > 0 ? _data.Companions[0] : null);
            if (r == null) { message = "You have no pet yet."; return false; }
            if (OwnsHeart(r, f)) { message = "You already have the " + PetHeartRules.Title(f) + " heart."; return false; }
            if (CombatDirector.InCombat) { message = "Not during a fight."; return false; }
            if (!CanCraftHeart(f)) { message = "You need " + HeartCostText(f) + "."; return false; }
            List<KeyValuePair<string, int>> cost = new List<KeyValuePair<string, int>>
            {
                new KeyValuePair<string, int>(PetHeartRules.CostMaterial(f), PetHeartRules.CostCount(f)),
                new KeyValuePair<string, int>(PetHeartRules.BaseMaterial, PetHeartRules.BaseCount)
            };
            if (!Game.Materials.Spend(cost)) { message = "The materials could not be spent."; return false; }
            GiveHeart(f, "crafted");
            PetSounds.Play2D(PetSounds.Clip.HeartSet, 0.8f, 1f);
            message = "The " + PetHeartRules.Title(f) + " heart is yours. Every pet can carry it.";
            return true;
        }

        /// <summary>What a heart costs, in words ("3 Ember Crystal and 4 Shard Chunk").</summary>
        public static string HeartCostText(WarFamily f)
        {
            return PetHeartRules.CostCount(f) + " " + MaterialDb.NameOf(PetHeartRules.CostMaterial(f)) + " and " + PetHeartRules.BaseCount + " " + MaterialDb.NameOf(PetHeartRules.BaseMaterial);
        }

        // ------------------------------------------------------------------ winning one with a keep

        /// <summary>Looks at the claimed keeps when something about them changed: the first of each family brings its heart.</summary>
        private void ScanKeeps()
        {
            if (_data.Companions.Count == 0 || Game.Root == null || Game.Root.FreeRoam) return;
            if (Game.Missions != null && Game.Missions.Active != null) return;
            CrystalWarSystem war = CrystalWarSystem.Instance;
            if (war == null || war.Book == null || war.Catalog == null || war.Catalog.keeps == null) return;
            if (war.Book.Revision == _heartKeeps && _data.Companions.Count == _heartRoster) return;
            _heartKeeps = war.Book.Revision;
            _heartRoster = _data.Companions.Count;
            for (int i = 0; i < war.Catalog.keeps.Count; i++)
            {
                KeepDefinition k = war.Catalog.keeps[i];
                KeepStatus s = k != null ? war.Book.Status(k.id) : null;
                if (s == null || s.State != SiegeState.Claimed) continue;
                bool news = false;
                for (int p = 0; p < _data.Companions.Count; p++) news |= _data.Companions[p] != null && !OwnsHeart(_data.Companions[p], k.Family);
                if (!GiveHeart(k.Family, "keep " + k.id) || !news) continue;
                PetSounds.Play2D(PetSounds.Clip.HeartSet, 0.8f, 1f);
                if (Game.Hud != null)
                    Game.Hud.Banner(PetHeartRules.Title(k.Family).ToUpperInvariant() + " HEART", "Your pets can carry the crystal of " + k.title + " now. Hold " + AssistKeyName() + " to swap hearts.", PetHeartRules.Ink(k.Family), 5f);
                MoveBook.Teach("pet.heart");
            }
        }

        private static string AssistKeyName()
        {
            if (Act.Bare) return Pad.Connected && Pad.LastUsed ? Pad.Tag(PadButton.North) : "C";
            return Pad.Connected && Pad.LastUsed ? Pad.Tag(PadButton.LB) + " + D-pad up" : "U";
        }

        // ------------------------------------------------------------------ showing it

        private void TickHeartLook(float dt)
        {
            CompanionRecord r = Active;
            if (_heartLook == null) return;
            if (_body == null || r == null || _body.Uid != r.Uid)
            {
                _heartLook.Tick(null, WarFamily.Glass, dt, true);
                _heartWornBy = null;
                return;
            }
            WarFamily heart = HeartOf(r);
            if (_heartWornBy != _body || _heartWorn != heart)
            {
                _heartWornBy = _body;
                _heartWorn = heart;
                _body.WearProfile(ProfileOf(r));
            }
            _heartLook.Tick(_body, heart, dt, ReducedEffectsH8S);
        }
    }

    /// <summary>Copies of the pet profiles in the colour and words of another heart. Engine-free, tested offline.</summary>
    public static class PetHeartProfile
    {
        /// <summary>The same pet with another heart: everything about its body and its movement is untouched.</summary>
        public static CompanionProfile For(CompanionProfile p, WarFamily f)
        {
            return new CompanionProfile
            {
                Archetype = p.Archetype,
                Title = p.Title,
                Role = p.Role,
                Locomotion = p.Locomotion,
                Explore = p.Explore,
                Combat = p.Combat,
                WalkSpeed = p.WalkSpeed,
                RunSpeed = p.RunSpeed,
                SprintSpeed = p.SprintSpeed,
                FlySpeed = p.FlySpeed,
                TurnRate = p.TurnRate,
                HoverHeight = p.HoverHeight,
                FollowDistance = p.FollowDistance,
                Side = p.Side,
                BodyRadius = p.BodyRadius,
                BodyHeight = p.BodyHeight,
                ExploreTitle = p.ExploreTitle,
                ExploreText = p.ExploreText,
                CombatTitle = WildPets.Attack(p.Archetype, f) ?? Attack(p.Combat, f),
                CombatText = WildPets.AttackText(p.Archetype, f) ?? Text(p.Combat, f),
                Accent = PetHeartRules.Ink(f),
                BaseLook = p.BaseLook
            };
        }

        /// <summary>The name of a pet's attack with a heart that is not its own ("Ember Lance").</summary>
        public static string Attack(CombatAssistKind kind, WarFamily f)
        {
            string word = kind == CombatAssistKind.Brace ? " Brace" : (kind == CombatAssistKind.Disruption ? " Snare" : " Lance");
            return PetHeartRules.Title(f) + word;
        }

        private static string Text(CombatAssistKind kind, WarFamily f)
        {
            string first = kind == CombatAssistKind.Brace
                ? "Slams down between you and the target and takes part of the hits from that side."
                : (kind == CombatAssistKind.Disruption ? "Dives at the target and staggers it." : "Leaps at the target and wounds it.");
            return first + " " + PetHeartRules.Effect(f) + " It leaves " + PetHeartRules.MarkName(f) + ": set it off with a clap, your second pair or a power.";
        }
    }
}
