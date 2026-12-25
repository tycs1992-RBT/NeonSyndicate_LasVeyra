using UnityEngine;

namespace NeonSyndicate
{
    // THE 17 POWERS AND THEIR HANDS (one clear picture each; the place in the list is the place in Abilities.Spells).
    // Shape, hand and place follow the body gestures of Characters/PowerHands.cs, so the light leaves the hand he really shows.
    //  #  power             family  shape   hand   leaves from             gather  the echo hand
    //  0  Ember Chain       Ember   Grip    right  the fist (a lash)       0.12    three burning fists, one flies from foe to foe (five in a breach)
    //  1  Quartz Ward       Ember   Palm    both   both palms pushed out   0       two great palms stand in front of him as a wall and break
    //  2  Mirage Step       Void    Knife   left   his body (hand cuts)    0       a flat hand stays where he stood and points where he went
    //  3  Static Lance      Storm   Point   right  the fingertip           0.12    a pointing spear hand rides the first metres of the bolt
    //  4  Gravity Well      Void    Claw    right  the open palm           0.12    a big open hand above the well that closes to a grip
    //  5  Glass Sight       Glass   Point   left   drawn at his eyes       0.12    a cupped hand opens from his eyes like a lens
    //  6  Canal Mend        Glass   Cup     both   lifted to his chest     0       two cupped hands of clear water rise from his hips to his chest
    //  7  Roc Call          Storm   Point   right  thrown to the sky       0.12    a talon hand shoots up into the sky (three in a breach)
    //  8  Ghost Frequency   Void    Spread  both   drawn past his face     0       two splayed dark hands sweep apart and down like a veil
    //  9  Drive Sigil       Storm   Fist    right  stamped on the vehicle  0       a fist stamps down onto the vehicle like a seal
    // 10  Sunbolt           Ember   Cup     right  the palm (a throw)      0.12    a burning palm pushes the orb through its first metres
    // 11  Shard Gaze        Ember   Claw    both   both palms (a mouth)    0       two claws open in front of the chest where the beam begins
    // 12  Cinderfall        Ember   Fist    both   torn down from the sky  0.12    a great fist falls from the sky onto the place with the crystal
    // 13  Volt Dash         Storm   Knife   both   his body (chest first)  0       a blade hand of arcs flies ahead along the dash
    // 14  Null Dart         Void    Spread  left   the fingertips (flick)  0.10    a pointing hand flies with the first dart
    // 15  Glass Needles     Glass   Spread  right  the five fingertips     0.10    a hand of spread fingers, palm down, bursts forward as a fan
    // 16  Shardfall Garden  Glass   Palm    right  slapped on the ground   0.12    a great palm comes down from above, the crack runs to the first blade

    /// <summary>Which hand casts a power.</summary>
    public enum PowerHandSide { Right, Left, Both }

    /// <summary>Where a power leaves him.</summary>
    public enum PowerHandPlace
    {
        /// <summary>The open palm, pushed forward.</summary>
        Palm,
        /// <summary>The knuckles of the fist, pushed forward.</summary>
        Fist,
        /// <summary>The tips of the fingers, stretched forward.</summary>
        Fingertips,
        /// <summary>The middle between both palms, in front of the chest.</summary>
        BothPalms,
        /// <summary>Pressed into the ground before his feet.</summary>
        Ground,
        /// <summary>Laid on his own chest.</summary>
        Chest,
        /// <summary>Drawn over his own eyes.</summary>
        Eyes,
        /// <summary>Held or thrown up, above his head.</summary>
        Raised,
        /// <summary>The hand leads, the power is his whole body.</summary>
        Body,
        /// <summary>The vehicle he sits in.</summary>
        Vehicle
    }

