using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How the one small moving part of an Artifact moves.</summary>
    public enum ArtifactMove
    {
        /// <summary>Turns round its axis, Speed degrees a second.</summary>
        Spin,
        /// <summary>Swells and sinks like a heart, Speed beats a second.</summary>
        Beat,
        /// <summary>Looks from side to side, Speed degrees to each side.</summary>
        Sway
    }

    /// <summary>The numbers of one Artifact model, as tools/look/blender/kit_relics.py printed them.</summary>
    public readonly struct ArtifactRow
    {
        /// <summary>0 Ember, 1 Storm, 2 Void, 3 Glass.</summary>
        public readonly int Family;
        /// <summary>The middle of the model and its largest side, in the units of the kit part.</summary>
        public readonly Vector3 Mid;
        public readonly float Span;
        /// <summary>Where the moving part hangs and the axis it moves round.</summary>
        public readonly Vector3 Pivot, Axis;
        public readonly ArtifactMove Move;
        public readonly float Speed;

        public ArtifactRow(int family, Vector3 mid, float span, Vector3 pivot, Vector3 axis, ArtifactMove move, float speed)
        {
            Family = family; Mid = mid; Span = span; Pivot = pivot; Axis = axis; Move = move; Speed = speed;
        }
    }

    /// <summary>The fixed facts of the twelve Artifacts that the models and the Reliquary share. Plain data, no engine calls.</summary>
    public static class ArtifactTable
    {
        public const int Count = 12;

        public static readonly string[] Names =
        {
            "Kiln Heart", "Choir Lens", "Tide Knot", "Stormcage Key", "Rime Mirror", "Veil Compass",
            "Brannoch's Knuckle", "Horde Crown", "Reader's Eye", "Harvest Sickle", "Deepcoil Scale", "Keepbreaker Sigil"
        };

        /// <summary>One line for each on where it is said to lie (the same words are cut into its plinth).</summary>
        public static readonly string[] Lies =
        {
            "Said to burn in the Cinderthroat Kiln, west in the Redspire.",
            "Said to hang in the Hanging Choir, high over the canal.",
            "Said to lie in the Tidegrave, south in the Dune Sea.",
            "Said to wait on top of Stormcage Spire, east in the Glasslight.",
            "Said to sleep in Rimehollow, north in the Rimewood.",
            "Said to turn in the Veilwell, on the Saltbrush Steppe.",
            "Said to go to the one who wins six gold medals in the Proving Ring.",
            "Said to fall to the one who breaks a great breach.",
            "Said to open for the one who has read all fourteen steles.",
            "Said to come to the one who has cut forty crystal nodes.",
            "Said to lie behind a cracked wall near the stair to the Underheart.",
            "Said to be earned by the one who holds four keeps."
        };

        public static readonly ArtifactRow[] Rows =
        {
            new ArtifactRow(0, new Vector3(-0.0001f, 0.1710f, 0.0002f), 0.3470f, new Vector3(0.0000f, 0.1500f, 0.0000f), new Vector3(0.0000f, 1.0000f, 0.0000f), ArtifactMove.Beat, 1.0f),   // Kiln Heart: 1494 and 76 triangles, charm 326
            new ArtifactRow(3, new Vector3(0.0000f, 0.1631f, 0.0000f), 0.3262f, new Vector3(0.0000f, 0.2350f, 0.0000f), new Vector3(1.0000f, 0.0000f, 0.0000f), ArtifactMove.Spin, 40.0f),   // Choir Lens: 888 and 400 triangles, charm 182
            new ArtifactRow(2, new Vector3(-0.0000f, 0.1500f, 0.0000f), 0.2467f, new Vector3(0.0000f, 0.1500f, 0.0000f), new Vector3(0.0000f, 1.0000f, 0.0000f), ArtifactMove.Spin, 55.0f),   // Tide Knot: 1236 and 112 triangles, charm 218
            new ArtifactRow(1, new Vector3(0.0108f, 0.1980f, -0.0000f), 0.3640f, new Vector3(0.0000f, 0.2620f, 0.0000f), new Vector3(0.0000f, 1.0000f, 0.0000f), ArtifactMove.Spin, 70.0f),   // Stormcage Key: 1576 and 226 triangles, charm 396
            new ArtifactRow(3, new Vector3(0.0000f, 0.1935f, 0.0000f), 0.4310f, new Vector3(0.0000f, 0.2150f, 0.0000f), new Vector3(0.0000f, 1.0000f, 0.0000f), ArtifactMove.Spin, 35.0f),   // Rime Mirror: 1132 and 168 triangles, charm 328
            new ArtifactRow(2, new Vector3(0.0000f, 0.1390f, 0.0000f), 0.2780f, new Vector3(0.0000f, 0.1760f, 0.0340f), new Vector3(0.0000f, 0.4690f, -0.8830f), ArtifactMove.Spin, 50.0f),   // Veil Compass: 904 and 64 triangles, charm 326
            new ArtifactRow(0, new Vector3(0.0000f, 0.1109f, -0.0002f), 0.2928f, new Vector3(0.0000f, 0.0920f, -0.0160f), new Vector3(0.0000f, 0.0000f, 1.0000f), ArtifactMove.Spin, 45.0f),   // Brannoch's Knuckle: 1552 and 256 triangles, charm 364
            new ArtifactRow(2, new Vector3(0.0010f, 0.1414f, -0.0045f), 0.2193f, new Vector3(0.0000f, 0.2150f, 0.0000f), new Vector3(0.0000f, 1.0000f, 0.0000f), ArtifactMove.Spin, 30.0f),   // Horde Crown: 1108 and 128 triangles, charm 260
            new ArtifactRow(3, new Vector3(0.0000f, 0.1440f, 0.0000f), 0.2880f, new Vector3(0.0000f, 0.1900f, 0.0000f), new Vector3(0.0000f, 1.0000f, 0.0000f), ArtifactMove.Sway, 32.0f),   // Reader's Eye: 626 and 176 triangles, charm 272
            new ArtifactRow(0, new Vector3(0.0749f, 0.1538f, 0.0015f), 0.3076f, new Vector3(0.0750f, 0.2000f, 0.0000f), new Vector3(0.0000f, 0.0000f, 1.0000f), ArtifactMove.Spin, 38.0f),   // Harvest Sickle: 640 and 120 triangles, charm 256
            new ArtifactRow(1, new Vector3(0.0000f, 0.1689f, 0.0000f), 0.3235f, new Vector3(0.0000f, 0.0000f, 0.0000f), new Vector3(0.0000f, 1.0000f, 0.0000f), ArtifactMove.Spin, 24.0f),   // Deepcoil Scale: 968 and 552 triangles, charm 260
            new ArtifactRow(1, new Vector3(0.0000f, 0.1691f, 0.0000f), 0.3382f, new Vector3(0.0000f, 0.2900f, 0.0000f), new Vector3(0.0000f, 1.0000f, 0.0000f), ArtifactMove.Spin, 28.0f),   // Keepbreaker Sigil: 816 and 176 triangles, charm 288
        };

        public static bool Valid(int id) { return id >= 0 && id < Count; }

        /// <summary>The angle or the swell of the moving part at a time: degrees for Spin and Sway, a scale near 1 for Beat.</summary>
        public static float Motion(ArtifactRow row, float time)
        {
            switch (row.Move)
            {
                case ArtifactMove.Beat:
                    float t = time * row.Speed;
                    t -= Mathf.Floor(t);
                    return 1f + 0.07f * Mathf.Exp(-t * 7f) + 0.04f * Mathf.Exp(-Mathf.Abs(t - 0.28f) * 12f);
                case ArtifactMove.Sway: return row.Speed * Mathf.Sin(time * 0.9f);
                default: return Mathf.Repeat(time * row.Speed, 360f);
            }
        }

        /// <summary>The slow breath of the crystal: between about 0.7 and 1.3, each Artifact a little out of step.</summary>
        public static float Breath(int id, float time) { return 1f + 0.3f * Mathf.Sin(time * 1.1f + id * 1.7f); }
    }
}
