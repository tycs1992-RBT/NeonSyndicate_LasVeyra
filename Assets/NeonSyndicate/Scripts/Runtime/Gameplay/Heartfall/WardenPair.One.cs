using UnityEngine;

namespace NeonSyndicate
{
    // The answers of the three pairs (plates that a perfect guard cracks, the Long Thread that is cut, both down at once), how the
    // two become one body, and how that body falls.
    public sealed partial class WardenPair
    {
        private int _pipsMan, _pipsBeast, _pipsOne;
        private int _answered = -1, _striking = -1, _lastStruck = -1, _lastAnswer;
        private bool _answeredBeast, _strikingBeast, _firstCut = true, _merged;
        private HeartThread _thread;
        private readonly float[] _cutT = new float[HeartfallRules.MostFighters];
        private readonly Vector3[] _feetWas = new Vector3[HeartfallRules.MostFighters];
        private float _thrownT, _selfMend, _downAt;
        private Vector3 _thrownA0, _thrownA1, _thrownB0, _thrownB1;
        private int _fallStep;

        private bool ThreadUp { get { return _thread != null && !_thread.IsCut; } }

        /// <summary>The Long Thread while it holds: its two ends (for the Echoes, who cut it too).</summary>
        public bool ThreadHolds(out Vector3 a, out Vector3 b)
        {
            a = b = transform.position;
            if (!ThreadUp || _man == null || (_phase != Phase.Two && _phase != Phase.One)) return false;
            ThreadEnds(out a, out b);
            return true;
        }

        /// <summary>How high over the foot of the hanging shard the thread of the one body ends.</summary>
        private const float ShardTip = -1.5f;

        private void ThreadEnds(out Vector3 a, out Vector3 b)
        {
            if (_one || _beast == null)
            {
                Transform hand = _man.Rig != null ? _man.Rig.HandR : null, tail = _suit != null ? _suit.TailTip : null;
                a = hand != null ? hand.position : _man.ChestPosition;
                b = _run.Shard != null ? _run.Shard.position + Vector3.up * ShardTip : tail != null ? tail.position : _man.transform.position - _man.transform.forward * 1.6f + Vector3.up * 0.8f;
                return;
            }
            a = _man.ChestPosition;
            b = _beast.ChestPosition;
        }

        // ================================================================== what the book says

        /// <summary>The pair stands open (its answer landed) or shuts again.</summary>
        private void Opens(bool open)
        {
            if (_man == null) return;
            if (open)
            {
                if (_suit != null) _suit.Tint(2.4f, 0.05f, 1.8f);
                BattleSounds.Play(BattleSounds.Clip.WardBreak, _f, _man.ChestPosition, 0.8f, 1.1f);
                return;
            }
            if (_suit != null) _suit.Tint(1.2f, 0.3f, 1f);
            if (_phase != Phase.Two && _phase != Phase.One) return;
            if (_i == 0 && Pips <= 0)
            {
                // No plate is left: the Gate stays hurtable.
                _run.Book.AnswerPair(0, WardenAnswer.PerfectGuard, Mathf.Max(0, _lastAnswer));
                return;
            }
            if (_i == 1 && _thread != null && _thread.IsCut)
            {
                _thread.Mend();
                for (int i = 0; i < _cutT.Length; i++) _cutT[i] = 0f;
                BattleSounds.Play(BattleSounds.Clip.WardUp, _f, _man.ChestPosition, 0.8f, 1.2f);
            }
        }

        // ================================================================== pair 0: the plates

        /// <summary>A fighter answered a blow. Only a parry or a catch is a sure sign of a perfect guard.</summary>
        private void OnAnswered(BattleAnswer a, CharacterBase attacker, WarFamily family)
        {
            if (_i != 0 || (a != BattleAnswer.Parry && a != BattleAnswer.Catch) || attacker == null) return;
            bool beast = _beast != null && attacker == (CharacterBase)_beast;
            if (!beast && attacker != (CharacterBase)_man) return;
            int who = _striking >= 0 ? _striking : Time.time - _blowAt < 0.3f ? _lastStruck : -1;
            if (who < 0) return;
            _answered = who;
            _answeredBeast = beast;
        }

