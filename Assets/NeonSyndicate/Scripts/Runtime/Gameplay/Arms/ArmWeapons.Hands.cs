using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The moves of his open hands. With the palms aimed (right mouse button or LT) the attack button throws a palm blast; held
    /// down it becomes the beam of both palms, as long as the crystal bar lasts; R (X on a controller) sends the volley from spread
    /// fingers. They are the same for every style and work differently in every family. Who is hit and what the family adds stands
    /// in ArmWeapons.HandHits, how they look in HandFx, their numbers in HandMoveRules.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        private HandMove _hand;
        private float _askPalm = -9f, _askVolley = -9f, _palmFrom, _palmReady, _palmLast = -9f, _volleyReady, _debugBeamUntil = -9f;
        private bool _palmHeld, _palmLeft;
        /// <summary>A blow or a dodge cut his palm or his beam off (or came before it) and he still holds both buttons: it comes again as soon as his hands are free.</summary>
        private bool _palmWaits;

        private HandBeam _beam;
        private float _beamT, _beamBite, _beamOver = -1f;
        private int _bites;
        private Vector3 _beamWay, _beamEnd, _ballAt;

        private readonly Vector3[] _tips = new Vector3[HandMoveRules.Fingers];
        private readonly Vector3[] _ends = new Vector3[HandMoveRules.Fingers * HandMoveRules.ShardsOfFinger];
        private readonly CharacterBase[] _aims = new CharacterBase[HandMoveRules.Fingers];

        /// <summary>True while the beam of both palms burns.</summary>
        public bool Beaming { get { return _move == Move.Hand && _hand == HandMove.Beam && _beamOver < 0f; } }

        /// <summary>Seconds until the next volley.</summary>
        public float VolleyLeft { get { return Mathf.Max(0f, _volleyReady - Time.time); } }

        /// <summary>The colour of a hand power: the family of the style, the rarity of the loot pair he wears for it, bigger in a breach.</summary>
        internal static HandTone Tone(ArmKind form)
        {
            LootGauntletSave worn = LootGauntlets.WornOf(form);
            return new HandTone(GauntletRules.Family(form), worn != null ? worn.Rarity : 0, HordeSystem.InBreach);
        }

        /// <summary>The middle of one open palm (or fist), and the point between both.</summary>
        internal static Vector3 HandPoint(PlayerController p, bool left)
        {
            LookArms look = LookArms.Of(p);
            return look != null ? look.Fist(left) : p.ChestPosition + p.transform.forward * 0.6f + p.transform.right * (left ? -0.2f : 0.2f);
        }

        internal static Vector3 Palms(PlayerController p) { return (HandPoint(p, false) + HandPoint(p, true)) * 0.5f; }

        // ================================================================== what he has done

        private static readonly int[] _done = new int[HandMoveRules.Moves];

        /// <summary>How often he has done this hand move since the game started. The practice of the Proving Ring counts with it.</summary>
        public static int DoneCount(HandMove m) { return m >= 0 && m < HandMove.Count ? _done[(int)m] : 0; }

        /// <summary>He did one of the ten moves with this style: it counts, and its card in the move book is learned.</summary>
        internal static void Did(HandMove m, ArmKind form)
        {
            _done[(int)m]++;
            MoveBook.Used(HandMoveWords.Ids[(int)m]);
            MoveBook.Used(HandMoveWords.FamilyIds[(int)GauntletRules.Family(form)]);
            if (Game.Bonds != null) Game.Bonds.MirrorHand(m, form);
        }

        // ================================================================== the buttons

        private bool HoldsPalm { get { return _palmHeld || Time.time < _debugBeamUntil; } }

        /// <summary>Palm, beam and volley. A press a moment too early is remembered.</summary>
        private void ReadHands(PlayerController p)
        {
            if (CrewBattle.InClash)
            {
                // The attack button pushes now: no palm blast, no volley, and nothing of it is remembered for afterwards.
                _askPalm = _askVolley = -9f;
                _palmHeld = _palmWaits = false;
                return;
            }
            if (Act.PalmDown && !AsksThrow())
            {
                _askPalm = _palmFrom = Time.time;
                _palmHeld = true;
                _palmWaits = p.Combat.State == PlayerCombat.Phase.Staggered || p.Combat.State == PlayerCombat.Phase.Dodging;
            }
            if (!Act.PalmHeld) _palmHeld = false;
            if (!_palmHeld) _palmWaits = false;
            if (Act.VolleyDown) _askVolley = Time.time;
            if (p.Combat.State != PlayerCombat.Phase.Free || p.Combat.CounterTarget != null) return;
            // His own press comes before a far move that goes by itself. A palm that is out makes room for what comes next.
            bool free = _move == Move.None || _gift > 0f, next = _move == Move.Hand && _hand == HandMove.Palm && _struck;
            if (!free && !next) return;
            if (BeginsThrow(p)) return;
            if (_palmWaits) _askPalm = _palmFrom = Time.time;
            if (Time.time - _askVolley <= CombatResponse04G.DodgeBuffer && (_free || Time.time >= _volleyReady)) StartVolley(p);
            else if (Time.time - _askPalm <= CombatResponse04G.DodgeBuffer && (_free || Time.time >= _palmReady)) StartPalm(p);
        }

        /// <summary>Takes the energy without a word when there is enough; without it the move goes at a little more than half its strength.</summary>
        private float HandStrength(float cost) { return Burn(cost) ? 1f : HandMoveRules.Empty; }

        private bool Burn(float cost)
        {
            Abilities a = Game.Abilities;
            if (_free || a == null || cost <= 0f) return true;
            cost *= SkillMods.PowerCost * LootGauntlets.FarCost(_kind);
            return a.Energy >= cost && a.SpendHeroEnergyH8S(cost);
        }

        private void BeginHand(PlayerController p, HandMove m, CharacterBase target)
        {
            if (_gift > 0f) StopMove(p);
            _kind = Gauntlets.Main;
            // A palm blast that is held on into the beam is one move: the beam keeps its number.
            bool goesOn = m == HandMove.Beam && _move == Move.Hand && _hand == HandMove.Palm;
            Begin(Move.Hand, p, target != null ? YawTo(p, target) : CameraYaw(p));
            _hand = m;
            _aimed = target;
            if (!goesOn) _openSerial = (int)ResonanceSystem.NextAction04N();
        }

        /// <summary>One frame of the running hand move.</summary>
        private void TickHand(PlayerController p, float dt)
        {
            switch (_hand)
            {
                case HandMove.Palm: TickPalm(p, dt); break;
                case HandMove.Volley: TickVolley(p, dt); break;
                case HandMove.Beam: TickBeam(p, dt); break;
                default: StopMove(p); break;
            }
        }

        /// <summary>A hand move ends, also when it is broken off.</summary>
        private void StopHand()
        {
            if (_beam != null) _beam.Off(false);
            _beam = null;
            _beamOver = -1f;
            _hand = HandMove.Fists;
            _throws = -1;
        }

        /// <summary>His body plays a row of the hands (FormPoseBook.Hands).</summary>
        internal static void HandSwing(PlayerController p, FormSlot slot, float t, float windup, float active, float seconds)
        {
            HumanoidAnimator a = p.Anim;
            a.AttackAnim = HandMoveRules.AnimOf(slot);
            a.AttackMirror = false;
            a.Form1 = FormPoseBook.Hands + 1;
            a.FormSlot = (int)slot;
            a.FormCharge = 0f;
            a.FormTime = seconds;
            a.AttackWindup = windup;
            a.AttackActive = active;
            a.AttackT = Mathf.Clamp01(t);
        }

        /// <summary>His hands are not free any more. A palm or a beam he still holds the buttons for waits until they are.</summary>
        private void CutOff(PlayerController p)
        {
            bool palms = _move == Move.Hand && (_hand == HandMove.Palm || _hand == HandMove.Beam) && _throws < 0 && _palmHeld;
            PlayerCombat.Phase now = p.Combat.State;
            StopMove(p);
            if (palms && (now == PlayerCombat.Phase.Staggered || now == PlayerCombat.Phase.Dodging)) _palmWaits = true;
        }

        // ================================================================== the palm blast

        private void StartPalm(PlayerController p)
        {
            _askPalm = -9f;
            _palmWaits = false;
            // Right first, then in turn while he keeps going.
            _palmLeft = Time.time - _palmLast < 1.2f && !_palmLeft;
            _palmLast = Time.time;
            BeginHand(p, HandMove.Palm, HandTarget(p, HandMoveRules.PalmReach, 34f));
            _weak = HandStrength(HandMoveRules.PalmCost);
            _palmReady = Time.time + HandMoveRules.PalmWait;
            Did(HandMove.Palm, _kind);
            Alarm(p);
        }

        private void TickPalm(PlayerController p, float dt)
        {
            HandSwing(p, _palmLeft ? FormSlot.PalmLeft : FormSlot.Palm, _t / HandMoveRules.PalmSeconds, HandMoveRules.PalmLeaves / HandMoveRules.PalmSeconds, 0.22f, HandMoveRules.PalmSeconds);
            Brake(p, 0.35f, dt);
            if (!_struck && _t >= HandMoveRules.PalmLeaves)
            {
                _struck = true;
                if (!ThrowsNow(p)) ReleasePalm(p);
            }
            if (HoldsPalm && _struck && Time.time - _palmFrom >= HandMoveRules.BeamAfter && BeamPays)
            {
                StartBeam(p);
                return;
            }
            // Held down he keeps his palm up for the moment until the beam comes.
            if (_t >= HandMoveRules.PalmSeconds && !(HoldsPalm && BeamPays && _t < HandMoveRules.BeamAfter + 0.1f)) StopMove(p);
        }

        private void ReleasePalm(PlayerController p)
        {
            WarFamily f = GauntletRules.Family(_kind);
            HandTone tone = Tone(_kind);
            Vector3 from = HandPoint(p, _palmLeft);
            bool at = Fair(_aimed);
            Vector3 way = ((at ? _aimed.ChestPosition : p.AimPoint) - from).normalized;
            float far = HandMoveRules.PalmReach;
            bool wall;
            Vector3 end = HandEnd(p, from, way, ref far, GauntletMoves.BaseDamage(_kind) * HandMoveRules.PalmBlows, out wall);
            if (at)
            {
                float body = Vector3.Dot(_aimed.ChestPosition - from, way);
                if (body < far) { far = body; end = _aimed.ChestPosition; }
            }
            float seconds = Mathf.Max(0.05f, far / HandMoveRules.PalmSpeed);
            HandFx.Palm(from, end, _palmLeft, seconds, at || wall, tone);
            BattleHooks.RaiseSwung(_kind, GauntletHit.Far, end, 0.8f);
            // Everybody on its way feels it, the one it was meant for most of all.
            float past = far + (f == WarFamily.Glass ? 1.5f : 0.6f);
            List<CharacterBase> foes = Foes(p, from + way * (past * 0.5f), past * 0.5f + 1.5f);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                float along = Vector3.Dot(c.ChestPosition - from, way);
                if (c != _aimed && (along < 0f || along > past || Off(from, from + way * past, c.ChestPosition) > HandMoveRules.PalmHalf + Girth(c) || !Seen(from, c))) continue;
                Later(new HandHit
                {
                    At = Time.time + Mathf.Clamp(along, 0f, HandMoveRules.PalmReach) / HandMoveRules.PalmSpeed, Who = c, Blows = HandMoveRules.PalmBlows * (c == _aimed ? 1f : 0.65f), Way = way,
                    Move = HandMove.Palm, How = GauntletHit.Far, Kind = _kind, Weak = _weak, Push = f == WarFamily.Void ? 0f : 1.6f, Touch = true, Pause = c == _aimed ? 0.03f : 0f
                });
            }
            if (f == WarFamily.Glass) StandPane(end - way * 0.4f, way, seconds);
            if (at) OpenDash(p, _aimed, seconds);
            Jolt(0.12f, 0.35f, 0.25f, 0.08f);
        }

        // ================================================================== the volley

        private void StartVolley(PlayerController p)
        {
            _askVolley = -9f;
            _askPalm = -9f;
            _palmWaits = false;
            BeginHand(p, HandMove.Volley, HandTarget(p, HandMoveRules.VolleyReach, HandMoveRules.VolleyHalf));
            _weak = HandStrength(HandMoveRules.VolleyCost);
            _volleyReady = Time.time + HandMoveRules.VolleyWait;
            Did(HandMove.Volley, _kind);
            Alarm(p);
        }

        private void TickVolley(PlayerController p, float dt)
        {
            HandSwing(p, FormSlot.Volley, _t / HandMoveRules.VolleySeconds, HandMoveRules.VolleyLeaves / HandMoveRules.VolleySeconds, 0.25f, HandMoveRules.VolleySeconds);
            Brake(p, 0.4f, dt);
            if (!_struck && _t >= HandMoveRules.VolleyLeaves)
            {
                _struck = true;
                ReleaseVolley(p);
            }
            if (_t >= HandMoveRules.VolleySeconds) StopMove(p);
        }

        private void ReleaseVolley(PlayerController p)
        {
            WarFamily f = GauntletRules.Family(_kind);
            Vector3 palm = HandPoint(p, false), right = p.transform.right;
            for (int i = 0; i < _tips.Length; i++) _tips[i] = palm + right * ((i - 2) * 0.045f) + Vector3.up * (0.06f - 0.015f * Mathf.Abs(i - 2));
            bool locked = Fair(_aimed) && p.Combat.LockTarget == _aimed;
            Vector3 ahead = Fair(_aimed) ? (_aimed.ChestPosition - palm).normalized : (p.AimPoint - palm).normalized;
            int n = PickAims(p, palm, ahead, locked, HandMoveRules.VolleyHalf * (f == WarFamily.Storm ? 1.6f : 1f));
            float longest = 1f;
            for (int i = 0; i < HandMoveRules.Fingers; i++)
            {
                int t = HandMoveRules.TargetOfFinger(i, n, locked);
                Vector3 end;
                if (t >= 0) end = _aims[t].ChestPosition;
                else
                {
                    Vector3 way = Quaternion.Euler(0f, (i - 2) * HandMoveRules.VolleyHalf * 0.4f, 0f) * ahead;
                    float far = HandMoveRules.VolleyReach;
                    bool wall;
                    end = HandEnd(p, palm, way, ref far, GauntletMoves.BaseDamage(_kind) * HandMoveRules.VolleyBlows, out wall);
                }
                longest = Mathf.Max(longest, (end - palm).magnitude);
                float loose = t >= 0 ? 0.28f : 0.45f;
                for (int s = 0; s < HandMoveRules.ShardsOfFinger; s++) _ends[s * HandMoveRules.Fingers + i] = end + Random.insideUnitSphere * loose;
            }
            float seconds = Mathf.Clamp(longest / HandMoveRules.VolleySpeed, 0.07f, 0.34f);
            HandFx.Volley(_tips, _ends, _ends.Length, seconds, false, Tone(_kind));
            BattleHooks.RaiseSwung(_kind, GauntletHit.Far, palm + ahead * (longest * 0.5f), longest * 0.5f);
            for (int i = 0; i < HandMoveRules.Fingers && n > 0; i++)
            {
                CharacterBase c = _aims[HandMoveRules.TargetOfFinger(i, n, locked)];
                HandHit h = new HandHit
                {
                    At = Time.time + seconds + 0.012f * i, Who = c, Blows = HandMoveRules.VolleyBlows, Way = c.ChestPosition - palm, Move = HandMove.Volley, How = GauntletHit.Far, Kind = _kind,
                    Weak = _weak, Touch = i < n, Quiet = i >= n, Pause = i == 0 ? 0.03f : 0f
                };
                Later(h);
                // The coals stick for a moment, then they go off together.
                if (f != WarFamily.Ember || i >= n) continue;
                h.At = Time.time + seconds + 0.5f;
                h.Blows = 0.5f;
                h.Radius = 1.5f;
                h.Pause = 0f;
                Later(h);
            }
            for (int i = 0; i < _aims.Length; i++) _aims[i] = null;
            Jolt(0.10f, 0.2f, 0.4f, 0.1f);
        }

        /// <summary>Up to five different enemies for five fingers: the aimed one first, then those nearest to the middle of the fan.</summary>
        private int PickAims(PlayerController p, Vector3 from, Vector3 ahead, bool locked, float half)
        {
            int n = 0;
            if (Fair(_aimed)) _aims[n++] = _aimed;
            if (locked) return n;
            List<CharacterBase> foes = Foes(p, from, HandMoveRules.VolleyReach);
            while (n < _aims.Length)
            {
                CharacterBase best = null;
                float least = half;
                for (int i = 0; i < foes.Count; i++)
                {
                    CharacterBase c = foes[i];
                    if (System.Array.IndexOf(_aims, c, 0, n) >= 0) continue;
                    float off = Vector3.Angle(Flat(ahead), Flat(c.ChestPosition - from));
                    if (off >= least || !Seen(from, c)) continue;
                    least = off;
                    best = c;
                }
                if (best == null) break;
                _aims[n++] = best;
            }
            return n;
        }

        // ================================================================== the beam

        private bool BeamPays { get { return _free || Game.Abilities == null || Game.Abilities.Energy >= HandMoveRules.BeamLeast; } }

        private void StartBeam(PlayerController p)
        {
            BeginHand(p, HandMove.Beam, HandTarget(p, HandMoveRules.BeamReach, 12f));
            _beamT = 0f;
            _beamBite = HandMoveRules.BeamBite;
            _beamOver = -1f;
            _bites = 0;
            _weak = 1f;
            Vector3 from = Palms(p);
            _beamWay = ((Fair(_aimed) ? _aimed.ChestPosition : p.AimPoint) - from).normalized;
            _ballAt = from + _beamWay * 1.2f;
            _beam = HandFx.Beam(Tone(_kind));
            Did(HandMove.Beam, _kind);
            Alarm(p);
        }

        private void TickBeam(PlayerController p, float dt)
        {
            // Wind-up, held, end: the solver stands on the hit pose at half time.
            if (_beamOver >= 0f)
            {
                _beamOver += dt;
                HandSwing(p, FormSlot.Beam, 0.5f + _beamOver / 0.26f * 0.5f, 0.2f, 0.3f, 0.5f);
                Brake(p, 0.4f, dt);
                if (_beamOver >= 0.26f) StopMove(p);
                return;
            }
            _beamT += dt;
            HandSwing(p, FormSlot.Beam, Mathf.Min(0.5f, _beamT / 0.14f * 0.5f), 0.2f, 0.3f, 0.5f);
            Brake(p, 0.6f, dt);
            if (!HoldsPalm || !Burn(HandMoveRules.BeamCost * dt))
            {
                EndBeam(p);
                return;
            }
            float power = HandMoveRules.BeamPower(_beamT);
            CharacterBase target = HandTarget(p, HandMoveRules.BeamReach, 12f);
            _aimed = target;
            _wantYaw = target != null ? YawTo(p, target) : CameraYaw(p);
            Vector3 from = Palms(p), want = ((target != null ? target.ChestPosition : p.AimPoint) - from).normalized;
            if (HordeSystem.InBreach && GauntletRules.Family(_kind) != WarFamily.Void) want = HandMoveRules.LevelBeam(want);
            _beamWay = Vector3.RotateTowards(_beamWay, want, 4.4f * dt, 0f).normalized;
            float far = HandMoveRules.BeamReach * Mathf.Clamp01(_beamT / 0.16f);
            _beamBite += dt;
            bool bite = _beamBite >= HandMoveRules.BeamBite;
            if (bite)
            {
                _beamBite = Mathf.Min(_beamBite - HandMoveRules.BeamBite, HandMoveRules.BeamBite);
                _bites++;
            }
            bool struck;
            _beamEnd = HandEnd(p, from, _beamWay, ref far, bite ? GauntletMoves.BaseDamage(_kind) * HandMoveRules.BeamBlows * HandMoveRules.BeamBite * power : 0f, out struck);
            struck |= BiteAlong(p, from, far, target, power, bite, dt);
            _beam.Set(HandPoint(p, false), HandPoint(p, true), _beamEnd, struck, power);
            if (!bite) return;
            if (Game.Cam != null) Game.Cam.Shake((Calm ? 0.03f : 0.07f) + 0.05f * power);
            Pad.Rumble(0.15f + 0.25f * power, 0.35f, HandMoveRules.BeamBite + 0.03f);
            Threats.Report(p.transform.position, 25f, p.gameObject, ThreatKind.Power);
        }

        private void EndBeam(PlayerController p)
        {
            bool word = _beamT > 0.45f;
            if (_beam != null) _beam.Off(word);
            _beam = null;
            _beamOver = 0f;
            if (word) BeamWord(p, HandMoveRules.BeamPower(_beamT));
        }
    }
}
