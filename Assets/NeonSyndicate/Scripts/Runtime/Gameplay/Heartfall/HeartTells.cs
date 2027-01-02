using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>A blow of the battlefield that is on its way to a place.</summary>
    internal struct HeartDue
    {
        public Vector3 At;
        public float Radius, When;
        public BattleAnswer Best;
        /// <summary>It fills a ring on the ground (else a ball in the air).</summary>
        public bool Ground;
    }

    /// <summary>The next blow that reaches a fighter who stays where they are: what a good player reads from the signs on the field.</summary>
    internal struct HeartDanger
    {
        /// <summary>Seconds until it lands.</summary>
        public float Left;
        public BattleAnswer Best;
        public Vector3 From;
        /// <summary>It runs along the ground: a jump is enough.</summary>
        public bool Jump;
        public string What;
    }

    // What the signs of the battle say, in numbers: for the test player and for Echoes that want to get out of the way.
    public sealed partial class HeartfallSystem
    {
        internal WardenPair PairNow { get { return _pair; } }
        internal TitanFight TitanNow { get { return _titan; } }

        /// <summary>How much farther the camera stands back while the giant is near: 1 anywhere else.</summary>
        internal static float CameraFar
        {
            get
            {
                HeartfallSystem s = Instance;
                if (s == null || s._run == null || s._titan == null || s._scene != Scene.Fighting || s._run.Party.Mine == null) return 1f;
                return Mathf.Lerp(1.42f, 1f, Mathf.InverseLerp(22f, 46f, MathUtil.FlatDistance(s._run.Party.Mine.Feet, s._titan.Feet)));
            }
        }

        /// <summary>The camera does not go into the giant.</summary>
        internal static float CameraRoom(Vector3 from, Vector3 dir, float most) { return Instance != null && Instance._titan != null ? Instance._titan.CameraRoom(from, dir, most) : most; }
        internal Vector3 AnchorAt(int i) { return _field != null && i >= 0 && i < _field.Anchors.Count ? _field.Anchors[i].At : _run.Site.Centre; }
        internal Vector3 MouthAt(int i) { return _mouth[i] != null ? _mouth[i].transform.position : _run.Site.At(HeartfallRules.AnchorAngle(i), HeartfallRules.MouthRing); }
        internal CharacterBase SealAt(int i) { return i >= 0 && i < _seals.Length ? _seals[i] : null; }
        internal bool Struck { get { return _struck; } }

        /// <summary>The chest of the fighter of this PC, when it stands there.</summary>
        internal bool ChestAt(out Vector3 at)
        {
            at = Vector3.zero;
            if (_chests == null || _chests.Length == 0 || _chests[0] == null) return false;
            at = _chests[0].transform.position;
            return true;
        }

        /// <summary>The nearest full enemy of the waves (null when none is near).</summary>
        internal NpcController FoeNear(Vector3 at, float reach)
        {
            NpcController best = null;
            float bd = reach * reach;
            for (int i = 0; i < _foes.Count; i++)
            {
                NpcController n = _foes[i].Npc;
                if (n == null || n.IsDead) continue;
                float d = MathUtil.FlatSqrDistance(n.transform.position, at);
                if (d < bd) { bd = d; best = n; }
            }
            return best;
        }

        /// <summary>The blow that reaches this fighter first. False when nothing is on its way.</summary>
        internal bool Tell(BattleFighter f, out HeartDanger d)
        {
            d = new HeartDanger { Left = 99f };
            if (_run == null || f == null || !f.Here) return false;
            HeartDanger one;
            for (int i = 0; i < _pairs.Count; i++) if (_pairs[i] != null && _pairs[i].Tell(f, out one) && one.Left < d.Left) d = one;
            if (_titan != null && _titan.Tell(f, out one) && one.Left < d.Left) d = one;
            List<HeartDue> due = _run.Due;
            for (int i = 0; i < due.Count; i++)
            {
                float left = due[i].When - Time.time;
                if (left < 0f || left >= d.Left) continue;
                if (due[i].Ground ? MathUtil.FlatDistance(f.Feet, due[i].At) > due[i].Radius || HeartRun.Over(f, due[i].At.y) : (f.Middle - due[i].At).magnitude > due[i].Radius + 0.9f) continue;
                d = new HeartDanger { Left = left, Best = due[i].Best, From = due[i].At, Jump = false, What = due[i].Ground ? "circle" : "lance" };
            }
            if (_dustAt >= 0f && (_dusted & (1 << f.Index)) == 0 && f.Feet.y < _run.Site.Centre.y + DustHigh)
            {
                float far = MathUtil.FlatDistance(f.Feet, _run.Site.Centre), u = (Time.time - _dustAt) / DustSeconds;
                for (float ahead = 0f; ahead < 1.2f; ahead += 0.05f)
                {
                    if (HeartFxRules.RingRadius(DustFrom, DustTo, u + ahead / DustSeconds) < far) continue;
                    if (ahead < d.Left) d = new HeartDanger { Left = ahead, Best = BattleAnswer.Slip, From = _run.Site.Centre, What = "dust" };
                    break;
                }
            }
            for (int i = 0; i < _foes.Count; i++)
            {
                NpcController n = _foes[i].Npc;
                BattleAnswer best;
                float run, left;
                if (n == null || n.IsDead || n.Target != f.Body || n.SignFlies || !((ICrystalSign)n).CrystalSign(out best, out run, out left) || best == BattleAnswer.None) continue;
                left += n.SignTravel(MathUtil.FlatDistance(n.transform.position, f.Feet));
                if (left < d.Left) d = new HeartDanger { Left = left, Best = best, From = n.transform.position, What = "foe" };
            }
            float sign;
            Vector3 from;
            if (f.Mine && SkyHunters.Instance != null && SkyHunters.Instance.NextSign(out sign, out from) && sign < d.Left)
                d = new HeartDanger { Left = sign, Best = BattleAnswer.Slip, From = from, What = "sky" };
            NpcController owner;
            BattleAnswer bolt;
            float lands;
            if (f.Mine && CrewBattle.Instance != null && CrewBattle.Instance.NextBolt(f.Middle, out owner, out bolt, out lands) && lands < d.Left)
                d = new HeartDanger { Left = lands, Best = bolt, From = owner != null ? owner.transform.position : f.Feet + Vector3.forward, What = "bolt" };
            return d.Left < 98f;
        }
    }

    public sealed partial class SkyHunters
    {
        /// <summary>The sign of a hunter that will strike next: seconds until it does.</summary>
        internal bool NextSign(out float left, out Vector3 from)
        {
            left = 99f;
            from = Vector3.zero;
            for (int i = 0; i < _all.Count; i++)
            {
                if (_all[i] == null || _all[i].Phase != SkyPhase.Sign || _all[i].Body == null) continue;
                float t = _all[i].SignLeft;
                if (t < 0f || t >= left) continue;
                left = t;
                from = _all[i].Body.transform.position;
            }
            return left < 98f;
        }
    }

    internal sealed partial class SkyHunter
    {
        internal float SignLeft { get { return Phase == SkyPhase.Sign ? SkyFightRules.Sign(Move, Late) - _t : -1f; } }
    }

    public sealed partial class WardenPair
    {
        /// <summary>The blow of this pair that would reach the fighter, while its sign runs.</summary>
        internal bool Tell(BattleFighter f, out HeartDanger d)
        {
            d = new HeartDanger { Left = 99f };
            if (_move == WardenMove.None || (_struck && _spec.Shape != WardenShape.Thread)) return false;
            if (_spec.Low && HeartRun.Over(f, _from.y)) return false;
            float left = _sign - _moveT;
            if (_spec.Shape == WardenShape.Thread)
            {
                Vector3 to = MathUtil.Flat(f.Feet - _from);
                float along = Vector3.Dot(to, _dir), side = Mathf.Abs(Vector3.Dot(to, new Vector3(_dir.z, 0f, -_dir.x)));
                if (along < -1f || along > _spec.Reach || side > 8.5f) return false;
                left += along / _spec.Reach;
                if (left < 0f) return false;
            }
            else if (!WardenRules.Reaches(in _spec, f.Feet, _from, _dir, _aimAt, 0.45f)) return false;
            d = new HeartDanger { Left = left, Best = _spec.Best, From = _spec.Shape == WardenShape.RingAim ? _aimAt : _from, Jump = _spec.Low, What = _move.ToString() };
            return true;
        }

        /// <summary>The thread of the second pair, while it holds: between the two, or the near end of the long line from the one body to the shard.</summary>
        internal bool ThreadAt(out Vector3 a, out Vector3 b)
        {
            if (!ThreadHolds(out a, out b)) return false;
            float flat = MathUtil.FlatDistance(a, b);
            if (_one && flat > 4f) b = Vector3.Lerp(a, b, 4f / flat);
            return true;
        }

        internal bool IsOneBody { get { return _one; } }
        internal bool Fights { get { return _phase == Phase.Two || _phase == Phase.One; } }
        internal bool ManDown { get { return _manDown; } }
        internal bool BeastDown { get { return _beastDown; } }
        internal int Number { get { return _i; } }
    }

    public sealed partial class TitanFight
    {
        private bool _graspLeft;

        /// <summary>The blow of the Titan that would reach the fighter, while its sign runs (lances and circles are in the run's list).</summary>
        internal bool Tell(BattleFighter f, out HeartDanger d)
        {
            d = new HeartDanger { Left = 99f };
            if (_body == null || _gone) return false;
            Vector3 feet = f.Feet, mid = f.Middle;
            float ground = Feet.y, far = MathUtil.FlatDistance(mid, Feet), y = mid.y - ground;
            if (_move != null && !_landed && _blow != null)
            {
                bool hit = false, jump = false;
                BattleAnswer best = BattleAnswer.Slip;
                switch (_move)
                {
                    case "footfall": hit = MathUtil.FlatDistance(feet, _body.Sole(false)) < 9.6f && !HeartRun.Over(f, ground); jump = true; break;
                    case "grasp": hit = (mid - _body.Palm(_graspLeft)).magnitude < 8.5f; break;
                    case "crown flare": hit = (mid - CrownAt).magnitude < FlareWide + 0.8f; break;
                    case "high backhand": hit = far > 4.5f && far < 23.5f && y > 8f && y < 18.5f; break;
                    case "low backhand": hit = far > 4.5f && far < 23.5f && y < 4f && !HeartRun.Over(f, ground); jump = true; break;
                    case "recall slam": hit = MathUtil.FlatDistance(feet, Feet + _root.forward * 4f) < 15.5f; best = BattleAnswer.Parry; break;
                }
                if (hit) d = new HeartDanger { Left = _moveAt + Blow * _moveFor - Time.time, Best = best, From = _move == "crown flare" ? CrownAt : _move == "grasp" ? _body.Palm(_graspLeft) : Feet, Jump = jump, What = _move };
            }
            if (_beam != null && far > 3f && far < BeamLong && !Shaded(feet) && y < 9f)
            {
                float age = Time.time - _moveAt, turn = Mathf.DeltaAngle(_beamYaw, _beamTo), way = turn < 0f ? -1f : 1f;
                float gap = Mathf.DeltaAngle(_beamYaw, MathUtil.YawOf(MathUtil.Flat(feet - Feet))) * way - Mathf.Atan2(BeamWide * 0.5f + 0.4f, far) * Mathf.Rad2Deg;
                if (gap > -6f && gap < Mathf.Abs(turn) + 4f)
                {
                    float left = Mathf.Max(0f, 2f - age) + Mathf.Max(0f, gap) / (138f / SweepFor);
                    if (left < d.Left) d = new HeartDanger { Left = left, Best = BattleAnswer.Parry, From = Feet, What = "beam" };
                }
            }
            if (_floodAt >= 0f && !_floodHit && !f.Rides && MathUtil.FlatDistance(feet, _run.Site.Centre) <= FloodWide)
            {
                float left = _floodAt + _floodFor + 0.3f - Time.time;
                if (left > 0f && left < d.Left) d = new HeartDanger { Left = left, Best = BattleAnswer.Slip, From = Feet, Jump = true, What = "tide" };
            }
            return d.Left < 98f;
        }

        /// <summary>The strings that still hold: where each is tied to the ground.</summary>
        internal bool TieAt(int i, out Vector3 foot)
        {
            foot = _tie[i & 7];
            return _run.Book.Phase == 2 && (_run.Book.Strings & (1 << i)) != 0 && _string[i] != null;
        }

        internal bool Flooding { get { return _floodAt >= 0f; } }
        internal CharacterBase PartAt(TitanPart p) { Creature c = _part[(int)p]; return c != null && c.gameObject.activeSelf ? c : null; }
    }
}