    /// <summary>What the echo hand of a power does.</summary>
    public enum PowerEcho
    {
        /// <summary>Flies from the hand along the power.</summary>
        Flies,
        /// <summary>One flies to each of several foes.</summary>
        Chain,
        /// <summary>Stands before him for a moment.</summary>
        Stands,
        /// <summary>Stays behind where he was.</summary>
        StaysBehind,
        /// <summary>Hangs above the place and closes.</summary>
        Closes,
        /// <summary>Is pressed onto him or onto what he sits in.</summary>
        Pressed,
        /// <summary>Sweeps down before him.</summary>
        Sweeps,
        /// <summary>Shoots up into the sky.</summary>
        Rises,
        /// <summary>Falls from the sky onto the place.</summary>
        Falls,
        /// <summary>Comes down onto the ground before his feet.</summary>
        Pounds
    }

    /// <summary>One power's hand: its shape, its side, where the power leaves, how long the light gathers and what the echo hand does.</summary>
    public struct PowerHandLookRow
    {
        public int Power;
        public HandShape Shape;
        public PowerHandSide Side;
        public PowerHandPlace Leave;
        /// <summary>Seconds the light runs into the hand before the power acts. 0: it acts at once (it saves his life or is held).</summary>
        public float Gather;
        public HandShape EchoShape;
        public PowerEcho Echo;
        /// <summary>Length of the echo hand in metres.</summary>
        public float Size;
        /// <summary>Seconds the echo hand lives.</summary>
        public float Seconds;
        /// <summary>The picture in one line, for the debug page and the report.</summary>
        public string Picture;

        public PowerHandLookRow(int power, HandShape shape, PowerHandSide side, PowerHandPlace leave, float gather, HandShape echoShape, PowerEcho echo, float size, float seconds, string picture)
        {
            Power = power; Shape = shape; Side = side; Leave = leave; Gather = gather;
            EchoShape = echoShape; Echo = echo; Size = size; Seconds = seconds; Picture = picture;
        }
    }

    /// <summary>
    /// The hands of the 17 crystal powers, free of the engine: every power begins with its own hand shape and leaves a hand, a
    /// fist or both palms. The rules of the powers (cost, damage, cooldown) are not here and do not change.
    /// </summary>
    public static class PowerHandLook
    {
        /// <summary>The longest the gather may hold a power back (the hit times that the rules know may move by this much).</summary>
        public const float MostGather = 0.12f;
        /// <summary>How much bigger the echo hand of a crowd power is inside a breach.</summary>
        public const float BreachSize = 1.6f;

