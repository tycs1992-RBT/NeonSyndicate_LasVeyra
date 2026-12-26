using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What leaves his hands: the pictures and sounds of the ten hand moves in the four families. The rules (who is hit, when, how
    /// hard) stand in ArmWeapons.Hands and PlayerCombat; this class only shows. Every call is safe at any time and costs nothing
    /// when its picture is missing. The fist moves are drawn in HandFx.Fists.cs, the open hand moves in HandFx.Palms.cs.
    /// </summary>
    public static partial class HandFx
    {
        /// <summary>Forgets everything that belonged to the last scene.</summary>
        public static void ResetStatics()
        {
            ResetFists();
            ResetPalms();
            HandLight.ResetStatics();
        }

        static partial void ResetFists();
        static partial void ResetPalms();

        // ------------------------------------------------------------------ the fists (moves 1, 3, 4, 5, 6)

        /// <summary>One hit of the fist chain: crystal bursts from the knuckles as far as the hit reaches. Power 0.5 light, 1 the end of the chain.</summary>
        public static void Punch(Vector3 fist, Vector3 ahead, float reach, bool left, HandTone tone, float power) { HandLight.GlowHit(); DrawPunch(fist, ahead, reach, left, tone, power); }
        static partial void DrawPunch(Vector3 fist, Vector3 ahead, float reach, bool left, HandTone tone, float power);

        /// <summary>Every frame while the charged fist gathers its light (share 0 to 1).</summary>
        public static void Gather(Vector3 fist, HandTone tone, float share) { HandLight.GlowCharge(share); DrawGather(fist, tone, share); }
        static partial void DrawGather(Vector3 fist, HandTone tone, float share);

        /// <summary>The charged fist lets go: a fist as big as he is and a shockwave that runs along the ground as far as reach.</summary>
        public static void Charged(Vector3 fist, Vector3 ahead, float reach, HandTone tone, float charge) { HandLight.GlowHit(); DrawCharged(fist, ahead, reach, tone, charge); }
        static partial void DrawCharged(Vector3 fist, Vector3 ahead, float reach, HandTone tone, float charge);

        /// <summary>He lands fist first: crystal rises in a ring as wide as the radius.</summary>
        public static void Pound(Vector3 ground, float radius, HandTone tone, float power) { HandLight.GlowHit(); DrawPound(ground, radius, tone, power); }
        static partial void DrawPound(Vector3 ground, float radius, HandTone tone, float power);

        /// <summary>The uppercut: something of the family lifts them from the ground to this height.</summary>
        public static void Rise(Vector3 ground, Vector3 ahead, HandTone tone, float height) { HandLight.GlowHit(); DrawRise(ground, ahead, tone, height); }
        static partial void DrawRise(Vector3 ground, Vector3 ahead, HandTone tone, float height);

        /// <summary>The slam that ends the uppercut: he drives them into the ground.</summary>
        public static void Slam(Vector3 ground, float radius, HandTone tone) { HandLight.GlowHit(); DrawSlam(ground, radius, tone); }
        static partial void DrawSlam(Vector3 ground, float radius, HandTone tone);

        /// <summary>He flies fist first for these seconds, a trail behind him.</summary>
        public static void Dash(PlayerController p, Vector3 ahead, float seconds, HandTone tone) { HandLight.GlowMove(); DrawDash(p, ahead, seconds, tone); }
        static partial void DrawDash(PlayerController p, Vector3 ahead, float seconds, HandTone tone);

        // ------------------------------------------------------------------ the open hands (moves 2, 7, 8, 9, 10)

        /// <summary>The palm blast: an open palm flies from his hand and arrives after the seconds; struck says whether something stands there.</summary>
        public static void Palm(Vector3 palm, Vector3 to, bool left, float seconds, bool struck, HandTone tone) { HandLight.GlowHit(); DrawPalm(palm, to, left, seconds, struck, tone); }
        static partial void DrawPalm(Vector3 palm, Vector3 to, bool left, float seconds, bool struck, HandTone tone);

        /// <summary>The volley: count shards leave the five fingertips (fingers) and arrive at their ends after the seconds.</summary>
        public static void Volley(Vector3[] fingers, Vector3[] ends, int count, float seconds, bool left, HandTone tone) { HandLight.GlowHit(); DrawVolley(fingers, ends, count, seconds, left, tone); }
        static partial void DrawVolley(Vector3[] fingers, Vector3[] ends, int count, float seconds, bool left, HandTone tone);

        /// <summary>The clap: both hands meet and a wave runs ahead (halfAngle to both sides) as far as the radius in these seconds. Great is the big one.</summary>
        public static void Clap(Vector3 hands, Vector3 ahead, float radius, float halfAngle, float seconds, bool great, HandTone tone) { HandLight.GlowHit(); DrawClap(hands, ahead, radius, halfAngle, seconds, great, tone); }
        static partial void DrawClap(Vector3 hands, Vector3 ahead, float radius, float halfAngle, float seconds, bool great, HandTone tone);

        /// <summary>The beam of both palms. Never null; lead it with Set every frame and end it with Off.</summary>
        public static HandBeam Beam(HandTone tone)
        {
            HandLight.GlowMove();
            HandBeam b = null;
            MakeBeam(tone, ref b);
            return b ?? new HandBeam();
        }
        static partial void MakeBeam(HandTone tone, ref HandBeam beam);

        /// <summary>The giant hand. Never null; Reach, then Hold every frame, then Throw or Drop.</summary>
        public static GiantHand Grab(HandTone tone)
        {
            HandLight.GlowMove();
            GiantHand g = null;
            MakeGrab(tone, ref g);
            return g ?? new GiantHand();
        }
        static partial void MakeGrab(HandTone tone, ref GiantHand hand);
    }

    /// <summary>The beam of both palms, led every frame.</summary>
    public partial class HandBeam
    {
        /// <summary>The two palms, where it ends, whether it burns on something there, and how strong it is (0 to 1, grows while it is held).</summary>
        public virtual void Set(Vector3 right, Vector3 left, Vector3 end, bool struck, float power) { }
        /// <summary>It ends; burst: with the family's last word at its end.</summary>
        public virtual void Off(bool burst) { }
    }

    /// <summary>The giant crystal hand that grabs a staggered enemy.</summary>
    public partial class GiantHand
    {
        /// <summary>It grows beside him and closes around the body within the seconds.</summary>
        public virtual void Reach(Vector3 from, Transform body, float bodyHeight, float seconds) { }
        /// <summary>It holds him here this frame (the middle of the grip), looking this way.</summary>
        public virtual void Hold(Vector3 at, Quaternion facing) { }
        /// <summary>It flings him with this speed, opens and breaks.</summary>
        public virtual void Throw(Vector3 velocity) { }
        /// <summary>It lets go and breaks where it is.</summary>
        public virtual void Drop() { }
    }
}
