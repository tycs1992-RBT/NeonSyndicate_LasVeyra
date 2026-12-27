using UnityEngine;

namespace NeonSyndicate
{
    // The rival at the ring: when the story is ready for one of his three fights the keeper calls once and marks the way; the panel has
    // a page for him; Free Roam can call all three at once. What he has won stays in the block of the ring.
    public sealed partial class RingSystem
    {
        /// <summary>The keeper has called for this fight already (one bit for each of the three, above the bits of the wins).</summary>
        private const int RivalCallBit = 64;

        private static readonly string[] RivalCalls =
        {
            "A stranger stands on my floor with a white beast. Ilven Sarrow. They ask for you.",
            "Sarrow is back. This time there is a line of light between the two.",
            "Sarrow waits in the ring again. They call it the last door."
        };

        private RivalDuel _duel;
        private int _rivalFight = 1;

        /// <summary>The fight against the rival that runs or ran last (1 to 3).</summary>
        public int RivalFight { get { return _rivalFight; } }

        /// <summary>True when this fight was won once.</summary>
        public static bool RivalWon(int fight) { return RivalRules.Won(Save.Ring, fight); }

        /// <summary>True when he may call this fight now.</summary>
        public static bool RivalOpen(int fight)
        {
            return RivalRules.Open(fight, Game.Root != null && Game.Root.FreeRoam, Save.Ring, Game.Bonds != null ? Game.Bonds.BestStage() : -1, MoveBook.Known("pet.line"), MoveBook.Known("pet.one"));
        }

        /// <summary>The fight the panel offers first: the one that is due, else the first open one he has not won, else the last.</summary>
        public static int RivalSuggested()
        {
            for (int f = 1; f <= RivalRules.Fights; f++) if (RivalOpen(f) && !RivalWon(f)) return f;
            return RivalWon(3) ? 3 : 1;
        }

        /// <summary>Calls him for one of the three fights. False with a plain reason when it cannot begin now.</summary>
        public bool BeginRival(int fight, out string why)
        {
            fight = Mathf.Clamp(fight, 1, RivalRules.Fights);
            if (!RivalOpen(fight))
            {
                why = RivalRules.Needs(fight);
                return false;
            }
            _rivalFight = fight;
            return Begin(RingMode.Rival, null, out why);
        }

        /// <summary>A line for the HUD and the result card.</summary>
        private string RivalTitle { get { return RivalRules.Person + ": " + RivalRules.Title(_rivalFight).ToLowerInvariant(); } }

        /// <summary>Against him he fights with his own hands and his own pet; when that one is too young for this fight the ring lends one that is not.</summary>
        private void RivalPet()
        {
            BondSystem b = Game.Bonds;
            if (b == null) return;
            int need = _rivalFight == 3 ? PetStageRules.Master : PetStageRules.Senior;
            CompanionRecord own = b.OnLoan >= 0 ? null : b.Active;
            bool fit = _setup.Pet < 0 && BondSystem.Partner(own) && own.State == (int)CompanionState.Following && BondSystem.StageOf(own) >= need;
            if (!fit) b.Loan(Mathf.Max(0, _setup.Pet), _setup.Pet >= 0 ? (WarFamily)_setup.Heart : WarFamily.Glass, need);
            // The bar is ready for what the fight is about: the line in the second, becoming one in the third.
            b.FillBond(_rivalFight == 1 ? 0.5f : 1f);
        }

        private void StartRival()
        {
            if (_duel != null) _duel.End();
            _duel = new RivalDuel(_rivalFight, _place, _root, (int)Settings.Difficulty);
        }

        private void TickRival(float dt, PlayerController p)
        {
            if (_duel == null || _duel.Gone)
            {
                Finish(RingEnd.Broken, "He is gone. Nothing is lost.");
                return;
            }
            _duel.Tick(dt, p);
            _clockOn = _duel.Fights;
            if (_duel.Broken) Finish(RingEnd.Broken, "The ring breaks the bout off. Nothing is lost.");
            else if (_duel.Beaten)
            {
                _tally.Fallen = 1;
                Finish(RingEnd.Won, null);
            }
        }

