using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The flying wave of a breach. Swarmers that leave the tear as one winding ribbon of light, climb to a flying pair and come at it
    /// in three rows of six, one row after the other. Each row lights up its lane before it comes. A row is beaten by a roll, by a climb,
    /// or by jaws and breath that meet it. Whoever is left after a while goes back; when he lands they come down and run like the others.
    /// </summary>
    public sealed partial class HordeSwarm
    {
        public const int WingRow = 6, WingRows = 3;
        private const float WingSign = 0.85f, WingSpeed = 32f, WingStays = 42f, WingGap = 1.65f, WingGather = 2.6f, RowRest = 1.5f;

        private struct Wing
        {
            public bool On, Bit;
            public int Row, Slot;
            public float Born;
        }

        private struct Row
        {
            /// <summary>0 gathers, 1 shows its lane, 2 comes.</summary>
            public int State, Bites;
            public float T, Side;
            public Vector3 From, To;
        }

        private readonly Wing[] _wing = new Wing[Most];
        private readonly Row[] _rows = new Row[WingRows];
        private Vector3 _wingTear;
        private WarFamily _wingFamily;
        private float _wingBegan, _rowAt, _landed;

        /// <summary>How many fly now.</summary>
        public int Winged
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Most; i++) if (_wing[i].On && _alive[i]) n++;
                return n;
            }
        }

        /// <summary>True while he is in the air, on his pet or as one with it.</summary>
        public static bool Aloft(PlayerController p) { return p != null && (p.MountAir || (p.Morphed && p.TravelState == TravelMode.Flight)); }

        /// <summary>Opens a flying wave: from now on Fly puts its members into the air.</summary>
        internal void BeginWings(Vector3 tear, WarFamily f)
        {
            _wingTear = tear;
            _wingFamily = f;
            _wingBegan = Time.time;
            _rowAt = Time.time + WingGather + 0.4f;
            _landed = 0f;
            float side = Random.value < 0.5f ? -1f : 1f;
            for (int r = 0; r < WingRows; r++) _rows[r] = new Row { Side = side * (28f + 17f * r) };
        }

        /// <summary>Makes room for this many: those nearest to the tear go back into it. How many went.</summary>
        internal int MakeRoom(int need, Vector3 tear)
        {
            int went = 0;
            for (int n = _count + need - Most; n > 0; n--)
            {
                int best = -1;
                float least = float.MaxValue;
                for (int i = 0; i < Most; i++)
                {
                    float d = _alive[i] && !_wing[i].On ? (Agents[i].Pos - tear).sqrMagnitude : float.MaxValue;
                    if (d >= least) continue;
                    least = d;
                    best = i;
                }
                if (best < 0) break;
                Lose(best);
                went++;
            }
            return went;
        }

        /// <summary>One more of the wave leaves the tear. Slot counts from 0.</summary>
        internal bool Fly(int kind, int slot)
        {
            int i = Add(kind, _wingTear, Vector3.forward);
            if (i < 0) return false;
            _wing[i] = new Wing { On = true, Row = slot / WingRow % WingRows, Slot = slot % WingRow, Born = Time.time + slot * 0.06f };
            _body[i].Health.MaxHealth = _health * 2f;
            _body[i].Health.Health = _health * 2f;
            return true;
        }

        /// <summary>The place of a row before it comes: ahead of him to one side, a little higher.</summary>
        private Vector3 RowPlace(int r, PlayerController p, out Vector3 look)
        {
            Vector3 flat = MathUtil.Flat(p.Velocity), ahead = flat.magnitude > 6f ? flat.normalized : Game.Cam != null ? Game.Cam.FlatForward : p.transform.forward;
            Vector3 way = Quaternion.Euler(0f, _rows[r].Side, 0f) * ahead;
            look = -way;
            return SkyHunter.Middle(p) + way * 25f + Vector3.up * (1.2f + 1.6f * r);
        }

        /// <summary>The rows take turns: one shows its lane and comes while the others wait.</summary>
        private void TickWings(PlayerController p, float dt)
        {
            if (Winged == 0 || p == null) return;
            _landed = Aloft(p) ? 0f : _landed + dt;
            float now = Time.time;
            for (int r = 0; r < WingRows; r++)
            {
                _rows[r].T += dt;
                if (_rows[r].State == 1 && _rows[r].T >= WingSign)
                {
                    _rows[r].State = 2;
                    _rows[r].T = 0f;
                    _rows[r].Bites = 0;
                    BattleSounds.Play(BattleSounds.Clip.Slip, _wingFamily, _rows[r].From, 1f, 0.7f);
                }
                else if (_rows[r].State == 2 && _rows[r].T >= (_rows[r].To - _rows[r].From).magnitude / WingSpeed)
                {
                    _rows[r].State = 0;
                    _rows[r].T = 0f;
                    _rows[r].Side = -_rows[r].Side;
                }
            }
            if (now < _rowAt || _landed > 0.5f || !Angry || p.IsDead) return;
            for (int k = 0; k < WingRows; k++)
            {
                int r = k, n = 0;
                float ready = 0f;
                if (_rows[r].State != 0 || _rows[r].T < 1.4f) continue;
                Vector3 mid = Vector3.zero, look, place = RowPlace(r, p, out look);
                for (int i = 0; i < Most; i++)
                {
                    if (!_wing[i].On || !_alive[i] || _wing[i].Row != r) continue;
                    n++;
                    mid += Agents[i].Pos;
                    if ((Agents[i].Pos - place).sqrMagnitude < 12f * 12f) ready++;
                }
                if (n == 0 || ready < n * 0.5f) continue;
                mid /= n;
                Vector3 him = SkyHunter.Middle(p);
                float far = (him - mid).magnitude;
                Vector3 goal = SkyFightRules.Lead(him, p.Velocity, WingSign + far / WingSpeed), way = (goal - mid).normalized;
                _rows[r].From = mid;
                _rows[r].To = goal + way * 17f;
                _rows[r].State = 1;
                _rows[r].T = 0f;
                _rowAt = now + RowRest + WingSign * 0.4f;
                SkyFightFx.Lane(_rows[r].From, _rows[r].To, WingGap * WingRow, _wingFamily, WingSign);
                for (int i = 0; i < Most; i++) if (_wing[i].On && _wing[i].Row == r) _wing[i].Bit = false;
                return;
            }
        }

        /// <summary>One frame of one that flies.</summary>
        private void WingStep(int i, PlayerController p, float now, float dt)
        {
            Agents[i].Rise = Mathf.MoveTowards(Agents[i].Rise, 0f, dt / 0.3f);
            Agents[i].Lift = 0f;
            if (now < _mind[i].FrozenUntil)
            {
                // Solid glass falls out of the air.
                Agents[i].Frozen = 1f;
                Agents[i].Pos.y -= 9f * dt;
                WingLands(i);
                return;
            }
            Agents[i].Frozen = 0f;
            _mind[i].T += dt;
            if (_mind[i].Deed == SwarmDeed.Stun || _mind[i].Deed == SwarmDeed.Thrown)
            {
                _mind[i].Vel = Vector3.Lerp(_mind[i].Vel, Vector3.down * 2.5f, 1f - Mathf.Exp(-3f * dt));
                Agents[i].Pos += _mind[i].Vel * dt;
                Agents[i].Yaw += 260f * dt;
                if (_mind[i].T >= _mind[i].Length) Do(i, SwarmDeed.Run, 0f);
                return;
            }
            Wing w = _wing[i];
            Vector3 pos = Agents[i].Pos, look, goal, place = RowPlace(w.Row, p, out look);
            Vector3 side = MathUtil.RightOf(look) * ((w.Slot - (WingRow - 1) * 0.5f) * WingGap);
            float speed;
            bool home = now - _wingBegan > WingStays, comes = _rows[w.Row].State == 2 && !home;
            if (home)
            {
                goal = _wingTear;
                speed = 26f;
                if ((goal - pos).sqrMagnitude < 9f)
                {
                    _wing[i].On = false;
                    Lose(i);
                    return;
                }
            }
            else if (_landed > 1.2f)
            {
                goal = p.transform.position + MathUtil.Flat(pos - p.transform.position).normalized * 5f;
                speed = 17f;
                WingLands(i);
                if (!_wing[i].On) return;
            }
            else if (_rows[w.Row].State != 0)
            {
                Row row = _rows[w.Row];
                Vector3 way = (row.To - row.From).normalized;
                look = MathUtil.Flat(way).normalized;
                side = MathUtil.RightOf(look) * ((w.Slot - (WingRow - 1) * 0.5f) * WingGap);
                goal = comes ? row.From + side + way * (WingSpeed * row.T) : row.From + side - way * 1.5f;
                speed = comes ? WingSpeed * 1.5f : 30f;
            }
            else
            {
                float age = Mathf.Clamp01((now - w.Born) / WingGather);
                goal = place + side + Vector3.up * (Mathf.Sin(now * 2.4f + i) * 0.5f);
                speed = 40f;
                if (age < 1f)
                {
                    // Out of the tear: one winding ribbon that opens into the rows.
                    float turn = age * 14f + w.Slot * 0.5f + w.Row * 2.1f, wide = 3.4f * Mathf.Sin(Mathf.PI * age);
                    Vector3 line = Vector3.Lerp(_wingTear, goal, age * age * (3f - 2f * age));
                    goal = line + new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), Mathf.Sin(turn * 0.7f)) * wide + Vector3.up * (7f * Mathf.Sin(Mathf.PI * age));
                    speed = 60f;
                }
            }
            Vector3 want = Vector3.ClampMagnitude((goal - pos) * (comes ? 12f : 4f), speed);
            _mind[i].Vel = Vector3.MoveTowards(_mind[i].Vel, want, (comes ? 260f : 90f) * dt);
            pos += _mind[i].Vel * dt;
            float ground;
            if (_landed < 0.5f && Height(pos, out ground) && pos.y < ground + 1.5f) pos.y = ground + 1.5f;
            Agents[i].Pos = pos;
            Agents[i].Push = _mind[i].Vel * 0.25f;
            Agents[i].Phase += 6f * dt;
            // Those with legs stretch as in a leap; the eye glows before its row comes.
            Agents[i].Leap = Agents[i].Kind == (int)SwarmKind.GlassEye ? 0f : 0.42f + 0.08f * Mathf.Sin(now * 7f + i);
            Agents[i].Wind = _rows[w.Row].State == 1 ? Mathf.Clamp01(_rows[w.Row].T / WingSign) : 0f;
            Turn(i, _rows[w.Row].State == 0 ? MathUtil.Flat(p.transform.position - pos) : _mind[i].Vel, 540f, dt);
            if (!comes || w.Bit || _rows[w.Row].Bites >= 2) return;
            Vector3 to = SkyHunter.Middle(p) - pos;
            if (to.magnitude > 1.9f + (p.Mounted ? PetRideRules.Radius(p.MountStage) * 0.6f : 0.2f)) return;
            _wing[i].Bit = true;
            if (p.MountRolls) return;
            _rows[w.Row].Bites++;
            Bite(i, Agents[i].Kind, p, to);
        }

        /// <summary>One that reaches the ground runs like the others from there.</summary>
        private void WingLands(int i)
        {
            float ground;
            Vector3 pos = Agents[i].Pos;
            if (!Height(pos, out ground) || pos.y > ground + 0.7f) return;
            Agents[i].Pos.y = ground;
            Agents[i].Leap = 0f;
            _wing[i] = default(Wing);
            Do(i, SwarmDeed.Run, 0f);
        }
    }
}