        private static readonly PowerHandLookRow[] Rows =
        {
            new PowerHandLookRow(CrystalPowerRules.EmberChain, HandShape.Grip, PowerHandSide.Right, PowerHandPlace.Fist, 0.12f, HandShape.Fist, PowerEcho.Chain, 0.8f, 0.16f, "three burning fists, one flies from foe to foe"),
            new PowerHandLookRow(CrystalPowerRules.QuartzWard, HandShape.Palm, PowerHandSide.Both, PowerHandPlace.BothPalms, 0f, HandShape.Palm, PowerEcho.Stands, 1.9f, 0.5f, "two great palms stand in front of him as a wall and break"),
            new PowerHandLookRow(CrystalPowerRules.MirageStep, HandShape.Knife, PowerHandSide.Left, PowerHandPlace.Body, 0f, HandShape.Knife, PowerEcho.StaysBehind, 1.1f, 0.3f, "a flat hand stays where he stood and points where he went"),
            new PowerHandLookRow(CrystalPowerRules.StaticLance, HandShape.Point, PowerHandSide.Right, PowerHandPlace.Fingertips, 0.12f, HandShape.Point, PowerEcho.Flies, 0.9f, 0.15f, "a pointing spear hand rides the first metres of the bolt"),
            new PowerHandLookRow(CrystalPowerRules.GravityWell, HandShape.Claw, PowerHandSide.Right, PowerHandPlace.Palm, 0.12f, HandShape.Claw, PowerEcho.Closes, 3f, 0.6f, "a big open hand above the well that closes to a grip"),
            new PowerHandLookRow(CrystalPowerRules.GlassSight, HandShape.Point, PowerHandSide.Left, PowerHandPlace.Eyes, 0.12f, HandShape.Cup, PowerEcho.Flies, 0.7f, 0.3f, "a cupped hand opens from his eyes like a lens"),
            new PowerHandLookRow(CrystalPowerRules.CanalMend, HandShape.Cup, PowerHandSide.Both, PowerHandPlace.Chest, 0f, HandShape.Cup, PowerEcho.Pressed, 0.6f, 0.3f, "two cupped hands of clear water rise from his hips to his chest"),
            new PowerHandLookRow(CrystalPowerRules.RocCall, HandShape.Point, PowerHandSide.Right, PowerHandPlace.Raised, 0.12f, HandShape.Claw, PowerEcho.Rises, 2.2f, 0.4f, "a talon hand shoots up into the sky"),
            new PowerHandLookRow(CrystalPowerRules.GhostFrequency, HandShape.Spread, PowerHandSide.Both, PowerHandPlace.Eyes, 0f, HandShape.Spread, PowerEcho.Sweeps, 1.1f, 0.35f, "two splayed dark hands sweep apart and down like a veil"),
            new PowerHandLookRow(CrystalPowerRules.DriveSigil, HandShape.Fist, PowerHandSide.Right, PowerHandPlace.Vehicle, 0f, HandShape.Fist, PowerEcho.Pressed, 1.4f, 0.3f, "a fist stamps down onto the vehicle like a seal"),
            new PowerHandLookRow(CrystalPowerRules.Sunbolt, HandShape.Cup, PowerHandSide.Right, PowerHandPlace.Palm, 0.12f, HandShape.Palm, PowerEcho.Flies, 0.8f, 0.15f, "a burning palm pushes the orb through its first metres"),
            new PowerHandLookRow(CrystalPowerRules.ShardGaze, HandShape.Claw, PowerHandSide.Both, PowerHandPlace.BothPalms, 0f, HandShape.Claw, PowerEcho.Stands, 0.6f, 0.3f, "two claws open in front of the chest where the beam begins"),
            new PowerHandLookRow(CrystalPowerRules.Cinderfall, HandShape.Fist, PowerHandSide.Both, PowerHandPlace.Raised, 0.12f, HandShape.Fist, PowerEcho.Falls, 2.6f, CrystalPowerRules.CinderWarn, "a great fist falls from the sky onto the place with the crystal"),
            new PowerHandLookRow(CrystalPowerRules.VoltDash, HandShape.Knife, PowerHandSide.Both, PowerHandPlace.Body, 0f, HandShape.Knife, PowerEcho.Flies, 1f, 0.18f, "a blade hand of arcs flies ahead along the dash"),
            new PowerHandLookRow(CrystalPowerRules.NullDart, HandShape.Spread, PowerHandSide.Left, PowerHandPlace.Fingertips, 0.10f, HandShape.Point, PowerEcho.Flies, 0.6f, 0.15f, "a pointing hand flies with the first dart"),
            new PowerHandLookRow(CrystalPowerRules.GlassNeedles, HandShape.Spread, PowerHandSide.Right, PowerHandPlace.Fingertips, 0.10f, HandShape.Spread, PowerEcho.Flies, 0.9f, 0.15f, "a hand of spread fingers, palm down, bursts forward as a fan"),
            new PowerHandLookRow(CrystalPowerRules.ShardfallGarden, HandShape.Palm, PowerHandSide.Right, PowerHandPlace.Ground, 0.12f, HandShape.Palm, PowerEcho.Pounds, 1.5f, 0.2f, "a great palm comes down from above, the crack runs to the first blade"),
        };

        /// <summary>How many powers have a hand.</summary>
        public static int Count { get { return Rows.Length; } }

        /// <summary>The hand of a power. An unknown power gets the plain palm of Sunbolt.</summary>
        public static PowerHandLookRow Of(int power)
        {
            return power >= 0 && power < Rows.Length ? Rows[power] : Rows[CrystalPowerRules.Sunbolt];
        }

