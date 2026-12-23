using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Daily life in the home court: a market stall, two people on a bench, someone who sweeps from place to place, and by day
    /// two children who throw a ball to each other while their grown-ups stand by.
    /// </summary>
    public sealed class LookCourtPlace : LookPlace
    {
        private static readonly string[] SellerLines = { "Bread from the north oven, salt from the flats. Look, do not squeeze.", "Three coins, or a good story. Today I need stories.", "You are the one with the arm. Take care of it, it takes care of us." };
        private static readonly string[] BenchLines = { "I come here to count the bells. I lost count years ago.", "The court was never this quiet. I like it.", "Sit when you can. The road does not run away." };
        private static readonly string[] SweepLines = { "Every morning dust, every evening dust. The broom never gets bored.", "I sweep the stone, the wind brings it back. We are old friends." };
        private static readonly string[] ParentLines = { "They play until the lamps come on. Then the bargaining starts.", "Not into the stall again, you two!", "Watch your feet, that ball has a mind of its own." };
        private static readonly string[] ChildLines = { "Did you really fly? Really really?", "I can throw it over the arch. Almost.", "When I am big I get a crystal arm too." };

        private readonly LookStreetPlan.CourtPlaces _p;
        private LookActor _sweeper;
        private readonly List<LookActor> _family = new List<LookActor>();
        private LookBallGame _ball;
        private AudioSource _tune;
        private float _sweepNext, _familyNext, _soundNext;
        private int _sweep;

        public LookCourtPlace(LookStreetPlan.CourtPlaces places) { _p = places; }

        public override IEnumerator<int> Build()
        {
            Begin("Court life", _p.HasStall ? _p.Stall : _p.Bench, 0f);
            bool stall = _p.HasStall && Empty(_p.Stall, 1.6f, 1.8f), bench = _p.HasBench && Empty(_p.Bench, 0.9f, 1.2f);
            if (stall) Stall();
            yield return 0;
            if (bench) Bench();
            yield return 0;
            if (_p.Sweep.Count > 0) _sweeper = Person(LookJob.Sweep, _p.Sweep[0], 40f, "Court keeper", SweepLines, LookTool.Broom, Appearance.Elder(Rand));
            yield return 0;
            if (stall) Person(LookJob.Stand, _p.Stall + Quaternion.Euler(0f, _p.StallYaw, 0f) * new Vector3(0.3f, 0f, -0.35f), _p.StallYaw, "Market seller", SellerLines);
            yield return 0;
            if (bench)
            {
                Quaternion q = Quaternion.Euler(0f, _p.BenchYaw, 0f);
                LookActor a = Person(LookJob.Sit, _p.Bench + q * new Vector3(-0.42f, 0f, 0f), _p.BenchYaw + 9f, "Neighbour", BenchLines);
                yield return 0;
                LookActor c = Person(LookJob.Sit, _p.Bench + q * new Vector3(0.42f, 0f, 0f), _p.BenchYaw - 9f, "Old neighbour", BenchLines, LookTool.None, Appearance.Elder(Rand));
                if (a != null && c != null)
                {
                    a.Watches = c.Watches = true;
                    a.Watch = c.Spot + Vector3.up * 1.2f;
                    c.Watch = a.Spot + Vector3.up * 1.2f;
                }
                yield return 0;
            }
            _familyNext = 0f;
            _sweepNext = Time.time + 20f;
        }

        private void Stall()
        {
            Transform t = new GameObject("Market stall").transform;
            t.SetParent(Root, false);
            Vector3 at = _p.Stall, g;
            if (LookPeople.Ground(at, at.y + 2.5f, out g)) at = g;
            t.SetPositionAndRotation(at, Quaternion.Euler(0f, _p.StallYaw, 0f));
            MeshBuilder b = LookLifeProps.Builder();
            LookLifeProps.Canopy(b, Vector3.zero, 0f, 3.3f, 2.3f, 2.4f, 2.1f, LifeMat.Red, LifeMat.Linen);
            // A sloping table with baskets of goods.
            b.Box((int)LifeMat.Wood, new Vector3(0f, 0.42f, 0.6f), new Vector3(2.8f, 0.84f, 0.7f), UVMode.World);
            b.Box((int)LifeMat.Wood, new Vector3(0f, 0.93f, 0.62f), new Vector3(3.0f, 0.05f, 0.95f), QMath.AX(12f), UVMode.World);
            GRand r = new GRand(4711);
            for (int i = 0; i < 4; i++)
            {
                Vector3 c = new Vector3(-1.08f + i * 0.72f, 0.985f, 0.64f);
                b.Cylinder((int)LifeMat.Linen, c, 0.22f, 0.30f, 0.13f, 12, QMath.AX(12f), false);
                LifeMat fruit = i == 0 ? LifeMat.Red : i == 1 ? LifeMat.Wood : i == 2 ? LifeMat.Teal : LifeMat.Rust;
                for (int k = 0; k < 9; k++)
                {
                    float a = k * 2.4f, ring = k == 0 ? 0f : 0.06f + 0.017f * k;
                    b.Sphere((int)fruit, c + new Vector3(Mathf.Cos(a) * ring, 0.10f + 0.035f * (1f - ring * 4f), Mathf.Sin(a) * ring), Vector3.one * r.Range(0.052f, 0.066f), 5, 8, Quaternion.identity);
                }
            }
            for (int i = 0; i < 5; i++)
            {
                // Bundles of herbs and a string of garlic hang under the roof.
                Vector3 top = new Vector3(-1.2f + i * 0.6f, 2.1f, 0.85f);
                b.Limb((int)LifeMat.Wood, top, top - new Vector3(0f, 0.16f, 0f), 0.006f, 4);
                b.Cylinder((int)(i % 2 == 0 ? LifeMat.Teal : LifeMat.Linen), top - new Vector3(0f, 0.42f, 0f), 0.075f, 0.03f, 0.27f, 8, Quaternion.identity, true);
            }
            LookLifeProps.Lantern(b, new Vector3(-1.42f, 1.98f, 1.02f), 0.22f);
            LookLifeProps.Lantern(b, new Vector3(1.42f, 1.98f, 1.02f), 0.22f);
            LookLifeProps.Crate(b, new Vector3(2.05f, 0f, 0.3f), 12f, 0.5f);
            LookLifeProps.Crate(b, new Vector3(2.1f, 0.5f, 0.28f), -16f, 0.38f);
            LookLifeProps.Barrel(b, new Vector3(-2.05f, 0f, 0.1f), 0.31f, 0.8f);
            LookLifeProps.Finish(b, t, "Market stall");
            LookLifeProps.Solid(t, new Vector3(0f, 0.5f, 0.6f), new Vector3(3f, 1f, 0.95f));
            LookLifeProps.Solid(t, new Vector3(2.05f, 0.45f, 0.3f), new Vector3(0.6f, 0.9f, 0.6f));
            LookLifeProps.Solid(t, new Vector3(-2.05f, 0.4f, 0.1f), new Vector3(0.6f, 0.8f, 0.6f));
            Lamp(t.TransformPoint(0f, 1.8f, 1.3f), Warm, 8f, 1.7f);
        }

        private void Bench()
        {
            Transform t = new GameObject("Court bench").transform;
            t.SetParent(Root, false);
            Vector3 at = _p.Bench, g;
            if (LookPeople.Ground(at, at.y + 2f, out g)) at = g;
            t.SetPositionAndRotation(at, Quaternion.Euler(0f, _p.BenchYaw, 0f));
            MeshBuilder b = LookLifeProps.Builder();
            LookLifeProps.Bench(b, Vector3.zero, 0f, 2.1f);
            Vector3 lamp = LookLifeProps.LampPost(b, new Vector3(1.55f, 0f, -0.35f), -70f, 2.6f);
            LookLifeProps.Finish(b, t, "Court bench");
            Lamp(t.TransformPoint(lamp), Warm, 8f, 1.5f);
        }

        protected override void Live(float dt, Vector3 player)
        {
            if (_sweeper != null && _p.Sweep.Count > 1 && Time.time > _sweepNext)
            {
                _sweepNext = Time.time + Random.Range(22f, 38f);
                _sweep = (_sweep + 1) % _p.Sweep.Count;
                _sweeper.Go(_p.Sweep[_sweep], Random.Range(0f, 360f));
            }
            if (Time.time > _familyNext)
            {
                _familyNext = Time.time + 2f;
                Families(player);
            }
            if (_tune == null && Time.time > _soundNext && _p.HasStall)
            {
                _soundNext = Time.time + 1.5f;
                _tune = LookStreetMusic.Play(LookStreetMusic.Tune.Court, Root, _p.Stall + Vector3.up * 1.4f, 2f, 24f);
            }
            if (_tune != null) _tune.volume = Mathf.MoveTowards(_tune.volume, Settings.MusicVolume * 0.34f, dt * 0.2f);
        }

        /// <summary>The children come in the morning and are gone after dusk; they never appear or vanish in plain sight.</summary>
        private void Families(Vector3 player)
        {
            if (!_p.HasPlay) return;
            bool want = LookStreetPlan.ChildrenOut(Game.Atmo != null ? Game.Atmo.Hours : 12f);
            bool seen = Visible(_p.Play, 4f) && MathUtil.FlatDistance(player, _p.Play) < 60f;
            if (_family.Count > 0 && !want && !seen)
            {
                if (_ball != null) Object.Destroy(_ball.gameObject);
                for (int i = _family.Count - 1; i >= 0; i--) { People.Remove(_family[i]); LookPeople.Remove(_family[i]); }
                _family.Clear();
                return;
            }
            if (_family.Count > 0 || !want || LookPeople.Room < 4 || (seen && Fresh > 6f)) return;
            if (!Empty(_p.Play, 2.6f, 1.4f)) { _familyNext = Time.time + 15f; return; }
            Quaternion q = Quaternion.Euler(0f, _p.PlayYaw, 0f);
            LookActor[] child = new LookActor[2];
            for (int i = 0; i < 2; i++)
            {
                // Each child stands at its grown-up's right hand, the two pairs face each other.
                float s = i == 0 ? -1f : 1f, yaw = _p.PlayYaw + (i == 0 ? 0f : 180f);
                Vector3 spot = _p.Play + q * new Vector3(0f, 0f, s * 2.5f), f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, r = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                LookActor parent = Person(LookJob.Stand, spot - r * FamilyRules.SideOffset + f * FamilyRules.BackOffset, yaw, i == 0 ? "Mother" : "Uncle", ParentLines);
                if (parent == null) return;
                _family.Add(parent);
                child[i] = Person(LookJob.Stand, spot, yaw, "Child", ChildLines, LookTool.None, Appearance.Child(Rand));
                if (child[i] == null) return;
                child[i].Led = true;
                child[i].Npc.MakeChild(parent.Npc);
                _family.Add(child[i]);
                parent.Watches = true;
                parent.Watch = _p.Play + Vector3.up * 0.8f;
            }
            GameObject go = new GameObject("Ball game");
            go.transform.SetParent(Root, false);
            _ball = go.AddComponent<LookBallGame>();
            _ball.Init(child[0], child[1]);
        }
    }

    /// <summary>Two children throw a ball to each other. The hands follow the ball; when anyone leaves, the ball lies still.</summary>
    [DefaultExecutionOrder(1010)]
    public sealed class LookBallGame : MonoBehaviour
    {
        private const float Radius = 0.13f;
        private LookActor _a, _b;
        private Transform _ball;
        private float _k, _hold = 1.2f, _flight = 1f, _spin;
        private bool _toB = true, _flying;
        private Vector3 _from;

        public void Init(LookActor a, LookActor b)
        {
            _a = a;
            _b = b;
            MeshBuilder m = LookLifeProps.Builder();
            m.Sphere((int)LifeMat.Red, Vector3.zero, Vector3.one * Radius, 10, 16, Quaternion.identity);
            m.Cylinder((int)LifeMat.Linen, new Vector3(0f, -0.022f, 0f), Radius * 1.01f, Radius * 1.01f, 0.044f, 16, Quaternion.identity, false);
            GameObject go = LookLifeProps.Finish(m, transform, "Ball");
            _ball = go.transform;
        }

        private static bool Ready(LookActor c)
        {
            if (c == null || !c.Free || c.Npc.Rig == null || c.Npc.Rig.Bones == null || c.Npc.Guardian == null) return false;
            return MathUtil.FlatSqrDistance(c.transform.position, FamilyRules.Spot(c.Npc.Guardian.transform.position, c.Npc.Guardian.transform.forward, c.Npc.Guardian.transform.right)) < 1f;
        }

        private static Vector3 Hands(LookActor c)
        {
            HumanoidRig rig = c.Npc.Rig;
            return rig.Bones[2].position + c.transform.forward * (0.40f * rig.Scale) - Vector3.up * (0.06f * rig.Scale);
        }

        private void LateUpdate()
        {
            if (_ball == null || GameTime.Paused) return;
            float dt = Time.deltaTime;
            if (!Ready(_a) || !Ready(_b))
            {
                // The game stops: the ball drops and stays where it is.
                Vector3 p = _ball.position, g;
                if (LookPeople.Ground(p, p.y + 0.3f, out g)) p.y = Mathf.MoveTowards(p.y, g.y + Radius, dt * 3f);
                _ball.position = p;
                _flying = false;
                _hold = 1.5f;
                return;
            }
            LookActor from = _toB ? _a : _b, to = _toB ? _b : _a;
            float holds = 1f, gets = 0f;
            if (!_flying)
            {
                _hold -= dt;
                Vector3 up = Vector3.up * (0.28f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 0f, _hold)));
                _ball.position = Vector3.Lerp(_ball.position, Hands(from) + up, 1f - Mathf.Exp(-dt * 18f));
                if (_hold <= 0f)
                {
                    _flying = true;
                    _k = 0f;
                    _from = _ball.position;
                    _flight = Random.Range(0.85f, 1.15f);
                    _spin = Random.Range(200f, 460f);
                }
            }
            else
            {
                _k = Mathf.Min(1f, _k + dt / _flight);
                Vector3 end = Hands(to);
                _ball.position = Vector3.Lerp(_from, end, _k) + Vector3.up * LookStreetPlan.Arc(_k, MathUtil.FlatDistance(_from, end));
                _ball.Rotate(new Vector3(1f, 0.3f, 0f), _spin * dt, Space.World);
                holds = Mathf.Clamp01(1f - _k * 3.5f);
                gets = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.85f, _k));
                if (_k >= 1f)
                {
                    _flying = false;
                    _toB = !_toB;
                    _hold = Random.Range(0.55f, 1.6f);
                    if (Game.Audio != null && Game.Player != null && MathUtil.FlatDistance(Game.Player.transform.position, end) < 18f) Game.Audio.PlayAt(SfxId.Throw, end, 0.10f, 1.5f, 16f);
                }
            }
            Arms(from, holds, _flying ? 0.9f : Mathf.InverseLerp(0.28f, 0f, _hold));
            Arms(to, gets, 0.2f);
        }

        /// <summary>Both arms reach for the ball: low while it is held, high at the throw.</summary>
        private static void Arms(LookActor c, float w, float high)
        {
            if (w <= 0.01f || c.Npc.Anim != null && c.Npc.Anim.Greeting) return;
            LookPose p = LookActorPose.Solve(LookJob.Stand, Time.time, 0f, 1);
            p.Arms = true;
            p.UpL = Vector3.Lerp(new Vector3(-0.16f, -0.80f, 0.58f), new Vector3(-0.16f, -0.25f, 0.95f), high);
            p.UpR = Vector3.Lerp(new Vector3(0.16f, -0.80f, 0.58f), new Vector3(0.16f, -0.25f, 0.95f), high);
            p.ForeL = Vector3.Lerp(new Vector3(0.20f, 0.18f, 0.96f), new Vector3(0.12f, 0.62f, 0.78f), high);
            p.ForeR = Vector3.Lerp(new Vector3(-0.20f, 0.18f, 0.96f), new Vector3(-0.12f, 0.62f, 0.78f), high);
            LookActor.Apply(c.Npc.Rig, p, w, false);
        }
    }
}
