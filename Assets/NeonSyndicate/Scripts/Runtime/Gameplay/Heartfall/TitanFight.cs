using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Titan as a fight: the body of Ombral, its ten parts that can be struck, the strings that tie it to the earth, the
    /// columns of wind on the anchors that still stand, and what it does (TitanFight.Moves). Life, parts and phases are in the
    /// book; this class shows them and hears every blow.
    /// </summary>
    public sealed partial class TitanFight : MonoBehaviour
    {
        private const float StringRing = 13f, WindWide = 4f, WindHigh = 24f;

        private HeartRun _run;
        private TitanBody _body;
        private HeartField _field;
        private HeartTally _tally;
        private readonly Creature[] _part = new Creature[(int)TitanPart.Count];
        private readonly HeartString[] _string = new HeartString[8];
        private readonly Vector3[] _tie = new Vector3[8];
        private readonly float[] _strain = new float[8];
        private readonly List<HeartWind> _winds = new List<HeartWind>(3);
        private readonly List<Vector3> _windAt = new List<Vector3>(3);
        private Transform _root;
        private float _rising, _heartbeat;
        private bool _stands, _gone;

        /// <summary>It lies and is done (the last picture runs).</summary>
        public bool Fallen { get; private set; }
        public Vector3 HeartAt { get { return _body != null ? _body.Point(TitanPart.Heart) : _run.Site.Centre + Vector3.up * 9f; } }
        public Vector3 CrownAt { get { return _body != null ? _body.Point(TitanPart.CrownL) : _run.Site.Centre + Vector3.up * 18f; } }
        public Vector3 Feet { get { return _root != null ? _root.position : _run.Site.Centre; } }

        /// <summary>The way it looks.</summary>
        public Vector3 Ahead { get { return _root != null ? MathUtil.Flat(_root.forward).normalized : Vector3.forward; } }

        /// <summary>The part an Echo should strike now.</summary>
        public CharacterBase AimFor(int fighter)
        {
            HeartfallBook b = _run.Book;
            if ((b.HeartIsOpen || b.Phase == 3) && _part[(int)TitanPart.Heart] != null) return _part[(int)TitanPart.Heart];
            for (int n = 0; n < (int)TitanPart.Heart; n++)
            {
                int p = (n + fighter * 2) % (int)TitanPart.Heart;
                if (_part[p] != null && !b.Broken((TitanPart)p) && (b.Phase > 1 || HeartfallRules.Asked(1, (TitanPart)p))) return _part[p];
            }
            return _part[(int)TitanPart.Chest];
        }

        /// <summary>A string that still holds, for an Echo's Link.</summary>
        public bool StringFor(int fighter, out Vector3 foot)
        {
            foot = Feet;
            for (int n = 0; n < _string.Length; n++)
            {
                int i = (n + fighter * 3) % _string.Length;
                if ((_run.Book.Strings & (1 << i)) == 0) continue;
                foot = _tie[i];
                return true;
            }
            return false;
        }

        public string DebugState
        {
            get
            {
                HeartfallBook b = _run.Book;
                return "Titan phase " + b.Phase + " life " + (b.Life01 * 100f).ToString("0") + " strings " + System.Convert.ToString(b.Strings, 2) + " heart " + b.HeartFor.ToString("0") + " race " + b.Race.ToString("0") + " does " + (_body != null ? _body.Now.ToString() : "-") + (_move != null ? " (" + _move + ")" : "");
            }
        }

        // ------------------------------------------------------------------ it stands up

        internal static TitanFight Raise(HeartRun run, HeartField field, HeartTally tally)
        {
            GameObject go = new GameObject("Titan fight");
            go.transform.SetParent(run.Home, false);
            TitanFight t = go.AddComponent<TitanFight>();
            t._run = run;
            t._field = field;
            t._tally = tally;
            t._rising = 0f;
            return t;
        }

        private void Stand()
        {
            _stands = true;
            BattleFighter near = _run.Party.Nearest(_run.Site.Centre, _run.Book);
            float yaw = MathUtil.YawOf(MathUtil.Flat((near != null ? near.Feet : _run.Site.At(180f, 30f)) - _run.Site.Centre));
            _body = TitanBody.Make(transform, _run.Site.Centre, yaw);
            if (_body == null)
            {
                Log.Error(HeartfallSystem.LogPrefix + "The Titan's body is missing on this PC.");
                GameObject plain = new GameObject("Titan");
                plain.transform.SetParent(transform, false);
                plain.transform.position = _run.Site.Centre;
                _root = plain.transform;
                // Nobody to fight must never stop the battle (the same rule as for the Wardens).
                _run.Book.DebugAct(HeartAct.Won);
                return;
            }
            _root = _body.transform;
            _body.Do(TitanMove.Rise, HeartfallBook.RiseSeconds - 2.2f);
            for (int i = 0; i < _part.Length; i++)
            {
                TitanPart p = (TitanPart)i;
                _part[i] = Creature.MakeTarget(transform, NameOf(p), _body.Point(p), _body.Size(p), HeartRun.Tag, info => Struck(p, info));
                _part[i].Health.Surface = ImpactSurface.Crystal;
            }
            for (int i = 0; i < _field.Anchors.Count; i++)
            {
                if (!_run.Book.Stands(i)) continue;
                _winds.Add(HeartFx.Wind(_field.Anchors[i].At, WindWide, WindHigh));
                _windAt.Add(_field.Anchors[i].At);
            }
        }

        private static string NameOf(TitanPart p)
        {
            switch (p)
            {
                case TitanPart.CrownL: return "Left horn";
                case TitanPart.CrownR: return "Right horn";
                case TitanPart.ShoulderL: return "Left shoulder";
                case TitanPart.ShoulderR: return "Right shoulder";
                case TitanPart.ForearmL: return "Left forearm";
                case TitanPart.ForearmR: return "Right forearm";
                case TitanPart.Chest: return "Chest plate";
                case TitanPart.KneeL: return "Left knee";
                case TitanPart.KneeR: return "Right knee";
                default: return "The heart";
            }
        }

        // ------------------------------------------------------------------ blows on it

        private float Struck(TitanPart p, DamageInfo info)
        {
            if (_gone || _run == null) return 0f;
            BattleFighter f = _run.Party.Of(info.Source);
            if (f == null) return 0f;
            HeartfallBook b = _run.Book;
            bool great = _run.Twin || (f.Mine && Game.Bonds != null && Game.Bonds.GreatHolds);
            float took = b.TitanStruck(p, info.Amount, f.Index, great, f.IsOne);
            if (_body != null) _body.Hit(p, Mathf.Clamp01(0.3f + info.Amount / 400f));
            if (took <= 0f) return 0f;
            _tally.Dealt(f.Index, took);
            if (great) _tally.Best(f.Index, 30f + took * 0.02f, "a great attack on the Titan");
            return took;
        }

        // ------------------------------------------------------------------ the book speaks

        internal void Hear(HeartWord w)
        {
            switch (w.What)
            {
                case HeartNews.PartBroke: PartBroke((TitanPart)w.A); break;
                case HeartNews.PhaseEnds: PhaseEnds(w.A); break;
                case HeartNews.PhaseBegins: PhaseBegins(w.A); break;
                case HeartNews.StringCut: StringCut(w.A, w.B); break;
                case HeartNews.HeartOpens: HeartOpens(); break;
                case HeartNews.HeartShuts: HeartShuts(); break;
                case HeartNews.RaceBegins: RaceBegins(w.A); break;
                case HeartNews.RaceLost: RaceLost(w.A); break;
            }
        }

        private void PartBroke(TitanPart p)
        {
            if (_body == null) return;
            Vector3 at = _body.Point(p);
            _body.Break(p);
            BattleFx.Glint(at, WarFamily.Glass, 16f, 60f, 0.6f);
            BattleSounds.Play(BattleSounds.Clip.Shatter, WarFamily.Glass, at, 1f, 0.55f);
            BattleSounds.Play(BattleSounds.Clip.Break, WarFamily.Void, at, 1f, 0.6f);
            if (Game.Cam != null) Game.Cam.Shake(0.7f);
            Pad.Rumble(0.9f, 0.5f, 0.6f);
            CombatDirector.Slow(0.45f, 0.35f);
            if (Game.Hud != null) Game.Hud.CombatText(NameOf(p).ToUpperInvariant() + " BREAKS", HeartParts.White);
            if (_move == null && p != TitanPart.Chest) Begin("flinch", TitanMove.Flinch, 1.1f);
        }

        private void PhaseEnds(int phase)
        {
            StopMove();
            if (_body != null && phase < 3) _body.Do(TitanMove.Roar, HeartfallBook.ShiftSeconds);
            if (_body != null) CreatureAudio.Play(CreatureSpeciesDb.Get("violet_wyvern"), CreatureCry.Roar, _body.Point(TitanPart.CrownL), 3f);
            if (Game.Cam != null) Game.Cam.Shake(0.9f);
            EndFlood();
            for (int i = 0; i < _string.Length; i++)
            {
                if (_string[i] != null) _string[i].End();
                _string[i] = null;
            }
        }

        private void PhaseBegins(int phase)
        {
            if (_body != null) _body.Phase(phase);
            _nextAt = Time.time + 1.6f;
            if (phase == 2)
            {
                HeartSky.Act(5, 4f);
                TieStrings();
                // Nobody stands before the strings with an empty bond: a quarter of the bar opens the Link once.
                for (int i = 0; i < _run.Party.Count; i++) _run.Party[i].FillBar(0.3f);
                Say(PadWords.Active ? MoveBook.PadNames("The strings hold it. On foot, not as one: hold LT, hold Y for the Link.") : "The strings hold it. On foot, not as one: hold right mouse, press C for the Link.", 6f);
                MoveBook.Teach("heart.strings");
            }
        }

        private static void Say(string line, float seconds) { if (Game.Hud != null) Game.Hud.NotifyBattle(line, seconds); }

        // ------------------------------------------------------------------ the strings

        private void TieStrings()
        {
            if (_body == null || _run.Book.Phase != 2 || _run.Book.Shift > 0f) return;
            int n = 0;
            for (int i = 0; i < _string.Length; i++) if ((_run.Book.Strings & (1 << i)) != 0) n++;
            int k = 0;
            for (int i = 0; i < _string.Length; i++)
            {
                if (_string[i] != null) _string[i].End();
                _string[i] = null;
                _strain[i] = 0f;
                if ((_run.Book.Strings & (1 << i)) == 0) continue;
                float angle = 360f / Mathf.Max(1, n) * k++ + 25f;
                Vector3 foot = _run.Site.Floor(Feet + MathUtil.DirFromYaw(angle) * StringRing);
                _tie[i] = foot;
                TitanBone bone = i % 4 == 0 ? TitanBone.UpperArmL : i % 4 == 1 ? TitanBone.UpperArmR : i % 4 == 2 ? TitanBone.Chest : TitanBone.Pelvis;
                _string[i] = HeartFx.String(foot, _body.Bone(bone), Vector3.zero);
            }
        }

        /// <summary>Every frame: a line of the Link that lies on a string grinds it through.</summary>
        private void TickStrings(float dt)
        {
            HeartfallBook b = _run.Book;
            if (b.Phase != 2 || b.Strings == 0) return;
            for (int i = 0; i < _string.Length; i++)
            {
                if ((b.Strings & (1 << i)) == 0 || _string[i] == null) continue;
                int by = -1;
                Vector3 at = _tie[i];
                for (int k = 0; k < _run.Party.Count && by < 0; k++)
                {
                    Vector3 p, q;
                    if (!b.IsUp(k) || !_run.Party[k].Line(out p, out q)) continue;
                    if (Gap(p, q, _tie[i], _string[i].Top, out at) < HeartfallRules.CutReach) by = k;
                }
                Vector3 s, t;
                if (by < 0 && _run.Team != null && _run.Team.Line(out s, out t) && Gap(s, t, _tie[i], _string[i].Top, out at) < HeartfallRules.CutReach) by = _run.Team.Partner;
                if (by < 0)
                {
                    _strain[i] = Mathf.Max(0f, _strain[i] - dt * 0.5f);
                    _string[i].Strain = _strain[i] / HeartfallRules.CutSeconds;
                    continue;
                }
                if (_strain[i] <= 0f) BattleSounds.Play(BattleSounds.Clip.Grind, _run.Party[by].Family, at, 0.9f, 1.1f);
                _strain[i] += dt;
                _string[i].StrainAt(at, _strain[i] / HeartfallRules.CutSeconds);
                if (_strain[i] >= HeartfallRules.CutSeconds) b.CutString(i, by);
            }
        }

        /// <summary>The distance between two lines in space, and the point on the second where they are nearest.</summary>
        internal static float Gap(Vector3 a, Vector3 b, Vector3 c, Vector3 d, out Vector3 at)
        {
            Vector3 u = b - a, v = d - c, w = a - c;
            float uu = Vector3.Dot(u, u), uv = Vector3.Dot(u, v), vv = Vector3.Dot(v, v), uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w);
            float den = uu * vv - uv * uv, s = den > 1e-5f ? Mathf.Clamp01((uv * vw - vv * uw) / den) : 0f;
            float t = vv > 1e-5f ? Mathf.Clamp01((uv * s + vw) / vv) : 0f;
            s = uu > 1e-5f ? Mathf.Clamp01((uv * t - uw) / uu) : 0f;
            at = c + v * t;
            return (a + u * s - at).magnitude;
        }

        private int _lastCut;

        private void StringCut(int i, int fighter)
        {
            _lastCut = fighter;
            if (_string[i] != null) _string[i].Cut();
            _string[i] = null;
            BattleSounds.Play(BattleSounds.Clip.ClashWin, _run.Party[fighter].Family, _tie[i], 1f, 1.2f);
            if (Game.Cam != null) Game.Cam.Shake(0.4f);
            Pad.Rumble(0.6f, 0.6f, 0.25f);
            _run.Party[fighter].FillBar(0.1f);
            int left = 0;
            for (int k = 0; k < 8; k++) if ((_run.Book.Strings & (1 << k)) != 0) left++;
            if (left > 0) Say(left == 1 ? "One string left." : left + " strings left.", 2f);
        }

        /// <summary>The kneeling: it tips forward, both hands hit the earth, and the chest hangs open before them.</summary>
        private void HeartOpens()
        {
            StopMove();
            if (_body == null) return;
            Begin("falls on its hands", TitanMove.FallToHands, 2.2f);
            CombatDirector.Slow(0.6f, 0.4f);
            _tally.Best(_lastCut, 34f, "cut the last string and brought the Titan to its hands");
            _run.Comes(Feet + _root.forward * 9f, 22f, 2.2f * 0.62f, BattleAnswer.Slip, true);
            StartCoroutine(After(2.2f * 0.62f, () =>
            {
                Vector3 at = Feet + _root.forward * 9f;
                HeartFx.Stomp(at, 22f);
                _run.Ring(at, 0f, 22f, 0.15f, null, WarFamily.Void, BattleAnswer.Slip, false, true, true);
                if (Game.Cam != null) Game.Cam.Shake(1f);
                Pad.Rumble(1f, 1f, 0.8f);
                _move = null;
                _body.Do(TitanMove.OnHands, 3f);
                Say("Its chest lies open. Everything you have!", 4f);
            }));
        }

        private System.Collections.IEnumerator After(float seconds, System.Action step)
        {
            yield return new WaitForSeconds(seconds);
            if (!_gone && _run != null) step();
        }

        private void HeartShuts()
        {
            Begin("gets up", TitanMove.PushUp, 2.4f);
            StartCoroutine(After(2.4f, TieStrings));
            Say("It stands up again, and the strings are tied.", 3.5f);
        }

        // ------------------------------------------------------------------ the race

        private void RaceBegins(int songs)
        {
            HeartSky.Act(6, 4f);
            StopMove();
            if (_body != null)
            {
                _body.Mirror = false;
                _body.Do(TitanMove.KneeDown, 2.2f);
                StartCoroutine(After(2.2f, () => { if (_move == null) _body.Do(TitanMove.Kneel, 4f); }));
            }
            Say(songs > 0 ? "The anchors sing. The heart bleeds." : "It calls the heart home. Break it first.", 4f);
            for (int i = 0; i < _field.Anchors.Count; i++) if (_run.Book.Stands(i) && _run.Book.Charge[i] >= 1f) _field.Flash(i);
            MoveBook.Teach("heart.one");
        }

        private void RaceLost(int winds)
        {
            Say("The heart is nearly gone. A second wind holds it back.", 4f);
            if (Game.Cam != null) Game.Cam.Shake(0.8f);
        }

        // ------------------------------------------------------------------ every frame

        internal void Tick(float dt)
        {
            if (_gone) return;
            HeartfallBook b = _run.Book;
            if (!_stands)
            {
                _rising += dt;
                if (_rising < 2.2f) return;
                _field.Split(1f);
                Stand();
                if (Game.Cam != null) Game.Cam.Shake(1f);
                Pad.Rumble(1f, 0.8f, 1.2f);
                return;
            }
            if (_body == null) return;
            TickParts(b);
            TickStrings(dt);
            TickWinds(dt);
            TickFlood(dt);
            if (b.Shift > 0f) return;
            TickMoves(dt);
            _heartbeat = b.Phase == 3 ? Mathf.Clamp01(b.Race / HeartfallRules.RaceSeconds) : 0.3f;
            _body.Beat(0.3f + 0.7f * _heartbeat);
        }

        private void TickParts(HeartfallBook b)
        {
            float ground = Feet.y;
            for (int i = 0; i < _part.Length; i++)
            {
                Creature c = _part[i];
                if (c == null) continue;
                TitanPart p = (TitanPart)i;
                bool heart = p == TitanPart.Heart, on = heart ? b.Broken(TitanPart.Chest) && (b.Phase == 3 || b.HeartIsOpen) : p == TitanPart.Chest ? !b.Broken(p) : true;
                if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
                if (!on) continue;
                Vector3 at = _body.Point(p);
                float r = _body.Size(p);
                // Parts near the ground stand on it for fists and feet; the others hang in the air.
                bool low = at.y - r - ground < 3.2f;
                Vector3 foot = low ? new Vector3(at.x, ground, at.z) : at;
                c.transform.position = foot;
                c.TargetSize(r, at - foot);
                if (heart || b.Broken(p)) c.TargetShows(b.TitanLife, b.TitanFull);
                else c.TargetShows(b.Parts[i], b.PartFull[i]);
            }
        }

        /// <summary>The columns of wind on the anchors that stand carry a fighter on foot up to the Titan's crown.</summary>
        private void TickWinds(float dt)
        {
            for (int i = 0; i < _run.Party.Count; i++)
            {
                BattleFighter f = _run.Party[i];
                if (!f.Here || !_run.Book.IsUp(i) || f.Rides) continue;
                for (int k = 0; k < _windAt.Count; k++)
                {
                    float d = MathUtil.FlatDistance(f.Feet, _windAt[k]), high = f.Feet.y - _windAt[k].y;
                    if (d > WindWide || high > WindHigh - 4f || high < -2f) continue;
                    f.Lift((high < WindHigh - 8f ? 11f : 4f) * (f.Mine && HeartfallSystem.Facet(3) ? 2f : 1f));
                }
            }
        }

        // ------------------------------------------------------------------ the end

        /// <summary>It falls. Gives back how long the fall takes.</summary>
        internal float Fall()
        {
            // Lances and circles that were still to land stay away.
            StopAllCoroutines();
            StopMove();
            EndFlood();
            Fallen = true;
            for (int i = 0; i < _string.Length; i++) { if (_string[i] != null) _string[i].End(); _string[i] = null; }
            for (int i = 0; i < _winds.Count; i++) if (_winds[i] != null) _winds[i].End();
            _winds.Clear();
            _windAt.Clear();
            HeartFx.HeartBreaks(HeartAt, CrownAt);
            if (_body != null) _body.Do(TitanMove.Fall, 7.5f);
            for (int i = 0; i < _part.Length; i++) if (_part[i] != null) _part[i].gameObject.SetActive(false);
            return 9.6f;
        }

        internal void Leave()
        {
            if (_gone) return;
            StopMove();
            EndFlood();
            _gone = true;
            for (int i = 0; i < _string.Length; i++) if (_string[i] != null) _string[i].End();
            for (int i = 0; i < _winds.Count; i++) if (_winds[i] != null) _winds[i].End();
            Destroy(gameObject);
        }

        private static readonly TitanBone[] LimbFrom = { TitanBone.ThighL, TitanBone.ThighR, TitanBone.ShinL, TitanBone.ShinR, TitanBone.UpperArmL, TitanBone.UpperArmR, TitanBone.ForearmL, TitanBone.ForearmR };
        private static readonly TitanBone[] LimbTo = { TitanBone.ShinL, TitanBone.ShinR, TitanBone.FootL, TitanBone.FootR, TitanBone.ForearmL, TitanBone.ForearmR, TitanBone.HandL, TitanBone.HandR };

        /// <summary>How far the camera may go back before it would stand inside the giant (its body has no walls of its own).</summary>
        internal float CameraRoom(Vector3 from, Vector3 dir, float most)
        {
            if (_body == null || _gone || (from - Feet).sqrMagnitude > 2500f) return most;
            most = Before(from, dir, _body.Bone(TitanBone.Chest).position, 4.1f, most);
            most = Before(from, dir, _body.Bone(TitanBone.Pelvis).position, 3.1f, most);
            most = Before(from, dir, CrownAt, 2.2f, most);
            for (int i = 0; i < LimbFrom.Length; i++)
            {
                Vector3 a = _body.Bone(LimbFrom[i]).position, b = _body.Bone(LimbTo[i]).position;
                for (int k = 0; k < 3; k++) most = Before(from, dir, Vector3.Lerp(a, b, 0.2f + 0.35f * k), 1.75f, most);
            }
            return most;
        }

        /// <summary>The way along a line until it meets a ball; a line that starts inside is left alone.</summary>
        private static float Before(Vector3 from, Vector3 dir, Vector3 ball, float radius, float most)
        {
            Vector3 o = from - ball;
            float b = Vector3.Dot(o, dir), c = o.sqrMagnitude - radius * radius;
            if (c <= 0f || b >= 0f) return most;
            float d = b * b - c;
            if (d < 0f) return most;
            float t = -b - Mathf.Sqrt(d);
            return t < most ? t : most;
        }
    }
}
