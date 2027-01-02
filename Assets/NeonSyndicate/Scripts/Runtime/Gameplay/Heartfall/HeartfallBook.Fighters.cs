using UnityEngine;

namespace NeonSyndicate
{
    // The fighters of the battle: who stands, who is down, the Second Winds of the party, and how it goes for them.
    public sealed partial class HeartfallBook
    {
        /// <summary>What the book knows of one fighter.</summary>
        public struct Fighter
        {
            public FighterState State;
            /// <summary>Seconds he still has on the ground, and his health as a share (told by the body every frame).</summary>
            public float Left, Share;
            /// <summary>Harm done from the ground since he went down.</summary>
            public float FromGround;
            public int Kills, Downs, Saves;
            public float Dealt;
            /// <summary>Nobody came for this place: it stays empty for the whole battle.</summary>
            public bool Gone;
            /// <summary>Played by the computer: the last Second Wind of the party is never spent on it, it rests and comes back by itself.</summary>
            public bool Echo;
        }

        public readonly Fighter[] Who;
        /// <summary>Second Winds the party still has.</summary>
        public int Winds { get; private set; }
        /// <summary>The breath of this act was given.</summary>
        private bool _breathed;
        /// <summary>How long somebody has stood with very little health.</summary>
        private float _lowFor;

        public bool IsUp(int f) { return f >= 0 && f < Fighters && Who[f].State == FighterState.Up; }
        public bool IsDown(int f) { return f >= 0 && f < Fighters && Who[f].State == FighterState.Down; }
        public int Standing { get { int n = 0; for (int i = 0; i < Fighters; i++) if (Who[i].State == FighterState.Up) n++; return n; } }
        public int DownNow { get { int n = 0; for (int i = 0; i < Fighters; i++) if (Who[i].State != FighterState.Up) n++; return n; } }

        /// <summary>The host's Heartglass is whole: the first fall of fighter 0 costs the party no Second Wind.</summary>
        public bool HeartWhole;

        /// <summary>A fighter of the book who has no body (an Echo that could not be made, later a friend who left).</summary>
        public void Absent(int f)
        {
            if (f <= 0 || f >= Fighters || Who[f].Gone) return;
            Who[f].Gone = true;
            Who[f].Left = 0f;
            Who[f].State = FighterState.Out;
            if (Running && Standing == 0 && DownNow == Fighters && !AnybodyDown()) Next(HeartAct.Lost);
        }

        private bool AnybodyDown() { for (int i = 0; i < Fighters; i++) if (Who[i].State == FighterState.Down) return true; return false; }

        /// <summary>The body tells its health every frame (0 to 1).</summary>
        public void Health(int f, float share) { if (f >= 0 && f < Fighters) Who[f].Share = Mathf.Clamp01(share); }

        /// <summary>A deadly blow. True when he goes down instead of dying: a Second Wind is spent and eight seconds begin.</summary>
        public bool Fell(int f)
        {
            if (!Running || f < 0 || f >= Fighters || Who[f].State != FighterState.Up) return Running && f >= 0 && f < Fighters && Who[f].State == FighterState.Down;
            if (Winds <= (Who[f].Echo ? 1 : 0))
            {
                GoOut(f);
                return false;
            }
            if (HeartWhole && f == 0) HeartWhole = false;
            else Winds--;
            Who[f].State = FighterState.Down;
            Who[f].Left = HeartfallRules.DownSeconds;
            Who[f].Downs++;
            Who[f].FromGround = 0f;
            Say(HeartNews.Down, f, Winds);
            return true;
        }

        /// <summary>He, his pet or his echo beat an enemy. On the ground that lifts him up again.</summary>
        public void Kill(int f)
        {
            if (f < 0 || f >= Fighters) return;
            Who[f].Kills++;
            if (Who[f].State == FighterState.Down) Rise(f);
        }

        /// <summary>Harm to a Warden. From the ground enough of it lifts him up.</summary>
        public void Dealt(int f, float damage)
        {
            if (f < 0 || f >= Fighters || !(damage > 0f)) return;
            Who[f].Dealt += damage;
            if (Who[f].State != FighterState.Down) return;
            Who[f].FromGround += damage;
            if (Who[f].FromGround >= HeartfallRules.RiseBy(Tier)) Rise(f);
        }

        /// <summary>Another fighter gave him a hand.</summary>
        public bool Help(int f, int by)
        {
            if (!IsDown(f) || !IsUp(by) || f == by) return false;
            Who[by].Saves++;
            Rise(f);
            return true;
        }

