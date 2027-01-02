using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Where the swarm can walk: a window of 64 by 64 metres around the player whose heights and walls are looked up a few
    /// at a time, the way to him around walls (worked out for all of them at once), and room between the bodies.
    /// </summary>
    public sealed partial class HordeSwarm
    {
        private const int SideMost = 128, CellsMost = SideMost * SideMost;
        /// <summary>The window of known ground: 64 m round him in a breach, 128 m round the middle of a great battle.</summary>
        private int _side = 64, _mask = 63, _cells = 64 * 64;
        private bool _fixed;
        private const byte Unknown = 0, Open = 1, Shut = 2;
        private const int RaysMost = 220;
        private readonly float[] _high = new float[CellsMost];
        private readonly byte[] _kind = new byte[CellsMost];
        private readonly int[] _cellX = new int[CellsMost], _cellZ = new int[CellsMost];
        private readonly ushort[] _far = new ushort[CellsMost];
        private readonly int[] _line = new int[CellsMost];
        private int _midX, _midZ, _scan;
        private float _floor, _fieldAt;
        private bool _fresh;

        private void StartGround(Vector3 centre)
        {
            System.Array.Clear(_kind, 0, _cells);
            for (int i = 0; i < _cells; i++) _far[i] = ushort.MaxValue;
            _floor = centre.y;
            _side = _fixed ? SideMost : 64;
            _mask = _side - 1;
            _cells = _side * _side;
            _midX = Mathf.FloorToInt(centre.x);
            _midZ = Mathf.FloorToInt(centre.z);
            _scan = 0;
            _fieldAt = 0f;
            _fresh = true;
        }

        private int Cell(int x, int z) { return (x & _mask) + (z & _mask) * _side; }

        /// <summary>One step of looking the ground up, nearest to the middle first at the start, and the ways to him four times a second.</summary>
        private void Ground(Vector3 round)
        {
            int x = Mathf.FloorToInt(round.x), z = Mathf.FloorToInt(round.z);
            if (!_fixed && (Mathf.Abs(x - _midX) > 3 || Mathf.Abs(z - _midZ) > 3)) { _midX = x; _midZ = z; _scan = 0; }
            float g;
            if (!_fixed) _floor = Height(round, out g) ? g : round.y;
            int rays = 0;
            for (int n = 0; n < 1024 && rays < RaysMost; n++)
            {
                // A square spiral would be nicer; rows from the middle outward are enough and cost nothing.
                int row = _scan / _side, col = _scan % _side;
                int cz = _midZ + ((row & 1) == 0 ? row / 2 : -1 - row / 2), cx = _midX - _side / 2 + col;
                _scan = (_scan + 1) % _cells;
                int c = Cell(cx, cz);
                if (_kind[c] != Unknown && _cellX[c] == cx && _cellZ[c] == cz) continue;
                rays++;
                Look(c, cx, cz);
            }
            if (Time.time < _fieldAt && !_fresh) return;
            _fresh = false;
            _fieldAt = Time.time + (_fixed ? 0.4f : 0.25f);
            Ways(x, z);
        }

        private void Look(int c, int cx, int cz)
        {
            _cellX[c] = cx;
            _cellZ[c] = cz;
            float near;
            // Uphill the next known cell is the better start for the ray than the height under his feet.
            float start = Known(cx - 1, cz, out near) || Known(cx + 1, cz, out near) || Known(cx, cz - 1, out near) || Known(cx, cz + 1, out near) ? near : _floor;
            RaycastHit hit;
            Vector3 top = new Vector3(cx + 0.5f, start + 3.2f, cz + 0.5f);
            if (!Physics.Raycast(top, Vector3.down, out hit, 9f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) { _kind[c] = Shut; _high[c] = start; return; }
            _high[c] = hit.point.y;
            bool wall = hit.normal.y < 0.6f || hit.point.y - start > 1.1f || Physics.CheckCapsule(hit.point + Vector3.up * 0.62f, hit.point + Vector3.up * 1.0f, 0.34f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            _kind[c] = wall ? Shut : Open;
        }

        private bool Known(int x, int z, out float high)
        {
            int c = Cell(x, z);
            high = _high[c];
            return _kind[c] == Open && _cellX[c] == x && _cellZ[c] == z;
        }

        /// <summary>The height of the ground at a point, smooth between the cells. False where the swarm knows no ground.</summary>
        private bool Height(Vector3 p, out float y)
        {
            float fx = p.x - 0.5f, fz = p.z - 0.5f;
            int x = Mathf.FloorToInt(fx), z = Mathf.FloorToInt(fz);
            fx -= x;
            fz -= z;
            float a, sum = 0f, share = 0f;
            for (int i = 0; i < 4; i++)
            {
                int ox = i & 1, oz = i >> 1;
                if (!Known(x + ox, z + oz, out a)) continue;
                float w = (ox == 0 ? 1f - fx : fx) * (oz == 0 ? 1f - fz : fz) + 0.001f;
                sum += a * w;
                share += w;
            }
            y = share > 0f ? sum / share : p.y;
            return share > 0f;
        }

        private bool CanStand(Vector3 p)
        {
            float h;
            return Known(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z), out h);
        }

        /// <summary>How many steps each open cell is away from him, walls and high steps in between counted.</summary>
        private void Ways(int px, int pz)
        {
            for (int i = 0; i < _cells; i++) _far[i] = ushort.MaxValue;
            int head = 0, tail = 0;
            float h;
            if (!Known(px, pz, out h))
            {
                // He stands on something the swarm cannot: start from the open cells around him.
                for (int r = 1; r <= 3 && tail == 0; r++)
                    for (int dz = -r; dz <= r; dz++)
                        for (int dx = -r; dx <= r; dx++)
                            if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) == r && Known(px + dx, pz + dz, out h)) { int s = Cell(px + dx, pz + dz); _far[s] = 0; _line[tail++] = s; }
                if (tail == 0) return;
            }
            else
            {
                int s = Cell(px, pz);
                _far[s] = 0;
                _line[tail++] = s;
            }
            while (head < tail)
            {
                int c = _line[head++];
                int x = _cellX[c], z = _cellZ[c];
                ushort next = (ushort)(_far[c] + 1);
                for (int d = 0; d < 8; d++)
                {
                    int nx = x + Dx[d], nz = z + Dz[d];
                    if (nx < _midX - _side / 2 || nx >= _midX + _side / 2 || nz < _midZ - _side / 2 || nz >= _midZ + _side / 2) continue;
                    int n = Cell(nx, nz);
                    if (_far[n] <= next || _kind[n] != Open || _cellX[n] != nx || _cellZ[n] != nz) continue;
                    if (Mathf.Abs(_high[n] - _high[c]) > 0.95f) continue;
                    // No cutting through the corner of a wall.
                    if (d >= 4 && (!Known(nx, z, out h) || !Known(x, nz, out h))) continue;
                    _far[n] = next;
                    _line[tail++] = n;
                    if (tail >= _cells) return;
                }
            }
        }

        private static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, Dz = { 0, 0, 1, -1, 1, -1, 1, -1 };

        /// <summary>The way from a point toward a goal near him: straight when nothing stands between, else down the field.</summary>
        private Vector3 WayTo(Vector3 from, Vector3 goal, bool field)
        {
            Vector3 to = goal - from;
            to.y = 0f;
            float m = to.magnitude;
            if (m < 0.05f) return Vector3.zero;
            to /= m;
            if (Clear(from, to, Mathf.Min(m, 16f))) return to;
            if (!field)
            {
                // The field leads to him only. Toward anybody else it feels its way round what stands there.
                for (int a = 1; a <= 4; a++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 turned = GreatRules.Turned(to, 28f * a * side);
                        if (Clear(from, turned, Mathf.Min(m, 4.5f))) return turned;
                    }
                return to;
            }
            int x = Mathf.FloorToInt(from.x), z = Mathf.FloorToInt(from.z), c = Cell(x, z);
            int best = _cellX[c] == x && _cellZ[c] == z ? _far[c] : ushort.MaxValue;
            Vector3 way = to;
            float least = float.MaxValue;
            for (int d = 0; d < 8; d++)
            {
                int nx = x + Dx[d], nz = z + Dz[d], n = Cell(nx, nz);
                if (_kind[n] != Open || _cellX[n] != nx || _cellZ[n] != nz || _far[n] == ushort.MaxValue) continue;
                float h;
                if (d >= 4 && (!Known(nx, z, out h) || !Known(x, nz, out h))) continue;
                Vector3 step = new Vector3(nx + 0.5f - from.x, 0f, nz + 0.5f - from.z);
                float worth = _far[n] - 0.3f * Vector3.Dot(step.normalized, to);
                if (_far[n] <= best && worth < least) { least = worth; way = step.normalized; }
            }
            return way;
        }

        private bool Clear(Vector3 from, Vector3 way, float metres)
        {
            float h, before;
            if (!Known(Mathf.FloorToInt(from.x), Mathf.FloorToInt(from.z), out before)) return false;
            for (float t = 0.8f; t < metres; t += 0.8f)
            {
                Vector3 p = from + way * t;
                if (!Known(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z), out h) || Mathf.Abs(h - before) > 0.95f) return false;
                before = h;
            }
            return true;
        }

        /// <summary>Moves one along its speed, sliding along walls, and keeps its feet on the ground.</summary>
        private void Walk(int i, float dt, float share)
        {
            Vector3 p = Agents[i].Pos, step = _mind[i].Vel * (dt * share);
            Vector3 to = new Vector3(p.x + step.x, p.y, p.z + step.z);
            if (!CanStand(to) && CanStand(p))
            {
                Vector3 a = new Vector3(p.x + step.x, p.y, p.z), b = new Vector3(p.x, p.y, p.z + step.z);
                bool alongX = CanStand(a), alongZ = CanStand(b);
                if (alongX && (!alongZ || Mathf.Abs(step.x) >= Mathf.Abs(step.z))) { to = a; _mind[i].Vel.z *= 0.3f; }
                else if (alongZ) { to = b; _mind[i].Vel.x *= 0.3f; }
                else { to = p; _mind[i].Vel *= 0.3f; }
            }
            float h;
            if (Height(to, out h)) to.y = Mathf.Lerp(p.y, h, 1f - Mathf.Exp(-14f * dt));
            Agents[i].Pos = to;
        }

        /// <summary>Keeps the bodies apart from each other and out of him. 60 bodies are 1,770 pairs, a fraction of a tenth of a millisecond.</summary>
        private void Room(PlayerController hero, float dt)
        {
            for (int i = 0; i < Most; i++)
            {
                if (!_alive[i] || Agents[i].Lift > 0.6f || _wing[i].On) continue;
                Vector3 a = Agents[i].Pos;
                float ra = SwarmMesh.Radius[Agents[i].Kind] * Agents[i].Size;
                for (int j = i + 1; j < Most; j++)
                {
                    if (!_alive[j] || _wing[j].On) continue;
                    float dx = Agents[j].Pos.x - a.x, dz = Agents[j].Pos.z - a.z;
                    float need = (ra + SwarmMesh.Radius[Agents[j].Kind] * Agents[j].Size) * SwarmRules.Apart, d2 = dx * dx + dz * dz;
                    if (d2 >= need * need || Agents[j].Lift > 0.6f) continue;
                    float d = Mathf.Sqrt(d2), push = (need - d) * Mathf.Min(1f, dt * 9f) * 0.5f;
                    if (d < 0.01f) { dx = (i & 1) - 0.5f; dz = (j & 1) - 0.5f; d = 0.7f; }
                    dx = dx / d * push;
                    dz = dz / d * push;
                    Shift(j, dx, dz);
                    a.x -= dx;
                    a.z -= dz;
                }
                if (_mind[i].Deed != SwarmDeed.Leap && hero != null)
                {
                    Vector3 him = PreyOf(i, hero).transform.position;
                    float dx = a.x - him.x, dz = a.z - him.z, need = 0.42f + _wide + ra, d2 = dx * dx + dz * dz;
                    if (d2 < need * need && Mathf.Abs(him.y - a.y) < 1.5f)
                    {
                        float d = Mathf.Max(0.05f, Mathf.Sqrt(d2)), out1 = need - d;
                        a.x += dx / d * out1;
                        a.z += dz / d * out1;
                    }
                }
                if (CanStand(a)) { Agents[i].Pos.x = a.x; Agents[i].Pos.z = a.z; }
            }
        }

        private void Shift(int i, float dx, float dz)
        {
            Vector3 p = Agents[i].Pos;
            p.x += dx;
            p.z += dz;
            if (CanStand(p)) { Agents[i].Pos.x = p.x; Agents[i].Pos.z = p.z; }
        }

        /// <summary>The share of the window whose ground is known, for the test pages and the opening of a breach.</summary>
        public float GroundKnown
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _cells; i++) if (_kind[i] != Unknown) n++;
                return n / (float)_cells;
            }
        }
    }
}
