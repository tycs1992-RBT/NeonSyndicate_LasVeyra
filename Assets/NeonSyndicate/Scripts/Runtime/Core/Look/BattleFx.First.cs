using UnityEngine;

namespace NeonSyndicate
{
    public static partial class BattleFx
    {
        private const int FirstPictures = 9, FirstOfFamily = 28, FirstForms = 12, FirstOthers = 10;

        /// <summary>How many pictures and shapes of the fight can be made before their first use (FirstUse asks for them one by one).</summary>
        internal const int FirstShapes = FirstPictures + FirstOfFamily * 4 + FirstForms * 2 + FirstOthers + (int)ReadShape.Count;

        /// <summary>
        /// The pictures that are calculated point by point: the light in an enemy's hand (one for each family, up to a thirtieth of
        /// a second), the glint round his own fist and the small strips of the lines and beams.
        /// </summary>
        private static void FirstPicture(int i)
        {
            if (i < 4) { FlareLight((WarFamily)i); return; }
            switch (i)
            {
                case 4: HandLight.GlintMap(); HandLight.GlintMesh(); break;
                case 5: Texture2D bead = BeadPicture; break;
                case 6: Texture2D soft = BeamSoft; break;
                case 7: Texture2D ramp = Ramp; break;
                default: for (int f = 0; f < 4; f++) Tex.PowerLine((WarFamily)f); break;
            }
        }

        /// <summary>
        /// Builds one shape of the fight now and keeps it: the gear of the enemy crews, bolts, caught bolts, wards, clash, far
        /// bodies. Without it each is built in the frame that needs it first, and the first fight stumbles.
        /// </summary>
        internal static void FirstShape(int i)
        {
            if (Root == null) return;
            if (i < FirstPictures) { FirstPicture(i); return; }
            i -= FirstPictures;
            if (i < FirstOfFamily * 4)
            {
                WarFamily f = (WarFamily)(i % 4);
                switch (i / 4)
                {
                    case 0: Gauntlet(f); break;
                    case 1: Cuff(f); break;
                    case 2: Focus(f); break;
                    case 3: BackPlates(f); break;
                    case 4: ArmPane(f); break;
                    case 5: WhipHandle(f); break;
                    case 6: Crest(f); break;
                    case 7: BoltMesh(f); break;
                    case 8: ShardMesh(f); break;
                    case 9: WardShard(f); break;
                    case 10: PlateMesh(f); break;
                    case 11: ShellPlate(f, 0); break;
                    case 12: ShellPlate(f, 1); break;
                    case 13: ShellPlate(f, 2); break;
                    case 14: BallMesh(f); break;
                    case 15: HeartMesh(f); break;
                    case 16: ArcMesh(f, 0); break;
                    case 17: ArcMesh(f, 1); break;
                    case 18: ClashCrownMesh(f); break;
                    case 19: FieldMesh(f); break;
                    case 20: SheathMesh(f); break;
                    case 21: SlideMesh(f); break;
                    case 22: FarCrown(f, false); break;
                    case 23: FarCrown(f, true); break;
                    case 24: FlareMesh(f); break;
                    case 25: CrownMesh(f); break;
                    case 26: ClashRowMesh(f, ClashRowMax); break;
                    default: OrbitMesh(f, AnswerFeel.CatchShards); break;
                }
                return;
            }
            i -= FirstOfFamily * 4;
            if (i < FirstForms * 2) { FarMesh(i / 2, i % 2 == 1); return; }
            i -= FirstForms * 2;
            switch (i)
            {
                case 0: VoidLens(true); break;
                case 1: VoidLens(false); break;
                case 2: VoidHeart(); break;
                case 3: CrackMesh(); break;
                case 4: ReadSlab(); break;
                case 5: ReadRim(); break;
                case 6: case 7: case 8: case 9: HeartShard(i - 6); break;
                default: ReadPicture((ReadShape)(i - FirstOthers)); break;
            }
        }
    }
}
