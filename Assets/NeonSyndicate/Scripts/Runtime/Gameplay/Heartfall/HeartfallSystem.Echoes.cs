using UnityEngine;

namespace NeonSyndicate
{
    // The Echoes: up to three heroes of crystal light the PC plays. They come out of the light of the ward, and a few times a
    // second each hears what the act wants: break this, hold that, cut there.
    public sealed partial class HeartfallSystem
    {
        private int _echoes;
        private float _taskAt;

        private void BringEchoes()
        {
            HeartRun r = _run;
            for (int i = 0; i < _echoes; i++)
            {
                Vector3 at = r.Site.At(180f + (i - (_echoes - 1) * 0.5f) * 16f, HeartfallRules.WardRadius + 12f);
                EchoFighter e = EchoFighter.Call(r, i, at, MathUtil.YawOf(MathUtil.Flat(r.Site.At(180f, 300f) - at)));
                if (e == null)
                {
                    Log.Error(LogPrefix + "Echo " + i + " could not be made.");
                    continue;
                }
                r.Party.Join(e);
                e.Fell = who => { if (_run != null) { _run.Book.Fell(who.Index); who.GoDown(); } };
                HeartFx.AnchorSong(at, 5f);
            }
            // The swarm hunts them too.
            if (r.Swarm != null && r.Party.Count > 1)
            {
                r.Swarm.Preys.Clear();
                for (int i = 0; i < r.Party.Count; i++) r.Swarm.Preys.Add(new SwarmPrey { Body = r.Party[i].Body, Bites = 3 });
            }
            // A place in the book without a body never stands for anybody.
            for (int i = r.Party.Count; i < r.Book.Fighters; i++) r.Book.Absent(i);
            if (r.Party.Count > 1) Say(r.Party.Count == 2 ? r.Party[1].Name + " waits at the ward." : "Your Echoes wait at the ward.", 4f);
        }

        /// <summary>Whom everybody should mean now: a seal, a Warden, the part of the Titan that is asked for. Null: the crowd.</summary>
        private CharacterBase AimNow(int fighter)
        {
            switch (_run.Book.Act)
            {
                case HeartAct.Fall:
                    for (int i = 0; i < _seals.Length; i++) if (_seals[i] != null) return _seals[i];
                    return null;
                case HeartAct.Wardens:
                    if (_pair == null) return null;
                    return _pair.Man != null && !_pair.Man.IsDead ? _pair.Man : _pair.Beast;
                case HeartAct.Titan: return _titan != null ? _titan.AimFor(fighter) : null;
                default: return null;
            }
        }

        /// <summary>What every Echo should do now.</summary>
        private void TickTasks()
        {
            if (Time.time < _taskAt) return;
            _taskAt = Time.time + 0.4f;
            HeartRun r = _run;
            HeartfallBook b = r.Book;
            for (int i = 1; i < r.Party.Count; i++)
            {
                BattleFighter f = r.Party[i];
                if (!f.Here) continue;
                switch (b.Act)
                {
                    case HeartAct.Fall: TaskFall(i); break;
                    case HeartAct.Storm: TaskStorm(i, f); break;
                    case HeartAct.Wardens:
                        if (_pair == null) r.Give(i, EchoTask.Follow, r.Party.Mine.Feet, null);
                        else
                        {
                            // Two bodies, two groups; whoever already lies on the floor is left alone.
                            CharacterBase man = _pair.Man, beast = _pair.Beast, aim = (i & 1) == 0 ? man : beast;
                            if (!Hurts(aim)) aim = Hurts(man) ? man : beast;
                            r.Give(i, EchoTask.Fight, aim != null ? aim.transform.position : r.Site.Centre, aim);
                        }
                        break;
                    case HeartAct.Titan: TaskTitan(i); break;
                    default: r.Give(i, EchoTask.Follow, r.Party.Mine.Feet, null); break;
                }
            }
        }

        private static bool Hurts(CharacterBase c) { return c != null && !c.IsDead && c.Health != null && !c.Health.Invulnerable; }

        private void TaskFall(int i)
        {
            for (int n = 0; n < _seals.Length; n++)
            {
                int k = (n + i) % _seals.Length;
                if (_seals[k] == null) continue;
                _run.Give(i, EchoTask.Break, _run.Site.Floor(_seals[k].ChestPosition + MathUtil.Flat(_seals[k].ChestPosition - _run.Site.Centre).normalized * 5f), _seals[k]);
                return;
            }
            _run.Give(i, EchoTask.Follow, _run.Party.Mine.Feet, null);
        }

        private void TaskStorm(int i, BattleFighter f)
        {
            HeartfallBook b = _run.Book;
            int aims = b.WaveAims, at = -1;
            // He holds one anchor, the Echoes the others: first those the wave wants.
            BattleFighter me = _run.Party.Mine;
            int his = NearestAnchor(me.Feet);
            for (int n = 0; n < 3 && at < 0; n++) { int k = (i + n) % 3; if (b.Stands(k) && (aims & (1 << k)) != 0 && k != his) at = k; }
            if (at < 0 && his >= 0 && b.Stands(his)) at = his;
            for (int n = 0; n < 3 && at < 0; n++) if (b.Stands(n)) at = n;
            if (at < 0)
            {
                _run.Give(i, EchoTask.Fight, me.Feet, null);
                return;
            }
            Vector3 foot = _field.Anchors[at].At;
            _run.Give(i, EchoTask.Hold, foot + MathUtil.Flat(_mouth[at] != null ? _mouth[at].transform.position - foot : Vector3.forward).normalized * 4f, null);
            // An Echo lets a full anchor sing when many stand round it.
            if (b.MaySing(at) && _run.Swarm != null && MathUtil.FlatDistance(f.Feet, foot) < 9f && _run.Swarm.Near(foot, HeartfallRules.SongRing(b.Fighters)) >= 16) b.Sing(i, at);
        }

        private int NearestAnchor(Vector3 p)
        {
            int best = -1;
            float bd = 24f;
            for (int i = 0; i < _field.Anchors.Count; i++)
            {
                float d = MathUtil.FlatDistance(p, _field.Anchors[i].At);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        private void TaskTitan(int i)
        {
            HeartfallBook b = _run.Book;
            if (_titan == null) return;
            Vector3 foot;
            // One Echo at a time cuts a string (only one of them may hold a Link), the others go on striking.
            int turn = 1 + (int)(Time.time / EchoRules.LinkEvery) % Mathf.Max(1, _run.Party.Count - 1);
            if (b.Phase == 2 && b.Strings != 0 && i == turn && _titan.StringFor(i, out foot))
            {
                _run.Give(i, EchoTask.Cut, foot, null);
                return;
            }
            CharacterBase aim = _titan.AimFor(i);
            _run.Give(i, b.Phase == 1 ? EchoTask.Break : EchoTask.Fight, aim != null ? aim.transform.position : _titan.Feet, aim);
        }
    }
}
