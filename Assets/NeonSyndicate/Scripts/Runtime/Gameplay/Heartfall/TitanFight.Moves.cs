using UnityEngine;

namespace NeonSyndicate
{
    // What the Titan does. One great sign at a time; every blow lands at 0.62 of its move, where the sign has closed. The flood
    // is the rule of the first phase, strings the rule of the second, the race the rule of the third.
    public sealed partial class TitanFight
    {
        private const float Blow = 0.62f, FloodWarn = 2.5f, FloodStays = 3f, FloodEvery = 15f, FloodWide = 72f, SweepFor = 3f, BeamLong = 42f, BeamWide = 4f;

        private string _move;
        private float _moveAt, _moveFor, _nextAt;
        private System.Action _blow;
        private bool _landed;
        private HeartFlood _flood;
        private float _floodAt = -1f, _floodNext;
        private int _floods, _turn;
        private bool _floodHit;
        private HeartBeam _beam;
        private float _beamYaw, _beamTo, _beamHit;
        private bool _beamOn;

        private void Begin(string name, TitanMove move, float seconds, System.Action blow = null)
        {
            StopMove();
            _move = name;
            _moveAt = Time.time;
            _moveFor = seconds;
            _blow = blow;
            _landed = false;
            if (_body != null) _body.Do(move, seconds);
        }

        private void StopMove()
        {
            _move = null;
            _blow = null;
            if (_beam != null) _beam.End();
            _beam = null;
            _beamOn = false;
        }

        private void TickMoves(float dt)
        {
            HeartfallBook b = _run.Book;
            BattleFighter near = _run.Party.Nearest(Feet, b);
            if (near != null) _body.Gaze(near.Middle);
            if (_move != null)
            {
                float t = (Time.time - _moveAt) / _moveFor;
                if (!_landed && t >= Blow)
                {
                    _landed = true;
                    if (_blow != null) _blow();
                }
                if (_beam != null) TickBeam(dt, near);
                if (t < 1f) return;
                StopMove();
                _nextAt = Time.time + Wait(b.Phase) * _run.Press;
                Settle(b);
                return;
            }
            if (b.Phase == 2 && b.HeartFor > 0f) return;
            Walk(b, near, dt);
            if (_run.Quiet || near == null || Time.time < _nextAt) return;
            Choose(b, near);
        }

        private static float Wait(int phase) { return phase == 1 ? 1.9f : phase == 2 ? 1.9f : 1.4f; }

        private void Settle(HeartfallBook b)
        {
            if (_body == null) return;
            if (b.Phase == 3) _body.Do(TitanMove.Kneel, 4f);
            else if (b.Phase == 2 && b.HeartFor > 0f) _body.Do(TitanMove.OnHands, 3f);
            else _body.Do(TitanMove.Stand, 3f);
        }

        /// <summary>In the first phase it walks at whoever is nearest, tied to the field; later it only turns.</summary>
        private void Walk(HeartfallBook b, BattleFighter near, float dt)
        {
            if (near == null || b.Phase == 3) return;
            Vector3 to = MathUtil.Flat(near.Feet - Feet);
            float turn = Mathf.DeltaAngle(_root.eulerAngles.y, MathUtil.YawOf(to)), rate = b.Phase == 1 ? 40f : 24f;
            float step = Mathf.Abs(turn) > 4f ? Mathf.Clamp(turn, -rate * dt, rate * dt) : 0f;
            _root.rotation = Quaternion.Euler(0f, _root.eulerAngles.y + step, 0f);
            float speed = 0f;
            if (b.Phase == 1 && to.magnitude > 15f && Mathf.Abs(turn) < 40f)
            {
                Vector3 next = Feet + _root.forward * 2.6f * dt;
                if (MathUtil.FlatDistance(next, _run.Site.Centre) < 22f)
                {
                    speed = 2.6f;
                    _root.position = new Vector3(next.x, _run.Site.Centre.y, next.z);
                }
            }
            _body.Step(speed, step / Mathf.Max(0.0001f, dt));
        }