        /// <summary>One perfect guard cracks one plate, and the two stand open.</summary>
        private void Crack()
        {
            int fighter = _answered;
            _answered = -1;
            if (_i != 0 || (_phase != Phase.Two && _phase != Phase.One) || _man == null) return;
            CharacterBase body = _answeredBeast && _beast != null ? (CharacterBase)_beast : _man;
            Vector3 at = body.ChestPosition;
            if (Pips > 0)
            {
                if (_one) _pipsOne--;
                else if (WardenRules.PlateOf(_pipsMan, _pipsBeast, _answeredBeast) == 1) _pipsBeast--;
                else _pipsMan--;
                Vector3 away = fighter < _run.Party.Count ? MathUtil.Flat(at - _run.Party[fighter].Feet) : Vector3.up;
                HeartFx.PlateBursts(at, away + Vector3.up * 0.4f);
                BattleSounds.Play(BattleSounds.Clip.Break, _f, at, 1f, 0.9f);
                if (Game.Cam != null) Game.Cam.Shake(0.25f);
                if (_suit != null) _suit.Burn(0.9f);
                Say(1, 3f);
            }
            BattleSounds.Play(BattleSounds.Clip.ParryRing, _f, at, 1f, 1f);
            EndMove();
            _hang = 1.2f;
            _rest += 0.8f;
            if (_answeredBeast && _beast != null) _beast.SkyAct(CreatureAction.Stagger, 1.2f, 0.1f, 0.9f);
            else _man.RingSway(1.2f);
            _lastAnswer = fighter;
            _run.Book.AnswerPair(0, WardenAnswer.PerfectGuard, fighter);
        }

        // ================================================================== one frame of the answers

        private void TickAnswer(float dt)
        {
            if (_thrownT > 0f)
            {
                _thrownT -= dt;
                float k = 1f - Mathf.Clamp01(_thrownT / 0.35f);
                _man.RivalPlace(_run.Site.Floor(Vector3.Lerp(_thrownA0, _thrownA1, k)) + Vector3.up * 0.02f, _man.transform.eulerAngles.y);
                if (_beast != null)
                {
                    _beastDo = BeastDo.Move;
                    BeastAt(Vector3.Lerp(_thrownB0, _thrownB1, k), _beast.transform.eulerAngles.y, !WardenRules.BeastFlies(_i), dt);
                    if (_thrownT <= 0f)
                    {
                        _beastDo = BeastDo.Stand;
                        _beastSet = false;
                    }
                }
            }
            if (_i == 1) TickThread(dt);
            else if (_i == 2 && _phase == Phase.Two) TickBoth();
        }

        // ================================================================== pair 1: the Long Thread

        private void ThreadBegins()
        {
            if (_thread != null || _man == null) return;
            if (_one)
            {
                Transform hand = _man.Rig != null ? _man.Rig.HandR : null, tail = _suit != null ? _suit.TailTip : null;
                if (hand == null) return;
                // As one it feeds from the shard over the field: a long line of light that everybody can see and cut.
                Transform end = _run.Shard != null ? _run.Shard : tail != null ? tail : _man.transform;
                _thread = HeartFx.Thread(hand, end, _f);
                if (_thread == null) return;
                _thread.LiftA = 0f;
                _thread.LiftB = _run.Shard != null ? ShardTip : tail != null ? 0f : 0.4f;
            }
            else
            {
                if (_beast == null) return;
                Transform chest = _man.Rig != null ? _man.Rig.Chest : null;
                _thread = HeartFx.Thread(chest != null ? chest : _man.transform, _beast.transform, _f);
                if (_thread == null) return;
                _thread.LiftA = chest != null ? 0f : 1.3f;
                _thread.LiftB = 0.9f;
            }
            _thread.Healing = true;
            for (int i = 0; i < _run.Party.Count && i < _feetWas.Length; i++) _feetWas[i] = _run.Party[i].Feet;
        }

