using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Becoming one with the pet, in numbers and words. How deep the two blend follows the stage of the pet: a Junior melts into
    /// his gauntlets (the Bond Form), a Senior gives him its arms, its wings or its shell, and with a Master his whole body changes and
    /// he may do it whenever he likes. Pure data and arithmetic, checked offline.
    /// </summary>
    public static class OneRules
    {
        /// <summary>How much larger the whole body is than he is.</summary>
        public const float Grow = 1.2f;

        /// <summary>
        /// How many times his own size he is where there is room: a giant, 3.5 to 4 metres high, the colossus the largest. Under a
        /// roof he is as large as fits, never smaller than Grow.
        /// </summary>
        public static float Size(string archetype)
        {
            return archetype == BondIds.AshWarden ? 2f : archetype == BondIds.VioletWyvern ? 1.86f : archetype == BondIds.QuartzGuide ? 1.84f : 1.78f;
        }

        /// <summary>The height of a body of this size, crown or ears with it, and the size that fits under a roof this high over his feet.</summary>
        public static float Tall(float size) { return 1.98f * size; }
        public static float Fitting(string archetype, float roof) { return Mathf.Clamp((roof - 0.15f) / 1.98f, Grow, Size(archetype)); }

        /// <summary>The camera of a being this large: how far its eye point rises, how much further it stands off and aside than for himself.</summary>
        public static float CameraRise(float size) { return 1.25f * Mathf.Max(0f, size - 1f); }
        public static float CameraBack(float size) { return 0.2f + 0.75f * Mathf.Max(0f, size - 1f); }
        /// <summary>The share of the step back for a crowd that is left while they are one: the giant shall fill the picture.</summary>
        public const float FightBack = 0.45f;
        public static float CameraSide(float size) { return 0.75f * Mathf.Max(0f, size - 1f); }
        /// <summary>Seconds the change takes until the new body stands.</summary>
        public const float ChangeSeconds = 0.55f;
        /// <summary>A full Bond bar holds the whole body this long in a fight; outside one it holds without an end.</summary>
        public const float FightSeconds = 24f;
        /// <summary>In a fight the change needs this much of the Bond bar, and a fight that finds them one leaves them at least this much.</summary>
        public const float Needs = 0.25f, FightLeast = 0.34f;
        /// <summary>What a beaten enemy gives back to the bar while they are one.</summary>
        public const float KillGives = 0.06f;
        /// <summary>Seconds of rest after the bar ran dry, or after a last blow threw them apart.</summary>
        public const float RestDry = 12f, RestBroken = 30f;
        /// <summary>Seconds between two strikes of the pet out of him.</summary>
        public const float StrikeRest = 6f;
        /// <summary>The health he keeps when a last blow throws them apart instead of killing him.</summary>
        public const float BrokenHealth = 0.25f;

        /// <summary>How deep they blend at a stage: 0 not at all, 1 the gauntlets, 2 arms, back and crest, 3 the whole body.</summary>
        public static int Depth(int stage) { return stage >= PetStageRules.Master ? 3 : stage == PetStageRules.Senior ? 2 : stage == PetStageRules.Junior ? 1 : 0; }

        /// <summary>True when they may be one whenever he likes, not only with a full bar in a fight.</summary>
        public static bool AtWill(int stage) { return Depth(stage) == 3; }

        /// <summary>The name of the one being, by the place of the pet in PetBattleRules.Index.</summary>
        public static readonly string[] Names = { "PRISM LORD", "KILN COLOSSUS", "TEMPEST HERALD", "STORMFANG", "DUSK REAVER" };

        private static readonly string[] Texts =
        {
            "Your fists send lances, and crystal wings carry you.",
            "Nothing shakes you. Every heavy blow erupts, and you land like a mountain.",
            "You strike and you are there. Lightning runs on, and the wind carries you.",
            "Faster than anything on legs. You strike and you are there, and a pack of light runs with you.",
            "Your heavy blows drag them in, and dark wings carry you."
        };

        public static string Name(string archetype) { return Names[Mathf.Clamp(PetBattleRules.Index(archetype), 0, Names.Length - 1)]; }
        public static string Text(string archetype) { return Texts[Mathf.Clamp(PetBattleRules.Index(archetype), 0, Texts.Length - 1)]; }

        /// <summary>What the gauntlets are worth while they are one.</summary>
        public static float Power(int stage) { int d = Depth(stage); return d == 3 ? 1.6f : d == 2 ? 1.35f : PetBattleRules.FormPower; }

        /// <summary>How much farther his blows reach with the arms of a grown pet.</summary>
        public static float Reach(int depth) { return depth >= 3 ? 1.65f : depth == 2 ? 1.12f : 1f; }

        /// <summary>The share of a hit the whole body lets through. Hob is a fortress.</summary>
        public static float Takes(string archetype) { return archetype == BondIds.AshWarden ? 0.35f : 0.7f; }

        /// <summary>How much faster he runs as the whole body.</summary>
        public static float Run(string archetype)
        {
            return archetype == BondIds.NeonJackal ? 1.55f : archetype == BondIds.AshWarden ? 1.12f : 1.28f;
        }

        /// <summary>How much faster his Surge gets as the whole body (nothing on legs beats the jackal).</summary>
        public static float Surge(string archetype) { return archetype == BondIds.NeonJackal ? 1.3f : 1f; }

        /// <summary>Metres his jump reaches as the whole body (his own is about 0.7).</summary>
        public static float JumpHeight(string archetype)
        {
            return archetype == BondIds.NeonJackal ? 4.2f : archetype == BondIds.AshWarden ? 3f : 3.2f;
        }

        /// <summary>Metres a second forward a jump at a run gets on top (the jackal and the warden leap far).</summary>
        public static float JumpAhead(string archetype)
        {
            return archetype == BondIds.NeonJackal ? 7f : archetype == BondIds.AshWarden ? 4.5f : 2f;
        }

        /// <summary>The speed upwards that reaches a height against his gravity.</summary>
        public static float JumpSpeed(string archetype) { return Mathf.Sqrt(2f * 19.6f * JumpHeight(archetype)); }

        /// <summary>True when the whole body has wings that carry it: one more press of jump in the air.</summary>
        public static bool Flies(string archetype) { return PetRideRules.Flies(archetype); }

        /// <summary>How much faster than his own flight the wings carry him.</summary>
        public static float FlySpeed(string archetype) { return Flies(archetype) ? 1.28f : 1f; }

        /// <summary>A landing from this fall speed on throws up a ring (metres a second); the warden needs much less.</summary>
        public static float LandsHard(string archetype) { return archetype == BondIds.AshWarden ? 8f : 16f; }

        /// <summary>What a landing ring is worth, in blows of the pet.</summary>
        public static float LandWorth(string archetype, float fall)
        {
            return (archetype == BondIds.AshWarden ? 1.6f : 1f) * Mathf.Lerp(0.8f, 1.8f, Mathf.InverseLerp(LandsHard(archetype), 34f, fall));
        }

        /// <summary>The bar after one frame. Outside a fight it stands still.</summary>
        public static float Drain(float bar, float dt, bool fight) { return fight ? Mathf.Max(0f, bar - dt / FightSeconds) : bar; }

        /// <summary>The bar when a fight begins (or he changes in one): never less than a short fight needs.</summary>
        public static float Begins(float bar) { return Mathf.Max(bar, FightLeast); }

        /// <summary>May he change now? Outside a fight always, in a fight with a quarter of the bar.</summary>
        public static bool Enough(float bar, bool fight) { return !fight || bar >= Needs; }

        /// <summary>The size of the body while it changes (0 to 1): it starts at his own size, runs a little past the new one and settles.</summary>
        public static float Growing(float t) { return Growing(t, Grow); }

        /// <summary>The same for a body that ends at another size.</summary>
        public static float Growing(float t, float size)
        {
            float k = Mathf.Clamp01(t), s = 1f - k;
            float back = 1f - s * s * s * (1f + 2.6f * k);
            return Mathf.LerpUnclamped(1f, size, back + 0.35f * Mathf.Sin(k * Mathf.PI) * k);
        }
    }
}
