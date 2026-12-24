using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Underheart in the new look: boulders and grown crystals stand along the cave walls, rock teeth hang from the
    /// ceilings, and stone piers carry the built rooms. Nothing here has collision, and every piece keeps clear of doors,
    /// named places and hazards (Free), so routes, quests and fights stay as they were. The pieces belong to their region's
    /// group and are drawn only while that group is shown.
    /// </summary>
    public sealed partial class UnderheartBuilder
    {
        /// <summary>How many pieces of the new look stand underground.</summary>
        public int LookPieces { get; private set; }

        /// <summary>Lamps are stronger and reach farther in the new look (light falls off faster there).</summary>
        private const float LampPower = 3.6f, LampReach = 1.8f;

        /// <summary>A lamp keeps a good part of its region's colour, but stone, skin and cloth still show their own.</summary>
        private Color Lamp(Color c)
        {
            float top = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            Color white = new Color(top, top * 0.94f, top * 0.86f);
            return StoneLamp(Color.Lerp(c, white, 0.55f));
        }

        /// <summary>Places the pieces of every room (once, after the rooms are built).</summary>
        public void DressLookR2()
        {
            try { DressStone(); }
            catch (System.Exception e) { Log.Exception("Underheart stone", e); }
            if (!LookMats.On || !LookKit.On) return;
            foreach (UhCell c in L.Cells)
            {
                if (c.OpenTop || c.Kind == UhCellKind.Cut || c.Kind == UhCellKind.Stair) continue;
                System.Random r = new System.Random(c.Index * 7919 + 17);
                Transform owner = Group(GroupOf(c));
                if (IsCave(c)) DressCave(c, owner, r);
                else if (c.Kind == UhCellKind.Room && !c.Sloped && !StoneOn) DressPiers(c, owner);
            }
        }

        /// <summary>Rooms cut out of the rock (their walls are rough), as against built ones.</summary>
        private static bool IsCave(UhCell c) { return c.Rock || c.Theme == UhTheme.Basalt || c.Theme == UhTheme.Garden; }

        private static string CrystalOf(UhTheme t) { return t == UhTheme.Basalt || t == UhTheme.Garden || t == UhTheme.Foundry ? "ember" : (t == UhTheme.Archive ? "quartz" : "teal"); }

        private static string RockOf(UhTheme t) { return t == UhTheme.Garden ? "red" : "dark"; }

        private void DressCave(UhCell c, Transform owner, System.Random r)
        {
            string rock = RockOf(c.Theme), crystal = CrystalOf(c.Theme);
            List<Vector3> normals = new List<Vector3>();
            List<Vector3> wall = WallPoints(c, 0.15f, 2.6f, normals);
            float tall = Mathf.Clamp(c.Height, 2.5f, 14f);
            for (int i = 0; i < wall.Count; i++)
            {
                double pick = r.NextDouble();
                float wide = Mathf.Lerp(1.2f, 2.3f, (float)r.NextDouble());
                if (!Free(c, wall[i] + normals[i] * 0.6f, 0.35f)) continue;
                if (pick < 0.62)
                {
                    // A boulder half sunk into the foot of the wall.
                    float high = Mathf.Lerp(0.9f, Mathf.Min(3.4f, tall * 0.5f), (float)(r.NextDouble() * r.NextDouble()));
                    Piece("rock_" + (1 + r.Next(8)), rock, wall[i] - normals[i] * wide * 0.12f + Vector3.down * 0.15f,
                        Quaternion.Euler((float)r.NextDouble() * 10f - 5f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 10f - 5f), new Vector3(wide, high, wide), owner);
                }
                else if (pick < 0.8)
                {
                    // Crystals grown out of the wall's foot, leaning into the room.
                    float size = Mathf.Lerp(0.7f, 1.7f, (float)r.NextDouble());
                    Quaternion lean = Quaternion.AngleAxis(Mathf.Lerp(8f, 26f, (float)r.NextDouble()), Vector3.Cross(Vector3.up, normals[i]));
                    Piece("cluster_" + (1 + r.Next(9)), crystal, wall[i] + normals[i] * 0.1f, lean * Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f), Vector3.one * size, owner);
                }
            }
            if (c.Sloped || c.Height < 4.2f) return;
            // Teeth of rock under the ceiling, denser toward the walls so the middle stays open.
            int teeth = Mathf.Clamp(Mathf.RoundToInt(c.SizeX * c.SizeZ / 13f), 2, 60);
            float ceiling = c.FloorLo + c.Height;
            for (int i = 0; i < teeth; i++)
            {
                float x = Mathf.Lerp(c.X0 + 0.6f, c.X1 - 0.6f, (float)r.NextDouble()), z = Mathf.Lerp(c.Z0 + 0.6f, c.Z1 - 0.6f, (float)r.NextDouble());
                float edge = Mathf.Min(Mathf.Min(x - c.X0, c.X1 - x), Mathf.Min(z - c.Z0, c.Z1 - z));
                float length = Mathf.Lerp(0.5f, Mathf.Min(4f, c.Height * 0.34f), (float)r.NextDouble()) * Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(edge / 6f));
                float wide = Mathf.Lerp(0.45f, 1.25f, (float)r.NextDouble());
                bool glows = r.NextDouble() < 0.16;
                Piece(glows ? "cluster_" + (1 + r.Next(9)) : "rock_" + (1 + r.Next(8)), glows ? crystal : rock, new Vector3(x, ceiling + 0.12f, z),
                    Quaternion.Euler(180f + (float)r.NextDouble() * 12f - 6f, (float)r.NextDouble() * 360f, 0f), new Vector3(wide, length, wide), owner);
            }
        }

        /// <summary>Bundled stone piers along the walls of the built rooms, from the floor to the ceiling.</summary>
        private void DressPiers(UhCell c, Transform owner)
        {
            if (c.Theme == UhTheme.Transit || c.Theme == UhTheme.Portal || c.Width < 5f || c.Height < 3f) return;
            List<Vector3> normals = new List<Vector3>();
            List<Vector3> wall = WallPoints(c, 0.02f, 5.2f, normals);
            float y = c.Height / 7.14f, xz = Mathf.Clamp(c.Height * 0.09f, 0.32f, 0.6f);
            for (int i = 0; i < wall.Count; i++)
                if (Free(c, wall[i] + normals[i] * 0.6f, 0.3f)) Piece("cluster_column", "dark", wall[i], Quaternion.Euler(0f, YawOf(normals[i]), 0f), new Vector3(xz, y, xz), owner);
        }

        private void Piece(string part, string style, Vector3 local, Quaternion turn, Vector3 scale, Transform owner)
        {
            Matrix4x4 m = Root.localToWorldMatrix * Matrix4x4.TRS(local, turn, scale);
            if (LookField.Add(part, style, m, owner)) LookPieces++;
        }
    }
}
