using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Catch and throw: while his palms are open (right mouse or LT) a crystal bolt from the front stops in one of them, turns
    /// there and glows in its own family. The attack button, or letting the palms go, throws it back harder than it came. One
    /// bolt in each hand; after three seconds it bursts there without harm. The numbers stand in CatchThrowRules.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        /// <summary>A bolt that sits in one of his palms.</summary>
        private sealed class PalmBolt
        {
            public bool Full;
            public CharacterBase Sender;
            public WarFamily Family;
            public float Damage, Since, Hum;
            public Vector3 From;
            public CaughtLook Look;
        }

        /// <summary>A bolt on its way back.</summary>
        private sealed class BackBolt
        {
            public GameObject Body;
            public CharacterBase Aim;
            /// <summary>Family is the one it came with (its touch and its mark), Mine the colour he throws it in.</summary>
            public WarFamily Family, Mine;
            public CaughtLook Ball;
            public Vector3 At, Way;
            public float Damage, Left, Since, Pace;
            /// <summary>The soft glow of the bolt that was lent to it, and its own size: it gets that back.</summary>
            public Transform Halo;
            public Vector3 HaloSize;
        }

        private readonly PalmBolt[] _palmBolts = { new PalmBolt(), new PalmBolt() };
        private readonly List<BackBolt> _backs = new List<BackBolt>(6);
        private readonly Stack<BackBolt> _backSpare = new Stack<BackBolt>(6);
        private float _palmsFrom, _askThrow = -9f, _debugPalmsUntil = -9f, _secondAt = -9f, _releaseAt = -9f;
        private bool _palmsOpen;
        private int _throws = -1;

        /// <summary>How many bolts sit in his palms now: 0, 1 or 2.</summary>
        public static int CaughtBolts
        {
            get
            {
                ArmWeapons a = Instance;
                return a == null ? 0 : (a._palmBolts[0].Full ? 1 : 0) + (a._palmBolts[1].Full ? 1 : 0);
            }
        }

        /// <summary>Bolts he caught with open palms and bolts he threw back since the game started, and thrown ones that struck somebody.</summary>
        public static int CaughtCount { get; private set; }
        public static int ThrownCount { get; private set; }
        public static int ThrownHits { get; private set; }

        /// <summary>The family of the bolt in one hand. False when that hand is empty.</summary>
        public static bool BoltInHand(bool left, out WarFamily family)
        {
            ArmWeapons a = Instance;
            PalmBolt b = a == null ? null : a._palmBolts[left ? 1 : 0];
            family = b != null ? b.Family : WarFamily.Ember;
            return b != null && b.Full;
        }

        private static void ResetCatch()
        {
            CaughtCount = 0;
            ThrownCount = 0;
            ThrownHits = 0;
        }

        private static void AddCatchLesson()
        {
            MoveBook.Add("answer.palm", "The five answers", "Catch and throw", "Hold right mouse, then left mouse", "Hold LT, then RB",
                "Open palms catch a crystal bolt that comes from the front. Attack, or let the palms go, and it flies back harder. One bolt fits in each hand, for three seconds.");
        }

        // ================================================================== the catch

        private bool PalmsUp { get { return Act.FarAimHeld || Time.time < _debugPalmsUntil; } }

        /// <summary>
        /// A crystal bolt is about to reach him: True when one of his open palms takes it out of the air, then the caller drops it.
        /// Everybody who sends bolts at him asks here in each step before he looks whom the bolt hits (never beams, never bullets).
        /// </summary>
        internal static bool Catches(CharacterBase sender, WarFamily family, Vector3 at, Vector3 way, float step, float radius, float damage)
        {
            ArmWeapons a = Instance;
            PlayerController p = Game.Player;
            if (a == null || p == null || p.IsDead || way.sqrMagnitude < 0.0001f || !CatchThrowRules.Arrives(p.ChestPosition, at, way, step, radius)) return false;
            return a.Catch(p, sender, family, at, way, damage);
        }

        private bool Catch(PlayerController p, CharacterBase sender, WarFamily family, Vector3 at, Vector3 way, float damage)
        {
            if (!CanUse(p) || !p.Combat.GauntletsOn || _wheel || p.Combat.State != PlayerCombat.Phase.Free) return false;
            // The beam and the volley need both hands; a palm blast leaves the other one free.
            if (_move != Move.None && !(_move == Move.Hand && _hand == HandMove.Palm)) return false;
            if (!PalmsUp)
            {
                // He was hit with his palms down: now he hears of it, once.
                MoveBook.Teach("answer.palm");
                return false;
            }
            Vector3 look = Game.Cam != null ? Game.Cam.FlatForward : p.transform.forward;
            if (!CatchThrowRules.InFront(p.transform.forward, way) && !CatchThrowRules.InFront(look, way)) return false;
            if (Time.time >= _debugPalmsUntil && !CatchThrowRules.InTime((int)Settings.Difficulty, Time.time - _palmsFrom)) return false;
            Vector3 chest = p.ChestPosition;
            int hand = CatchThrowRules.HandFor(Vector3.Dot(p.transform.right, Flat(at - chest)), _palmBolts[0].Full, _palmBolts[1].Full);
            if (hand < 0 || Physics.Linecast(at, chest, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            PutInPalm(p, hand, sender, family, at, damage);
            return true;
        }

        private void PutInPalm(PlayerController p, int hand, CharacterBase sender, WarFamily family, Vector3 at, float damage)
        {
            PalmBolt b = _palmBolts[hand];
            if (b.Look != null) b.Look.Off();
            b.Full = true;
            b.Sender = sender;
            b.Family = family;
            b.Damage = damage;
            b.Since = Time.time;
            b.Hum = Time.time + 0.5f;
            b.From = at;
            b.Look = BattleFx.Caught(family, hand);
            if (b.Look != null) b.Look.Place(at, 0f, 0f);
            CaughtCount++;
            HandLight.GlowHit();
            LookArms arms = LookArms.Of(p);
            if (arms != null) arms.Kick(1f, hand == 1);
            p.Anim.GuardHit = 1f;
            Vector3 palm = HandPoint(p, hand == 1);
            BattleSounds.Play(BattleSounds.Clip.Catch, family, palm, 0.9f, 1f);
            BattleFx.CaughtBegins(family, palm, at);
            CombatDirector.HitStop(Calm ? 0.02f : 0.05f);
            Jolt(0.14f, 0.35f, 0.7f, 0.12f);
            p.Combat.PalmCaught(sender, family);
            MoveBook.Teach("answer.palm");
        }

        // ================================================================== the throw

        /// <summary>The attack button while a bolt sits in his palm: it goes back instead of a palm blast. True when the press is used up.</summary>
        private bool AsksThrow()
        {
            if (CaughtBolts == 0) return false;
            _askThrow = Time.time;
            return true;
        }

        /// <summary>The palms open and close, bolts that wait too long burst, and those on their way back fly.</summary>
        private void TickCatch(PlayerController p, float dt)
        {
            for (int i = _backs.Count - 1; i >= 0; i--) if (!FlyBack(p, _backs[i], dt)) EndBack(i);
            // A wheel or a page is open: his hands stay as they were.
            if (_wheel || (Game.Hud != null && Game.Hud.WheelOpen) || (Game.Menus != null && Game.Menus.IsOpen) || (Game.Phone != null && Game.Phone.IsOpen)) return;
            bool up = PalmsUp;
            if (up && !_palmsOpen) _palmsFrom = Time.time;
            bool letGo = _palmsOpen && !up;
            _palmsOpen = up;
            if (CaughtBolts == 0)
            {
                // Nothing left to throw: an old order must not send the next bolt off the moment he catches it.
                _secondAt = _releaseAt = -9f;
                return;
            }
            if (!CanUse(p))
            {
                DropCaught(true);
                return;
            }
            for (int h = 0; h < _palmBolts.Length; h++)
            {
                PalmBolt b = _palmBolts[h];
                if (!b.Full) continue;
                if (CatchThrowRules.Bursts(Time.time - b.Since)) { Fizzle(p, h); continue; }
                if (Time.time < b.Hum) continue;
                b.Hum = Time.time + 1.1f;
                BattleSounds.Play(BattleSounds.Clip.Loaded, b.Family, HandPoint(p, h == 1), 0.3f, 1f + 0.12f * h);
            }
            // Everybody has to see the ball in his palm first: a quick hand waits for it.
            if (letGo && _releaseAt < 0f) _releaseAt = CatchThrowRules.ThrowsAt(Time.time, HeldSince(CatchThrowRules.ThrowsFirst(_palmBolts[0].Full, _palmBolts[0].Since, _palmBolts[1].Full, _palmBolts[1].Since)));
            if (_releaseAt > 0f && Time.time >= _releaseAt)
            {
                _releaseAt = -9f;
                LetGo(p);
            }
            if (_secondAt > 0f && Time.time >= _secondAt)
            {
                _secondAt = -9f;
                int left = _palmBolts[0].Full ? 0 : _palmBolts[1].Full ? 1 : -1;
                if (left >= 0) Leave(p, left);
            }
        }

        /// <summary>He takes his palms down: everything in them flies, the second bolt a blink after the first.</summary>
        private void LetGo(PlayerController p)
        {
            if (_throws >= 0) { _secondAt = CatchThrowRules.ThrowsAt(Time.time + 0.12f, HeldSince(1 - _throws)); return; }
            int first = CatchThrowRules.ThrowsFirst(_palmBolts[0].Full, _palmBolts[0].Since, _palmBolts[1].Full, _palmBolts[1].Since);
            if (first < 0) return;
            if (p.Combat.State == PlayerCombat.Phase.Free && _move == Move.None && p.Combat.CounterTarget == null) StartThrow(p, first);
            else Leave(p, first);
            _secondAt = CatchThrowRules.ThrowsAt(Time.time + 0.22f, HeldSince(1 - first));
        }

        /// <summary>Since when he holds the bolt in this hand, long ago when there is none.</summary>
        private float HeldSince(int hand) { return hand >= 0 && hand < _palmBolts.Length && _palmBolts[hand].Full ? _palmBolts[hand].Since : -9f; }

        /// <summary>The remembered press of the attack button, once his hands are free for it. True when a throw began.</summary>
        private bool BeginsThrow(PlayerController p)
        {
            if (Time.time - _askThrow > CombatResponse04G.DodgeBuffer) return false;
            int hand = CatchThrowRules.ThrowsFirst(_palmBolts[0].Full, _palmBolts[0].Since, _palmBolts[1].Full, _palmBolts[1].Since);
            if (hand < 0) return false;
            if (Time.time < CatchThrowRules.ThrowsAt(_askThrow, HeldSince(hand)))
            {
                // The press is kept until the ball has been seen in his palm.
                _askThrow = Time.time;
                return false;
            }
            StartThrow(p, hand);
            return true;
        }

        private void StartThrow(PlayerController p, int hand)
        {
            _askThrow = -9f;
            _askPalm = -9f;
            _palmHeld = _palmWaits = false;
            BeginHand(p, HandMove.Palm, ThrowAim(p, _palmBolts[hand].Sender));
            _throws = hand;
            _palmLeft = hand == 1;
            _palmLast = Time.time;
            _palmReady = Time.time + HandMoveRules.PalmWait * 0.6f;
            Alarm(p);
        }

        /// <summary>The palm of a throw comes forward: the bolt leaves it. False when this palm is an ordinary blast.</summary>
        private bool ThrowsNow(PlayerController p)
        {
            int hand = _throws;
            _throws = -1;
            if (hand < 0) return false;
            if (_palmBolts[hand].Full) Leave(p, hand);
            return true;
        }

        /// <summary>The one he looks at, else whoever sent it.</summary>
        private CharacterBase ThrowAim(PlayerController p, CharacterBase sender)
        {
            CharacterBase c = HandTarget(p, CatchThrowRules.Far * 0.8f, CatchThrowRules.LookHalf);
            if (c != null) return c;
            return Fair(sender) && (sender.ChestPosition - p.ChestPosition).magnitude < CatchThrowRules.Far && Seen(p.ChestPosition, sender) ? sender : null;
        }

        private void Leave(PlayerController p, int hand)
        {
            PalmBolt b = _palmBolts[hand];
            CharacterBase aim = ThrowAim(p, b.Sender);
            Vector3 from = b.Look != null ? b.Look.At : HandPoint(p, hand == 1), to = aim != null ? aim.ChestPosition : p.AimPoint, way = to - from;
            way = way.sqrMagnitude > 0.01f ? way.normalized : p.transform.forward;
            float gap = aim != null ? (to - from).magnitude - Girth(aim) : CatchThrowRules.Far;
            Vector3 back = from - way * (CatchThrowRules.Room - gap);
            // He stands so near that there would be no flight at all: it swings back a little first, when nothing is behind it.
            if (gap < CatchThrowRules.Room && !Physics.Linecast(from, back - way * 0.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                from = back;
                gap = CatchThrowRules.Room;
            }
            BackBolt s = _backSpare.Count > 0 ? _backSpare.Pop() : new BackBolt();
            s.Aim = aim;
            s.Family = b.Family;
            s.Mine = GauntletRules.Family(Gauntlets.Main);
            s.Since = Time.time;
            s.Damage = b.Damage;
            s.At = from;
            s.Way = way;
            s.Left = CatchThrowRules.Far;
            // Somebody right before him: it takes its time, or nobody would see it fly.
            s.Pace = CatchThrowRules.Pace(gap);
            // It goes back as his own: a thick bolt in the colour of his hands with the ball at its head and a long trail.
            s.Body = BattleFx.Bolt(s.Mine, Calm ? 2.2f : 2.9f);
            if (s.Body != null)
            {
                Vector3 thick = s.Body.transform.localScale;
                s.Body.transform.localScale = new Vector3(thick.x, thick.y, thick.z * 0.6f);
                s.Body.transform.SetPositionAndRotation(from, Quaternion.LookRotation(way));
                // Its soft glow is meant for a bolt far away: right beside his head it was all one saw, so here it is less than half as wide.
                s.Halo = s.Body.transform.Find("Halo");
                if (s.Halo != null)
                {
                    s.HaloSize = s.Halo.localScale;
                    s.Halo.localScale = s.HaloSize * 0.42f;
                }
            }
            s.Ball = BattleFx.Thrown(s.Mine, 1.3f, from);
            if (s.Ball != null) s.Ball.Place(from, 1f, 0f);
            _backs.Add(s);
            Empty(b);
            ThrownCount++;
            HandLight.GlowHit();
            LookArms arms = LookArms.Of(p);
            if (arms != null) arms.Kick(1f, hand == 1);
            BattleFx.CaughtLeaves(s.Mine, from, way);
            BattleSounds.Play(BattleSounds.Clip.Bolt, s.Family, from, 0.9f, 1.2f);
            BattleHooks.RaiseSwung((ArmKind)(int)s.Family, GauntletHit.Far, from + way * 4f, 0.8f);
            MoveBook.Used("answer.palm");
            Jolt(0.18f, 0.6f, 0.4f, 0.1f);
        }

        private static void Empty(PalmBolt b)
        {
            if (b.Look != null) b.Look.Off();
            b.Look = null;
            b.Full = false;
            b.Sender = null;
        }

        /// <summary>Too long in the hand: it falls apart there and hurts nobody.</summary>
        private void Fizzle(PlayerController p, int hand)
        {
            PalmBolt b = _palmBolts[hand];
            Vector3 at = b.Look != null ? b.Look.At : HandPoint(p, hand == 1);
            BattleFx.CaughtBursts(b.Family, at);
            BattleSounds.Play(BattleSounds.Clip.WardHit, b.Family, at, 0.5f, 1.25f);
            Pad.Rumble(0.15f, 0.3f, 0.08f);
            Empty(b);
        }

        /// <summary>Everything in his hands is gone without a throw (he fell, got into a car, a scene began).</summary>
        private void DropCaught(bool seen)
        {
            for (int h = 0; h < _palmBolts.Length; h++)
            {
                PalmBolt b = _palmBolts[h];
                if (!b.Full) continue;
                if (seen && b.Look != null) BattleFx.CaughtBursts(b.Family, b.Look.At);
                Empty(b);
            }
            _throws = -1;
            _askThrow = -9f;
            _secondAt = -9f;
            _releaseAt = -9f;
        }

        /// <summary>Nothing stays in his hands or in the air when the game leaves play for good.</summary>
        private void EndCatch()
        {
            if (CaughtBolts > 0) DropCaught(false);
            for (int i = _backs.Count - 1; i >= 0; i--) EndBack(i);
        }

        private void EndBack(int i)
        {
            BackBolt s = _backs[i];
            _backs.RemoveAt(i);
            if (s.Halo != null) s.Halo.localScale = s.HaloSize;
            s.Halo = null;
            if (s.Body != null) BattleFx.Return(s.Body);
            if (s.Ball != null) s.Ball.Off();
            s.Ball = null;
            s.Body = null;
            s.Aim = null;
            _backSpare.Push(s);
        }

        /// <summary>One step of a bolt on its way back. False when it is over.</summary>
        private bool FlyBack(PlayerController p, BackBolt s, float dt)
        {
            if (dt <= 0f) return true;
            float step = Mathf.Min((Time.time - s.Since < CatchThrowRules.Seen ? s.Pace : CatchThrowRules.Speed) * dt, s.Left);
            if (Fair(s.Aim)) s.Way = Vector3.RotateTowards(s.Way, (s.Aim.ChestPosition - s.At).normalized, CatchThrowRules.Homing * dt, 0f).normalized;
            CharacterBase met = null;
            float least = float.MaxValue;
            Vector3 to = s.At + s.Way * step;
            List<CharacterBase> foes = Foes(p, s.At + s.Way * (step * 0.5f), step * 0.5f + 2.5f);
            for (int i = 0; i < foes.Count; i++)
            {
                float along = Vector3.Dot(foes[i].ChestPosition - s.At, s.Way), girth = Girth(foes[i]);
                if (along < -0.3f || along - girth > step || along >= least || Off(s.At, to, foes[i].ChestPosition) > 0.4f + girth) continue;
                least = along;
                met = foes[i];
            }
            float far = step;
            bool wall;
            Vector3 end = HandEnd(p, s.At, s.Way, ref far, met == null ? CatchThrowRules.Damage(s.Damage) : 0f, out wall);
            if (met != null && (!wall || least - Girth(met) <= far))
            {
                Return(p, met, s);
                return false;
            }
            if (wall)
            {
                BattleFx.ThrownLands(s.Mine, end, s.Way);
                BattleSounds.FamilyPlay(FamilySound.Light, s.Family, end, 0.7f);
                return false;
            }
            s.At = to;
            s.Left -= step;
            if (s.Body != null) s.Body.transform.SetPositionAndRotation(s.At, Quaternion.LookRotation(s.Way));
            if (s.Ball != null) s.Ball.Place(s.At, Time.time - s.Since + 1f, 0f);
            return s.Left > 0.01f;
        }

        /// <summary>It strikes: more than it was sent with, its family's own touch, and that family's mark at once.</summary>
        private void Return(PlayerController p, CharacterBase c, BackBolt s)
        {
            ArmKind kind = (ArmKind)(int)s.Family;
            float worth = CatchThrowRules.Damage(s.Damage), was = _weak;
            Vector3 at = c.ChestPosition - s.Way * (Girth(c) * 0.7f);
            _weak = 1f;
            // For a crew that learns it is something new: it breaks a plate.
            CrewBattle.Say(ReadRules.Other, 0);
            CrewBattle.FullWorth(true);
            Hit(p, c, kind, worth, s.Way, DamageType.Power, CatchThrowRules.Poise, GauntletHit.Far);
            CrewBattle.FullWorth(false);
            CrewBattle.Hush();
            _weak = was;
            GauntletMarks.PetMark(c, s.Family, MarkRules.Need);
            Touch(p, c, kind, HandMove.Palm, worth, s.Way, true);
            SealKeeper seal = SealKeeper.Of(c);
            if (seal != null) seal.ThrownBolt(at);
            BattleFx.ThrownLands(s.Mine, at, s.Way);
            BattleSounds.FamilyPlay(FamilySound.Heavy, s.Family, at, 0.9f);
            CombatDirector.HitStop(Calm ? 0.03f : 0.07f);
            Jolt(0.25f, 0.7f, 0.4f, 0.13f);
            ThrownHits++;
        }

        // ================================================================== for a look at it

        /// <summary>The nearest caster (else the nearest crystal fighter) looses one plain bolt at him now. False when there is none within 60 m.</summary>
        public static bool DebugBoltAtHim()
        {
            PlayerController p = Game.Player;
            if (p == null) return false;
            NpcController best = null;
            float least = float.MaxValue;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || n.IsDead || !n.FightsWithCrystal) continue;
                float far = (n.transform.position - p.transform.position).magnitude;
                if (far > 60f) continue;
                if (n.CrewKind != CrewKind.Caster) far += 100f;
                if (far >= least) continue;
                least = far;
                best = n;
            }
            if (best == null)
            {
                Log.Info("Catch: no crystal fighter within 60 m who could send a bolt.");
                return false;
            }
            Vector3 from = best.CrewHand(), way = p.ChestPosition - from;
            return CrewBattle.Fire(best, best.CrewFamily, from, way, 19f, 20f, 0.3f, way.magnitude + 12f, BattleAnswer.Catch);
        }

        /// <summary>Puts bolts of these families into his palms (right, left; -1 for none) and holds the palms open for so long, for a picture without an enemy.</summary>
        public static bool DebugHoldBolts(int right, int left, float seconds)
        {
            ArmWeapons a = Instance;
            PlayerController p = Game.Player;
            if (a == null || !CanUse(p)) return false;
            a._debugPalmsUntil = Time.time + Mathf.Max(0.1f, seconds);
            a._palmsOpen = true;
            a._palmsFrom = Time.time;
            for (int h = 0; h < 2; h++)
            {
                int f = h == 0 ? right : left;
                if (f >= 0) a.PutInPalm(p, h, null, (WarFamily)(f & 3), p.ChestPosition + p.transform.forward * 1.4f, 20f);
            }
            return true;
        }

        /// <summary>Throws what he holds as if the attack button was pressed. False when his hands are empty.</summary>
        public static bool DebugThrow() { return Instance != null && Instance.AsksThrow(); }
    }
}