        private void Choose(HeartfallBook b, BattleFighter near)
        {
            _turn++;
            BattleFighter aim = _run.Party[_turn % _run.Party.Count];
            if (!aim.Here || !b.IsUp(aim.Index)) aim = near;
            Vector3 to = MathUtil.Flat(aim.Feet - Feet);
            float far = to.magnitude, high = aim.Feet.y - Feet.y;
            bool left = Vector3.Dot(_root.right, to) < 0f, ground = high < 4f;
            if (b.Phase == 1)
            {
                // Nobody sits on its head or hides behind it: the crown flares.
                bool over = !ground && high > 9f && (far < 8.5f || Vector3.Angle(_root.forward, to) > 105f && far < 17f);
                if (over && _turn % 2 == 0) Flare();
                else if (ground && far < 11f) Footfall(left);
                else if (!ground && far < 23f && _turn % 3 == 0) Backhand(left, true);
                else if (!ground && far < 20f && _turn % 3 == 1 && !b.Broken(left ? TitanPart.ForearmL : TitanPart.ForearmR)) Grasp(left);
                else Lances(b, 1);
            }
            else if (b.Phase == 2)
            {
                int k = _turn % 4;
                if (k == 0) HeartBeamNow(aim);
                else if (k == 1 && far < 24f) Backhand(left, false);
                else if (k == 2) Rain();
                else if (far < 13f) Footfall(left);
                else Backhand(left, false);
            }
            else
            {
                int k = _turn % 3;
                if (k == 0) Recall();
                else if (k == 1) HeartBeamNow(aim);
                else Lances(b, 3);
            }
        }

        private static CharacterBase Nobody { get { return null; } }

        // ------------------------------------------------------------------ the blows

        private void Sign(Vector3 at, float pitch) { BattleSounds.Play(BattleSounds.Clip.TellBig, WarFamily.Void, at, 1f, pitch); }

        /// <summary>Lines run from the horns to every fighter, then the lances land. Fewer with every horn that broke.</summary>
        private void Lances(HeartfallBook b, int phase)
        {
            int horns = (b.Broken(TitanPart.CrownL) ? 0 : 1) + (b.Broken(TitanPart.CrownR) ? 0 : 1);
            if (phase == 1 && horns == 0) { Backhand(_turn % 2 == 0, true); return; }
            int n = horns >= 2 ? 5 : 3;
            Begin("crown lances", TitanMove.CrownLances, 2.3f);
            Sign(CrownAt, 1.3f);
            for (int i = 0; i < n; i++)
            {
                BattleFighter f = _run.Party[i % _run.Party.Count];
                if (!f.Here || !b.IsUp(f.Index)) f = _run.Party.Nearest(Feet, b);
                if (f == null) return;
                int k = i;
                StartCoroutine(After(0.28f * i, () =>
                {
                    Vector3 from = _body.Point(k % 2 == 0 ? TitanPart.CrownL : TitanPart.CrownR), at = f.Middle + f.Velocity * (k < 2 ? 0.25f : 0.8f);
                    HeartFx.Lance(from, at, 1.15f, 1.4f);
                    _run.Comes(at, 2.4f, 1.15f, BattleAnswer.Slip, false);
                    StartCoroutine(After(1.15f, () => _run.Ball(at, 2.4f, 0.085f, Nobody, WarFamily.Void, BattleAnswer.Slip, true, false)));
                }));
            }
        }

        /// <summary>A ball of dark light grows round its head and bursts: whoever circles too near has to get away.</summary>
        private void Flare()
        {
            float seconds = 2.3f;
            Begin("crown flare", TitanMove.Roar, seconds, () =>
            {
                Vector3 at = CrownAt;
                HeartFx.Stomp(at, 9f);
                BattleFx.Ring(WarFamily.Void, at, Vector3.up, 2f, FlareWide, 1.2f, 0.5f, true);
                BattleFx.Ring(WarFamily.Void, at, _root.forward, 2f, FlareWide, 1.2f, 0.5f, true);
                _run.Ball(at, FlareWide, 0.15f, Nobody, WarFamily.Void, BattleAnswer.Slip, true, true);
                BattleSounds.Play(BattleSounds.Clip.HitBig, WarFamily.Void, at, 1f, 0.5f);
                if (Game.Cam != null) Game.Cam.Shake(0.8f);
            });
            HeartFx.Grasp(_body.Bone(TitanBone.Head), FlareWide, seconds * Blow);
            Sign(CrownAt, 0.75f);
        }

