using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A rest camp: a fire ring with two benches, a tent, stores, a pole with a banner and a lamp that shows it from afar,
    /// and either somebody who keeps the fire or a creature asleep beside it. Smoke stands over it all day.
    /// </summary>
    public sealed class OutlandCamp : OutlandPlace
    {
        private static readonly Color Warm = new Color(1f, 0.62f, 0.3f);
        private readonly OutlandCampSpot _c;
        private Light _fire;
        private Blip _blip;
        private LookActor _who;
        private OutlandSleeper _beast;
        private float _puff, _smoke, _seed, _again;

        public OutlandCamp(OutlandSystem sys, OutlandCampSpot c) : base(sys) { _c = c; }

        private bool Frost { get { return CityLayout.IsFrostline(_c.At.x, _c.At.z); } }

        protected override void Where(out Vector3 at, out float yaw, out float room)
        {
            at = _c.At;
            yaw = _c.Yaw;
            room = OutlandPlanner.CampRoom + 1f;
        }

        protected override void OnShell()
        {
            _seed = MathUtil.Hash01(Mathf.RoundToInt(At.x), Mathf.RoundToInt(At.z)) * 50f;
            MeshBuilder b = OutlandLook.Builder();
            List<OutBox> boxes = new List<OutBox>();
            CampShape(b, boxes, Frost);
            OutlandLook.Cull(OutlandLook.Finish(b, Shell, "Camp"), 0.012f);
            OutlandLook.Solids(Shell, boxes);
            WarFamily f = (WarFamily)(MathUtil.Hash(_c.Name.Length, 5) & 3);
            OutlandLook.Crystal(Shell, World(4.7f, 0f, -1.4f), 1.25f, Yaw + 30f, f, 1, true);
            // Rocks at the back and to one side keep the wind off.
            WildPieceKind rock = Frost ? WildPieceKind.SnowBoulder : WildPieceKind.Boulder;
            Transform world = new GameObject("Rocks").transform;
            world.SetParent(Shell, false);
            world.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            OutlandLook.Pieces(world, new List<WildPiece>
            {
                OutlandLook.Piece(rock, World(-1.7f, 0f, -7.6f), Yaw + 20f, new Vector3(3.4f, 2.5f, 2.4f), 11 + _c.Name.Length),
                OutlandLook.Piece(rock, World(2.6f, 0f, -7.4f), Yaw + 130f, new Vector3(2.7f, 1.9f, 2.2f), 23 + _c.Name.Length),
                OutlandLook.Piece(rock, World(-6.4f, 0f, -2.4f), Yaw + 75f, new Vector3(2.6f, 1.7f, 2.1f), 37 + _c.Name.Length),
                OutlandLook.Piece(rock, World(6.6f, 0f, -4.2f), Yaw + 210f, new Vector3(2.2f, 1.4f, 1.9f), 41 + _c.Name.Length)
            });
        }

        /// <summary>Everything of a camp that was made by hand, with its collision.</summary>
        public static void CampShape(MeshBuilder b, List<OutBox> boxes, bool frost)
        {
            OutlandLook.FirePlace(b, Vector3.zero, 0.64f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 foot = QMath.AY(i * 120f + 15f) * Vector3.forward * 0.95f;
                OutlandLook.Rod(b, OutMat.Iron, foot, foot * -0.06f + Vector3.up * 1.75f, 0.026f, 5);
            }
            OutlandLook.Rod(b, OutMat.Iron, Vector3.up * 1.7f, Vector3.up * 0.98f, 0.01f, 4);
            b.Sphere((int)OutMat.Iron, Vector3.up * 0.8f, new Vector3(0.22f, 0.18f, 0.22f), 6, 10, Quaternion.identity);
            OutlandLook.Bench(b, new Vector3(2.15f, 0f, 0.35f), 82f, 2.1f);
            OutlandLook.Bench(b, new Vector3(-1.6f, 0f, 1.55f), -48f, 1.9f);
            Tent(b, new Vector3(0.3f, 0f, -4.7f), frost ? OutMat.Red : OutMat.Linen);
            OutlandLook.Crate(b, new Vector3(2.7f, 0f, -3.5f), 16f, 0.72f);
            OutlandLook.Crate(b, new Vector3(3.35f, 0f, -2.9f), 48f, 0.54f);
            OutlandLook.Crate(b, new Vector3(2.75f, 0.72f, -3.5f), 40f, 0.46f);
            for (int i = 0; i < 6; i++)
            {
                float y = 0.11f + (i > 2 ? 0.19f : 0f) + (i > 4 ? 0.19f : 0f), z = -2.4f + (i > 4 ? 0.22f : i > 2 ? 0.11f + (i - 3) * 0.22f : i * 0.22f);
                OutlandLook.Rod(b, OutMat.Wood, new Vector3(-3.7f, y, z), new Vector3(-2.7f, y, z), 0.105f, 7);
            }
            Vector3 pole = new Vector3(-3.9f, 0f, -4.4f);
            OutlandLook.Rod(b, OutMat.Wood, pole - Vector3.up * 0.3f, pole + Vector3.up * 6.4f, 0.085f, 7);
            OutlandLook.Rod(b, OutMat.Wood, pole + new Vector3(-0.1f, 6.05f, 0f), pole + new Vector3(1.25f, 6.05f, 0f), 0.04f, 5);
            OutlandLook.Both(b, OutMat.Red, pole + new Vector3(0.12f, 6f, 0f), pole + new Vector3(1.2f, 6f, 0f), pole + new Vector3(1.12f, 3.9f, 0.12f), pole + new Vector3(0.2f, 4.1f, 0.05f));
            OutlandLook.Lantern(b, pole + Vector3.up * 6.75f, 0.5f);
            if (frost) for (int i = 0; i < 5; i++) b.Sphere((int)OutMat.Snow, QMath.AY(i * 72f + 40f) * Vector3.forward * (5.6f + i % 2) - Vector3.up * 0.12f, new Vector3(1.5f, 0.42f, 1.1f), 6, 12, QMath.AY(i * 50f));
            // The bench at the right has no collision: somebody sits on it.
            boxes.Add(new OutBox(new Vector3(-1.6f, 0.23f, 1.55f), new Vector3(1.9f, 0.46f, 0.42f), QMath.AY(-48f)));
            boxes.Add(new OutBox(new Vector3(2.95f, 0.5f, -3.3f), new Vector3(1.2f, 1f, 1.1f), QMath.AY(30f)));
            boxes.Add(new OutBox(new Vector3(-3.2f, 0.25f, -2.2f), new Vector3(1.1f, 0.5f, 0.7f), Quaternion.identity));
            boxes.Add(new OutBox(pole + Vector3.up * 3f, new Vector3(0.2f, 6.4f, 0.2f), Quaternion.identity));
            for (int i = -1; i <= 1; i += 2) boxes.Add(new OutBox(new Vector3(0.3f + i * 0.78f, 1f, -4.7f), new Vector3(0.08f, 2.4f, 3.3f), QMath.AZ(i * 36f)));
        }

        /// <summary>A tent with a ridge, two cloth sides, a closed back and flaps drawn aside at the front.</summary>
        private static void Tent(MeshBuilder b, Vector3 at, OutMat cloth)
        {
            const float w = 1.55f, h = 2.05f, l = 1.75f;
            Vector3 a = at + new Vector3(0f, h, l), c = at + new Vector3(0f, h, -l), sag = Vector3.up * -0.12f;
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 f = at + new Vector3(i * w, 0f, l), k = at + new Vector3(i * w, 0f, -l), mid = at + new Vector3(i * w * 0.5f, h * 0.5f, 0f) + sag;
                Vector3 fm = (a + f) * 0.5f, km = (c + k) * 0.5f;
                OutlandLook.Both(b, cloth, a, c, km, fm);
                OutlandLook.Both(b, cloth, fm, km, k, f);
                OutlandLook.Both(b, cloth, c, k, at + new Vector3(0f, 0f, -l), c);
                Vector3 flap = at + new Vector3(i * w * 0.62f, 0f, l + 0.35f);
                OutlandLook.Both(b, cloth, a, f, flap, a);
                OutlandLook.Rod(b, OutMat.Wood, f, a + new Vector3(-i * 0.12f, 0.16f, 0f), 0.045f, 6);
                OutlandLook.Rod(b, OutMat.Wood, k, c + new Vector3(-i * 0.12f, 0.16f, 0f), 0.045f, 6);
                OutlandLook.Rod(b, OutMat.Linen, mid + new Vector3(i * 0.05f, 0.1f, l), at + new Vector3(i * (w + 1f), 0f, l + 0.3f), 0.012f, 4);
            }
            OutlandLook.Rod(b, OutMat.Wood, a + Vector3.forward * 0.2f, c - Vector3.forward * 0.2f, 0.05f, 6);
            b.Box((int)OutMat.Red, at + new Vector3(0.35f, 0.07f, -0.3f), new Vector3(0.85f, 0.14f, 2f), Quaternion.identity, UVMode.World);
            b.Cylinder((int)OutMat.Linen, at + new Vector3(-0.05f, 0.2f, -1.15f), 0.13f, 0.13f, 0.8f, 9, QMath.AZ(-90f), true);
        }

        protected override void OnWake()
        {
            _fire = OutlandLook.Lamp(Live, Vector3.up * 0.95f, Warm, 14f, 2.6f);
            OutlandLook.Lamp(Live, new Vector3(-3.9f, 6.6f, -4.1f), new Color(1f, 0.74f, 0.45f), 12f, 1.6f);
            OutlandSounds.Fire(Live, Vector3.up * 0.4f);
            // While the player is around, nothing wild is sent to a camp.
            LocalQuiet.AcquireAdmission(_c.Id, At, 48f);
            Interactable rest = Interactable.Create("Camp " + _c.Name, At + Vector3.up * 0.5f, 2.3f, "Press E to rest at " + _c.Name, () => Sys.OpenCamp(_c), Live);
            rest.HeightTolerance = 3f;
            if (_c.Sleeper)
            {
                GameObject go = new GameObject("Sleeper");
                go.transform.SetParent(Live, false);
                go.transform.SetPositionAndRotation(OutlandSystem.Surface(World(-4.3f, 0f, 0.9f)), Quaternion.Euler(0f, Yaw + 140f, 0f));
                _beast = go.AddComponent<OutlandSleeper>();
                _beast.Init(Frost ? "frost_stalker" : "ash_burrower", 90 + _c.Name.Length, Frost ? 1f : 1.25f);
                Interactable pet = Interactable.Create("Pet sleeper", go.transform.position + Vector3.up * 0.4f, 2f, "Press E to scratch it behind the ears", _beast.Scratch, Live);
                pet.Condition = () => _beast != null && _beast.Ready;
            }
        }

        public override void Tick(float dt, float distance)
        {
            if (distance < 26f && Sys.Quiet()) Sys.FindCamp(_c);
            float t = Time.time * 7f + _seed;
            _fire.intensity = 2.5f + (OutlandLook.Calm ? 0f : (Mathf.PerlinNoise(t, _seed) - 0.5f) * 1.5f);
            _puff -= dt;
            _smoke -= dt;
            _again -= dt;
            if (Game.Fx != null && _puff <= 0f && distance < 75f)
            {
                _puff = OutlandLook.Calm ? 0.3f : 0.11f;
                Game.Fx.FirePuff(At + new Vector3(Random.Range(-0.2f, 0.2f), 0.24f, Random.Range(-0.2f, 0.2f)), 0.42f);
            }
            if (Game.Fx != null && _smoke <= 0f)
            {
                _smoke = 0.55f;
                Game.Fx.Smoke(At + Vector3.up * 1.7f, new Vector3(0.35f, 1.7f, 0.15f), 0.9f, 0.55f);
            }
            if (_c.Sleeper || _who != null || distance > 110f || _again > 0f) return;
            _again = 4f;
            // On the bench, at the pot, or beside the fire with cold hands.
            Vector3 at = _c.Job == LookJob.Sit ? new Vector3(2.15f, 0f, 0.35f) : _c.Job == LookJob.Cook ? new Vector3(-0.35f, 0f, -1.25f) : new Vector3(-1f, 0f, -1.3f);
            float yaw = _c.Job == LookJob.Sit ? 262f : _c.Job == LookJob.Cook ? 16f : 38f;
            _who = OutlandSystem.Person(_c.Job, OutlandSystem.Surface(World(at.x, 0f, at.z)), Yaw + yaw, _c.Who, 300 + _c.Id.Length * 13, _c.Who.Length % 2 == 0, _c.Lines, _c.Job == LookJob.Cook ? LookTool.Ladle : LookTool.None);
            if (_who == null) return;
            _who.Watch = At + Vector3.up * 0.7f;
            _who.Watches = true;
        }

        /// <summary>A found camp stays on the map, also when the player is far away.</summary>
        public override void Mark()
        {
            bool known = Sys.CampFound(_c.Id);
            if (known && _blip == null)
            {
                _blip = Blip.Add(BlipKind.Service, null, At + Vector3.up * 0.01f, new Color(1f, 0.72f, 0.4f), "R", _c.Name, false);
                _blip.Size = 0.95f;
            }
            if (!known && _blip != null) { Blip.Remove(_blip); _blip = null; }
        }

        protected override void OnSleep()
        {
            LocalQuiet.Release(_c.Id);
            LookPeople.Remove(_who);
            _who = null;
            _beast = null;
            _fire = null;
        }
    }

    /// <summary>A creature asleep by a fire: built on a worker thread, lying down, breathing; it looks up when it is scratched.</summary>
    public sealed class OutlandSleeper : MonoBehaviour
    {
        private Task<CreatureBody> _job;
        private CreatureRig _rig;
        private float _yaw, _awake;

        /// <summary>True once the body is there.</summary>
        public bool Ready { get { return _rig != null; } }

        public void Init(string species, int seed, float scale)
        {
            gameObject.layer = Layers.Characters;
            _yaw = transform.eulerAngles.y;
            CreatureLook look = ObsidianLookH8S.For(species, seed).Clone();
            look.Scale *= scale;
            look.GlowStrength *= 0.45f;
            int detail = BodyFactory.AmbientDetail;
            _job = Task.Run(() => CreatureBuilder.Build(look, detail));
        }

        /// <summary>It lifts its head for a moment.</summary>
        public void Scratch()
        {
            _awake = 5f;
            if (Game.Audio != null) Game.Audio.PlayAt(SfxId.CrystalChime, transform.position, 0.35f, 0.7f, 20f);
            if (Game.Fx != null) Game.Fx.CrystalBurst(transform.position + Vector3.up * 0.9f, new Color(1f, 0.7f, 0.45f), OutlandLook.Calm ? 2 : 6, 0.5f);
            if (Game.Hud != null) Game.Hud.Notify("It hums, and goes back to sleep.", 2.5f);
        }

        private void Update()
        {
            if (_job != null)
            {
                if (!_job.IsCompleted) return;
                Task<CreatureBody> done = _job;
                _job = null;
                if (done.IsFaulted || done.Result == null) { Log.Warn("The sleeper at a camp was not built."); return; }
                _rig = CreatureRig.Build(gameObject, done.Result, null, true);
                _rig.SetGlow(0.35f);
            }
            float dt = Time.deltaTime;
            if (_rig == null || dt <= 0f || Game.Player == null || (Game.Player.transform.position - transform.position).sqrMagnitude > 6400f) return;
            _awake -= dt;
            CreaturePoseInput p = CreaturePoseInput.Idle(transform.position, _yaw);
            p.Time = Time.time * 0.6f;
            p.Rest04M = 1f;
            if (_awake > 0f)
            {
                p.HasLookTarget = true;
                p.LookTarget = Game.Player.HeadPosition;
            }
            _rig.Pose.Solve(ref p, dt);
            _rig.ApplyPose();
        }
    }
}
