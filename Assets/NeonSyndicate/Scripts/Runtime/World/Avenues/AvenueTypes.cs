using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a small scene beside the street shows. Row is a line of trees, lamps, hedges or banners.</summary>
    public enum AvenueKind
    {
        Market, MasonYard, Prayer, StatueBed, FallenTower, Waiting, Cart, Well, BrokenArch, ColumnRuin, CrystalBreak, TowerRubble,
        TreeRing, StoreYard, BannerGate, Row
    }

    /// <summary>The pieces this system builds itself (everything else comes from the Blender kit).</summary>
    public enum AvenueProp
    {
        None, Stall, Crates, Barrels, Sacks, Bench, Lamp, CrystalLamp, Wall, StoneRing, FlowerBed, Statue, Well, Cart, Shrine, Candles,
        Blocks, Trestle, Hoist, Banner, Slabs, Puddle, Drum, Sign
    }

    /// <summary>One piece of a scene: a kit part or an own piece, where it stands and how much ground it needs.</summary>
    public struct AvenuePiece
    {
        /// <summary>The kit part, or null for an own piece.</summary>
        public string Part, Style;
        /// <summary>Which own piece, when Part is null.</summary>
        public AvenueProp Prop;
        /// <summary>Where it stands and how large it is.</summary>
        public Vector3 At, Scale;
        /// <summary>Turn round the upright axis, then tipping forward and sideways (degrees).</summary>
        public float Yaw, Pitch, Roll;
        /// <summary>The middle of the ground it needs, and its radius.</summary>
        public Vector3 Spot;
        /// <summary>The radius of ground it needs round Spot.</summary>
        public float Room;
        /// <summary>Which variant of an own piece.</summary>
        public int Look;
        /// <summary>True for the piece the scene is about: without it the scene is left out.</summary>
        public bool Main;

        /// <summary>The placement for drawing.</summary>
        public Matrix4x4 Frame { get { return LookStandIn.Frame(At, QMath.Euler(Pitch, Yaw, Roll), Scale); } }
    }

    /// <summary>A place in a scene where a person can sit or work.</summary>
    public struct AvenueSeat
    {
        /// <summary>The spot on the ground.</summary>
        public Vector3 At;
        /// <summary>Where the person looks, and how high the seat is.</summary>
        public float Yaw, Height;
        /// <summary>What the person does here.</summary>
        public LookJob Job;
        /// <summary>What the person holds.</summary>
        public LookTool Tool;
    }

    /// <summary>A lamp point of a scene. Tone 0 is warm, 1 violet, 2 teal.</summary>
    public struct AvenueLamp
    {
        /// <summary>Where the light is.</summary>
        public Vector3 At;
        /// <summary>0 warm, 1 violet, 2 sea green.</summary>
        public int Tone;
    }

    /// <summary>A small composed scene, or a short row beside a street. Its front looks at the street.</summary>
    public sealed class AvenueScene
    {
        /// <summary>Its place in the plan, and the seed of its details.</summary>
        public int Index, Seed;
        /// <summary>What it shows.</summary>
        public AvenueKind Kind;
        /// <summary>The middle on the ground.</summary>
        public Vector3 At;
        /// <summary>The direction its front looks (towards the street).</summary>
        public float Yaw;
        /// <summary>How far its pieces reach from the middle, and how far to the front.</summary>
        public float Radius, Front;
        /// <summary>0 near home, 1 in the city core, 2 in the ring outside.</summary>
        public int Ring;
        /// <summary>Set by the running game: it was built, and people come here.</summary>
        public bool Standing, Lively;
        /// <summary>Everything that stands in it; the main pieces come first.</summary>
        public readonly List<AvenuePiece> Pieces = new List<AvenuePiece>();
        /// <summary>Where a real light can burn at night.</summary>
        public readonly List<AvenueLamp> Lamps = new List<AvenueLamp>();
        /// <summary>Places for people.</summary>
        public readonly List<AvenueSeat> Seats = new List<AvenueSeat>();

        /// <summary>How many copies of kit parts the scene draws.</summary>
        public int Copies { get { int n = 0; for (int i = 0; i < Pieces.Count; i++) if (Pieces[i].Part != null) n++; return n; } }
    }

    /// <summary>A street or a paved way that gets scenes and rows.</summary>
    public sealed class AvenueStreet
    {
        /// <summary>The name of the road or the id of the paved way.</summary>
        public string Name;
        /// <summary>Its middle line.</summary>
        public readonly List<Vector3> Points = new List<Vector3>();
        /// <summary>Half its width.</summary>
        public float Half;
        /// <summary>True for a paved way on foot, false for a road with cars.</summary>
        public bool Paved;
        /// <summary>True for the streets where every spot must have something in sight.</summary>
        public bool Main;
        /// <summary>How near it comes to the home court.</summary>
        public float Home;
    }

    /// <summary>Everything the system places in one city.</summary>
    public sealed class AvenuePlan
    {
        /// <summary>All scenes, then all rows.</summary>
        public readonly List<AvenueScene> Scenes = new List<AvenueScene>();
        /// <summary>The streets and paved ways they stand at.</summary>
        public List<AvenueStreet> Streets = new List<AvenueStreet>();
        /// <summary>Points that something in sight is measured from: the middle of each scene and each spot of a row.</summary>
        public readonly List<Vector3> Anchors = new List<Vector3>();
        /// <summary>Copies of kit parts and own pieces.</summary>
        public int Copies, Props;
        /// <summary>Checked points along the main streets, how many have something near, and how many have no room for anything.</summary>
        public int Points, Covered, NoRoom;
        internal AvenueGround Ground;

        /// <summary>The distance from a point to the nearest scene or row.</summary>
        public float Nearest(Vector3 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < Anchors.Count; i++)
            {
                float x = Anchors[i].x - p.x, z = Anchors[i].z - p.z, d = x * x + z * z;
                if (d < best) best = d;
            }
            return Mathf.Sqrt(best);
        }
    }
}