        /// <summary>
        /// Seconds the button press waits while the light runs into the hand. Nothing when the power saves his life or is held,
        /// when he sits in a vehicle (no hands to see) or when a caught attack makes this cast free (it must not run out).
        /// </summary>
        public static float Gather(int power, bool inVehicle, bool caught)
        {
            if (inVehicle || caught || power < 0 || power >= Rows.Length) return 0f;
            return Mathf.Min(Rows[power].Gather, MostGather);
        }

        /// <summary>True for the powers that are made for a crowd: their echo hand grows inside a breach.</summary>
        public static bool ForCrowd(int power)
        {
            return CrystalPowerRules.KindOf(power) == PowerKind.Heavy || power == CrystalPowerRules.EmberChain || power == CrystalPowerRules.QuartzWard;
        }

        /// <summary>The length of the echo hand in metres: bigger in a breach for a crowd power, a little smaller with reduced effects.</summary>
        public static float EchoSize(int power, bool breach, bool calm)
        {
            float size = Of(power).Size;
            if (breach && ForCrowd(power)) size *= BreachSize;
            return calm ? size * 0.8f : size;
        }

        /// <summary>
        /// How many echo hands a power throws: the chain three (five in a breach), the talon one (three in a breach), a wall, a
        /// scoop or a veil of both hands two, every other one. Reduced effects halve the many.
        /// </summary>
        public static int EchoCount(int power, bool breach, bool calm)
        {
            PowerHandLookRow r = Of(power);
            int n = 1;
            if (r.Echo == PowerEcho.Chain) n = breach ? 5 : 3;
            else if (r.Echo == PowerEcho.Rises) n = breach ? 3 : 1;
            else if (r.Side == PowerHandSide.Both && (r.Echo == PowerEcho.Stands || r.Echo == PowerEcho.Pressed || r.Echo == PowerEcho.Sweeps)) n = 2;
            if (calm && n > 2) n = (n + 1) / 2;
            return n;
        }

        /// <summary>True when the power starts at the hand in front of him (a shot, a wave, a beam), so its start point moves there.</summary>
        public static bool Shoots(PowerHandPlace leave)
        {
            return leave == PowerHandPlace.Palm || leave == PowerHandPlace.Fist || leave == PowerHandPlace.Fingertips || leave == PowerHandPlace.BothPalms;
        }

        /// <summary>
        /// Where the hand is when the power leaves it, from his feet, his chest and the way he looks (forward and right are flat
        /// and one metre long). This is the end of the cast pose, so a power can start there in the frame the button is pressed.
        /// </summary>
        public static Vector3 LeavePoint(PowerHandPlace leave, PowerHandSide side, Vector3 feet, Vector3 chest, Vector3 forward, Vector3 right)
        {
            float s = side == PowerHandSide.Right ? 1f : side == PowerHandSide.Left ? -1f : 0f;
            switch (leave)
            {
                case PowerHandPlace.Palm: return chest + right * (0.2f * s) + Vector3.up * 0.1f + forward * 0.62f;
                case PowerHandPlace.Fist: return chest + right * (0.2f * s) + Vector3.up * 0.05f + forward * 0.6f;
                case PowerHandPlace.Fingertips: return chest + right * (0.2f * s) + Vector3.up * 0.12f + forward * 0.72f;
                case PowerHandPlace.BothPalms: return chest + Vector3.up * 0.02f + forward * 0.55f;
                case PowerHandPlace.Ground: return feet + right * (0.18f * s) + forward * 0.55f + Vector3.up * 0.05f;
                case PowerHandPlace.Chest: return chest + right * (-0.05f * s) + forward * 0.16f;
                case PowerHandPlace.Eyes: return chest + Vector3.up * 0.42f + forward * 0.18f;
                case PowerHandPlace.Raised: return chest + right * (0.24f * s) + Vector3.up * 0.72f + forward * 0.22f;
                case PowerHandPlace.Body: return chest + right * (0.15f * s) + forward * 0.5f;
                default: return chest;
            }
        }
    }
}