        private const float FlareWide = 12f;

        private void Grasp(bool left)
        {
            float seconds = 2.1f;
            _graspLeft = left;
            Begin("grasp", left ? TitanMove.GraspL : TitanMove.GraspR, seconds, () =>
            {
                Vector3 at = _body.Palm(left);
                if (_run.Ball(at, 5f, 0.17f, Nobody, WarFamily.Void, BattleAnswer.Slip, false, true) > 0 && Game.Cam != null) Game.Cam.Shake(0.8f);
                BattleSounds.Play(BattleSounds.Clip.HitBig, WarFamily.Void, at, 1f, 0.6f);
            });
            HeartFx.Grasp(_body.Bone(left ? TitanBone.HandL : TitanBone.HandR), 5f, seconds * Blow);
            Sign(_body.Palm(left), 0.9f);
        }

        /// <summary>The great arm sweeps half round it: high in the first phase, over the ground in the second.</summary>
        private void Backhand(bool left, bool high)
        {
            bool weak = _run.Book.Broken(left ? TitanPart.ShoulderL : TitanPart.ShoulderR);
            float reach = _run.Book.Broken(left ? TitanPart.ForearmL : TitanPart.ForearmR) ? 16f : 23f, seconds = weak ? 2.9f : 2.45f;
            Begin(high ? "high backhand" : "low backhand", high ? (left ? TitanMove.BackhandL : TitanMove.BackhandR) : left ? TitanMove.LowBackhandL : TitanMove.LowBackhandR, seconds, () =>
            {
                float ground = Feet.y;
                for (int i = 0; i < _run.Party.Count; i++)
                {
                    BattleFighter f = _run.Party[i];
                    if (!f.Here || !_run.Book.IsUp(i)) continue;
                    Vector3 to = MathUtil.Flat(f.Middle - Feet);
                    float y = f.Middle.y - ground;
                    if (to.magnitude > reach || to.magnitude < 5f || Vector3.Angle(_root.forward, to) > 100f) continue;
                    if (high ? y < 8.5f || y > 18f : y > 3.6f || HeartRun.Over(f, ground)) continue;
                    if (f.Struck(_run.Harm(0.17f), Feet, Nobody, WarFamily.Void, high ? BattleAnswer.Slip : BattleAnswer.Slip, false, true))
                        f.Throw((to.normalized + _root.right * (left ? 1f : -1f)).normalized * 8f + Vector3.up * 3f, 0.9f);
                }
                if (!high) HeartFx.Stomp(Feet + _root.forward * 12f, 10f);
                if (Game.Cam != null) Game.Cam.Shake(0.6f);
            });
            Sign(_body.Palm(left), 0.7f);
            if (!high) BattleFx.Ring(WarFamily.Void, Feet + Vector3.up * 0.2f, Vector3.up, 6f, reach, 0.6f, seconds * Blow, false);
        }

        private void Footfall(bool left)
        {
            float seconds = 1.9f;
            Begin("footfall", TitanMove.Footfall, seconds, () =>
            {
                Vector3 at = _body.Sole(false);
                at.y = Feet.y;
                HeartFx.Stomp(at, 9f);
                _run.Ring(at, 0f, 9f, 0.14f, Nobody, WarFamily.Void, BattleAnswer.Slip, true, true, true);
                if (Game.Cam != null) Game.Cam.Shake(0.8f);
                Pad.Rumble(0.8f, 0.5f, 0.35f);
            });
            Vector3 mark = _body.Sole(false);
            BattleFx.Ring(WarFamily.Void, new Vector3(mark.x, Feet.y + 0.15f, mark.z), Vector3.up, 9f, 1f, 0.5f, seconds * Blow, false);
            Sign(mark, 0.8f);
        }

