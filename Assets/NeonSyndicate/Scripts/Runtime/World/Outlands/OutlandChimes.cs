using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The chime puzzle: four crystals around an old plinth, each with its own colour and note. They ring in an order; the
    /// player strikes them in the same order with the use key or with any hit. Three rounds of three, four and five. A wrong
    /// strike only shows the round again, a little slower; after four the crystals fall silent and a new try is free.
    /// </summary>
    public sealed class OutlandChimes : OutlandActivity
    {
        private const int Stones = 4;
        private const float Around = 4.4f;

        private readonly Vector3[] _at = new Vector3[Stones];
        private readonly Light[] _light = new Light[Stones];
        private readonly Transform[] _ring = new Transform[Stones];
        private readonly float[] _glow = new float[Stones];
        private readonly int[] _order = new int[OutlandRules.ChimeMost];
        private int _count, _round, _shown, _step, _misses, _try;
        private float _wait, _idle, _struck;
        private bool _mine;

        public OutlandChimes(OutlandSystem sys, OutlandSpot spot) : base(sys, spot) { }

        protected override string Prompt { get { return "Press E to wake the chimes"; } }

        protected override void OnBuild()
        {
            Leave = 45f;
            MeshBuilder b = OutlandLook.Builder();
            b.Cylinder((int)OutMat.Stone, Vector3.zero, 0.95f, 0.85f, 0.22f, 10, Quaternion.identity, true);
            b.Cylinder((int)OutMat.Stone, Vector3.up * 0.22f, 0.5f, 0.42f, 0.62f, 8, Quaternion.identity, true);
            b.Sphere((int)OutMat.Glow, Vector3.up * 0.98f, new Vector3(0.16f, 0.2f, 0.16f), 6, 8, Quaternion.identity);
            for (int i = 0; i < Stones; i++)
            {
                WarFamily f = (WarFamily)i;
                Vector3 way = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward, local = way * Around;
                Vector3 world = OutlandSystem.Ground(Place.TransformPoint(local));
                float tall = 2.1f + 0.35f * i;
                _at[i] = world;
                b.Cylinder((int)OutMat.Stone, local, 0.85f, 0.74f, 0.16f, 9, Quaternion.identity, true);
                OutlandLook.Crystal(Root, world + Vector3.up * 0.1f, tall, i * 77f + Spot.Yaw, f, i);
                _light[i] = OutlandLook.Lamp(Root, world + Vector3.up * tall * 0.6f - way * 0.4f, OutlandLook.Tone(f), 8f, 0f);
                _ring[i] = OutlandLook.Ring(Root, world + Vector3.up * 0.1f, 1f, OutlandLook.Shine(f), true);
                _ring[i].gameObject.SetActive(false);
                GameObject hit = new GameObject("Chime " + f);
                hit.layer = Layers.World;
                hit.transform.SetParent(Root, false);
                hit.transform.position = world + Vector3.up * tall * 0.5f;
                CapsuleCollider c = hit.AddComponent<CapsuleCollider>();
                c.radius = 0.42f;
                c.height = tall;
                int index = i;
                hit.AddComponent<OutlandStrike>().Struck = () => Strike(index);
                Interactable it = Interactable.Create("Chime " + f, world + Vector3.up * 0.6f, 2f, "Press E to strike the crystal", () => Strike(index), Root);
                it.Condition = () => Running && _mine;
                it.Priority = 1;
            }
            OutlandLook.Finish(b, Place, "Plinth");
            OutlandLook.Solid(Place, Vector3.up * 0.42f, new Vector3(0.95f, 0.84f, 0.95f), Quaternion.identity);
        }

        protected override void OnBegin()
        {
            _round = 0;
            _misses = 0;
            _try++;
            Show(0.9f);
        }

        /// <summary>The crystals show the order of this round.</summary>
        private void Show(float wait)
        {
            _count = OutlandRules.ChimeOrder(Task.Seed + _try * 19, _round, Stones, _order);
            _shown = 0;
            _step = 0;
            _mine = false;
            _wait = wait;
            Objective("Listen: " + _count + " crystals");
            Counter("ROUND", _round + 1, OutlandRules.ChimeRounds);
        }

        private void Sound(int i, float glow)
        {
            _glow[i] = glow;
            OutlandSounds.Play(OutlandSounds.Clip.Note, _at[i] + Vector3.up * 1.4f, 0.8f, OutlandRules.ChimePitch(i));
        }

        private void Strike(int i)
        {
            // One blast can reach several crystals: only the first of them rings.
            if (Time.time < _struck + 0.22f) return;
            _struck = Time.time;
            Sound(i, 1f);
            if (Game.Fx != null) Game.Fx.CrystalBurst(_at[i] + Vector3.up * 1.4f, OutlandLook.Tone((WarFamily)i), OutlandLook.Calm ? 3 : 8, 0.5f);
            if (!Running || !_mine) return;
            _idle = 0f;
            if (_order[_step] != i)
            {
                _misses++;
                OutlandSounds.Play(OutlandSounds.Clip.Wrong, _at[i] + Vector3.up, 0.6f);
                Pad.Rumble(0.3f, 0.1f, 0.15f);
                if (_misses >= OutlandRules.ChimeMisses) { Fail("The crystals fall silent. Wake them again when you like."); return; }
                if (Game.Hud != null) Game.Hud.Notify("Not that one. Listen again.", 2f);
                Show(1.3f);
                return;
            }
            _step++;
            if (_step < _count) return;
            _round++;
            if (_round >= OutlandRules.ChimeRounds) { Win(); return; }
            OutlandSounds.Play(OutlandSounds.Clip.Pass, At + Vector3.up, 0.6f);
            Show(1.4f);
        }

        protected override void OnRun(float dt)
        {
            if (_mine)
            {
                _idle += dt;
                if (_idle > 24f) Show(0.4f);
                return;
            }
            _wait -= dt;
            if (_wait > 0f) return;
            if (_shown < _count)
            {
                Sound(_order[_shown], 1f);
                _shown++;
                _wait = OutlandRules.ChimeGap(_misses);
                return;
            }
            _mine = true;
            _idle = 0f;
            Objective("Strike the crystals in the same order");
        }

        protected override void OnTick(float dt, float distance)
        {
            bool near = distance < 80f;
            for (int i = 0; i < Stones; i++)
            {
                _glow[i] = Mathf.MoveTowards(_glow[i], 0f, dt * 1.5f);
                float g = _glow[i];
                if (_light[i].enabled != near) _light[i].enabled = near;
                _light[i].intensity = (Done ? 1.1f : 0.5f) + g * (OutlandLook.Calm ? 2.5f : 5f);
                bool lit = g > 0.02f;
                if (_ring[i].gameObject.activeSelf != lit) _ring[i].gameObject.SetActive(lit);
                if (lit) _ring[i].localScale = Vector3.one * (0.9f + (1f - g) * 1.1f);
            }
        }

        protected override void OnEnd(bool won)
        {
            _mine = false;
            if (won) for (int i = 0; i < Stones; i++) _glow[i] = 1f;
        }
    }
}
