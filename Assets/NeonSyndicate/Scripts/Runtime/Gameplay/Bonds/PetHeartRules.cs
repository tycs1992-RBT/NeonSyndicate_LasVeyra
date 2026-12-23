using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Why a pet does not join a mark right now.</summary>
    public enum LinkBlock
    {
        /// <summary>Nothing: it dives.</summary>
        None,
        /// <summary>No pet is out.</summary>
        NoPet,
        /// <summary>Malik is dead, driving or knocked down.</summary>
        PlayerBusy,
        /// <summary>The pet rests, is hurt or was not rescued yet.</summary>
        Asleep,
        /// <summary>The pet is one with the bike.</summary>
        Fused,
        /// <summary>The pet is in the middle of another attack.</summary>
        Busy,
        /// <summary>Malik sneaks.</summary>
        Sneaking,
        /// <summary>Malik carries somebody or something.</summary>
        Carrying,
        /// <summary>The pet is too far from Malik.</summary>
        TooFar,
        /// <summary>The enemy is too far from the pet.</summary>
        TargetTooFar,
        /// <summary>The enemy carries no mark.</summary>
        NoMark,
        /// <summary>Mark and heart are of the same crystal: nothing to fuse.</summary>
        SameFamily,
        /// <summary>The last Link Strike was a moment ago.</summary>
        Recharging
    }

    /// <summary>Everything the link rule looks at, as plain values.</summary>
    public struct LinkCheck
    {
        /// <summary>A bonded pet stands in the world (not hidden, not on its way).</summary>
        public bool HasPet;
        /// <summary>The bond state (CompanionState) of the pet.</summary>
        public int State;
        /// <summary>Malik is dead, on a vehicle or knocked down.</summary>
        public bool PlayerBusy;
        /// <summary>The pet is already doing an assist.</summary>
        public bool PetBusy;
        /// <summary>Malik is crouched: the pet stays quiet with him.</summary>
        public bool Sneaking;
        /// <summary>Malik carries somebody or something.</summary>
        public bool Carrying;
        /// <summary>Metres between Malik and the pet.</summary>
        public float PetDistance;
        /// <summary>Metres between the pet and the marked enemy.</summary>
        public float TargetDistance;
        /// <summary>The mark Malik's power left.</summary>
        public ResonanceState Mark;
        /// <summary>The heart the pet carries.</summary>
        public WarFamily Heart;
        /// <summary>Seconds until the next link is ready.</summary>
        public float Cooldown;
    }

    /// <summary>
    /// The crystal hearts of the pets and the link between Malik and his pet, in one engine-free place (tested offline):
    /// which heart a pet has from birth, how hearts are written into the save (CompanionRecord.Aspects, "heart:ember" and
    /// "owned:ember"), which mark a heart leaves, its colours, what a new heart costs, when a Link Strike may start, how the
    /// link meter fills and how a wild animal can be calmed.
    /// </summary>
    public static class PetHeartRules
    {
        /// <summary>Ember, Storm, Void and Glass.</summary>
        public const int Families = 4;
        /// <summary>Save entry of the heart a pet carries ("heart:ember").</summary>
        public const string HeartPrefix = "heart:";
        /// <summary>Save entry of a heart that was won ("owned:ember").</summary>
        public const string OwnedPrefix = "owned:";

        /// <summary>Holding the assist button this long opens the heart wheel. Shorter is a tap: the assist.</summary>
        public const float HoldSeconds = 0.35f;
        /// <summary>Time runs at this speed while the heart wheel is open (the weapon wheel uses the same).</summary>
        public const float WheelTime = 0.2f;

        /// <summary>Seconds between two Link Strikes.</summary>
        public const float LinkCooldown = 12f;
        /// <summary>The pet joins when it is this close to Malik.</summary>
        public const float LinkRange = 18f;
        /// <summary>The longest dive a pet makes at a marked enemy.</summary>
        public const float LinkReach = 24f;
        /// <summary>The pet has to hit within this time after the mark.</summary>
        public const float LinkSeconds = 1.5f;
        /// <summary>Metres a leap covers for an ordinary assist; farther targets get the old ranged strike.</summary>
        public const float LeapReach = 14f;

        /// <summary>What a power of Malik that marks an enemy adds to the link meter.</summary>
        public const float MarkFill = 0.08f;
        /// <summary>What a Resonance Burst adds.</summary>
        public const float BurstFill = 0.14f;
        /// <summary>What a pet attack on the button adds.</summary>
        public const float AssistFill = 0.22f;
        /// <summary>What a Link Strike adds.</summary>
        public const float LinkFill = 0.18f;

        /// <summary>Malik and the pet strike together: reach of the blow in metres.</summary>
        public const float FinisherRadius = 7f;
        /// <summary>An enemy this close (or aimed at) is enough to start the finisher.</summary>
        public const float FinisherReach = 16f;

        /// <summary>Ember: how long the enemy burns.</summary>
        public const float BurnSeconds = 3f;
        /// <summary>Storm: how far the lightning jumps.</summary>
        public const float JumpRadius = 7f;
        /// <summary>Storm: the part of the bite the second enemy takes.</summary>
        public const float JumpShare = 0.6f;
        /// <summary>Void: how far the enemy is dragged toward Malik.</summary>
        public const float PullMetres = 1.6f;
        /// <summary>Glass: the speed that is left to the enemy.</summary>
        public const float SlowFactor = 0.55f;
        /// <summary>Glass: how long the frost lasts.</summary>
        public const float SlowSeconds = 3f;

        /// <summary>A wild animal can be calmed below this share of its health.</summary>
        public const float TameHealth = 0.34f;
        /// <summary>The prompt shows this close to the animal.</summary>
        public const float TameRange = 3f;
        /// <summary>How long the offer takes.</summary>
        public const float TameSeconds = 2f;

        // ------------------------------------------------------------------ names and marks

        /// <summary>The word a family is saved and looked up under ("ember", "storm", "void", "glass").</summary>
        public static string Word(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return "ember";
                case WarFamily.Storm: return "storm";
                case WarFamily.Void: return "void";
                default: return "glass";
            }
        }

        /// <summary>The name players read.</summary>
        public static string Title(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return "Ember";
                case WarFamily.Storm: return "Storm";
                case WarFamily.Void: return "Void";
                default: return "Glass";
            }
        }

        /// <summary>The name with its article, for a sentence ("an Ember", "a Storm").</summary>
        public static string Named(WarFamily f) { return (f == WarFamily.Ember ? "an " : "a ") + Title(f); }

        /// <summary>One short line: what the heart does to an enemy.</summary>
        public static string Effect(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return "Sets the enemy on fire.";
                case WarFamily.Storm: return "Lightning jumps to a second enemy.";
                case WarFamily.Void: return "Pulls the enemy a step closer.";
                default: return "Frost slows the enemy down.";
            }
        }

        /// <summary>Reads a family word. False for anything else.</summary>
        public static bool TryWord(string word, out WarFamily f)
        {
            for (int i = 0; i < Families; i++)
                if (Word((WarFamily)i) == word)
                {
                    f = (WarFamily)i;
                    return true;
                }
            f = WarFamily.Ember;
            return false;
        }

        /// <summary>The mark a heart leaves on the enemy the pet strikes.</summary>
        public static ResonanceState MarkOf(WarFamily f) { return (ResonanceState)((int)f + 1); }

        /// <summary>The family behind a mark. False when there is no mark.</summary>
        public static bool FamilyOf(ResonanceState mark, out WarFamily f)
        {
            int i = (int)mark - 1;
            bool ok = i >= 0 && i < Families;
            f = ok ? (WarFamily)i : WarFamily.Ember;
            return ok;
        }

        /// <summary>The name of the mark a heart leaves, as the HUD writes it.</summary>
        public static string MarkName(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return "Kindled";
                case WarFamily.Storm: return "Stormlit";
                case WarFamily.Void: return "Unmoored";
                default: return "Glassbound";
            }
        }

        // ------------------------------------------------------------------ the heart in the save

        /// <summary>The heart a pet is born with: Glint is Glass, Hob is Ember, Skein is Storm.</summary>
        public static WarFamily Natural(string archetype)
        {
            switch (archetype)
            {
                case BondIds.AshWarden: return WarFamily.Ember;
                case BondIds.StormSkimmer: return WarFamily.Storm;
                case BondIds.NeonJackal: return WarFamily.Storm;
                case BondIds.VioletWyvern: return WarFamily.Void;
                default: return WarFamily.Glass;
            }
        }

        /// <summary>The heart a pet carries now. Without a saved one it is the heart it was born with.</summary>
        public static WarFamily HeartOf(string archetype, IList<string> aspects)
        {
            WarFamily f;
            if (aspects != null)
                for (int i = aspects.Count - 1; i >= 0; i--)
                    if (Read(aspects[i], HeartPrefix, out f)) return f;
            return Natural(archetype);
        }

        /// <summary>Writes the heart a pet carries (one entry, never two). True when something changed.</summary>
        public static bool SetHeart(List<string> aspects, WarFamily f)
        {
            if (aspects == null) return false;
            string want = HeartPrefix + Word(f);
            int found = 0;
            bool same = false;
            for (int i = 0; i < aspects.Count; i++)
                if (aspects[i] != null && aspects[i].StartsWith(HeartPrefix, System.StringComparison.Ordinal))
                {
                    found++;
                    same = aspects[i] == want;
                }
            if (found == 1 && same) return false;
            for (int i = aspects.Count - 1; i >= 0; i--)
                if (aspects[i] != null && aspects[i].StartsWith(HeartPrefix, System.StringComparison.Ordinal)) aspects.RemoveAt(i);
            aspects.Add(want);
            return true;
        }

        /// <summary>True when this pet's own list says the heart was won.</summary>
        public static bool HasOwned(IList<string> aspects, WarFamily f)
        {
            if (aspects == null) return false;
            for (int i = 0; i < aspects.Count; i++) if (Is(aspects[i], OwnedPrefix, Word(f))) return true;
            return false;
        }

        /// <summary>Writes a won heart (once). True when it is new.</summary>
        public static bool AddOwned(List<string> aspects, WarFamily f)
        {
            if (aspects == null || HasOwned(aspects, f)) return false;
            aspects.Add(OwnedPrefix + Word(f));
            return true;
        }

        /// <summary>A pet may carry a heart that is its own, that was won, or any heart in Free Roam.</summary>
        public static bool MayCarry(string archetype, bool won, WarFamily f, bool freeRoam)
        {
            return freeRoam || won || Natural(archetype) == f;
        }

        private static bool Read(string entry, string prefix, out WarFamily f)
        {
            for (int i = 0; i < Families; i++)
                if (Is(entry, prefix, Word((WarFamily)i)))
                {
                    f = (WarFamily)i;
                    return true;
                }
            f = WarFamily.Ember;
            return false;
        }

        /// <summary>True when the entry is exactly prefix and word. Makes no new text: the HUD asks many times a second.</summary>
        private static bool Is(string entry, string prefix, string word)
        {
            return entry != null && entry.Length == prefix.Length + word.Length && string.CompareOrdinal(entry, 0, prefix, 0, prefix.Length) == 0
                && string.CompareOrdinal(entry, prefix.Length, word, 0, word.Length) == 0;
        }

        // ------------------------------------------------------------------ what a heart costs

        /// <summary>The material that carries a family (existing materials, no new currency).</summary>
        public static string CostMaterial(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return "ember_crystal";
                case WarFamily.Storm: return "core_volt";
                case WarFamily.Void: return "rift_shard";
                default: return "glass_chitin";
            }
        }

        /// <summary>How many of the family's material a heart takes (the rarer it is, the fewer).</summary>
        public static int CostCount(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return 3;
                case WarFamily.Storm: return 1;
                case WarFamily.Void: return 2;
                default: return 8;
            }
        }

        /// <summary>The common material every heart takes on top.</summary>
        public const string BaseMaterial = "shard_chunk";
        /// <summary>How many of the common material.</summary>
        public const int BaseCount = 4;

        // ------------------------------------------------------------------ colours

        /// <summary>The colour of a heart's crystals and light.</summary>
        public static Color Crystal(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1.00f, 0.30f, 0.07f);
                case WarFamily.Storm: return new Color(0.16f, 0.86f, 0.95f);
                case WarFamily.Void: return new Color(0.46f, 0.16f, 0.95f);
                default: return new Color(0.80f, 0.94f, 1.00f);
            }
        }

        /// <summary>A readable version for text and bars (Void is lifted so it can be read on black).</summary>
        public static Color Ink(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1.00f, 0.50f, 0.20f);
                case WarFamily.Storm: return new Color(0.36f, 0.90f, 1.00f);
                case WarFamily.Void: return new Color(0.74f, 0.50f, 1.00f);
                default: return new Color(0.82f, 0.95f, 1.00f);
            }
        }

        /// <summary>The colour the hide drifts to under a heart: charcoal, deep teal, near black violet, ice.</summary>
        public static Color Hide(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(0.23f, 0.17f, 0.14f);
                case WarFamily.Storm: return new Color(0.16f, 0.34f, 0.40f);
                case WarFamily.Void: return new Color(0.11f, 0.09f, 0.15f);
                default: return new Color(0.70f, 0.82f, 0.90f);
            }
        }

        /// <summary>How far the hide follows the heart. The warden keeps its stone shell; only dark and ice reach it more.</summary>
        public static float HideShare(string archetype, WarFamily f)
        {
            switch (archetype)
            {
                case BondIds.AshWarden: return f == WarFamily.Void || f == WarFamily.Glass ? 0.6f : 0.35f;
                case BondIds.StormSkimmer: return 0.6f;
                // The jackal stays black with every heart; only frost whitens its fur.
                case BondIds.NeonJackal: return f == WarFamily.Glass ? 0.7f : 0.2f;
                case BondIds.VioletWyvern: return 0.7f;
                default: return 0.85f;
            }
        }

        // ------------------------------------------------------------------ the link

        /// <summary>May the pet dive at an enemy Malik has just marked? The first reason against it, or None.</summary>
        public static LinkBlock Link(LinkCheck c)
        {
            if (!c.HasPet) return LinkBlock.NoPet;
            if (c.State == (int)CompanionState.Fused) return LinkBlock.Fused;
            if (c.State == (int)CompanionState.Resting || c.State == (int)CompanionState.Downed || c.State == (int)CompanionState.Rescue) return LinkBlock.Asleep;
            if (c.PlayerBusy) return LinkBlock.PlayerBusy;
            if (c.PetBusy || c.State == (int)CompanionState.Assisting) return LinkBlock.Busy;
            if (c.Sneaking) return LinkBlock.Sneaking;
            if (c.Carrying) return LinkBlock.Carrying;
            if (c.PetDistance > LinkRange) return LinkBlock.TooFar;
            if (c.TargetDistance > LinkReach) return LinkBlock.TargetTooFar;
            WarFamily mark;
            if (!FamilyOf(c.Mark, out mark)) return LinkBlock.NoMark;
            if (mark == c.Heart) return LinkBlock.SameFamily;
            return c.Cooldown > 0f ? LinkBlock.Recharging : LinkBlock.None;
        }

        /// <summary>The ring at the pet panel: 0 just used, 1 ready.</summary>
        public static float RingFill(float cooldownLeft) { return 1f - Mathf.Clamp01(cooldownLeft / LinkCooldown); }

        /// <summary>The meter after something filled it.</summary>
        public static float Fill(float meter, float add) { return Mathf.Clamp01(meter + Mathf.Max(0f, add)); }

        /// <summary>A full meter: the next press of the assist button is the finisher.</summary>
        public static bool Full(float meter) { return meter >= 0.999f; }

        /// <summary>How long a leap takes. Short hops are quick, a long dive still lands inside the link window.</summary>
        public static float LeapSeconds(float metres) { return Mathf.Clamp(0.30f + Mathf.Max(0f, metres) * 0.035f, 0.35f, 0.95f); }

        /// <summary>How high a leap rises over its line.</summary>
        public static float LeapHeight(float metres) { return Mathf.Clamp(0.45f + metres * 0.09f, 0.5f, 1.7f); }

        /// <summary>Damage of a Link Strike or of the finisher for a pet of this strength (rank power times tuning power).</summary>
        public static float LinkDamage(float petPower, bool finisher) { return (finisher ? 130f : 48f) * Mathf.Clamp(petPower, 1f, 3f); }

        /// <summary>The part of the finisher that reaches someone this far from its centre.</summary>
        public static float FinisherShare(float metres)
        {
            if (metres > FinisherRadius) return 0f;
            return Mathf.Lerp(0.85f, 0.4f, Mathf.Clamp01(metres / FinisherRadius));
        }

        /// <summary>Which of the four hearts a direction points at (up Ember, right Storm, down Void, left Glass), -1 near the middle.</summary>
        public static int WheelIndex(Vector2 v, float dead)
        {
            if (v.magnitude < dead) return -1;
            float ang = Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
            return Mathf.RoundToInt(Mathf.Repeat(ang, 360f) / 90f) % Families;
        }

        // ------------------------------------------------------------------ calming a wild animal

        /// <summary>True when a wild animal can be offered a bond crystal: weak, alive, an ordinary one of a kind that bonds.</summary>
        public static bool CanTame(string species, float health01, bool alive, bool elite, bool boss, bool alreadyBonded)
        {
            if (!alive || elite || boss || alreadyBonded) return false;
            return Tameable(species) && health01 > 0f && health01 < TameHealth;
        }

        /// <summary>The wild kinds that can become a pet.</summary>
        public static bool Tameable(string species) { return species == "neon_jackal" || species == "violet_wyvern"; }

        /// <summary>Progress of the offer: it only grows while nothing interrupts it, and starts again from zero after that.</summary>
        public static float TameProgress(float progress, float dt, bool holding, bool hit, float distance)
        {
            if (!holding || hit || distance > TameRange + 0.6f) return 0f;
            return Mathf.Clamp01(progress + Mathf.Max(0f, dt) / TameSeconds);
        }
    }

    /// <summary>
    /// Tells a tap of the assist button from a hold: a tap counts when the button comes up early, a hold opens the wheel
    /// and letting go closes it. Plain values, tested offline.
    /// </summary>
    public struct PetPress
    {
        /// <summary>What happened this frame.</summary>
        public enum Result { None, Tap, Open, Close }

        private bool _down;
        private float _time;

        /// <summary>True while the wheel is open.</summary>
        public bool Open { get; private set; }

        /// <summary>0 to 1: how much of the hold is done.</summary>
        public float Progress { get { return _down && !Open ? Mathf.Clamp01(_time / PetHeartRules.HoldSeconds) : 0f; } }

        /// <summary>One frame of the button. dt is real time, not slowed time.</summary>
        public Result Update(bool pressed, bool held, float dt)
        {
            if (!_down)
            {
                if (!pressed) return Result.None;
                _down = true;
                _time = 0f;
                // A press and release inside one frame is still a tap.
                if (held) return Result.None;
                _down = false;
                return Result.Tap;
            }
            if (!held)
            {
                bool was = Open;
                Reset();
                return was ? Result.Close : Result.Tap;
            }
            _time += Mathf.Max(0f, dt);
            if (Open || _time < PetHeartRules.HoldSeconds) return Result.None;
            Open = true;
            return Result.Open;
        }

        /// <summary>Forgets the press (a menu opened, Malik died). Nothing is triggered.</summary>
        public void Reset()
        {
            _down = false;
            _time = 0f;
            Open = false;
        }
    }
}
