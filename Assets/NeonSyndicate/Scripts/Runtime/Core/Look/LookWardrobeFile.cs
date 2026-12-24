using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Reads what an outfit file (LKW3, written by tools/look/blender/wardrobe_trades.py) says about itself, without building a
    /// mesh: its levels of detail, and from the block TELL at its end the pieces that tell the trade and how many triangles each
    /// keeps in every level. Plain data, so tests can prove the budgets and the outline offline.
    /// </summary>
    public sealed class LookWardrobeFile
    {
        public Vector3 Skull;
        public string[] Bones, Slots;
        /// <summary>For every level: where it starts in the file, its points and its triangles.</summary>
        public int[] LevelAt, Points, Triangles;
        /// <summary>Where the list of skin parts starts.</summary>
        public long PartsAt;
        /// <summary>The box of every level in the file's own space (empty without the block TELL).</summary>
        public Vector3[] Low = new Vector3[0], High = new Vector3[0];
        /// <summary>The telling pieces by name, and their triangles in every level: Kept[piece][level].</summary>
        public string[] Tells = new string[0];
        public int[][] Kept = new int[0][];

        /// <summary>Reads the head of a file and its block TELL when it has one. Throws on a file that is not LKW3.</summary>
        public static LookWardrobeFile Read(byte[] raw)
        {
            LookWardrobeFile file = new LookWardrobeFile();
            using (BinaryReader r = new BinaryReader(new MemoryStream(raw)))
            {
                if (r.ReadInt32() != 0x33574B4C) throw new InvalidDataException("not an LKW3 file");
                file.Skull = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                file.Bones = Names(r);
                file.Slots = Names(r);
                int levels = r.ReadInt32();
                file.LevelAt = new int[levels];
                file.Points = new int[levels];
                file.Triangles = new int[levels];
                for (int i = 0; i < levels; i++)
                {
                    file.LevelAt[i] = (int)r.BaseStream.Position;
                    file.Points[i] = r.ReadInt32();
                    file.Triangles[i] = r.ReadInt32();
                    r.BaseStream.Position += file.Points[i] * 28L + file.Triangles[i] * 6L;
                }
                file.PartsAt = r.BaseStream.Position;
                int parts = r.ReadInt32();
                for (int p = 0; p < parts; p++)
                {
                    Text(r);
                    int kind = r.ReadInt32(), a = r.ReadInt32(), b = r.ReadInt32();
                    r.BaseStream.Position += kind == 0 ? b * 4L : a * 40L + b * 6L;
                }
                if (r.BaseStream.Position + 8 > r.BaseStream.Length || r.ReadInt32() != 0x4C4C4554) return file;
                int rows = r.ReadInt32();
                file.Low = new Vector3[rows];
                file.High = new Vector3[rows];
                for (int i = 0; i < rows; i++)
                {
                    r.ReadInt32();
                    file.Low[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    file.High[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                }
                int tells = r.ReadInt32();
                file.Tells = new string[tells];
                file.Kept = new int[tells][];
                for (int t = 0; t < tells; t++)
                {
                    file.Tells[t] = Text(r);
                    file.Kept[t] = new int[rows];
                    for (int i = 0; i < rows; i++) file.Kept[t][i] = r.ReadInt32();
                }
            }
            return file;
        }

        /// <summary>The triangles a telling piece keeps at a level, or 0 when the outfit has no such piece.</summary>
        public int KeptAt(string tell, int level)
        {
            int t = Array.IndexOf(Tells, tell);
            return t < 0 || level < 0 || level >= Kept[t].Length ? 0 : Kept[t][level];
        }

        /// <summary>The points, normals, slot numbers and triangles of one level, as plain arrays.</summary>
        public void Level(byte[] raw, int level, out Vector3[] at, out Vector3[] normal, out int[] slot, out int[] triangles)
        {
            using (BinaryReader r = new BinaryReader(new MemoryStream(raw)))
            {
                r.BaseStream.Position = LevelAt[level];
                int count = r.ReadInt32(), faces = r.ReadInt32();
                at = new Vector3[count];
                normal = new Vector3[count];
                slot = new int[count];
                for (int i = 0; i < count; i++)
                {
                    at[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    normal[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte());
                    r.ReadSByte();
                    r.ReadByte(); r.ReadByte();
                    slot[i] = Mathf.Clamp((int)((r.ReadByte() + 0.5f) / 25f), 0, 9);
                    r.ReadByte();
                    r.BaseStream.Position += 8;
                }
                triangles = new int[faces * 3];
                for (int i = 0; i < triangles.Length; i++) triangles[i] = r.ReadUInt16();
            }
        }

        private static string[] Names(BinaryReader r)
        {
            string[] names = new string[r.ReadInt32()];
            for (int i = 0; i < names.Length; i++) names[i] = Text(r);
            return names;
        }

        private static string Text(BinaryReader r) { return Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); }
    }
}
