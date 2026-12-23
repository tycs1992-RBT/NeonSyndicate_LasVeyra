using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sky trail: eight rings of light once around a place. Their height follows what Malik can do: low for a runner, up
    /// and down for a leaper, a climb and a dive for a flyer. The bright ring is the next one; the clock starts when he
    /// passes the first. Too slow, and the light fades; the next try is free.
    /// </summary>
    public sealed class OutlandTrail : OutlandActivity
    {
        private readonly List<Vector3> _rings = new List<Vector3>();
        private readonly List<Transform> _shown = new List<Transform>();
        private Transform _hoops;
        private MeshRenderer[] _looks;
        private Material _bright, _dim;
        private Light _light;
        private Blip _next;
        private OutlandWay _way;
        private int _at;
        private float _left, _total;
        private Vector3 _was;

        public OutlandTrail(OutlandSystem sys, OutlandSpot spot) : base(sys, spot) { }

        protected override string Prompt { get { return "Press E to light the trail"; } }

        protected override void OnBuild()
        {
            Leave = Spot.Site.Radius + 130f;
            MeshBuilder b = OutlandLook.Builder();
            b.Cylinder((int)OutMat.Stone, Vector3.zero, 0.62f, 0.5f, 0.3f, 9, Quaternion.identity, true);
            OutlandLook.Rod(b, OutMat.Iron, Vector3.up * 0.25f, Vector3.up * 1.55f, 0.06f, 7);
            OutlandLook.Rod(b, OutMat.Iron, Vector3.up * 1.2f - Vector3.right * 0.22f, Vector3.up * 1.2f + Vector3.right * 0.22f, 0.035f, 6);
            OutlandLook.Finish(b, Place, "Trail stand");
            OutlandLook.Ring(Place, Vector3.up * 1.98f, 0.44f, OutlandLook.Shine(Task.Family), false);
            OutlandLook.Lamp(Place, Vector3.up * 1.9f, Tone, 7f, 1.3f);
            OutlandLook.Solid(Place, Vector3.up * 0.8f, new Vector3(0.6f, 1.6f, 0.6f), Quaternion.identity);
            _bright = OutlandLook.Shine(Task.Family, 3f);
            _dim = OutlandLook.Shine(Task.Family, 0.5f);
        }

        private void Hoops()
        {
            if (_hoops != null) return;
            _hoops = new GameObject("Rings").transform;
            _hoops.SetParent(Root, false);
            _looks = new MeshRenderer[OutlandRules.TrailRings];
            for (int i = 0; i < OutlandRules.TrailRings; i++)
            {
                Transform t = OutlandLook.Ring(_hoops, Vector3.zero, OutlandRules.TrailReach * 0.86f, _dim, false);
                _shown.Add(t);
                _looks[i] = t.GetComponent<MeshRenderer>();
            }
            _light = OutlandLook.Lamp(_hoops, Vector3.zero, Tone, 14f, 3f);
        }

        protected override void OnBegin()
        {
            Hoops();
            _way = OutlandRules.WayFor(Game.Travel != null && Game.Travel.LeapUnlocked, Game.Travel != null && Game.Travel.FlightUnlocked);
            _rings.Clear();
            for (int i = 0; i < Spot.Points.Length; i++)
                _rings.Add(OutlandSystem.Ground(Spot.Points[i]) + Vector3.up * OutlandRules.TrailHeight(_way, i, Spot.Points.Length));
            _total = OutlandRules.TrailTime(_rings, _way);
            _left = _total;
            _at = 0;
            _was = Middle;
            _hoops.gameObject.SetActive(true);
            for (int i = 0; i < _shown.Count; i++)
            {
                bool there = i < _rings.Count;
                _shown[i].gameObject.SetActive(there);
                if (!there) continue;
                Vector3 from = i == 0 ? At + Vector3.up * 1.5f : _rings[i - 1], way = _rings[i] - from;
                if (i + 1 < _rings.Count) way = way.normalized + (_rings[i + 1] - _rings[i]).normalized;
                _shown[i].SetPositionAndRotation(_rings[i], Quaternion.LookRotation(way.sqrMagnitude > 0.01f ? way : Vector3.forward, Vector3.up));
            }
            _next = Blip.Add(BlipKind.Activity, null, _rings[0], Tone, "O", "Next ring", true);
            Show();
            Objective(_way == OutlandWay.Flight ? "Fly to the first ring" : _way == OutlandWay.Leap ? "Leap to the first ring" : "Run to the first ring");
        }

        private static Vector3 Middle { get { return Game.PlayerPosition + Vector3.up; } }

        private void Show()
        {
            for (int i = 0; i < _shown.Count; i++)
            {
                if (_looks[i] == null) continue;
                _looks[i].sharedMaterial = i == _at ? _bright : _dim;
                if (i < _at && _shown[i].gameObject.activeSelf) _shown[i].gameObject.SetActive(false);
            }
            if (_at >= _rings.Count) return;
            _light.transform.position = _rings[_at];
            if (_next != null) _next.Position = _rings[_at];
            Counter("RINGS", _at, _rings.Count);
        }

        protected override void OnRun(float dt)
        {
            Vector3 now = Middle;
            if (_at > 0)
            {
                _left -= dt;
                if (Game.Hud != null) Game.Hud.SetTimer("LIGHT", Mathf.Max(0f, _left));
                if (_left <= 0f) { Fail("The light faded at ring " + (_at + 1) + " of " + _rings.Count + ". A new try is free."); return; }
            }
            else if (Clock > 60f) { Fail("The rings went out. Light them again when you like."); return; }
            if (OutlandRules.Through(_was, now, _rings[_at], OutlandRules.TrailReach))
            {
                OutlandSounds.Play(OutlandSounds.Clip.Pass, now, 0.8f, OutlandRules.ChimePitch(_at * 5 / Mathf.Max(1, _rings.Count - 1)));
                if (Game.Fx != null) Game.Fx.CrystalBurst(_rings[_at], Tone, OutlandLook.Calm ? 4 : 14, 1.2f);
                Pad.Rumble(0.1f, 0.3f, 0.12f);
                _at++;
                if (_at >= _rings.Count) { Win(); return; }
                if (_at == 1) Objective("Cross the bright rings before the light fades");
                Show();
            }
            _was = now;
            float beat = OutlandLook.Calm ? 1f : 1f + 0.05f * Mathf.Sin(Clock * 6f);
            _shown[_at].localScale = Vector3.one * (OutlandRules.TrailReach * 0.86f * beat);
        }

        protected override void OnEnd(bool won)
        {
            if (_hoops != null) _hoops.gameObject.SetActive(false);
            if (_next != null) Blip.Remove(_next);
            _next = null;
        }
    }
}