        private void TickThread(float dt)
        {
            if (_thread == null)
            {
                if (!_manDown && !_beastDown) ThreadBegins();
                return;
            }
            bool booked = Booked;
            if (_thread.IsCut)
            {
                _thread.Healing = false;
                // Called by hand for a test there is no book to shut the pair: it mends by itself.
                if (!booked)
                {
                    _selfMend -= dt;
                    if (_selfMend <= 0f) Opens(false);
                }
                return;
            }
            _thread.Healing = !booked || !_run.Book.PairOpen(1);
            // It mends by the health of a pair that one fighter meets at tier 1: blows do not grow with the tier or the party either.
            float heal = WardenRules.ThreadHeals * dt, might = _run.Might;
            if (!_manDown && _man.Health.Health > WardenRules.FloorHealth) _man.Health.Heal((_one ? HeartfallRules.OneBody(1, 1, might) : HeartfallRules.Warden(1, 1, might)) * heal);
            if (_beast != null && !_beastDown && _beast.Health.Health > WardenRules.FloorHealth) _beast.Health.Heal(HeartfallRules.Beast(1, 1, might) * heal);
            Vector3 a, b, la, lb, at = Vector3.zero;
            ThreadEnds(out a, out b);
            float reach = _one ? 2.6f : WardenRules.ThreadReach, dash = _one ? 1.6f : WardenRules.ThreadDash;
            for (int i = 0; i < _run.Party.Count && i < _cutT.Length; i++)
            {
                BattleFighter f = _run.Party[i];
                if (!f.Here || !_run.Book.IsUp(i))
                {
                    _cutT[i] = 0f;
                    continue;
                }
                Vector3 feet = f.Feet;
                // The fighter's own Link, held against the thread in the air for a moment.
                bool line = f.Line(out la, out lb) && WardenRules.LinesApart(la, lb, a, b, out at) < reach;
                // The line between two fighters counts for the one who holds its other end.
                if (!line && _run.Team != null && _run.Team.Partner == i) line = _run.Team.Line(out la, out lb) && WardenRules.LinesApart(la, lb, a, b, out at) < reach;
                if (line)
                {
                    _cutT[i] += dt;
                    if (_cutT[i] >= WardenRules.ThreadHold)
                    {
                        CutThread(i, at);
                        return;
                    }
                }
                else _cutT[i] = 0f;
                // Or a dodge or a roll straight through it, so nobody without the Link is stuck. An Echo that rolls by does not count.
                if (f.Played && f.Slips && (WardenRules.Crosses(_feetWas[i], feet, a, b) || WardenRules.OffLine(feet, a, b) < dash))
                {
                    WardenRules.LinesApart(feet + Vector3.up, feet + Vector3.up * 1.1f, a, b, out at);
                    CutThread(i, at);
                    return;
                }
                _feetWas[i] = feet;
            }
        }

        private void CutThread(int fighter, Vector3 at)
        {
            _thread.Cut(at);
            _thread.Healing = false;
            _cutT[fighter] = 0f;
            _selfMend = 8f;
            EndMove();
            _hang = WardenRules.ThreadHang;
            _rest += 0.6f;
            BattleSounds.Play(BattleSounds.Clip.GrindBreak, _f, at, 1f, 1f);
            Say(1, 2.6f);
            _man.RingSway(WardenRules.ThreadHang);
            if (!_one && _beast != null)
            {
                // Both are thrown apart and hang open.
                _thrownA0 = _man.transform.position;
                _thrownB0 = _beast.transform.position;
                WardenRules.ThrownApart(_thrownA0, _thrownB0, at, out _thrownA1, out _thrownB1);
                _thrownT = 0.35f;
                _beast.SkyAct(CreatureAction.Stagger, WardenRules.ThreadHang, 0.1f, 0.9f);
            }
            if (_firstCut)
            {
                // The moment of the act: the thread snaps.
                _firstCut = false;
                CombatDirector.Slow(0.4f, 0.25f);
                Color c = MarkFusionRules.FamilyColor(fighter < _run.Party.Count ? _run.Party[fighter].Family : _f);
                HeartFx.Flash(c, Color.Lerp(c, Color.white, 0.6f), 0.45f);
                if (Game.Cam != null) Game.Cam.Shake(0.4f);
            }
            _lastAnswer = fighter;
            _run.Book.AnswerPair(1, WardenAnswer.CutTheLine, fighter);
        }

