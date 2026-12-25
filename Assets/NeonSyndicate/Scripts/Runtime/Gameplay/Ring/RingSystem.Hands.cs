using UnityEngine;

namespace NeonSyndicate
{
    // The practice of the ten hand moves: four echoes stand and take it, and the ring asks for one move after the other. A move
    // counts as soon as his hands do it. The echoes never strike back and never fall; for the giant hand one of them sways.
    public sealed partial class RingSystem
    {
        /// <summary>The practice was finished once (a bit of BattleSave.Ring).</summary>
        private const int HandsBit = 4;
        /// <summary>Seconds the praise stands before the next move is asked, and after which a move that does not come is passed over.</summary>
        private const float HandGood = 1.5f, HandPass = 75f;
        /// <summary>The echo sways this long, open for the giant hand; an echo further than this from its spot walks back.</summary>
        private const float SwaySeconds = 4f, WalkBack = 3f;

        private static readonly RingFoe[] HandFoes =
        {
            new RingFoe(CrewKind.Striker, WarFamily.Storm, 0), new RingFoe(CrewKind.Striker, WarFamily.Ember, 0),
            new RingFoe(CrewKind.Striker, WarFamily.Glass, 0), new RingFoe(CrewKind.Striker, WarFamily.Void, 0)
        };

        private int _hand, _handBase, _handsDone;
        private float _handMetAt = -1f, _handFrom, _swayAt;

        /// <summary>True once all ten hand moves were asked and done at the ring.</summary>
        public static bool HandsDone { get { return (Save.Ring & HandsBit) != 0; } }

        /// <summary>The hand move the practice asks for right now, or Count when none.</summary>
        public static HandMove HandAsked
        {
            get { return Instance != null && Instance._fighting && Instance._mode == RingMode.Hands && Instance._handMetAt < 0f ? (HandMove)Instance._hand : HandMove.Count; }
        }

        private void AskHand(int i)
        {
            _hand = i;
            _handBase = ArmWeapons.DoneCount((HandMove)i);
            _handFrom = Time.time;
            _handMetAt = -1f;
            _swayAt = 0f;
            if (Game.Abilities != null) Game.Abilities.Refill();
        }

        private void TickHands(PlayerController p)
        {
            // Practice costs nothing: the bar is full again before the next try.
            if (Game.Abilities != null && Game.Abilities.Energy < 35f && !(ArmWeapons.Instance != null && ArmWeapons.Instance.Beaming)) Game.Abilities.Refill();
            if (_handMetAt >= 0f)
            {
                if (Time.time - _handMetAt < HandGood) return;
                NextHand();
                return;
            }
            HandMove m = (HandMove)_hand;
            if (ArmWeapons.DoneCount(m) > _handBase)
            {
                _handsDone++;
                _handMetAt = _lessonMetAt = Time.time;
                if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.55f, 0.9f + 0.04f * _handsDone);
                return;
            }
            if (Time.time - _handFrom > HandPass)
            {
                Note("Later, then.", 2f);
                NextHand();
                return;
            }
            if (m == HandMove.GiantHand) Sway(p);
        }

        private void NextHand()
        {
            if (_hand + 1 < HandMoveRules.Moves) AskHand(_hand + 1);
            else Finish(RingEnd.Won, null);
        }

        /// <summary>One echo near him loses its balance and stays open until the giant hand took it.</summary>
        private void Sway(PlayerController p)
        {
            if (p.Combat == null || p.Combat.Finishing || p.Combat.FinishTarget != null || Time.time < _swayAt) return;
            _swayAt = Time.time + 0.5f;
            NpcController best = null;
            float least = 9f;
            for (int i = 0; i < _slots.Count; i++)
            {
                NpcController n = _slots[i].Npc;
                if (n == null || n.IsDead || n.IsRagdolled) continue;
                float far = MathUtil.FlatDistance(n.transform.position, p.transform.position);
                if (far >= least) continue;
                least = far;
                best = n;
            }
            if (best == null) return;
            best.RingSway(SwaySeconds);
            p.Combat.OpenFinish(best);
        }

        /// <summary>An echo of the practice stands at its spot and looks at him; thrown away it comes back.</summary>
        private void HoldEcho(Slot s, NpcController n, PlayerController p)
        {
            if (!s.Fighting)
            {
                n.RingStand();
                s.Fighting = true;
                return;
            }
            if (n.IsRagdolled || n.IsStaggered || n.StealthHeldH8S) return;
            float off = MathUtil.FlatDistance(n.transform.position, s.At);
            if (off > WalkBack && !s.Free)
            {
                s.Free = true;
                n.MoveTo(s.At, false, null);
            }
            else if (off < 0.9f) s.Free = false;
            if (!s.Free) n.RingFace(p.transform.position);
        }

        private void DrawHands(float W, float y, Color tint)
        {
            if (_hand >= HandMoveRules.Moves) return;
            HandMove m = (HandMove)_hand;
            WarFamily f = GauntletRules.Family(Gauntlets.Main);
            Color c = CrystalUi.Family(f);
            string hint = HandMoveWords.Says[_hand] + "\n" + RingRules.FamilyNames[(int)f] + ": " + HandMoveWords.Family(m, f);
            Lesson(W, y, HandMoveWords.Names[_hand].ToUpperInvariant(), hint, PadInUse ? MoveBook.PadNames(HandMoveWords.Pads[_hand]) : HandMoveWords.Keys[_hand], _handMetAt >= 0f, c);
        }

        /// <summary>Begins the practice at once, wherever he stands (captures and checks).</summary>
        public static bool DebugHands() { return Instance != null && Instance.DebugBegin(RingMode.Hands, null); }
    }
}
