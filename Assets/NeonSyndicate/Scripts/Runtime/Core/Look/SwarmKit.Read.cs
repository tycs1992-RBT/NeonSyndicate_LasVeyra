using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One level of detail of a swarm body: loose triangles, three corners each (corner i belongs to triangle i / 3), so
    /// every face is flat. The channels are the ones SwarmMesh describes.
    /// </summary>
    public sealed class SwarmBodyData
    {
        /// <summary>The place of every corner, in metres, feet on y = 0, looking along +z.</summary>
        public Vector3[] Points;
        /// <summary>The normal of every corner: rounded on smooth dark parts, the normal of the face on crystal.</summary>
        public Vector3[] Normals;
        /// <summary>Crystal share, shade of the creases, tone, and the shard number in alpha.</summary>
        public Color32[] Colours;
        /// <summary>The middle of the shard and its random number.</summary>
        public Vector4[] Uv0;
        /// <summary>The joint the corner swings about and the moment in the step.</summary>
        public Vector4[] Uv1;
        /// <summary>Limb weight, part, side, and how far along the limb.</summary>
        public Vector4[] Uv2;

        /// <summary>How many triangles the level has.</summary>
        public int Triangles { get { return Points == null ? 0 : Points.Length / 3; } }
    }

    /// <summary>The reading of a baked swarm body and the simple lump that stands in for a missing one. No engine calls.</summary>
    public static partial class SwarmKit
    {
        /// <summary>How many shards the simple lump has.</summary>
        public const int FallbackShards = 12;
        /// <summary>The bytes of one corner in a file: 3 floats, 4 bytes of colour, 12 floats.</summary>
        public const int CornerBytes = 76;
        private const int HeadBytes = 20;

        /// <summary>
        /// Reads a baked body. The file (little endian): the letters SWM2, the kind, the count of shards, the count of
        /// levels, a zero, then for each level the count of corners and so many corners of 76 bytes: place and normal (3 floats each),
        /// colour (4 bytes), uv0, uv1, uv2 (4 floats each). Returns null when the bytes are not such a file.
        /// </summary>
        public static SwarmBodyData[] Read(byte[] data, out int kind, out int shards)
        {
            kind = -1;
            shards = 0;
            if (data == null || data.Length < HeadBytes || data[0] != (byte)'S' || data[1] != (byte)'W' || data[2] != (byte)'M' || data[3] != (byte)'2') return null;
            kind = BitConverter.ToInt32(data, 4);
            shards = BitConverter.ToInt32(data, 8);
            int levels = BitConverter.ToInt32(data, 12);
            if (kind < 0 || kind >= SwarmMesh.Kinds || shards < 1 || shards > 255 || levels < SwarmMesh.Levels || levels > 8) return null;
            SwarmBodyData[] made = new SwarmBodyData[SwarmMesh.Levels];
            int at = HeadBytes;
            for (int l = 0; l < SwarmMesh.Levels; l++)
            {
                if (at + 4 > data.Length) return null;
                int n = BitConverter.ToInt32(data, at);
                at += 4;
                if (n < 3 || n % 3 != 0 || n > 60000 || (long)at + (long)n * CornerBytes > data.Length) return null;
                SwarmBodyData d = new SwarmBodyData { Points = new Vector3[n], Normals = new Vector3[n], Colours = new Color32[n], Uv0 = new Vector4[n], Uv1 = new Vector4[n], Uv2 = new Vector4[n] };
                for (int i = 0; i < n; i++, at += CornerBytes)
                {
                    d.Points[i] = new Vector3(F(data, at), F(data, at + 4), F(data, at + 8));
                    d.Normals[i] = new Vector3(F(data, at + 12), F(data, at + 16), F(data, at + 20));
                    d.Colours[i] = new Color32(data[at + 24], data[at + 25], data[at + 26], data[at + 27]);
                    d.Uv0[i] = Four(data, at + 28);
                    d.Uv1[i] = Four(data, at + 44);
                    d.Uv2[i] = Four(data, at + 60);
                    if (d.Colours[i].a >= shards) return null;
                }
                made[l] = d;
            }
            return made;
        }

        private static float F(byte[] data, int at)
        {
            return BitConverter.ToSingle(data, at);
        }

        private static Vector4 Four(byte[] data, int at)
        {
            return new Vector4(F(data, at), F(data, at + 4), F(data, at + 8), F(data, at + 12));
        }

        /// <summary>
        /// A simple lump of the right height and width with twelve shards, all of it body, for a kind whose file is
        /// missing. It keeps the triangle limits: 540 near, 192 far.
        /// </summary>
        public static SwarmBodyData Fallback(int kind, int level)
        {
            int k = Mathf.Clamp(kind, 0, SwarmMesh.Kinds - 1);
            int across = level == 0 ? 15 : 8, up = level == 0 ? 15 : 10, n = across * up * 6, at = 0;
            float tall = SwarmMesh.Tall[k], wide = SwarmMesh.Radius[k];
            SwarmBodyData d = new SwarmBodyData { Points = new Vector3[n], Normals = new Vector3[n], Colours = new Color32[n], Uv0 = new Vector4[n], Uv1 = new Vector4[n], Uv2 = new Vector4[n] };
            for (int i = 0; i < up; i++)
                for (int j = 0; j < across; j++)
                {
                    int band = i * 3 / up, slice = j * 4 / across, shard = band * 4 + slice;
                    Vector3 middle = Lump((band + 0.5f) / 3f, (slice + 0.5f) / 4f, tall, wide) * 0.6f + Vector3.up * tall * 0.2f;
                    for (int c = 0; c < 6; c++)
                    {
                        int di = c == 1 || c == 2 || c == 4 ? 1 : 0, dj = c == 2 || c == 4 || c == 5 ? 1 : 0;
                        d.Points[at] = Lump((i + di) / (float)up, (j + dj) / (float)across, tall, wide);
                        d.Colours[at] = new Color32((byte)(i * 2 > up ? 255 : 0), 255, 128, (byte)shard);
                        d.Uv0[at] = new Vector4(middle.x, middle.y, middle.z, shard / (float)FallbackShards);
                        d.Uv1[at] = new Vector4(0f, tall * 0.5f, 0f, j / (float)across);
                        d.Uv2[at] = new Vector4(0f, SwarmMesh.PartBody, 0f, 0f);
                        at++;
                    }
                }
            for (int t = 0; t + 2 < n; t += 3)
            {
                Vector3 flat = Vector3.Cross(d.Points[t + 1] - d.Points[t], d.Points[t + 2] - d.Points[t]).normalized;
                d.Normals[t] = d.Normals[t + 1] = d.Normals[t + 2] = flat;
            }
            return d;
        }

        private static Vector3 Lump(float u, float v, float tall, float wide)
        {
            float s = Mathf.Sin(u * Mathf.PI), angle = v * Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(angle) * s * wide, (0.5f - 0.5f * Mathf.Cos(u * Mathf.PI)) * tall, Mathf.Sin(angle) * s * wide * 1.3f);
        }
    }
}