        // ================================================================== the floor

        /// <summary>A body whose health reached its floor goes down; the book says what follows.</summary>
        private void Floors()
        {
            if (!_manDown && _man.Health.Health <= WardenRules.FloorHealth) Down(0);
            if (_phase != Phase.Two) return;
            if (_beast != null && !_beastDown && _beast.Health.Health <= WardenRules.FloorHealth) Down(1);
        }

        private void Down(int which)
        {
            bool booked = Booked;
            if (which == 0)
            {
                _manDown = true;
                _man.Health.Invulnerable = true;
                _man.RingSway(1.5f);
            }
            else
            {
                _beastDown = true;
                _beast.Health.Invulnerable = true;
                _beast.SkyAct(CreatureAction.Stagger, 1.5f, 0.1f, 0.9f);
                _beastDo = BeastDo.Lie;
            }
            _downAt = Time.time;
            EndMove();
            BattleSounds.Play(BattleSounds.Clip.Break, _f, which == 0 ? _man.ChestPosition : _beast.ChestPosition, 1f, 0.7f);
            bool both = _manDown && (_beastDown || _beast == null);
            if (booked)
            {
                _run.Book.PairDown(_i, which);
                // Without a beast on this PC the Warden alone stands for both.
                if (_i == 2 && which == 0 && _beast == null) _run.Book.PairDown(_i, 1);
            }
            else if (_i != 2 || both) BeginMerge();
        }

        /// <summary>The Low Vault: one alone on the floor is pulled up again when the other does not follow in time.</summary>
        private void TickBoth()
        {
            if (_manDown == _beastDown) return;
            if (_manDown && !_man.IsStaggered && !_man.IsRagdolled) _man.RingSway(1f);
            bool rises = Booked ? _run.Book.PairRises(_i) : Time.time - _downAt > HeartfallRules.BothSeconds;
            if (!rises) return;
            if (_manDown)
            {
                _manDown = false;
                _man.Health.Health = _man.Health.MaxHealth * WardenRules.RiseShare;
                _man.Health.Invulnerable = false;
            }
            else if (_beast != null)
            {
                _beastDown = false;
                _beast.Health.Health = _beast.Health.MaxHealth * WardenRules.RiseShare;
                _beast.Health.Invulnerable = false;
                _beastDo = BeastDo.Keep;
            }
            if (_beast != null) _markB = BattleFx.Line(_man.transform.position, _beast.transform.position, 0.5f, _f, 0.6f);
            BattleSounds.Play(BattleSounds.Clip.WardUp, _f, _man.ChestPosition, 1f, 0.8f);
            Say(1, 3f);
            _rest = Mathf.Max(_rest, 1f);
        }

        // ================================================================== the two become one

        private void BeginMerge()
        {
            if (_phase >= Phase.Merge || _man == null) return;
            EndMove();
            Next(Phase.Merge);
            _merged = false;
            _thrownT = 0f;
            if (_thread != null) _thread.End();
            _thread = null;
            _man.Health.Invulnerable = true;
            _man.RivalTalks = true;
            if (_beast != null)
            {
                _beast.Health.Invulnerable = true;
                _beastDo = BeastDo.Join;
            }
            RivalFx.Merge(_man.transform.position, WardenRules.MergeSeconds);
            BattleSounds.Play(BattleSounds.Clip.WardUp, _f, _man.ChestPosition, 1f, 0.5f);
            PetTitle.Show(WardenRules.Title(_i, true), WardenRules.Rank(_i), Ink(), WardenRules.TalkSeconds, false);
            Say(2, 3.2f);
        }