        private void Rise(int f)
        {
            Who[f].State = FighterState.Up;
            Who[f].Left = 0f;
            Who[f].Share = HeartfallRules.RiseHealth;
            Say(HeartNews.Rose, f);
        }

        private void GoOut(int f)
        {
            Who[f].State = FighterState.Out;
            Who[f].Left = Who[f].Echo ? HeartfallRules.EchoOutSeconds : 0f;
            Say(HeartNews.Out, f);
            for (int i = 0; i < Fighters; i++) if (Who[i].State != FighterState.Out) return;
            Next(HeartAct.Lost);
        }

        /// <summary>
        /// Whoever was out comes back with each new act, wave and phase, and when a pair has fallen: nobody only watches for long.
        /// </summary>
        private void EverybodyBack()
        {
            for (int i = 0; i < Fighters; i++) if (Who[i].State == FighterState.Out && !Who[i].Gone) Return(i);
        }

        private void Return(int f)
        {
            Who[f].State = FighterState.Up;
            Who[f].Share = HeartfallRules.RiseHealth;
            Say(HeartNews.Back, f);
        }

        private void TickFighters(float dt)
        {
            for (int i = 0; i < Fighters && Running; i++)
            {
                bool rests = Who[i].Echo && !Who[i].Gone && Who[i].State == FighterState.Out;
                if (!rests && Who[i].State != FighterState.Down) continue;
                Who[i].Left -= dt;
                if (Who[i].Left > 0f) continue;
                if (rests) Return(i);
                else GoOut(i);
            }
            float least = 1f;
            for (int i = 0; i < Fighters; i++) if (Who[i].State == FighterState.Up) least = Mathf.Min(least, Who[i].Share);
            _lowFor = Standing > 0 && least < HeartfallRules.LowShare ? _lowFor + dt : 0f;
            if (!Running || _breathed || Standing == 0 || !HeartfallRules.NearlyLost(Winds, least, _lowFor)) return;
            _breathed = true;
            Say(HeartNews.Breath);
        }

        /// <summary>How it goes, from -1 (nearly lost) to 1 (far ahead).</summary>
        public float Mood
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < Fighters; i++) sum += Who[i].State == FighterState.Up ? Who[i].Share : 0f;
                return HeartfallRules.Mood(sum / Fighters, DownNow, Fighters, Winds, AnchorsStanding, Ahead());
            }
        }

        /// <summary>Ahead of the clock of this act counts a little too.</summary>
        private float Ahead()
        {
            if (Act == HeartAct.Titan && TitanFull > 0f)
            {
                float done = 1f - Life01, due = Mathf.Clamp01(ActTime / 400f);
                return (done - due) * 0.8f;
            }
            return 0f;
        }

        /// <summary>How long enemies rest between two attacks, times the usual.</summary>
        public float Press { get { return HeartfallRules.Press(Mood); } }

        /// <summary>One line for logs and the tester.</summary>
        public string State()
        {
            string s = Act + " " + ActTime.ToString("0") + "s/" + Clock.ToString("0") + "s winds " + Winds + " mood " + Mood.ToString("0.00");
            if (Act == HeartAct.Fall) s += " seals " + SealsLeft;
            if (Act >= HeartAct.Storm && Act <= HeartAct.Titan) s += " anchors " + AnchorsStanding;
            if (Act == HeartAct.Storm) for (int i = 0; i < Anchors.Length; i++) s += (i == 0 ? " (" : " ") + Mathf.RoundToInt(100f * Anchors[i] / Mathf.Max(1f, AnchorFull)) + (i == Anchors.Length - 1 ? ")" : "");
            if (Act == HeartAct.Storm) s += " wave " + Wave + " " + WaveIs + " " + WaveTime.ToString("0");
            if (Act == HeartAct.Wardens) for (int i = 0; i < Pairs; i++) s += " pair" + i + " " + _pairs[i].Is + (_pairs[i].Open > 0f ? " open" : "");
            if (Act == HeartAct.Titan) s += " phase " + Phase + " life " + Life01.ToString("0.000") + " parts " + PartsBroken + (Phase == 2 ? " strings " + Strings + " heart " + HeartFor.ToString("0") : "") + (Phase == 3 ? " race " + Race.ToString("0") : "");
            for (int i = 0; i < Fighters; i++) s += " | " + i + " " + Who[i].State + " " + Who[i].Share.ToString("0.00") + " k" + Who[i].Kills;
            return s;
        }
    }
}