        // ------------------------------------------------------------------ the beam of the heart

        private void HeartBeamNow(BattleFighter aim)
        {
            Begin("heart beam", TitanMove.HeartBeam, 2f + SweepFor + 0.6f);
            _beam = HeartFx.Beam(BeamLong, BeamWide);
            float to = MathUtil.YawOf(MathUtil.Flat(aim.Feet - Feet)), side = Vector3.Dot(_root.right, MathUtil.Flat(aim.Feet - Feet)) < 0f ? -1f : 1f;
            _beamYaw = to - side * 62f;
            _beamTo = to + side * 75f;
            _beamOn = false;
            _beamHit = 0f;
            Sign(_body.ChestSlit, 1f);
        }

        private void TickBeam(float dt, BattleFighter near)
        {
            float age = Time.time - _moveAt;
            Vector3 from = _body.ChestSlit;
            if (age > 2f)
            {
                _beamYaw = Mathf.MoveTowardsAngle(_beamYaw, _beamTo, 138f / SweepFor * dt);
                if (!_beamOn) { _beamOn = true; _beam.Fire = true; if (Game.Cam != null) Game.Cam.Shake(0.5f); }
            }
            else _beam.Warn = age / 2f;
            // It strikes the ground some way out and runs over it.
            Vector3 way = (MathUtil.DirFromYaw(_beamYaw) * 26f + Vector3.up * (Feet.y + 1f - from.y)).normalized;
            _beam.Aim(from, way);
            if (age > 2f + SweepFor) { _beam.End(); _beam = null; return; }
            if (!_beamOn || Time.time < _beamHit) return;
            for (int i = 0; i < _run.Party.Count; i++)
            {
                BattleFighter f = _run.Party[i];
                if (!f.Here || !_run.Book.IsUp(i)) continue;
                Vector3 flat = MathUtil.Flat(f.Feet - Feet);
                float along = Vector3.Dot(flat, MathUtil.DirFromYaw(_beamYaw));
                if (along < 3f || along > BeamLong || Mathf.Abs(Vector3.Dot(flat, MathUtil.RightOf(MathUtil.DirFromYaw(_beamYaw)))) > BeamWide * 0.5f + 0.4f) continue;
                // High fliers are over it, and an anchor between them stops it.
                float beamY = from.y + way.y / Mathf.Max(0.2f, MathUtil.Flat(way).magnitude) * along;
                if (f.Middle.y > Mathf.Max(beamY, Feet.y) + 4f || Shaded(f.Feet)) continue;
                if (f.Struck(_run.Harm(0.16f), Feet, Nobody, WarFamily.Glass, BattleAnswer.Parry, true, true)) _beamHit = Time.time + 0.9f;
            }
        }

        private bool Shaded(Vector3 p)
        {
            for (int i = 0; i < _field.Anchors.Count; i++)
                if (_field.Anchors[i].Standing && MathUtil.FlatDistance(_field.Anchors[i].At, Feet) < MathUtil.FlatDistance(p, Feet) && HeartRun.OffLane(_field.Anchors[i].At, Feet, p) < 1.4f) return true;
            return false;
        }

        // ------------------------------------------------------------------ rain and recall

        private void Rain()
        {
            Begin("shard rain", TitanMove.ShardRain, 2.9f);
            Sign(CrownAt, 1.1f);
            for (int i = 0; i < 8; i++)
            {
                BattleFighter f = _run.Party[i % _run.Party.Count];
                Vector3 at = i < _run.Party.Count ? f.Feet : f.Feet + MathUtil.DirFromYaw(i * 77f + _turn * 31f) * (5f + 1.6f * i);
                at = _run.Site.Floor(at);
                float warn = 1.5f + 0.12f * i;
                HeartFx.RainCircle(at, 4f, warn);
                _run.Comes(at, 4f, warn, BattleAnswer.Slip, true);
                StartCoroutine(After(warn, () => _run.Ring(at, 0f, 4f, 0.12f, Nobody, WarFamily.Glass, BattleAnswer.Slip, true, false, false)));
            }
        }

