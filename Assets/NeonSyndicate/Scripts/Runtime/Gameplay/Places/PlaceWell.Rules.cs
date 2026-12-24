using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a strike on a socket of the wheel did.</summary>
    public enum WellAnswer { Nothing = 0, Wrong = 1, Lit = 2, Solved = 3 }

    /// <summary>
    /// The rules of the Veilwell, as plain numbers. The wheel lock has four sockets, each with the crystal of one
    /// family; a socket opens when it is struck with the family that beats its crystal. Two crystals are only there in
    /// the Veil, two only outside it. There is no order and no clock, a wrong strike costs nothing, and the still stone
    /// by the hub makes the wheel dark again: it can never lock. Glass makes a mirror stair grow. No engine calls.
    /// </summary>
    public static class PlaceWellRules
    {
        public const int Sockets = 4, AllLit = 15;
        /// <summary>How near a strike must come: to a socket crystal, to the still stone, to a mirror.</summary>
        public const float SocketReach = 1.7f, StillReach = 1.2f, MirrorReach = 1.8f;
        /// <summary>How fast the hub of the wheel carries him (m/s) and how long he must stand on it before it starts.</summary>
        public const float HubSpeed = 6f, HubWait = 0.7f;
        /// <summary>How long a mirror stair takes to grow.</summary>
        public const float GrowSeconds = 1.6f;

        private static readonly WarFamily[] Shown = { WarFamily.Ember, WarFamily.Storm, WarFamily.Glass, WarFamily.Void };
        // Ember beats Glass, Glass beats Storm, Storm beats Void, Void beats Ember (the same wheel as the gauntlet's).
        private static readonly WarFamily[] Opener = { WarFamily.Void, WarFamily.Glass, WarFamily.Ember, WarFamily.Storm };

        /// <summary>The family whose crystal stands in socket i.</summary>
        public static WarFamily SocketFamily(int socket) { return Shown[((socket % Sockets) + Sockets) % Sockets]; }

        /// <summary>The family that opens socket i: the one that beats its crystal.</summary>
        public static WarFamily Wakes(int socket) { return Opener[((socket % Sockets) + Sockets) % Sockets]; }

        /// <summary>True when the crystal of socket i is only there in the Veil (sockets 1 and 3); the other two are only there outside it.</summary>
        public static bool VeilOnly(int socket) { return (socket & 1) == 1; }

        /// <summary>True when the crystal of socket i is there in the world he is in.</summary>
        public static bool There(int socket, bool inner) { return VeilOnly(socket) == inner; }

        /// <summary>
        /// A strike on socket i with a family, in the Veil or outside it. Lit sockets stay lit; an empty socket (its
        /// crystal is in the other world) and a solved wheel answer nothing; the wrong family answers Wrong and changes nothing.
        /// </summary>
        public static WellAnswer Strike(ref int lit, int socket, WarFamily family, bool inner)
        {
            if (socket < 0 || socket >= Sockets || lit == AllLit || !There(socket, inner) || (lit & (1 << socket)) != 0) return WellAnswer.Nothing;
            if (family != Wakes(socket)) return WellAnswer.Wrong;
            lit |= 1 << socket;
            return lit == AllLit ? WellAnswer.Solved : WellAnswer.Lit;
        }

        /// <summary>The still stone: the wheel goes dark, unless it is solved. True when something changed.</summary>
        public static bool Still(ref int lit)
        {
            if (lit == AllLit || lit == 0) return false;
            lit = 0;
            return true;
        }

        /// <summary>True when a family makes a mirror stair grow.</summary>
        public static bool Grows(WarFamily family) { return family == WarFamily.Glass; }

        /// <summary>True when a strike that reaches so far touches a thing of a size.</summary>
        public static bool Reaches(Vector3 strike, float reach, Vector3 thing, float size)
        {
            float r = Mathf.Max(0f, reach) + size;
            return (strike - thing).sqrMagnitude <= r * r;
        }

        /// <summary>
        /// True when the stones should hum: the next thing he can do lies in the other world. Outside at the foot of
        /// the tower that is not there; outside on the wheel while a Veil socket is still dark and no outside socket
        /// is; in the Veil on the wheel floor once both Veil sockets are lit and an outside one is not.
        /// </summary>
        public static bool ShouldShift(Vector3 local, bool inner, int lit)
        {
            if (lit == AllLit || !PlaceWellPlan.InRing(local)) return false;
            bool high = local.y > PlaceWellPlan.WheelFloor - 1f;
            int here = 0, there = 0;
            for (int i = 0; i < Sockets; i++)
            {
                if ((lit & (1 << i)) != 0) continue;
                if (There(i, inner)) here++; else there++;
            }
            if (!inner) return high ? here == 0 && there > 0 : local.y < 3f;
            return high && here == 0 && there > 0;
        }

        /// <summary>How far he clears with a running jump on flat ground (run speed, take-off speed, gravity).</summary>
        public static float JumpReach(float run, float up, float gravity) { return gravity > 0f ? run * 2f * up / gravity : 0f; }
    }
}
