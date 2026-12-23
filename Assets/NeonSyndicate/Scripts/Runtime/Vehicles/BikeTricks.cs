using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Hover bike tricks: in the air, hold the handbrake (Space, or RB or B on a controller) and push a direction. Left and
    /// right spin, forward and back flip, a diagonal rolls; letting go finishes the turn. A clean landing gives points, a
    /// short boost and money the first time; a bad one only shakes the bike.
    /// </summary>
    public sealed class BikeTricks : MonoBehaviour
    {
        private static BikeTricks _it;
        private readonly BikeTrickRun _run = new BikeTrickRun();
        private Vehicle _bike;
        private bool _air, _taught;
        private int _whooshAt;
        private string _name = "", _small = "";
        private float _showUntil;
        private bool _good;
        private float _autoUntil;
        private Vector2 _auto;

        /// <summary>Forgets the live object (a new Play session).</summary>
        public static void ResetStatics() { _it = null; }

        /// <summary>Boot step.</summary>
        public void Init()
        {
            _it = this;
            MoveBook.Add("bike_trick", "Driving", "Bike tricks", "Space + W A S D in the air", "RB + left stick in the air",
                "Jump with a hover bike, hold the handbrake and push a direction. Let go to finish the turn before you land.");
            HudOverlays.Register("bike tricks", Draw);
        }

        private void Update()
        {
            PlayerController p = Game.Player;
            Vehicle v = Game.IsPlaying && p != null && !p.IsDead && p.InVehicle && p.Seat == 0 ? p.CurrentVehicle : null;
            if (v != null && (!v.Def.IsBike || v.IsDestroyed)) v = null;
            if (v != _bike)
            {
                if (_bike != null) _bike.EndTrick(0f);
                _bike = v;
                _air = false;
                _run.Reset();
            }
            float dt = Time.deltaTime;
            if (v == null || dt <= 0f) return;
            bool fused = Game.Fusion != null && FusionRules.Engaged(Game.Fusion.State);
            if (v.GroundedWheels == 0 && v.AirTime > BikeTrickRules.MinAir)
            {
                if (!_air)
                {
                    _air = true;
                    _whooshAt = 0;
                    _run.Reset();
                }
                if (!_taught && v.AirTime > 0.7f && !fused)
                {
                    _taught = true;
                    MoveBook.Teach("bike_trick");
                }
                InAir(v, fused, dt);
            }
            else if (_air && v.GroundedWheels > 0)
            {
                _air = false;
                Landed(v);
            }
        }

        private void InAir(Vehicle v, bool fused, float dt)
        {
            bool auto = Time.time < _autoUntil;
            Vector2 stick = auto ? _auto : GInput.Move;
            BikeTrick want = !fused && (Act.Handbrake || auto) ? BikeTrickRules.Choose(stick.x, stick.y) : BikeTrick.None;
            // Nothing new starts right above the ground.
            if (_run.Kind == BikeTrick.None && want != BikeTrick.None && Physics.Raycast(v.transform.position + Vector3.up * 0.3f, Vector3.down, 1.1f, Layers.WheelMask, QueryTriggerInteraction.Ignore)) want = BikeTrick.None;
            bool was = v.Tricking;
            _run.Step(want, stick.x, dt);
            if (_run.Kind == BikeTrick.None)
            {
                if (was) v.EndTrick(0f);
                return;
            }
            v.ShowTrick(BikeTrickRules.Turn(_run.Kind, _run.Side, _run.Angle));
            int half = Mathf.FloorToInt(_run.Angle / 180f) + _run.Done.Count * 100;
            if (half == _whooshAt) return;
            _whooshAt = half;
            if (Game.Audio != null) Game.Audio.PlayAt(SfxId.Whoosh, v.transform.position, 0.45f, 1.25f, 50f);
        }

        private void Landed(Vehicle v)
        {
            if (!_run.Any) return;
            float miss;
            bool clean = _run.Land(out miss);
            v.EndTrick(clean ? Mathf.Abs(miss) * 0.12f : 15f);
            if (!clean)
            {
                Show("Shaky landing", "Let go earlier to finish the turn", false);
                if (Game.Audio != null) Game.Audio.PlayAt(SfxId.MetalHit, v.transform.position, 0.4f, 0.7f, 40f);
                Pad.Rumble(0.5f, 0.2f, 0.3f);
                return;
            }
            int points = BikeTrickRules.Points(_run.Done);
            if (points <= 0) return;
            string name = BikeTrickRules.Name(_run.Done);
            float boost = BikeTrickRules.Boost(points);
            v.QueueFusionImpulse(boost, 0f, 1.12f);
            string small = points + " points";
            int prize = FirstTimes(_run.Done);
            GarageSave s = Game.Garage != null ? Game.Garage.Data : null;
            if (s != null && points > s.BestTrick)
            {
                small += ", your best jump";
                s.BestTrick = points;
                s.BestTrickName = name;
            }
            if (prize > 0)
            {
                small += "   +" + MathUtil.Money(prize) + " first time";
                if (Game.Economy != null) Game.Economy.Earn(prize, "Bike trick");
            }
            Show(name, small, true);
            MoveBook.Used("bike_trick");
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.5f, 1f + Mathf.Min(0.5f, points / 1500f));
            if (Game.Fx != null) Game.Fx.Flash(v.transform.position + Vector3.up * 0.4f, UIKit.Cyan, 2.5f, 7f, 0.3f);
            Pad.Rumble(0.2f, 0.5f, 0.18f);
        }

        private static int FirstTimes(List<BikeTrickDone> done)
        {
            GarageSave s = Game.Garage != null ? Game.Garage.Data : null;
            if (s == null) return 0;
            int money = 0;
            foreach (BikeTrickDone d in done)
            {
                string id = BikeTrickRules.Id(d);
                if (s.Tricks.Contains(id)) continue;
                s.Tricks.Add(id);
                money += BikeTrickRules.FirstPrize(d);
            }
            return money;
        }

        private void Show(string name, string small, bool good)
        {
            _name = name;
            _small = small;
            _good = good;
            _showUntil = Time.time + 2.6f;
        }

        private void Draw(float w, float h)
        {
            if (_bike == null) return;
            string name = _name, small = _small;
            bool good = _good;
            if (_air && _run.Any)
            {
                good = true;
                string done = BikeTrickRules.Name(_run.Done);
                string now = _run.Kind != BikeTrick.None ? BikeTrickRules.Name(_run.Kind) + " " + Mathf.RoundToInt(_run.Angle) + "\u00b0" : "";
                name = done.Length > 0 && now.Length > 0 ? done + " + " + now : done + now;
                small = "Let go to finish the turn";
            }
            else if (Time.time > _showUntil) return;
            Rect r = new Rect(w - 750f, h * 0.42f, 290f, 74f);
            UIKit.Rect(r, new Color(0f, 0f, 0f, 0.55f));
            UIKit.Rect(new Rect(r.x, r.y, 4f, r.height), good ? UIKit.Cyan : UIKit.Pink);
            UIKit.Text(new Rect(r.x + 14f, r.y + 7f, r.width - 20f, 30f), name, name.Length > 24 ? 17 : 22, good ? Color.white : new Color(1f, 0.8f, 0.7f), TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 14f, r.y + 41f, r.width - 20f, 28f), small, 15, good ? UIKit.Gold : Color.white, TextAnchor.UpperLeft, FontStyle.Normal);
        }

        /// <summary>
        /// Play mode check, on a hover bike: throws it 9 m/s up and does a trick by itself. Directions as on the stick:
        /// (1, 0) spin, (0, 1) front flip, (0, -1) back flip, (0.7, 0.7) roll.
        /// </summary>
        public static string DebugTrick(float x, float y)
        {
            if (_it == null || _it._bike == null) return "Sit on a hover bike first.";
            _it._bike.QueueFusionImpulse(4f, 9f, 1.1f);
            _it._auto = new Vector2(x, y);
            _it._autoUntil = Time.time + 1.05f;
            return "Trick: " + BikeTrickRules.Name(BikeTrickRules.Choose(x, y));
        }
    }
}