        private void Recall()
        {
            Begin("recall", TitanMove.RecallPull, 2.5f);
            HeartFx.Recall(Feet, 58f, 2.5f);
            Sign(HeartAt, 0.6f);
            StartCoroutine(Pulls(2.3f));
            StartCoroutine(After(2.5f, () =>
            {
                if (_run.Book.Phase != 3 || _run.Book.Act != HeartAct.Titan) return;
                Begin("recall slam", TitanMove.RecallSlam, 1.3f, () =>
                {
                    HeartFx.Stomp(Feet + _root.forward * 4f, 15f);
                    _run.Ring(Feet + _root.forward * 4f, 0f, 15f, 0.2f, _part[(int)TitanPart.Heart], WarFamily.Void, BattleAnswer.Parry, true, true, false);
                    if (Game.Cam != null) Game.Cam.Shake(1f);
                    Pad.Rumble(1f, 0.6f, 0.4f);
                });
            }));
        }

        /// <summary>Everybody who stands on the ground is drawn in. Who is one with his pet is too heavy.</summary>
        private System.Collections.IEnumerator Pulls(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && !_gone)
            {
                for (int i = 0; i < _run.Party.Count; i++)
                {
                    BattleFighter f = _run.Party[i];
                    if (!f.Here || f.IsOne || f.Rides || !_run.Book.IsUp(i)) continue;
                    Vector3 to = MathUtil.Flat(Feet - f.Feet);
                    if (to.magnitude > 58f || to.magnitude < 9f) continue;
                    f.Draw(to.normalized * 5.5f);
                }
                yield return null;
            }
        }

        // ------------------------------------------------------------------ the flood

        private void TickFlood(float dt)
        {
            HeartfallBook b = _run.Book;
            if (b.Phase != 1 || b.Shift > 0f) return;
            if (_floodAt < 0f)
            {
                if (_floodNext <= 0f) _floodNext = Time.time + 7f;
                if (Time.time < _floodNext || _run.Quiet) return;
                _floodAt = Time.time;
                _floodHit = false;
                _flood = HeartFx.Flood(_run.Site.Centre, FloodWide);
                float warn = FloodWarn + (_floods == 0 ? 1.5f : 0f);
                _floodFor = warn;
                _floods++;
                Sign(Feet, 0.5f);
                if (_floods <= 2) Say("The ground drinks the tide. Get off it!", 3.5f);
                MoveBook.Teach("heart.tide");
                return;
            }
            float t = Time.time - _floodAt;
            if (t < _floodFor)
            {
                if (_flood != null) _flood.Warn = t / _floodFor;
                return;
            }
            float up = t - _floodFor;
            if (_flood != null) _flood.Level = Mathf.Clamp01(up / 0.35f) * Mathf.Clamp01((FloodStays - up) / 0.6f);
            if (!_floodHit && up > 0.3f)
            {
                _floodHit = true;
                float ground = _run.Site.Centre.y;
                for (int i = 0; i < _run.Party.Count; i++)
                {
                    BattleFighter f = _run.Party[i];
                    if (!f.Here || !_run.Book.IsUp(i) || f.Rides || HeartRun.Over(f, ground) || MathUtil.FlatDistance(f.Feet, _run.Site.Centre) > FloodWide) continue;
                    if (f.Struck(_run.Harm(0.15f), Feet, Nobody, WarFamily.Storm, BattleAnswer.Slip, false, true)) f.Throw(Vector3.up * 7f + MathUtil.Flat(f.Feet - Feet).normalized * 3f, 0.8f);
                }
                if (Game.Cam != null) Game.Cam.Shake(0.6f);
            }
            if (up < FloodStays) return;
            EndFlood();
            _floodNext = Time.time + (b.ActTime > 190f ? 9f : FloodEvery) * _run.Press;
        }

        private float _floodFor;

        private void EndFlood()
        {
            if (_flood != null) _flood.End();
            _flood = null;
            _floodAt = -1f;
        }
    }
}
