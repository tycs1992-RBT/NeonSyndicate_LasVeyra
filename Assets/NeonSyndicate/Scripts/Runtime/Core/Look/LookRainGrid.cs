using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A small map around the camera: the height of the first thing a falling drop meets in each cell. Rain is only drawn
    /// above that height, splashes sit on it, and a big step between two cells is a roof edge that drips. The map scrolls
    /// with the camera; cells nobody has looked at yet count as roofed, so no drop ever falls through a ceiling. Pure data:
    /// the caller does the looking.
    /// </summary>
    public sealed class LookRainGrid
    {
        /// <summary>Cells per side and their width in metres.</summary>
        public const int Size = 40, Count = Size * Size;
        public const float Cell = 1.2f;
        /// <summary>The height of a cell that is roofed or unknown, and of one with nothing under it.</summary>
        public const float Closed = 9999f, Open = -9999f;
        /// <summary>A roof edge drops at least and at most this far.</summary>
        public const float LeastDrop = 2.2f, MostDrop = 18f;

        private static readonly int[] OffsetX = new int[Count], OffsetZ = new int[Count];
        /// <summary>The height of every cell, stored in place (a cell keeps its slot while the map scrolls).</summary>
        public readonly float[] Heights = new float[Count];
        private readonly bool[] _known = new bool[Count];
        private int _cx, _cz, _scan, _again;
        private bool _placed;

        /// <summary>True when a height changed since the picture of the map was last taken.</summary>
        public bool Dirty;

        static LookRainGrid()
        {
            int n = 0;
            int[] order = new int[Count];
            float[] far = new float[Count];
            for (int z = 0; z < Size; z++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = x - Size / 2 + 0.5f, dz = z - Size / 2 + 0.5f;
                    order[n] = z * Size + x;
                    far[n] = dx * dx + dz * dz;
                    n++;
                }
            Array.Sort(far, order);
            for (int i = 0; i < Count; i++)
            {
                OffsetX[i] = order[i] % Size - Size / 2;
                OffsetZ[i] = order[i] / Size - Size / 2;
            }
        }

        public LookRainGrid() { Clear(); }

        /// <summary>Forgets everything.</summary>
        public void Clear()
        {
            for (int i = 0; i < Count; i++) { Heights[i] = Closed; _known[i] = false; }
            _scan = 0;
            _again = 0;
            _placed = false;
            Dirty = true;
        }

        private static int Index(float v) { return Mathf.FloorToInt(v / Cell); }
        private static int Wrap(int v) { v %= Size; return v < 0 ? v + Size : v; }
        private static int Slot(int x, int z) { return Wrap(z) * Size + Wrap(x); }

        /// <summary>True when every cell of the map has been looked at.</summary>
        public bool Full { get { return _placed && _scan >= Count; } }

        /// <summary>Centres the map on a point; cells that came into it are unknown again.</summary>
        public void Move(float x, float z)
        {
            int cx = Index(x), cz = Index(z);
            if (_placed && cx == _cx && cz == _cz) return;
            if (!_placed || Mathf.Abs(cx - _cx) >= Size || Mathf.Abs(cz - _cz) >= Size) { Clear(); _placed = true; }
            else
            {
                // A slot keeps its cell only when that cell is inside both the old and the new window.
                for (int i = 0; i < Count; i++)
                {
                    int wx = cx + OffsetX[i], wz = cz + OffsetZ[i];
                    if (wx >= _cx - Size / 2 && wx < _cx + Size / 2 && wz >= _cz - Size / 2 && wz < _cz + Size / 2) continue;
                    int s = Slot(wx, wz);
                    _known[s] = false;
                    Heights[s] = Closed;
                }
                Dirty = true;
            }
            _cx = cx;
            _cz = cz;
            _scan = 0;
        }

        /// <summary>The next cell to look at: unknown cells first, the nearest first, then all of them again in turn.</summary>
        public bool Next(out int slot, out float x, out float z)
        {
            slot = 0;
            x = z = 0f;
            if (!_placed) return false;
            int i;
            while (_scan < Count)
            {
                i = _scan++;
                slot = Slot(_cx + OffsetX[i], _cz + OffsetZ[i]);
                if (_known[slot]) continue;
                Middle(i, out x, out z);
                return true;
            }
            i = _again;
            _again = (_again + 1) % Count;
            slot = Slot(_cx + OffsetX[i], _cz + OffsetZ[i]);
            Middle(i, out x, out z);
            return true;
        }

        private void Middle(int i, out float x, out float z)
        {
            x = (_cx + OffsetX[i] + 0.5f) * Cell;
            z = (_cz + OffsetZ[i] + 0.5f) * Cell;
        }

        /// <summary>Writes what a look found.</summary>
        public void Set(int slot, float height)
        {
            if (_known[slot] && Mathf.Abs(Heights[slot] - height) < 0.01f) return;
            _known[slot] = true;
            Heights[slot] = height;
            Dirty = true;
        }

        /// <summary>The first height a drop meets above a point of the map; roofed when unknown or outside it.</summary>
        public float At(float x, float z)
        {
            int cx = Index(x), cz = Index(z);
            if (!_placed || cx < _cx - Size / 2 || cx >= _cx + Size / 2 || cz < _cz - Size / 2 || cz >= _cz + Size / 2) return Closed;
            return Heights[Slot(cx, cz)];
        }

        /// <summary>True when a roof is over a point.</summary>
        public bool Covered(Vector3 p) { return At(p.x, p.z) > p.y + 0.4f; }

        /// <summary>How much roof is over a point, 0 to 1: the share of the nine cells around it, so a doorway sounds half open.</summary>
        public float Cover(Vector3 p)
        {
            int roofed = 0;
            for (int z = -1; z <= 1; z++)
                for (int x = -1; x <= 1; x++)
                    if (At(p.x + x * Cell * 1.5f, p.z + z * Cell * 1.5f) > p.y + 0.4f) roofed++;
            return roofed / 9f;
        }

        /// <summary>
        /// Looks for a roof edge at the i-th nearest cell: true when a neighbour lies far enough below it and the edge is
        /// near the height of the eye. high and low are the middles of the two cells at their own heights.
        /// </summary>
        public bool Edge(int i, float eye, out Vector3 high, out Vector3 low)
        {
            high = low = Vector3.zero;
            int x = _cx + OffsetX[i], z = _cz + OffsetZ[i], s = Slot(x, z);
            if (!_placed || !_known[s]) return false;
            float h = Heights[s];
            if (h > eye + 14f || h < eye - 5f) return false;
            for (int k = 0; k < 4; k++)
            {
                int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), nz = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                if (nx < _cx - Size / 2 || nx >= _cx + Size / 2 || nz < _cz - Size / 2 || nz >= _cz + Size / 2) continue;
                int t = Slot(nx, nz);
                float drop = h - Heights[t];
                if (!_known[t] || drop < LeastDrop || drop > MostDrop) continue;
                high = new Vector3((x + 0.5f) * Cell, h, (z + 0.5f) * Cell);
                low = new Vector3((nx + 0.5f) * Cell, Heights[t], (nz + 0.5f) * Cell);
                return true;
            }
            return false;
        }
    }
}
