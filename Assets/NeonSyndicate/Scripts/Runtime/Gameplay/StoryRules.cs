using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How a chase or a tail came to its end.</summary>
    public enum ChaseEnd
    {
        /// <summary>It still goes on.</summary>
        None,
        /// <summary>The car reached the place it was driving to.</summary>
        Arrived,
        /// <summary>The driver is dead.</summary>
        DriverDown,
        /// <summary>The driver is no longer in the seat.</summary>
        DriverOut,
        /// <summary>The player sits in the chased car.</summary>
        PlayerInside,
        /// <summary>The car stood still for too long.</summary>
        StoodStill,
        /// <summary>The car lies on its roof or side.</summary>
        Flipped,
        /// <summary>The car moves, but does not get away from one spot (wedged between walls or cars).</summary>
        Wedged
    }

    /// <summary>What can be seen of a chased car in one frame.</summary>
    public struct ChaseSight
    {
        /// <summary>Where the car is.</summary>
        public Vector3 At;
        /// <summary>Its speed in meters per second.</summary>
        public float Speed;
        /// <summary>Flat distance to the place it drives to.</summary>
        public float ToGoal;
        /// <summary>The driver is dead.</summary>
        public bool DriverDown;
        /// <summary>The driver is not in the car.</summary>
        public bool DriverOut;
        /// <summary>The player is in the car.</summary>
        public bool PlayerInside;
        /// <summary>The car is upside down.</summary>
        public bool Flipped;
        /// <summary>False holds the clocks for standing still (a truck only counts as stopped while the player is near).</summary>
        public bool HoldStill;
    }

    /// <summary>
    /// Watches a chased car and says when the chase is over, whatever happened to the car. Without it a van that hangs on a
    /// wall, or a driver shot through the window, would leave the player with a mission step that never ends. Pure maths.
    /// </summary>
    public sealed class ChaseWatch
    {
        /// <summary>This close to its goal the car has arrived.</summary>
        public float ArriveWithin = 25f;
        /// <summary>Standing still means slower than this (meters per second) ...</summary>
        public float StillSpeed = 1f;
        /// <summary>... for this many seconds.</summary>
        public float StillFor = 10f;
        /// <summary>A flipped car counts after this many seconds.</summary>
        public float FlippedFor = 3f;
        /// <summary>A car that did not leave a circle of this radius ...</summary>
        public float WedgedRadius = 12f;
        /// <summary>... for this many seconds is wedged.</summary>
        public float WedgedFor = 25f;

        /// <summary>How the chase ended (None while it goes on). Never changes back.</summary>
        public ChaseEnd End { get; private set; }

        private float _still, _flipped, _around;
        private Vector3 _anchor;
        private bool _placed;

        /// <summary>One frame of the chase.</summary>
        public ChaseEnd Tick(ChaseSight s, float dt)
        {
            if (End != ChaseEnd.None) return End;
            if (s.DriverDown) return End = ChaseEnd.DriverDown;
            if (s.PlayerInside) return End = ChaseEnd.PlayerInside;
            if (s.DriverOut) return End = ChaseEnd.DriverOut;
            if (s.ToGoal < ArriveWithin) return End = ChaseEnd.Arrived;
            _flipped = s.Flipped ? _flipped + dt : 0f;
            if (_flipped >= FlippedFor) return End = ChaseEnd.Flipped;
            if (s.Speed >= StillSpeed) _still = 0f;
            else if (!s.HoldStill) _still += dt;
            if (_still >= StillFor) return End = ChaseEnd.StoodStill;
            if (!_placed || StoryRules.Flat(s.At, _anchor) > WedgedRadius)
            {
                _placed = true;
                _anchor = s.At;
                _around = 0f;
            }
            else if (!s.HoldStill) _around += dt;
            if (_around >= WedgedFor) return End = ChaseEnd.Wedged;
            return ChaseEnd.None;
        }
    }

    /// <summary>
    /// The small decisions of the story missions as plain maths: when a truck counts as stopped, how long a fair timer runs,
    /// when the last foes come to the player, and which part of a mission a new try starts from.
    /// </summary>
    public static class StoryRules
    {
        /// <summary>The least time for the ambulance ride of The Flooded Grid.</summary>
        public const float CanalLeast = 300f;
        /// <summary>The careful driving speed the ambulance time is worked out with (meters per second, about 40 km/h).</summary>
        public const float CanalSpeed = 11f;
        /// <summary>Extra seconds for turning round in the canal and the last corner.</summary>
        public const float CanalSpare = 60f;
        /// <summary>The Red Moth courier drives this long, then he gives up.</summary>
        public const float CourierDrives = 65f;
        /// <summary>The Red Moth courier needs at most this long to reach his car on foot, then he turns and fights.</summary>
        public const float CourierRuns = 20f;
        /// <summary>The chase text shows the distance when the van is further away than this.</summary>
        public const float ShowDistanceFrom = 120f;
        /// <summary>A chased van further away than this is about to be lost.</summary>
        public const float LoseDistance = 330f;
        /// <summary>Seconds out of reach before a chased van is lost.</summary>
        public const float LoseSeconds = 15f;
        /// <summary>At the start of a chase the player gets this long to find a car before anything can be lost.</summary>
        public const float LoseGrace = 25f;

        /// <summary>Flat distance between two points.</summary>
        public static float Flat(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>The length of a road route in meters.</summary>
        public static float Length(IList<Vector3> route)
        {
            float sum = 0f;
            for (int i = 1; route != null && i < route.Count; i++) sum += Flat(route[i - 1], route[i]);
            return sum;
        }

        /// <summary>The way from the canal floor to a door: along the channel to one of its two ends, then the road from there.</summary>
        public static float CanalWay(float siteX, float endX, float roadFromEnd)
        {
            return Mathf.Abs(endX - siteX) + Mathf.Max(0f, roadFromEnd);
        }

        /// <summary>A fair time for the ambulance: never less than five minutes, more when the way is long.</summary>
        public static float CanalSeconds(float meters)
        {
            return Mathf.Max(CanalLeast, meters / CanalSpeed + CanalSpare);
        }

        /// <summary>The clock of a rescue holds while the player is out of the vehicle, or is forced to stand while foes are near.</summary>
        public static bool ClockHolds(bool inVehicle, float speed, bool foesNear)
        {
            return !inVehicle || (speed < 2f && foesNear);
        }

        /// <summary>The tribute wagon is crippled: two runner stones (tires) gone, half its health gone, or nobody left who drives it.</summary>
        public static bool Crippled(int tiresGone, float health01, bool driverGone)
        {
            return driverGone || tiresGone >= 2 || health01 < 0.5f;
        }

        /// <summary>How long the tribute wagon must stand before it counts as stopped.</summary>
        public static float TruckStill(bool crippled)
        {
            return crippled ? 1.5f : 6f;
        }

        /// <summary>
        /// The last foes come to the player when nobody was hurt for a while and they are too far away, or when nobody could
        /// find them for a long time (one may hang on a roof or behind a wall).
        /// </summary>
        public static bool BringFoes(float calmSeconds, float nearestMeters)
        {
            return calmSeconds > 90f || (calmSeconds > 45f && nearestMeters > 70f);
        }

        /// <summary>The chase line under the objective: how far the target is, or that it is about to be lost.</summary>
        public static string ChaseLine(string what, float meters, float lost)
        {
            int m = Mathf.RoundToInt(meters / 10f) * 10;
            if (lost > 0f) return "You are losing " + what + "! " + m + " m away";
            return meters > ShowDistanceFrom ? "Catch up: " + what + " is " + m + " m away" : "";
        }

        /// <summary>The share of the bar under that line (full when close, empty when lost).</summary>
        public static float ChaseBar(float meters, float lost)
        {
            if (lost > 0f) return Mathf.Clamp01(1f - lost / LoseSeconds);
            return Mathf.Clamp01(1f - (meters - ShowDistanceFrom) / (LoseDistance - ShowDistanceFrom));
        }

        /// <summary>The courier of Nocturne Market gives up: driven long enough, or the car can hardly go on.</summary>
        public static bool CourierGivesUp(float drivenSeconds, int tiresGone, float health01, ChaseEnd end)
        {
            return drivenSeconds >= CourierDrives || tiresGone >= 2 || health01 < 0.45f || end != ChaseEnd.None;
        }

        /// <summary>The end of the retry offer ("Press Enter to retry ..."): the last part when there is one, or the whole mission.</summary>
        public static string RetryText(string title, int part)
        {
            return part > 0 ? "from the last part: " + title : title;
        }
    }
}
