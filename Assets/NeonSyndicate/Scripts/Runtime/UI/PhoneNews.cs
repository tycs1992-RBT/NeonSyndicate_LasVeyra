using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Short messages on the phone when something is new for the player: a story job that waits, a keep the syndicate comes
    /// back to, a pet that needs care, a new number. At most one every three minutes, never in fights, scenes, missions or
    /// pursuits. All of them can be read later on the phone (Messages); they are kept in the save.
    /// </summary>
    public sealed class PhoneNews : MonoBehaviour
    {
        private static PhoneNews _it;
        private float _look, _last, _hello;
        private int _step = -1;
        private float _stepAt;

        /// <summary>Forgets the live object (a new Play session).</summary>
        public static void ResetStatics() { _it = null; }

        private void Awake()
        {
            _it = this;
            _last = Time.time - PhoneRules.NewsGap + 60f;
        }

        private void Update()
        {
            if (Time.unscaledTime < _look) return;
            _look = Time.unscaledTime + 2f;
            if (Game.Garage == null || Game.Player == null || Game.Atmo == null) return;
            int step = Phone.StoryStep();
            if (step != _step)
            {
                _step = step;
                _stepAt = Time.time;
            }
            bool mission = Game.Missions != null && Game.Missions.Active != null;
            bool scene = (Game.Cam != null && Game.Cam.InCinematic) || (Game.Hud != null && Game.Hud.FadeAlpha > 0.05f) || Game.Player.IsDead;
            bool menu = (Game.Menus != null && Game.Menus.IsOpen) || (Game.Phone != null && Game.Phone.IsOpen);
            if (!PhoneRules.MayBuzz(Time.time, _last, Game.IsPlaying, mission, CombatDirector.InCombat, Game.Wanted != null ? Game.Wanted.Stars : 0, scene, menu)) return;
            PhoneNote n = Next(Game.Garage.Data.Notes);
            if (n != null) Buzz(n);
        }

        private void Buzz(PhoneNote n)
        {
            _last = Time.time;
            PhoneRules.Add(Game.Garage.Data.Notes, n);
            if (Game.Hud != null) Game.Hud.Notify("Message from " + n.Who + ": " + n.Text, 7f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.PhoneRing, 0.28f, 1.6f);
            Pad.Rumble(0.15f, 0.35f, 0.25f);
        }

        private static PhoneNote Note(string who, string text)
        {
            return new PhoneNote { Who = who, Text = text, Day = Game.Atmo.Day, Hour = Game.Atmo.Hours };
        }

        private static PhoneNote At(PhoneNote n, Vector3 at)
        {
            n.HasSpot = true;
            n.X = at.x;
            n.Z = at.z;
            return n;
        }

        private static bool Fresh(List<PhoneNote> list, PhoneNote n, float hours)
        {
            return n != null && !PhoneRules.Knows(list, n.Text, Game.Atmo.Day, Game.Atmo.Hours, hours);
        }

        /// <summary>The most important thing the player was not told yet, or null.</summary>
        private PhoneNote Next(List<PhoneNote> list)
        {
            PhoneNote n = Keep();
            if (Fresh(list, n, 20f)) return n;
            n = Story();
            if (Fresh(list, n, 1e6f)) return n;
            n = Pet();
            if (Fresh(list, n, 24f)) return n;
            // New numbers are not urgent: one every eight minutes at most.
            if (Time.time < _hello) return null;
            string who, text;
            for (int i = 0; i < Phone.ContactCount; i++)
            {
                if (!Phone.HelloOf(i, out who, out text)) continue;
                n = Note(who, text);
                if (!Fresh(list, n, 1e6f)) continue;
                _hello = Time.time + 480f;
                return n;
            }
            _hello = Time.time + 60f;
            return null;
        }

        private static PhoneNote Keep()
        {
            CrystalWarSystem war = CrystalWarSystem.Instance;
            string id;
            float at;
            if (war == null || war.Book == null || !war.Book.NextAttack(out id, out at)) return null;
            KeepDefinition d = war.Book.Definition(id);
            KeepView view = war.View(id);
            if (d == null) return null;
            PhoneNote n = Note(Phone.HasNumber("Dante Rook") ? "Dante Rook" : "Keep watch", "The syndicate gathers near " + d.title + ". They want it back. Be there when it starts.");
            return view != null ? At(n, view.Origin) : n;
        }

        private PhoneNote Story()
        {
            if (Game.Missions == null || Game.Root == null || Game.Root.FreeRoam || Game.Missions.StoryProgress == 0 || Time.time - _stepAt < 90f) return null;
            MissionDef next = Game.Missions.NextStory;
            if (next == null || next.StartPosition == null) return null;
            return At(Note(next.Contact, "I have work for you: \"" + next.Title + "\". Look for the yellow marker."), next.StartPosition());
        }

        private static PhoneNote Pet()
        {
            CompanionRecord r = Game.Bonds != null ? Game.Bonds.Active : null;
            if (r == null) return null;
            string name = BondSystem.NameOf(r);
            if (r.State == (int)CompanionState.Downed || r.Health01 < 0.35f) return Note("Luma", "Dad, " + name + " is hurt. Take it to a care station, please.");
            return r.CareCooldown <= 0f && r.Trust < BondRules.MaxTrust && r.CareCount > 0 ? Note("Luma", "I think " + name + " misses you. A care station would make it happy again.") : null;
        }

        /// <summary>Play mode check: sends the next real message now, or a test message when nothing is new.</summary>
        public static string DebugMessage()
        {
            if (_it == null || Game.Garage == null || Game.Atmo == null) return "No slate.";
            _it._hello = 0f;
            _it._stepAt = -999f;
            PhoneNote n = _it.Next(Game.Garage.Data.Notes) ?? Note("Luma", "Test message, Dad.");
            _it.Buzz(n);
            return n.Who + ": " + n.Text;
        }
    }
}
