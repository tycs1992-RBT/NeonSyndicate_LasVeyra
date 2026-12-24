using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The four kinds of swarmer of a breach. The number is the number of their crystal family.</summary>
    public enum SwarmKind { CinderMite = 0, SparkHound = 1, Grasp = 2, GlassEye = 3 }

    /// <summary>
    /// One swarmer as the drawing sees it. HordeSwarm owns and moves them all; SwarmDraw only reads them. Every share runs
    /// from 0 to 1 unless said otherwise.
    /// </summary>
    public struct SwarmAgent
    {
        /// <summary>The point on the ground under its middle.</summary>
        public Vector3 Pos;
        /// <summary>Its turn in degrees; 0 looks along +z.</summary>
        public float Yaw;
        /// <summary>Metres walked so far, so the feet match the ground. Every swarmer starts at another number.</summary>
        public float Phase;
        /// <summary>A SwarmKind number.</summary>
        public int Kind;
        /// <summary>1 at the moment it is hit, gone after 0.15 seconds.</summary>
        public float Hurt;
        /// <summary>0 on the ground. Runs from 0 to 1 over one leap, dart or grab; 0.5 is the middle of it.</summary>
        public float Leap;
        /// <summary>1 frozen solid, falls to 0 as it thaws.</summary>
        public float Frozen;
        /// <summary>1 burning, falls to 0 as the fire goes out.</summary>
        public float Burn;
        /// <summary>0 alive. Runs from 0 to 1 in 0.7 seconds: the first half it is thrown whole away from the blow, the second half it breaks apart, then it is gone.</summary>
        public float Dying;
        /// <summary>Metres its feet are above the ground (leaping, thrown, floating without weight).</summary>
        public float Lift;
        /// <summary>Runs from 0 to 1 while it winds up its bite, grab or throw.</summary>
        public float Wind;
        /// <summary>Its size, 0.85 to 1.2.</summary>
        public float Size;
        /// <summary>1 while it climbs out of the tear, 0 when all of it is out.</summary>
        public float Rise;
        /// <summary>0 no crystal mark on it, else the family number of the mark plus 1.</summary>
        public int Mark;
        /// <summary>The speed the last blow gave it, for the way its pieces fly.</summary>
        public Vector3 Push;
    }

    /// <summary>
    /// How a swarm body is stored in its mesh. SwarmKit makes the bodies, SwarmDraw and its shader read them, so both keep to
    /// this page. Metres, feet on y = 0, looking along +z, size 1, one part, no picture. The file carries the normals:
    /// rounded on the dark flanks and shells, flat on crystal.
    /// Colour: red = share of grown crystal that glows (0 dark body, 1 crystal), green = shade in the creases (1 open),
    /// blue = small difference of tone (exactly 1 on crystal marks the hottest light: belly, iris rim, palm light, eyes), alpha = number of the shard this face belongs to, divided by 255.
    /// uv0 (four numbers): the middle of that shard, and a random number 0 to 1 of the shard.
    /// uv1 (four numbers): the joint this corner swings about, and the moment in the step when its limb swings (0 to 1).
    /// uv2 (four numbers): how much the limb carries this corner (0 to 1), the part (see Part), the side (-1 left, 1 right,
    /// 0 middle), and how far along the limb the corner is (0 at the joint, 1 at the tip).
    /// </summary>
    public static class SwarmMesh
    {
        /// <summary>How many kinds and how many levels of detail there are (0 near, 1 far), and the most swarmers at once.</summary>
        public const int Kinds = 4, Levels = 2, Most = 64;
        /// <summary>The most triangles of a body near and far, and the distance in metres where the far one takes over.</summary>
        public const int NearTriangles = 540, FarTriangles = 192;
        public const float FarFrom = 18f;
        /// <summary>Seconds a swarmer takes to break apart, and metres of one full step of each kind.</summary>
        public const float DyingSeconds = 0.35f;
        /// <summary>Seconds a killed swarmer flies whole before it breaks, the whole time from the blow until it is gone, and the share of that time it flies.</summary>
        public const float ThrownSeconds = 0.35f, GoneSeconds = ThrownSeconds + DyingSeconds, ThrownShare = ThrownSeconds / GoneSeconds;
        public static readonly float[] Stride = { 0.75f, 1.8f, 1.1f, 2.0f };
        /// <summary>Height of each kind at size 1, and how high above the ground the Glass Eye floats.</summary>
        public static readonly float[] Tall = { 0.85f, 1.15f, 1.0f, 0.9f };
        public const float EyeFloats = 0.95f;
        /// <summary>The radius of the body for steering and for hits.</summary>
        public static readonly float[] Radius = { 0.5f, 0.5f, 0.52f, 0.42f };
        /// <summary>Numbers of the parts in uv2: the body, a leg or finger, a jaw, claw or thumb, the head or iris, loose stones.</summary>
        public const int PartBody = 0, PartLimb = 1, PartJaw = 2, PartHead = 3, PartLoose = 4;
        /// <summary>The soft shade under a floating body: it stays on the ground and fades towards its rim.</summary>
        public const int PartShade = 5;
    }
}
