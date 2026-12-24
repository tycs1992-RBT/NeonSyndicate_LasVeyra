using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One thing to do at a named place, while the player is near it: its props, its start prompt, the mark on the map, and
    /// the frame every kind shares (start, run, a free retry after a fail, the reward once). It is removed again when the
    /// player leaves.
    /// </summary>
    public abstract class OutlandActivity
    {
        protected readonly OutlandSystem Sys;
        public readonly OutlandSpot Spot;
        /// <summary>Everything of this place hangs here; it stands at the origin of the world.</summary>
        public Transform Root { get; private set; }
        /// <summary>The start point on the ground, turned toward the middle of the place.</summary>
        protected Transform Place { get; private set; }
        /// <summary>True during a try.</summary>
        public bool Running { get; private set; }
        /// <summary>Seconds since it was started.</summary>
        protected float Clock { get; private set; }
        /// <summary>Metres from the start at which a running try ends.</summary>
        protected float Leave = 110f;
        private Interactable _start;
        private WorldMarker _marker;
        private Blip _blip;

        protected OutlandActivity(OutlandSystem sys, OutlandSpot spot)
        {
            Sys = sys;
            Spot = spot;
        }

        protected OutlandTask Task { get { return Spot.Task; } }
        /// <summary>True when this task was done before.</summary>
        public bool Done { get { return Sys.IsDone(Spot.Id); } }
        protected Vector3 At { get { return Place.position; } }
        protected Color Tone { get { return OutlandLook.Tone(Task.Family); } }

        /// <summary>The words of the start prompt, for example "Press E to listen".</summary>
        protected abstract string Prompt { get; }
        protected virtual bool FromVehicle { get { return false; } }
        /// <summary>Builds the props around Place.</summary>
        protected abstract void OnBuild();
        protected abstract void OnBegin();
        protected abstract void OnRun(float dt);
        /// <summary>A try is over; won tells how.</summary>
        protected abstract void OnEnd(bool won);
        /// <summary>Every frame while the place is there, running or not.</summary>
        protected virtual void OnTick(float dt, float distance) { }
        protected virtual void OnRemove() { }

        /// <summary>Puts the props and the start prompt into the world.</summary>
        public void Build()
        {
            Root = new GameObject("Outland " + Task.Title).transform;
            Root.SetParent(Sys.transform, false);
            Place = new GameObject("Start").transform;
            Place.SetParent(Root, false);
            Place.SetPositionAndRotation(OutlandSystem.Ground(Spot.At), Quaternion.Euler(0f, Spot.Yaw, 0f));
            OnBuild();
            _start = Interactable.Create("Outland " + Task.Title, At + Vector3.up * 0.6f, 2.7f, Prompt, Begin, Root);
            _start.Condition = () => !Running && !Done && Sys.MayStart();
            _start.Blocked = WhyClosed;
            _start.InVehicle = FromVehicle;
            _start.HeightTolerance = 3.5f;
            Refresh();
        }

        /// <summary>Why the start prompt is missing right now (a mission runs, the wardens hunt him), or "".</summary>
        private string WhyClosed()
        {
            if (Running || Done) return "";
            string task = ClosedBecause.Task();
            if (task.Length > 0) return task;
            return Game.Wanted != null && Game.Wanted.Stars > 0 ? "Lose your wanted level first" : "";
        }

        /// <summary>Shows or hides the mark of the start.</summary>
        private void Refresh()
        {
            bool open = !Running && !Done;
            if (open && _marker == null) _marker = WorldMarker.Create(At, Tone, 1.25f, Root, true);
            if (_marker != null) _marker.gameObject.SetActive(open);
            if (open && _blip == null)
            {
                _blip = Blip.Add(BlipKind.Activity, null, At + Vector3.up * 0.01f, Tone, "!", Task.Title, false);
                _blip.ShowOnMinimap = true;
                _blip.Size = 1.1f;
            }
            if (!open && _blip != null) { Blip.Remove(_blip); _blip = null; }
        }

        /// <summary>Starts a try (the start prompt, or the debug page).</summary>
        public void Begin()
        {
            if (Running || Done || !Sys.MayStart()) return;
            Running = true;
            Clock = 0f;
            Sys.Current = this;
            Refresh();
            if (Game.Hud != null) Game.Hud.Banner(Task.Title.ToUpperInvariant(), OutlandRules.HowTo(Task.Kind), Tone, 5f);
            OutlandSounds.Play(OutlandSounds.Clip.Go, At, 0.7f);
            Pad.Rumble(0.15f, 0.25f, 0.2f);
            OnBegin();
        }

        /// <summary>Ends the try without a reward. With a reason the player is told what happened and that he may try again.</summary>
        public void Fail(string why)
        {
            if (!Running) return;
            Close(false);
            if (string.IsNullOrEmpty(why)) return;
            OutlandSounds.Play(OutlandSounds.Clip.Fail, Game.PlayerPosition, 0.6f);
            if (Game.Hud != null) Game.Hud.Banner("NOT THIS TIME", why, new Color(1f, 0.6f, 0.4f), 4f);
        }

        /// <summary>The try worked: the reward is paid once.</summary>
        protected void Win(int money = -1, bool piece = true)
        {
            if (!Running) return;
            Close(true);
            OutlandSounds.Play(OutlandSounds.Clip.Chord, Game.PlayerPosition + Vector3.up, 0.8f);
            Sys.Finish(this, money, piece);
            Refresh();
        }

        /// <summary>Ends the try as won (tests in Play mode).</summary>
        public void ForceWin() { Win(); }

        private void Close(bool won)
        {
            Running = false;
            if (Sys.Current == this) Sys.Current = null;
            if (Game.Hud != null)
            {
                // A mission that just took over has already written its own objective.
                if (Game.Missions == null || Game.Missions.Active == null) Game.Hud.ClearObjective();
                Game.Hud.ClearCounter();
                Game.Hud.ClearTimer();
            }
            try { OnEnd(won); }
            catch (System.Exception e) { Log.Exception("Outland end " + Task.Title, e); }
            Refresh();
        }

        /// <summary>Every frame while the place is there.</summary>
        public void Tick(float dt, Vector3 player)
        {
            float d = MathUtil.FlatDistance(player, At);
            OnTick(dt, d);
            if (d < 60f && !Running && !Done && !Sys.Told.Contains(Spot.Id) && Sys.MayStart())
            {
                Sys.Told.Add(Spot.Id);
                if (Game.Hud != null) Game.Hud.Notify("Something waits here: " + Task.Title + ".", 4.5f);
            }
            if (!Running) return;
            Clock += dt;
            if (Game.Player == null || Game.Player.IsDead) Fail("You fell. It waits for you, a new try is free.");
            else if (d > Leave) Fail("You left. It waits for you, a new try is free.");
            else if (!Sys.Quiet()) Fail(null);
            else OnRun(dt);
        }

        /// <summary>Takes everything away again; a running try ends without a word.</summary>
        public void Remove()
        {
            Fail(null);
            try { OnRemove(); }
            catch (System.Exception e) { Log.Exception("Outland remove " + Task.Title, e); }
            if (_blip != null) Blip.Remove(_blip);
            _blip = null;
            if (Root != null) Object.Destroy(Root.gameObject);
        }

        /// <summary>Shows what to do now.</summary>
        protected static void Objective(string text) { if (Game.Hud != null) Game.Hud.SetObjective(text); }
        protected static void Counter(string label, int a, int b) { if (Game.Hud != null) Game.Hud.SetCounter(label, a, b); }

        /// <summary>The right class for a kind.</summary>
        public static OutlandActivity Make(OutlandSystem sys, OutlandSpot spot)
        {
            switch (spot.Task.Kind)
            {
                case OutlandKind.Chimes: return new OutlandChimes(sys, spot);
                case OutlandKind.SkyTrail: return new OutlandTrail(sys, spot);
                case OutlandKind.Nest: return new OutlandNest(sys, spot);
                case OutlandKind.Waystone: return new OutlandWaystone(sys, spot);
                case OutlandKind.Traveller: return new OutlandTraveller(sys, spot);
                default: return new OutlandSinger(sys, spot);
            }
        }
    }

    /// <summary>Tells its owner when the player hits it with a weapon, a fist or a power.</summary>
    public sealed class OutlandStrike : MonoBehaviour, IDamageable
    {
        public System.Action Struck;
        private float _again;

        public bool IsAlive { get { return true; } }

        public void TakeDamage(DamageInfo info)
        {
            if (!info.FromPlayer || info.Type == DamageType.Fall || Time.time < _again || Struck == null) return;
            _again = Time.time + 0.3f;
            Struck();
        }
    }
}