        private void TickMerge(float dt)
        {
            Stand(AimPoint(_man.transform.position));
            _man.RivalRaise(1f);
            if (!_merged && _phaseT >= 0.8f * WardenRules.MergeSeconds)
            {
                _merged = true;
                if (_beast != null)
                {
                    if (_beast.Health != null) _beast.Health.Damaged -= BeastHurt;
                    _beast.LedLeave();
                    _beast.Despawn(false);
                    _beast = null;
                }
                _one = true;
                _manDown = _beastDown = false;
                _pipsOne = Mathf.Min(WardenRules.OnePlates, _pipsMan + _pipsBeast);
                Wear(true);
                _man.DisplayName = WardenRules.Title(_i, true);
                _man.Health.MaxHealth = _man.Health.Health = HeartfallRules.OneBody(_run.Tier, _run.Book.Fighters, _run.Might);
                BattleSounds.Play(BattleSounds.Clip.ClashWin, _f, _man.ChestPosition, 1f, 0.6f);
                if (_beastKind != null) CreatureAudio.Play(_beastKind, CreatureCry.Roar, _man.ChestPosition, 3.4f);
                if (_suit != null)
                {
                    _suit.Burn(1f);
                    _suit.Roar(1.2f);
                }
                PetUnleashFx.Wave(_f, _man.transform.position, 0.6f, 8f, 0f, 0.5f, true);
                if (Game.Cam != null) Game.Cam.Shake(0.5f);
            }
            if (_phaseT < WardenRules.MergeSeconds) return;
            Next(Phase.One);
            _man.Health.Invulnerable = false;
            _man.RivalTalks = false;
            Rehold();
            _rest = 1.2f;
            _last = WardenMove.None;
            if (_i == 1) ThreadBegins();
            if (_i == 0 && Pips <= 0 && Booked) _run.Book.AnswerPair(0, WardenAnswer.PerfectGuard, Mathf.Max(0, _lastAnswer));
        }

        // ================================================================== the fall

        private void BeginFall(bool tell)
        {
            if (_phase >= Phase.Fall || _man == null) return;
            EndMove();
            if (_thread != null) _thread.End();
            _thread = null;
            Next(Phase.Fall);
            _fallStep = 0;
            _man.RivalRest();
            _man.RingSway(WardenRules.FallSeconds);
            if (_beast != null)
            {
                // Felled by the word of the book while still two: the beast goes with him.
                BattleFx.Glint(_beast.ChestPosition, _f, 4f, 12f, 0.7f);
                if (_beast.Health != null) _beast.Health.Damaged -= BeastHurt;
                _beast.LedLeave();
                _beast.Despawn(false);
                _beast = null;
            }
            if (tell && Booked) _run.Book.OneFell(_i);
            BattleSounds.Play(BattleSounds.Clip.WardBreak, _f, _man.ChestPosition, 1f, 0.6f);
            Say(3, 3f);
            if (_suit != null) _suit.Tint(2.6f, 0.1f, 2f);
        }

        /// <summary>It kneels, cracks run over it, plates burst off, one last burst, then it is light and gone.</summary>
        private void TickFall(float dt)
        {
            Vector3 chest = _man.ChestPosition;
            if (_fallStep < 3 && _phaseT >= 0.3f + 0.55f * _fallStep)
            {
                float turn = 120f * _fallStep + 40f;
                Vector3 away = WardenRules.Round(Vector3.zero, turn, 1f) + Vector3.up * 0.5f;
                HeartFx.PlateBursts(chest + away * 0.4f, away);
                BattleSounds.Play(BattleSounds.Clip.Break, _f, chest, 0.9f, 0.8f + 0.1f * _fallStep);
                if (_suit != null) _suit.Burn(0.7f);
                _fallStep++;
            }
            if (_fallStep == 3 && _phaseT >= 1.75f)
            {
                _fallStep = 4;
                BattleFx.Shards(_f, chest, Vector3.up, 11f, 1f, 0.3f, 0.9f, 24);
                BattleFx.Glint(chest, _f, 6f, 18f, 0.8f);
                PetUnleashFx.Wave(_f, _man.transform.position, 0.5f, 9f, 0f, 0.5f, true);
                BattleSounds.Play(BattleSounds.Clip.Shatter, _f, chest, 1f, 0.7f);
                if (Game.Cam != null) Game.Cam.Shake(0.45f);
                if (_suit != null)
                {
                    _suit.Tint(5f, 0f, 6f);
                    _suit.Burn(1f);
                }
            }
            if (_phaseT < WardenRules.FallSeconds) return;
            BattleFx.Glint(chest, _f, 3f, 10f, 0.5f);
            Cleanup();
            Next(Phase.Gone);
        }
    }
}
