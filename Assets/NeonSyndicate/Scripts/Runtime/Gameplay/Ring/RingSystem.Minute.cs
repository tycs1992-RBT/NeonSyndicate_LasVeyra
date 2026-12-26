using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    // The first minute in the Proving Ring, second by second: the arrival (the camera goes once around him, the floor lights
    // from the keeper's side, one deep bell), Ser Brannoch's lines, then the five lessons with one big prompt in the lower
    // middle, a moment of praise for each lesson done, a kind word for each one passed over, and the end card. The rules and
    // every number are in RingRules; the bout itself (echoes, leaving, lending, cleaning up) is the ordinary bout code.
    public sealed partial class RingSystem
    {
        internal const string MinuteKey = "ring minute";

        private readonly int[] _marks = new int[RingRules.FirstBout.Length];
        private readonly List<Slot> _prepared = new List<Slot>(4);
        private RingRules.Lesson _step;
        private RingCard _card;
        private string _sayLine, _praiseTitle = "", _praiseLine = "";
        private bool _stepFresh, _stepPassed, _stepHalf, _bondSeen, _camOn, _jump, _arriving, _petPlace, _overlayOn, _minuteCalm;
        private float _minuteT, _stepWait, _breakAt = -1f, _praiseUntil, _sayAt = -1f, _heldAt = -99f, _camYaw, _minuteCardAt = -1f, _petUntil, _praiseAt = -99f;
        private int _arriveLine = 2;

        /// <summary>The marks of the five lessons of the running or last first bout: 0 not reached, 1 done, 2 passed over.</summary>
        public int[] LessonMarks { get { return (int[])_marks.Clone(); } }

        /// <summary>The end card of the first bout, or null before the first lesson began.</summary>
        public RingCard Card { get { return _card; } }

        // ================================================================== a step begins

        /// <summary>The card and the prompt are made the first time they are needed; they go with the ring system.</summary>
        private void EnsureMinute()
        {
            if (_card == null)
            {
                _card = gameObject.AddComponent<RingCard>();
                _card.Ring = this;
            }
            if (_overlayOn) return;
            _overlayOn = true;
            HudOverlays.Register(MinuteKey, DrawMinute);
        }

        /// <summary>Called by BeginLesson as a step is loaded (for the first step in the middle of Begin, before the floor is lit).</summary>
        private void BeginStep(RingRules.Lesson l)
        {
            _step = l;
            _stepFresh = true;
            _stepPassed = _stepHalf = _bondSeen = false;
            _stepWait = 0f;
            _breakAt = -1f;
            _prepared.Clear();
            EnsureMinute();
            if (_wave == 0 && !_jump)
            {
                // A new first bout: the table starts at second 0.
                for (int i = 0; i < _marks.Length; i++) _marks[i] = 0;
                _minuteT = _praiseUntil = 0f;
                _sayAt = _minuteCardAt = -1f;
                _arriveLine = 0;
                _arriving = true;
                _minuteCalm = BattleFx.Calm;
                _gap = RingRules.GateSecond(_minuteCalm);
                if (_card != null) _card.CloseSilently();
            }
            _jump = false;
            if (l.WantsPartner || l.FillBond) LendPartner();
            if (l.FillBond && Game.Bonds != null) Game.Bonds.FillBond(1f);
        }

        /// <summary>The first frame of a step: the light of its family, the keeper's line, a breath before the echo steps out.</summary>
        private void FreshStep(PlayerController p)
        {
            _stepFresh = false;
            if (_arriving)
            {
                _arriving = false;
                StartArrival(p);
                return;
            }
            _family = _step.Foes.Length > 0 ? _step.Foes[0].Family : WarFamily.Glass;
            if (_place != null)
            {
                _place.Curtain(true, _family);
                // While the gold of a praise still runs the bout code sets the new colour when it ends.
                if (_moodUntil <= 0f) _place.SetMood(RingMood.Bout, _family);
            }
            float wait = Mathf.Max(0f, _praiseUntil - Time.time);
            Say(_step.Says, wait);
            _gap = Mathf.Max(_gap, wait + RingRules.LessonGap);
            if (_step.WantsPartner)
            {
                _petPlace = true;
                _petUntil = Time.time + 4f;
            }
        }

        // ================================================================== seconds 0 to 10: arrival and keeper

        private void StartArrival(PlayerController p)
        {
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.9f, 0.42f);
            if (_place != null)
            {
                BattleSounds.Play(BattleSounds.Clip.WardUp, WarFamily.Void, _place.Centre, 0.8f, 0.5f);
                _place.LightFromKeeper();
            }
            // With calmer effects there is no camera circle: he keeps his own view and the keeper speaks sooner.
            if (_minuteCalm || Game.Cam == null || p == null) return;
            _camOn = true;
            _camYaw = p.Yaw + 180f;
        }

        private void TickArrival(PlayerController p)
        {
            if (_camOn)
            {
                float len = RingRules.ArriveSeconds(false);
                // Any wish to move or fight ends the circle at once: it is a greeting, never a cage.
                bool wants = _minuteT > 0.5f && (GInput.Move.sqrMagnitude > 0.16f || GInput.GameMouseDown(0) || GInput.GameMouseDown(1) || Pad.AnyDown());
                if (_minuteT >= len || wants || Game.Cam == null) StopCircle();
                else
                {
                    float turn = _camYaw + RingRules.ArriveAngle(_minuteT, len);
                    Vector3 chest = p.transform.position + Vector3.up * 1.25f;
                    Vector3 at = chest + RingLayout.Polar(4.8f, turn) + Vector3.up * (0.25f + 0.5f * Mathf.Sin(_minuteT / len * Mathf.PI));
                    Game.Cam.SetCinematic(at, chest, 50f);
                }
            }
            if (_arriveLine >= 2) return;
            if (_minuteT < RingRules.ArriveLineAt(_arriveLine, _minuteCalm)) return;
            if (VoicePlayer.Speaking && _minuteT < RingRules.ArriveLineAt(_arriveLine, _minuteCalm) + 3f) return;
            Speak(_arriveLine == 0 ? RingRules.KeeperHands : RingRules.KeeperWatch);
            _arriveLine++;
        }

        /// <summary>Gives the camera back. Safe to call at any time.</summary>
        private void StopCircle()
        {
            if (!_camOn) return;
            _camOn = false;
            if (Game.Cam != null) Game.Cam.ClearCinematic();
        }

        // ================================================================== the keeper's voice

        /// <summary>One line of the keeper, now or after a wait (so it never cuts the praise before it).</summary>
        private void Say(string line, float wait)
        {
            if (string.IsNullOrEmpty(line)) return;
            if (wait <= 0.01f)
            {
                _sayAt = -1f;
                Speak(line);
                return;
            }
            _sayLine = line;
            _sayAt = Time.time + wait;
        }

        private void TickSay()
        {
            // The keeper never cuts himself short: the next line waits until the last word is out (at most three seconds more).
            if (_sayAt < 0f || Time.time < _sayAt || (VoicePlayer.Speaking && Time.time < _sayAt + 3f)) return;
            _sayAt = -1f;
            Speak(_sayLine);
        }

        private static void Speak(string line)
        {
            if (Game.Hud == null || string.IsNullOrEmpty(line)) return;
            Game.Hud.Subtitle(RingRules.KeeperName, line, Mathf.Clamp(1.3f + line.Length * 0.05f, 2.4f, 4.5f));
        }

        // ================================================================== the lessons

        /// <summary>Every frame of a first bout, after the echoes were moved.</summary>
        private void TickMinute(float dt)
        {
            PlayerController p = Game.Player;
            if (_step == null || p == null) return;
            _minuteT += dt;
            if (_stepFresh) FreshStep(p);
            TickArrival(p);
            TickSay();

            bool fights = false;
            for (int i = 0; i < _slots.Count; i++)
            {
                Slot s = _slots[i];
                if (s.Npc == null || s.Fell) continue;
                if (!_prepared.Contains(s)) Prepare(s);
                fights |= s.Fighting;
            }
            if (!_lessonMet && !_stepPassed)
            {
                if (_step.WantsPartner && (Game.Bonds == null || Game.Bonds.Active == null))
                {
                    // No partner can come at all: the step is not his to fail.
                    _stepPassed = true;
                    _marks[StepIndex] = 2;
                }
                else
                {
                    if (fights && !PartnerRests()) _stepWait += dt;
                    if (RingRules.LessonMet(_step, _lessonBase, _tally)) Met();
                    else if (RingRules.PassedOver(_step, false, _stepWait)) PassOver();
                    else _stepHalf = RingRules.LessonHalf(_step, _lessonBase, _tally);
                }
            }
            Hold();
            if (_breakAt >= 0f && Time.time >= _breakAt)
            {
                // The partner's leap has landed: its move breaks the echo.
                _breakAt = -1f;
                for (int i = 0; i < _slots.Count; i++) if (_slots[i].Npc != null) _slots[i].Fell = true;
            }
            if (_step.FillBond && !_bondSeen && _tally.BondForms > _lessonBase.BondForms)
            {
                _bondSeen = true;
                Say(RingRules.KeeperBond, 0f);
                if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.6f, 1.5f);
            }
            PlacePartner(p);
        }

        private int StepIndex { get { return Mathf.Clamp(_wave, 0, _marks.Length - 1); } }

        /// <summary>True while an echo of the running lesson may not fall yet.</summary>
        private bool Holds { get { return RingRules.HealthFloor(_step, _lessonMet || _stepPassed, _stepWait) > 0f; } }

        /// <summary>
        /// An echo of the first bout as it steps out: the captain gets the health of a real fight, and a blow that would
        /// break the echo is held back while its lesson waits.
        /// </summary>
        private void Prepare(Slot s)
        {
            _prepared.Add(s);
            NpcController n = s.Npc;
            if (n == null || n.Health == null) return;
            if (s.Foe.Rank >= 2)
            {
                n.Health.MaxHealth *= RingRules.CaptainShare / RingRules.CaptainShareWas;
                n.Health.Health = n.Health.MaxHealth;
            }
            n.Health.OnLethal = delegate(DamageInfo info)
            {
                if (!(_fighting && _mode == RingMode.First && _slots.Contains(s) && Holds)) s.Fell = true;
                return true;
            };
        }

        /// <summary>The floor under the echoes of a waiting lesson: no lesson is skipped by a fast hand.</summary>
        private void Hold()
        {
            bool open = _lessonMet || _stepPassed;
            if (RingRules.HealthFloor(_step, open, _stepWait) <= 0f) return;
            for (int i = 0; i < _slots.Count; i++)
            {
                NpcController n = _slots[i].Npc;
                if (n == null || _slots[i].Fell || n.Health == null) continue;
                float held = RingRules.HeldHealth(n.Health.Health, n.Health.MaxHealth, _step, open, _stepWait);
                if (held <= n.Health.Health) continue;
                n.Health.Health = held;
                if (Time.time - _heldAt < 0.8f) continue;
                // A soft ring of crystal tells him that hitting harder is not the way: the prompt is.
                _heldAt = Time.time;
                BattleSounds.Play(BattleSounds.Clip.WardHit, _slots[i].Foe.Family, n.ChestPosition, 0.4f, 1.3f);
            }
        }

        private void Met()
        {
            _lessonMet = true;
            _lessonMetAt = Time.time;
            _stepHalf = false;
            _marks[StepIndex] = 1;
            _praiseAt = Time.time;
            _praiseUntil = Time.time + RingRules.PraiseSeconds;
            _praiseTitle = _step.Title;
            _praiseLine = _step.Praise;
            Say(_step.Praise, 0f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.7f, 1.15f + 0.07f * StepIndex);
            Pad.Rumble(0.15f, 0.35f, 0.14f);
            if (_place != null && !BattleFx.Calm)
            {
                // The light of the praise: gold runs through the floor for a breath, then the family's colour returns.
                _place.SetMood(RingMood.Won, _family);
                _moodUntil = Time.time + 1.2f;
            }
            if (_step.WantsPartner) _breakAt = Time.time + RingRules.PartnerBreak;
            if (_step.FillBond && Game.Bonds != null) Game.Bonds.FillBond(1f);
            Log.Info(LogPrefix + "Lesson done: " + _step.Title + " at " + _minuteT.ToString("0.0") + " s.");
        }

        private void PassOver()
        {
            _stepPassed = true;
            _stepHalf = false;
            _marks[StepIndex] = 2;
            Say(RingRules.KeeperPass, 0f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.Notify, 0.4f, 0.9f);
            for (int i = 0; i < _slots.Count; i++) if (_slots[i].Npc != null && !_slots[i].Fell) _slots[i].Npc.RingFree();
            Log.Info(LogPrefix + "Lesson passed over: " + _step.Title + " at " + _minuteT.ToString("0.0") + " s.");
        }

        // ================================================================== the partner

        /// <summary>The PARTNER and CLASH steps need a pet that can fight: his own, or Glint on loan (the bout's end gives it back).</summary>
        private static void LendPartner()
        {
            BondSystem b = Game.Bonds;
            if (b == null || b.OnLoan >= 0) return;
            CompanionRecord r = b.Active;
            if (r != null && BondRules.CanCombatAssist(r.Rank) && r.State == (int)CompanionState.Following) return;
            b.Loan(0, GauntletRules.Family(Gauntlets.Off));
        }

        /// <summary>True while the pet cannot answer the button yet (its last move was a moment ago): that time is not his fault.</summary>
        private bool PartnerRests()
        {
            if (!_step.WantsPartner || Game.Bonds == null) return false;
            CompanionRecord r = Game.Bonds.Active;
            return r != null && Game.Bonds.CombatCooldownLeft(r.Uid) > 0.05f;
        }

        /// <summary>The pet comes in from the keeper's side as the PARTNER step begins.</summary>
        private void PlacePartner(PlayerController p)
        {
            if (!_petPlace) return;
            if (Time.time > _petUntil || _place == null || Game.Bonds == null)
            {
                _petPlace = false;
                return;
            }
            if (Game.Bonds.ActiveBody == null) return;
            _petPlace = false;
            Vector3 from = p.transform.position;
            Vector3 at = _place.Centre + MathUtil.Flat(_place.KeeperSpot - _place.Centre).normalized * (RingPlace.Radius - 2f);
            // Never further away than it can still answer the button from.
            float most = Mathf.Min(9f, PetHeartRules.LinkRange * 0.6f);
            if (MathUtil.FlatDistance(at, from) > most) at = from + MathUtil.Flat(at - from).normalized * most;
            at.y = _place.Centre.y;
            Game.Bonds.PlaceReturned(at, MathUtil.YawOf(MathUtil.Flat(from - at)));
            BattleSounds.Play(BattleSounds.Clip.WardUp, GauntletRules.Family(Gauntlets.Off), at, 0.6f, 1.4f);
        }

        // ================================================================== after the bout: the card

        /// <summary>
        /// Called every frame by the card (also when no bout runs): gives the camera back when a bout ended in the middle
        /// of the arrival, and shows the end card where the panel used to open after a won first bout.
        /// </summary>
        internal void MinuteWatch()
        {
            if (_camOn && (!_fighting || _mode != RingMode.First)) StopCircle();
            if (Game.State == GameState.Title || Game.State == GameState.Loading || _fighting)
            {
                _minuteCardAt = -1f;
                return;
            }
            if (_cardAt >= 0f && _result != null && _result.Mode == RingMode.First && _result.End == RingEnd.Won)
            {
                _minuteCardAt = _cardAt;
                _cardAt = -1f;
            }
            if (_minuteCardAt < 0f || Time.time < _minuteCardAt) return;
            _minuteCardAt = -1f;
            if (_place == null || _card == null || _result == null) return;
            if (MathUtil.FlatDistance(Game.PlayerPosition, _place.Centre) > RingRules.AwayMetres + 10f) return;
            if (_card.Open(_marks, _result.Seconds, _result.Gains.Count > 0 ? RingRules.FirstCrystals : 0)) return;
            // Something else owns the screen: the panel is tried as before, and the banner has said the rest.
            SeedSetup();
            if (_panel != null) _panel.Open(RingPanel.Page.Choose);
        }

        // ================================================================== the prompt under the clock

        private static readonly Color Good = new Color(0.45f, 0.95f, 0.55f), Ink = new Color(0.05f, 0.05f, 0.08f);

        /// <summary>The real name of each button in a line of buttons, for the keyboard or for the pad in his hands.</summary>
        internal static string Buttons(string keys, string pad, bool onPad)
        {
            string[] words = ((onPad ? pad : keys) ?? "").Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                if (onPad) words[i] = w == "LT" ? Pad.Glyph(PadButton.LT) : w == "RT" ? Pad.Glyph(PadButton.RT) : w == "X" ? Pad.Glyph(PadButton.West) : w == "Y" ? Pad.Glyph(PadButton.North) : w;
                else words[i] = w == "R" ? UIKit.KeyName(Keys.Reload) : w == "C" ? UIKit.KeyName(Keys.Shoulder) : w;
            }
            return string.Join(" ", words);
        }

        private void DrawMinute(float W, float H)
        {
            if (!_fighting || _mode != RingMode.First || _step == null || (_panel != null && _panel.IsOpen)) return;
            try { DrawPrompt(W, H); }
            catch (Exception e)
            {
                if (Time.unscaledTime - _logged < 10f) return;
                _logged = Time.unscaledTime;
                Log.Exception(LogPrefix + "Prompt", e);
            }
        }

        private void DrawPrompt(float W, float H)
        {
            Color tint = CrystalUi.Family(_family);
            // The praise of a lesson stays for its moment, also when its echo broke at once and the next step has begun.
            bool onPad = PadInUse, praise = Time.time < _praiseUntil && _praiseTitle.Length > 0;
            string title = _step.Title, hint = _step.Hint, buttons = Buttons(_step.Keys, _step.Pad, onPad);
            float alpha = 1f;
            if (praise)
            {
                title = _praiseTitle + ": GOOD";
                hint = _praiseLine;
                buttons = "";
            }
            else if (_lessonMet)
            {
                hint = _step.FillBond && _bondSeen ? "" : _step.Then;
                buttons = hint.Length > 0 ? Buttons(_step.ThenKeys, _step.ThenPad, onPad) : "";
                alpha = 0.85f;
            }
            else if (_stepPassed)
            {
                hint = "Beat him and we go on.";
                buttons = Buttons("Left mouse", "RT", onPad);
                alpha = 0.85f;
            }
            else if (_stepHalf)
            {
                hint = _step.Half;
                buttons = Buttons("Left mouse", "RT", onPad);
            }
            else if (PartnerRests()) hint = "Your partner gathers itself. One moment.";

            // The row of five small stones: done, passed over, this one, still to come.
            float pip = 26f, gapX = 12f, rowW = _marks.Length * pip + (_marks.Length - 1) * gapX;
            bool shown = praise || (_slots.Count > 0 && hint.Length > 0);
            float hintHigh = hint.Length > 0 ? UIKit.TextHeight(hint, 26, 780f) + 4f : 0f;
            float capHigh = buttons.Length > 0 ? 50f : 0f;
            float h = shown ? 62f + capHigh + hintHigh + 14f : 0f, w = 860f, x = (W - w) * 0.5f;
            // It stands high, under the clock of the bout: the middle and the lower part of the picture belong to the fighters.
            float px = (W - rowW) * 0.5f, py = 92f, y = py + pip + 10f;
            for (int i = 0; i < _marks.Length; i++)
            {
                Rect r = new Rect(px + i * (pip + gapX), py, pip, pip);
                if (_marks[i] == 1) CrystalUi.Gem(r, UIKit.Gold, 1f);
                else if (i == StepIndex && _marks[i] == 0)
                {
                    float beat = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
                    CrystalUi.Gem(r, new Color(tint.r, tint.g, tint.b, beat), 1f);
                }
                else CrystalUi.Gem(r, new Color(1f, 1f, 1f, _marks[i] == 2 ? 0.55f : 0.3f), 0f);
            }
            if (!shown) return;

            CrystalUi.Panel(new Rect(x, y, w, h), praise ? Good : tint, 0.9f * alpha, 0.72f);
            // The word of the lesson jumps a little when it is done.
            float pop = praise ? Mathf.Clamp01(1f - (Time.time - _praiseAt) / 0.25f) : 0f;
            // A blow the floor held back makes the word blink, so the eye goes to the prompt and not to the echo.
            bool blink = !praise && !_lessonMet && !_stepPassed && Time.time - _heldAt < 0.25f;
            Color word = praise ? Good : blink ? Color.white : tint;
            UIKit.Text(new Rect(x, y + 6f, w, 56f), title, 46 + Mathf.RoundToInt(8f * pop), new Color(word.r, word.g, word.b, alpha), TextAnchor.MiddleCenter, FontStyle.Bold);
            float ty = y + 62f;
            if (buttons.Length > 0)
            {
                // The button stands in a stone of its own, black on gold: the one thing to read.
                float cw = Mathf.Max(120f, UIKit.Measure(buttons, 30, FontStyle.Bold).x + 44f);
                Rect cap = new Rect((W - cw) * 0.5f, ty, cw, 44f);
                CrystalUi.Slab(cap, UIKit.Gold, alpha);
                UIKit.Text(cap, buttons, 30, new Color(Ink.r, Ink.g, Ink.b, alpha), TextAnchor.MiddleCenter, FontStyle.Bold, false);
                ty += capHigh;
            }
            if (hint.Length > 0) UIKit.Text(new Rect(x + 40f, ty, w - 80f, hintHigh), hint, 26, new Color(1f, 1f, 1f, alpha), TextAnchor.UpperCenter, FontStyle.Normal, true, true);
        }

        // ================================================================== for trying it out

        /// <summary>
        /// Jumps to a row of the first minute (RingRules.MinuteStep): 0 arrival, 1 the keeper speaks, 2 the gate opens,
        /// 3 PARRY, 4 CATCH, 5 SWAP HANDS, 6 PARTNER, 7 CLASH, 8 the end card. Begins the first bout when none runs.
        /// False when it cannot begin.
        /// </summary>
        public static bool DebugMinute(int step)
        {
            RingSystem r = Instance;
            if (r == null) return false;
            step = Mathf.Clamp(step, 0, (int)RingRules.MinuteStep.Card);
            if (step == (int)RingRules.MinuteStep.Card) return r.DebugCard();
            bool first = r._fighting && r._mode == RingMode.First;
            if ((!first || step <= (int)RingRules.MinuteStep.Gate) && !r.DebugBegin(RingMode.First, null)) return false;
            if (step == (int)RingRules.MinuteStep.Arrive) return true;
            r.StopCircle();
            r._arriving = false;
            if (step <= (int)RingRules.MinuteStep.Gate)
            {
                bool gate = step == (int)RingRules.MinuteStep.Gate;
                r._stepFresh = false;
                r._minuteT = gate ? RingRules.GateSecond(r._minuteCalm) : RingRules.ArriveSeconds(r._minuteCalm);
                r._arriveLine = gate ? 2 : 0;
                r._gap = gate ? 0f : RingRules.GateSecond(r._minuteCalm) - r._minuteT;
                return true;
            }
            int lesson = step - (int)RingRules.MinuteStep.Parry;
            r.SendEchoesAway(0f);
            r._arriveLine = 2;
            r._minuteT = RingRules.MinuteFrom[step];
            r._praiseUntil = 0f;
            r._jump = true;
            r.LoadWave(lesson);
            r._gap = 0.3f;
            Log.Info(LogPrefix + "Debug: the first minute jumps to " + RingRules.MinuteNames[step] + ".");
            return true;
        }

        /// <summary>Shows the end card now: after a running first bout as it stands, else with five ticks and the last time.</summary>
        private bool DebugCard()
        {
            if (_fighting && _mode == RingMode.First)
            {
                StopCircle();
                return DebugWin();
            }
            if (_fighting) return false;
            EnsureMinute();
            return _card.Open(new[] { 1, 1, 1, 1, 1 }, LastSeconds > 1f ? LastSeconds : 78.4f, RingRules.FirstCrystals);
        }
    }
}
