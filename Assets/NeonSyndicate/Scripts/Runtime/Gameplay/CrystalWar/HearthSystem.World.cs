using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The war beyond the yard, kept small: the dawn report card (what was earned, who threatens whom, when the next night
    /// comes), tribute that flies home, and the waygates that stand at claimed keeps once the Flight Dais is built. The
    /// street fight and the Veil surge of the day live in their own files (RivalSkirmish, VeilSurge) and are asked here.
    /// </summary>
    public sealed partial class HearthSystem
    {
        private const float ReportSeconds = 15f, ReportFrom = 6f, ReportUntil = 10f;

        private readonly List<string> _records = new List<string>();
        private readonly List<string> _report = new List<string>();
        private readonly Dictionary<string, GameObject> _gates = new Dictionary<string, GameObject>();
        private float _reportAt = -999f, _waygateReadyAt, _streetAgain;
        private int _reportDay;
        private bool _flying;
        private RivalSkirmish _fightInTown;
        private VeilSurge _surge;

        /// <summary>Something worth a line in tomorrow's report.</summary>
        private void Record(string line)
        {
            if (_records.Count < 4) _records.Add(line);
        }

        private void ClearWorld()
        {
            StopAllCoroutines();
            if (_flying && Game.Hud != null) Game.Hud.FadeTo(0f, 0.2f);
            _flying = false;
            _records.Clear();
            _report.Clear();
            _reportAt = -999f;
            _streetAgain = _waygateReadyAt = 0f;
            foreach (GameObject g in _gates.Values) if (g != null) Destroy(g);
            _gates.Clear();
            if (_fightInTown != null) _fightInTown.End(false);
            if (_surge != null) _surge.End(false);
            _fightInTown = null;
            _surge = null;
        }

        private void PollWorld()
        {
            if (War == null) return;
            FitKeepGates();
            bool calm = !Busy() && _book.Stage != NightStage.Running;
            if (_book.LastReportDay != Day && Hour >= ReportFrom)
            {
                // A busy morning, or a game that starts later in the day: the lines wait for tomorrow.
                if (Hour >= ReportUntil) _book.LastReportDay = Day;
                else if (calm) Dawn();
            }
            if (_fightInTown != null && _fightInTown.Over) _fightInTown = null;
            if (_surge != null && _surge.Over) _surge = null;
            if (!calm || !CrystalWarSystem.WarOpen || !NewPlayerGate.Allows("streets")) return;
            // One thing at a time: a street fight and a surge never run together, nor beside a call home.
            if (TurfSystem.FightOn || _fightInTown != null || _surge != null || _book.Stage == NightStage.Calling || Time.time < _streetAgain) return;
            if (WarRepeatRules.SkirmishDue(Day, Hour, _book.LastSkirmishDay)) StartSkirmish(false);
            else if (WarRepeatRules.SurgeDue(Day, Hour, _book.LastSurgeDay)) StartSurge(false);
        }

        private void TickWorld(float dt)
        {
            if (_mine) TickRest(dt);
            if (_fightInTown != null) _fightInTown.Tick(dt, CrystalWarSystem.StoryMission || HoldsWarClock);
            if (_surge != null) _surge.Tick(dt, CrystalWarSystem.StoryMission || HoldsWarClock);
        }

        /// <summary>Two syndicates meet at a street place far from everything else. The player may watch, join or ignore it.</summary>
        /// <summary>Nothing begins in the streets while he stands in a breach or in the ring: its banner would lie over that fight.</summary>
        private static bool Fighting { get { return HordeSystem.InBreach || RingSystem.BoutRunning; } }

        private string StartSkirmish(bool forced)
        {
            string why = "he fights in a breach or in the ring.";
            if (!forced && Fighting) { NoPlace("street fight", why); return why; }
            RivalSkirmish s = RivalSkirmish.Begin(Day, forced, Record, out why);
            // No free place here (out in the wilds, for example): it is tried again in a while.
            if (s != null) _book.LastSkirmishDay = Day;
            else NoPlace("street fight", why);
            _fightInTown = s;
            return s == null ? why : null;
        }

        private string StartSurge(bool forced)
        {
            string why = "he fights in a breach or in the ring.";
            if (!forced && Fighting) { NoPlace("Veil surge", why); return why; }
            VeilSurge s = VeilSurge.Begin(Day, forced, transform, Record, out why);
            if (s != null) _book.LastSurgeDay = Day;
            else NoPlace("Veil surge", why);
            _surge = s;
            return s == null ? why : null;
        }

        private void NoPlace(string what, string why)
        {
            _streetAgain = Time.time + 75f;
            Log.Info(LogPrefix + "No " + what + " yet: " + why);
        }

        private void DrawWorldLines(float W, float H)
        {
            // One line at a time: the call home wins over a street fight, a street fight over a surge.
            if (_book.Stage == NightStage.Running || _book.Stage == NightStage.Calling) return;
            if (_fightInTown != null) _fightInTown.Draw(W, H);
            else if (_surge != null) _surge.Draw(W, H);
        }

        // ================================================================== the dawn report

        /// <summary>Six in the morning: the tribute that flies home arrives and the short report card is shown.</summary>
        private void Dawn()
        {
            bool first = _book.LastReportDay < 0;
            _book.LastReportDay = Day;
            SiegeBook war = War;
            _report.Clear();
            int keeps = 0, stored = 0, flown = 0;
            string threat = null;
            float soonest = float.MaxValue;
            float share = HearthRules.TributeHome(_book.Level(HearthModule.FlightDais));
            for (int i = 0; i < war.Count; i++)
            {
                string id = war.IdAt(i);
                KeepStatus s = war.Status(id);
                KeepDefinition d = war.Definition(id);
                if (s == null || d == null || s.State != SiegeState.Claimed) continue;
                keeps++;
                if (share > 0f && !s.AttackRunning)
                {
                    float days = war.TakeTribute(id, share);
                    int money = WarClockRules.Money(days, d.tributeMoney), material = WarClockRules.Material(days, d.tributeMaterialCount);
                    if (money > 0 && Game.Economy != null) Game.Economy.Earn(money, d.title + " tribute");
                    if (material > 0 && Game.Materials != null) Game.Materials.Add(d.tributeMaterial, material, false);
                    flown += money;
                    s = war.Status(id);
                }
                stored += WarClockRules.Money(s.TributeDays, d.tributeMoney);
                if (s.AttackAt >= 0f && s.AttackAt < soonest)
                {
                    soonest = s.AttackAt;
                    FactionDef f = FactionDb.Get(d.faction);
                    threat = (f != null ? f.Name : "The syndicate") + " will come for " + d.title + " " + When(s.AttackAt - CrystalWarSystem.NowHours) + ".";
                }
            }
            for (int i = 0; i < _records.Count; i++) _report.Add(_records[i] + ".");
            _records.Clear();
            if (flown > 0) _report.Add("Tribute flown home: " + MathUtil.Money(flown) + ".");
            if (keeps > 0) _report.Add(keeps + (keeps == 1 ? " keep" : " keeps") + " yours, " + MathUtil.Money(stored) + " of tribute waiting there.");
            if (threat != null) _report.Add(threat);
            if (_mine && FirstEcho)
            {
                int next = ShatterNightRules.NextDay(Day, _book.LastNightDay) - Day;
                _report.Add(next <= 0 ? "Shatter Night: tonight." : next == 1 ? "Shatter Night: tomorrow." : "Shatter Night: in " + next + " days.");
            }
            // The very first morning has nothing to tell, and a war that has not begun stays silent.
            if (_report.Count == 0 || (first && keeps == 0 && !FirstEcho)) return;
            _reportDay = Day;
            _reportAt = Time.time;
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.35f);
        }

        private static string When(float hours)
        {
            if (hours < 3f) return "very soon";
            if (hours < 16f) return "today";
            return hours < 40f ? "by tomorrow" : "in about two days";
        }

        private void DrawReport(float W, float H)
        {
            float t = Time.time - _reportAt;
            if (t < 0f || t > ReportSeconds || _report.Count == 0 || CombatDirector.InCombat) return;
            float a = Mathf.Clamp01(Mathf.Min(t / 0.4f, (ReportSeconds - t) / 0.6f));
            Rect slot = HudLayout04E.EncounterSlot(W, H);
            float w = Mathf.Min(620f, W - 80f), h = 46f + 26f * _report.Count;
            Rect r = new Rect(slot.x + (slot.width - w) * 0.5f, slot.y, w, h);
            CrystalUi.Plate(r, new Color(UIKit.Panel.r, UIKit.Panel.g, UIKit.Panel.b, UIKit.Panel.a * a), new Color(UIKit.Cyan.r, UIKit.Cyan.g, UIKit.Cyan.b, 0.55f * a));
            UIKit.Text(new Rect(r.x + 16f, r.y + 7f, w - 32f, 26f), "WAR REPORT, DAY " + _reportDay, 19, new Color(UIKit.Cyan.r, UIKit.Cyan.g, UIKit.Cyan.b, a), TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 0; i < _report.Count; i++)
                UIKit.Text(new Rect(r.x + 16f, r.y + 36f + 26f * i, w - 32f, 24f), _report[i], 17, new Color(1f, 1f, 1f, a), TextAnchor.MiddleLeft);
        }

        // ================================================================== the waygate

        /// <summary>Seconds until the waygate can be used again (0: ready).</summary>
        public float WaygateWait { get { return Mathf.Max(0f, _waygateReadyAt - Time.time); } }

        private string WaygateLine()
        {
            return WaygateWait > 0.5f ? "Waygate: ready in " + Mathf.CeilToInt(WaygateWait) + " s" : "Waygate: travel to a keep";
        }

        private void OpenWaygate()
        {
            string why = TravelProblem();
            if (why != null) Note(why, 4f);
            else if (_panel != null && !_panel.OpenTravel()) Note("Not now.", 2f);
        }

        /// <summary>Why the waygate will not carry him now, or null.</summary>
        public string TravelProblem()
        {
            if (_book.Level(HearthModule.FlightDais) <= 0) return _book.Offline ? "The waygate is dark. Repair the modules first." : "Build the Flight Dais first.";
            if (_flying) return "One moment.";
            if (WaygateWait > 0.5f) return "The waygate gathers light: " + Mathf.CeilToInt(WaygateWait) + " seconds.";
            SiegeBook war = War;
            if (HoldsWarClock || (war != null && (war.ActiveSiege != null || war.ActiveAttack != null))) return "Not while a siege or an attack runs.";
            if (CombatDirector.InCombat) return "Not in a fight.";
            return Game.Strongholds != null ? Game.Strongholds.CrystalWarHomeBlocked() : "Hearthspire is not ready.";
        }

        /// <summary>Travels to a claimed keep, or home when keep is null.</summary>
        public bool Travel(string keep)
        {
            string why = TravelProblem();
            Vector3 to = Ground(GateSpot.x, GateSpot.z - 1.6f);
            if (why == null && keep != null)
            {
                KeepView v = CrystalWarSystem.Instance != null ? CrystalWarSystem.Instance.View(keep) : null;
                KeepStatus s = War != null ? War.Status(keep) : null;
                if (v == null || s == null || s.State != SiegeState.Claimed) why = "That keep is not yours.";
                else to = KeepGateSpot(v) + Inward(v) * 1.7f;
            }
            if (why != null)
            {
                Note(why, 4f);
                return false;
            }
            StartCoroutine(Fly(to, keep));
            return true;
        }

        private IEnumerator Fly(Vector3 to, string keep)
        {
            _flying = true;
            _waygateReadyAt = Time.time + HearthRules.WaygateWait(_book.Level(HearthModule.FlightDais));
            MoveBook.Used("home.waygate");
            HearthSounds.Play(HearthSounds.Clip.Waygate, Game.PlayerPosition + Vector3.up, 1f, 1f, 60f);
            if (Game.Fx != null) Game.Fx.Flash(Game.PlayerPosition + Vector3.up * 1.4f, LookPower.Light("void"), Calm ? 2f : 6f, 18f, 0.7f);
            if (Game.Hud != null) Game.Hud.FadeTo(1f, 0.45f);
            yield return new WaitForSecondsRealtime(0.55f);
            if (Game.Root != null && Game.Player != null && !Game.Player.IsDead) Game.Root.TeleportPlayer(to);
            yield return new WaitForSecondsRealtime(0.45f);
            if (Game.Hud != null) Game.Hud.FadeTo(0f, 0.6f);
            if (Game.Fx != null) Game.Fx.CrystalBurst(to + Vector3.up, LookPower.Light("void"), 22, 1.8f);
            _flying = false;
            Log.Info(LogPrefix + "Waygate: " + (keep ?? "home") + ".");
        }

        private static Vector3 Inward(KeepView v)
        {
            Vector3 d = MathUtil.Flat(v.Origin - v.GateWorld);
            return d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
        }

        /// <summary>Just inside a keep's gate, off to one side, so it never stands in the way of a siege.</summary>
        private static Vector3 KeepGateSpot(KeepView v)
        {
            Vector3 inward = Inward(v), side = Vector3.Cross(Vector3.up, inward);
            Vector3 p = v.GateWorld + inward * 3.4f + side * 7.4f;
            float y;
            if (CreatureDirector.GroundAt(p + Vector3.up, 4f, out y)) p.y = y;
            return p;
        }

        /// <summary>A waygate stands at every claimed keep near the player while the Flight Dais works.</summary>
        private void FitKeepGates()
        {
            SiegeBook war = War;
            CrystalWarSystem sys = CrystalWarSystem.Instance;
            int level = _mine ? _book.Level(HearthModule.FlightDais) : 0;
            for (int i = 0; war != null && sys != null && i < war.Count; i++)
            {
                string id = war.IdAt(i);
                KeepStatus s = war.Status(id);
                KeepView v = sys.View(id);
                GameObject g;
                _gates.TryGetValue(id, out g);
                bool want = level > 0 && s != null && v != null && s.State == SiegeState.Claimed && MathUtil.FlatDistance(Game.PlayerPosition, v.Origin) < 160f;
                if (want == (g != null)) continue;
                if (!want)
                {
                    Destroy(g);
                    _gates.Remove(id);
                    continue;
                }
                g = new GameObject("Waygate at " + id);
                g.transform.SetParent(transform, false);
                Vector3 inward = Inward(v);
                g.transform.SetPositionAndRotation(KeepGateSpot(v), Quaternion.LookRotation(inward));
                WaygateStones(g.transform, Vector3.zero, 0f, level, false);
                Interactable use = Interactable.Create("Waygate home / " + id, g.transform.position, 1.9f, "Waygate: travel home", delegate { Travel(null); }, g.transform);
                use.HeightTolerance = 2f;
                use.Condition = delegate { return !_flying && _book.Level(HearthModule.FlightDais) > 0; };
                use.DynamicPrompt = delegate { return WaygateWait > 0.5f ? "Waygate: ready in " + Mathf.CeilToInt(WaygateWait) + " s" : "Waygate: travel home"; };
                _gates[id] = g;
            }
        }
    }
}