        /// <summary>After the bout he says his word and goes. Called every frame.</summary>
        private void TickRivalLeaving(float dt)
        {
            if (_duel == null || _fighting) return;
            _duel.TickLeaving(dt);
            if (_duel.Gone) _duel = null;
        }

        private void EndRival(bool won, bool now)
        {
            if (_duel == null) return;
            if (!now)
            {
                _duel.Leave(won);
                return;
            }
            _duel.End();
            _duel = null;
        }

        private void RewardRival(RingResult r)
        {
            string key = "rival" + _rivalFight;
            float best;
            _bestFree.TryGetValue(key, out best);
            r.Best = best;
            if (r.End != RingEnd.Won) return;
            r.NewBest = RingRules.Better(_clock, best);
            if (r.NewBest) _bestFree[key] = r.Best = _clock;
            BattleSave s = Save;
            if (Game.Gps != null && Game.Gps.LeadKey == LeadKey) Game.Gps.ClearLead();
            if (RivalWon(_rivalFight)) return;
            s.Ring |= RivalRules.Bit(_rivalFight);
            int n = RivalRules.Crystals(_rivalFight);
            if (_rivalFight == 1)
            {
                FamilyCrystals.Give(WarFamily.Glass, n, false);
                r.Gains.Add(n + " Glass crystals");
            }
            else if (n > 0)
            {
                for (int f = 0; f < 4; f++) FamilyCrystals.Give((WarFamily)f, n, false);
                r.Gains.Add(n + " crystals of each family");
            }
            int stones = 0;
            for (int i = 0; i < RivalRules.Stones(_rivalFight); i++) if (Game.Player != null && PowerFacets.FindStone(Game.Player.ChestPosition)) stones++;
            if (stones > 0) r.Gains.Add(stones == 1 ? "A facet stone" : stones + " facet stones");
            if (_rivalFight == 3) r.Gains.Add("His respect: the Ring is yours");
        }

        /// <summary>The keeper's call when one of his fights is due in the story: a line and the way marker, once for each fight.</summary>
        private void PollRival()
        {
            if (_readyFor < 8f || !FirstDone || _fighting || Game.Root == null || Game.Root.FreeRoam || !PastPrologue) return;
            int due = RivalRules.Due(Save.Ring, Game.Bonds != null ? Game.Bonds.BestStage() : -1, MoveBook.Known("pet.line"), MoveBook.Known("pet.one"));
            if (due == 0 || (Save.Ring & (RivalCallBit << (due - 1))) != 0 || Busy(true) || CombatDirector.InCombat) return;
            Save.Ring |= RivalCallBit << (due - 1);
            if (Game.Hud != null) Game.Hud.SubtitleAfter(RingRules.KeeperName, RivalCalls[due - 1], 8f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.5f, 0.7f);
            ShowTheWay(false);
            Note("Ilven Sarrow waits at the Proving Ring. Marked on the map.", 6f);
        }

        /// <summary>The boss bar while he fights.</summary>
        internal static bool RivalBar(out CharacterBase boss, out float poise, out string label)
        {
            boss = null;
            poise = 0f;
            label = "";
            RingSystem r = Instance;
            return r != null && r._fighting && r._duel != null && r._duel.Bar(out boss, out poise, out label);
        }

        /// <summary>For the test bot: what the two are doing, and the two themselves.</summary>
        public static string RivalState() { return Instance != null && Instance._duel != null ? Instance._duel.State() : "no rival"; }
        public static CharacterBase RivalMan { get { return Instance != null && Instance._duel != null ? Instance._duel.Man : null; } }
        public static CharacterBase RivalBeast { get { return Instance != null && Instance._duel != null ? Instance._duel.Beast : null; } }
    }
}
