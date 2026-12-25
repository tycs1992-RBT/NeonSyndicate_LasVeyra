using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a hand power looks like: its family, the rarity of the pair he wears (0 to 5) and whether it plays in a crowd (bigger).</summary>
    public struct HandTone
    {
        public WarFamily Family;
        public int Rarity;
        public bool Crowd;

        public HandTone(WarFamily family, int rarity, bool crowd)
        {
            Family = family;
            Rarity = rarity;
            Crowd = crowd;
        }
    }

    /// <summary>
    /// Crystal light that comes out of a hand: the echo hands (a fist, a palm, a grab of crystal) that every hand power throws, and
    /// the weapon of a style that flashes out of the hand for one blow. Both grow in a moment, hold and break into shards.
    /// </summary>
    public static partial class HandLight
    {
        /// <summary>Forgets everything that belonged to the last scene.</summary>
        public static void ResetStatics() { Reset(); }

        static partial void Reset();

        /// <summary>
        /// Throws an echo hand: it comes out at from, flies to to in the given seconds and breaks there. Facing looks where the fist
        /// or the palm looks, up is the way the fingers of an open hand point. An open hand is led by its middle, a fist by its
        /// wrist. Size is the length of the hand in metres.
        /// </summary>
        public static void Throw(HandShape shape, bool left, Vector3 from, Vector3 to, Quaternion facing, float size, float seconds, HandTone tone)
        {
            Thrown(shape, left, from, to, facing, size, seconds, tone);
        }

        static partial void Thrown(HandShape shape, bool left, Vector3 from, Vector3 to, Quaternion facing, float size, float seconds, HandTone tone);

        /// <summary>An echo hand that somebody leads every frame (Set) until it is let go (Break). Never null; it may draw nothing.</summary>
        public static EchoHand Lead(HandShape shape, bool left, HandTone tone)
        {
            EchoHand hand = null;
            Led(shape, left, tone, ref hand);
            return hand ?? new EchoHand();
        }

        static partial void Led(HandShape shape, bool left, HandTone tone, ref EchoHand hand);

        /// <summary>The weapon of a style flashes out of his right (or left) hand, stays on it for the seconds of the blow and breaks.</summary>
        public static void Style(PlayerController p, ArmKind style, bool left, float seconds, HandTone tone) { Flash(p, style, left, seconds, tone); }

        static partial void Flash(PlayerController p, ArmKind style, bool left, float seconds, HandTone tone);
    }

    /// <summary>One led echo hand.</summary>
    public partial class EchoHand
    {
        /// <summary>True until it broke.</summary>
        public virtual bool Live { get { return false; } }
        /// <summary>Puts it at a place this frame, looking this way, this many metres long; shown 0 to 1 (how far it has grown).</summary>
        public virtual void Set(Vector3 at, Quaternion facing, float size, float shown) { }
        /// <summary>Changes its shape (a claw closes to a grip): a short time means at once, a longer one after it has passed.</summary>
        public virtual void Shape(HandShape shape, float seconds) { }
        /// <summary>It breaks into shards that fly along push.</summary>
        public virtual void Break(Vector3 push) { }
    }
}
