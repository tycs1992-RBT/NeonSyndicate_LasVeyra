using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    public sealed partial class LookRoadStopView
    {
        private static readonly string[] DriverLines =
        {
            "The lift coils died. One good push and they catch again.", "Forty crates of salt and not one spare fuse.",
            "I kicked it already. That usually works."
        };
        private static readonly string[] ThanksLines =
        {
            "She hums again. I owe you.", "I let the coils warm up, then I am gone.", "Good hands, friend. Safe road."
        };
        private static readonly string[] SalvageLines =
        {
            "Everything out here belonged to someone. Now it is parts.", "Mind the arc, it bites.",
            "This one flew once. You can still see the ribs.", "We take the metal and leave the ghosts."
        };

        private Transform _truck;
        private VehicleParts _parts;
        private LookActor _driver;
        private LookPusher _pusher;
        private float _push, _lift, _low;
        private bool _pushing, _fixed;

        // ------------------------------------------------------------------ a broken-down hover truck

        private IEnumerator<int> Breakdown()
        {
            VehicleDef def = VehicleDb.Find("Anvil Ranger") ?? VehicleDb.FirstOfClass(VehicleClass.Pickup);
            if (def == null) yield break;
            GameObject go = new GameObject("Broken truck");
            _truck = go.transform;
            _truck.SetParent(_root, false);
            Color paint = def.Paints != null && def.Paints.Length > 0 ? def.Paints[_random.Next(def.Paints.Length)] : new Color(0.5f, 0.24f, 0.12f);
            _parts = VehicleModels.Build(def, _truck, paint);
            _low = -(def.Clearance - 0.06f);
            GameObject solid = new GameObject("Solid");
            solid.layer = Layers.World;
            solid.transform.SetParent(_truck, false);
            BoxCollider box = solid.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, def.Clearance + (def.Height - def.Clearance) * 0.42f, 0f);
            box.size = new Vector3(def.Width * 0.94f, (def.Height - def.Clearance) * 0.84f, def.Length * 0.96f);
            _fixed = _owner.GaveToday(Stop);
            _lift = _fixed ? 1f : 0f;
            Pose(0f);
            float front = def.Length * 0.5f;
            yield return 0;
            MeshBuilder b = LookLifeProps.Builder();
            // Tools, two warning cones with a light, and what fell off the bed.
            LookLifeProps.Crate(b, new Vector3(front + 0.9f, 0f, -0.5f), 21f, 0.42f);
            LookLifeProps.Crate(b, new Vector3(-front - 0.7f, 0f, -0.8f), -14f, 0.62f);
            LookLifeProps.Crate(b, new Vector3(-front - 1.5f, 0f, -0.3f), 35f, 0.5f);
            LookLifeProps.Barrel(b, new Vector3(-front - 0.5f, 0f, -1.9f), 0.3f, 0.8f);
            b.Box((int)LifeMat.Iron, new Vector3(front + 0.35f, 0.1f, -1.15f), new Vector3(0.5f, 0.2f, 0.26f), QMath.AY(-18f), UVMode.World);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 p = new Vector3(i * (front + 2.4f), 0f, 3.1f);
                b.Box((int)LifeMat.Iron, p + Vector3.up * 0.02f, new Vector3(0.36f, 0.04f, 0.36f), UVMode.World);
                b.Cylinder((int)LifeMat.Red, p, 0.15f, 0.045f, 0.55f, 10, Quaternion.identity, true);
                b.Cylinder((int)LifeMat.Linen, p + Vector3.up * 0.22f, 0.118f, 0.093f, 0.13f, 10, Quaternion.identity, false);
                b.Sphere((int)LifeMat.Glow, p + Vector3.up * 0.60f, new Vector3(0.05f, 0.06f, 0.05f), 5, 8, Quaternion.identity);
            }
            LookLifeProps.Lantern(b, new Vector3(front + 0.9f, 0.55f, -0.5f), 0.24f);
            LookLifeProps.Finish(b, _root, "Breakdown things");
            Lamp(new Vector3(front + 0.9f, 0.95f, -0.2f), Warm, 8f, 1.6f);
            _sparkAt = new Vector3(front - 0.55f, 1.0f, 1.35f);
            _sparks = !_fixed;
            _steamAt = new Vector3(front - 0.7f, 1.05f, 1.1f);
            _steamDark = 0.35f;
            _steam = !_fixed;
            Interactable rear = Interactable.Create("Push the truck", World(-front - 0.7f, 0.7f, 1.1f), 1.9f, "Press E and hold to push the truck", StartPush, _root);
            rear.Condition = () => !Gone && !_fixed && !_pushing && _driver != null && _driver.Free;
            _pusher = go.AddComponent<LookPusher>();
            _tick = PushTick;
            yield return 0;
            _driver = _fixed ? Person(LookJob.Lean, new Vector3(1.0f, 0f, -0.9f), 20f, "Truck driver", ThanksLines)
                             : Person(LookJob.Repair, new Vector3(front + 0.62f, 0f, 1.15f), -90f, "Truck driver", DriverLines, LookTool.Wrench);
        }

        /// <summary>The place, height and tilt of the truck for the present push and lift.</summary>
        private void Pose(float shake)
        {
            float slide = _fixed && _push <= 0f ? 1f : Mathf.Clamp01((_push - 0.12f) / 0.88f);
            float bob = _lift > 0.98f ? Mathf.Sin(Time.time * 1.7f) * 0.025f : 0f;
            _truck.localPosition = new Vector3(slide * 2.2f, Mathf.Lerp(_low, 0f, Mathf.SmoothStep(0f, 1f, _lift)) + bob + Mathf.Abs(shake) * 0.02f, 1.1f);
            _truck.localRotation = Quaternion.Euler(Mathf.Lerp(2.4f, 0f, _lift) + shake * 0.6f, 90f, Mathf.Lerp(3.6f, 0f, _lift) + shake * 0.4f);
            if (_parts != null && _parts.Underglow != null) _parts.Underglow.gameObject.SetActive(_lift > 0.3f);
        }

        private void StartPush()
        {
            if (_fixed || _driver == null) return;
            _pushing = true;
            _push = Mathf.Max(_push, 0.02f);
            _driver.Say("Good! Push, I start the coils.", 3f);
            // The driver steps out of the way first.
            _driver.Do(LookJob.Stand);
            _driver.Go(World(1.2f, 0f, -1.3f), _root.eulerAngles.y + 20f);
        }

        private void PushTick(float dt, Vector3 player, float d)
        {
            if (_truck == null) return;
            if (_pushing && !_fixed)
            {
                Vector3 rear = _truck.TransformPoint(new Vector3(0f, 0f, -2.9f));
                bool held = LookPeople.UseHeld && MathUtil.FlatDistance(player, rear) < 2.6f && Game.Player != null && !Game.Player.InVehicle;
                // The truck does not move while the driver still stands in front of it.
                bool clear = _driver == null || !_driver.Free || _driver.Home || _push < 0.12f;
                _push = clear || !held ? LookRoadPlan.Push(_push, held, dt) : _push;
                if (_pusher != null) _pusher.Weight = Mathf.MoveTowards(_pusher.Weight, held ? 1f : 0f, dt * 5f);
                if (Game.Hud != null) Game.Hud.SetProgress("Push the truck", _push);
                Pose(held ? Mathf.PerlinNoise(Time.time * 9f, 0.4f) - 0.5f : 0f);
                if (held && Random.value < dt * 3f && Game.Fx != null) Game.Fx.Dust(rear + Vector3.up * 0.1f, -_truck.forward * 0.8f, 0.6f);
                if (_push <= 0f) { _pushing = false; if (_pusher != null) _pusher.Weight = 0f; }
                if (_push >= 1f) Freed();
                return;
            }
            if (_pusher != null && _pusher.Weight > 0f) _pusher.Weight = Mathf.MoveTowards(_pusher.Weight, 0f, dt * 5f);
            if (!_fixed) return;
            _lift = Mathf.MoveTowards(_lift, 1f, dt * 0.55f);
            if (d < 70f) Pose(0f);
        }

        private void Freed()
        {
            _fixed = true;
            _pushing = false;
            _sparks = false;
            _steam = false;
            _owner.Gave(Stop);
            Vector3 at = _truck.position + Vector3.up;
            if (Game.Fx != null) Game.Fx.Sparks(at + _truck.forward * 2f, Vector3.up * 3f, 18);
            if (Game.Audio != null)
            {
                Game.Audio.PlayAt(SfxId.ExplosionSmall, at, 0.18f, 1.7f);
                Game.Audio.PlayAt(SfxId.Swing, at, 0.4f, 0.5f);
            }
            if (Game.Economy != null) Game.Economy.Earn(LookRoadPlan.PushCash(Game.Atmo != null ? Game.Atmo.Day : 0, Stop.Index), "Helped a driver");
            if (_driver == null) return;
            _driver.Lines = ThanksLines;
            _driver.Do(LookJob.Lean);
            _driver.Say("She floats! Here, for your trouble.", 4f);
        }

        // ------------------------------------------------------------------ a salvage crew at an old wreck

        private IEnumerator<int> Salvage()
        {
            VehicleDef def = VehicleDb.FirstOfClass(VehicleClass.Van) ?? VehicleDb.Find("Anvil Ranger");
            if (def != null)
            {
                GameObject go = new GameObject("Wreck");
                go.transform.SetParent(_root, false);
                go.transform.localPosition = new Vector3(-0.6f, -0.22f, -1.4f);
                go.transform.localRotation = Quaternion.Euler(-7f, 64f, 17f);
                VehicleParts wreck = VehicleModels.Build(def, go.transform, new Color(0.30f, 0.17f, 0.10f));
                if (wreck.Underglow != null) wreck.Underglow.gameObject.SetActive(false);
                if (wreck.DoorL != null) wreck.DoorL.gameObject.SetActive(false);
                LookFleet.Strip(go.transform);
                Material rust = LookLifeProps.Materials[(int)LifeMat.Rust];
                foreach (MeshRenderer body in new[] { wreck.BodyRenderer, wreck.FarRenderer })
                {
                    if (body == null) continue;
                    Material[] coat = body.sharedMaterials;
                    for (int i = 0; i < coat.Length; i++) if (coat[i] == wreck.Paint) coat[i] = rust;
                    body.sharedMaterials = coat;
                }
                LookLifeProps.Solid(_root, new Vector3(-0.6f, 0.8f, -1.4f), new Vector3(def.Width, 1.8f, def.Length), 64f);
            }
            yield return 0;
            MeshBuilder b = LookLifeProps.Builder();
            // A tripod crane with a chain over the wreck.
            Vector3 top = new Vector3(-0.4f, 4.6f, -1.3f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad + 0.5f;
                Vector3 foot = new Vector3(top.x + Mathf.Cos(a) * 3f, 0f, top.z + Mathf.Sin(a) * 2.7f);
                b.Limb((int)LifeMat.Rust, foot, top, 0.075f, 6);
                b.Cylinder((int)LifeMat.Iron, foot, 0.22f, 0.18f, 0.08f, 8, Quaternion.identity, true);
            }
            b.Cylinder((int)LifeMat.Iron, top - new Vector3(0f, 0.32f, 0.12f), 0.2f, 0.2f, 0.24f, 12, QMath.AX(90f), true);
            for (int i = 0; i < 13; i++)
                b.Box((int)LifeMat.Iron, top - new Vector3(0f, 0.55f + i * 0.13f, 0f), new Vector3(i % 2 == 0 ? 0.075f : 0.025f, 0.15f, i % 2 == 0 ? 0.025f : 0.075f), UVMode.World);
            b.Limb((int)LifeMat.Metal, top - new Vector3(0f, 2.25f, 0f), top - new Vector3(0.12f, 2.5f, 0f), 0.03f, 6);
            b.Limb((int)LifeMat.Metal, top - new Vector3(0.12f, 2.5f, 0f), top - new Vector3(-0.08f, 2.62f, 0f), 0.03f, 6);
            // The heap of parts: bent plates, pipes, a coil.
            GRand r = new GRand(Stop.Seed);
            for (int i = 0; i < 14; i++)
            {
                Vector3 p = new Vector3(3.6f + r.Range(-1.1f, 1.1f), 0.12f + 0.34f * Mathf.Max(0f, 1f - i / 9f), -1.6f + r.Range(-1f, 1f));
                Quaternion q = QMath.AY(r.Range(0f, 360f)) * QMath.AX(r.Range(-28f, 28f)) * QMath.AZ(r.Range(-24f, 24f));
                if (i % 3 == 0) b.Cylinder((int)LifeMat.Rust, p, 0.09f, 0.09f, r.Range(0.7f, 1.5f), 8, q * QMath.AX(80f), true);
                else b.Box((int)(i % 2 == 0 ? LifeMat.Rust : LifeMat.Metal), p, new Vector3(r.Range(0.5f, 1.1f), 0.06f, r.Range(0.4f, 0.8f)), q, UVMode.World);
            }
            b.Cylinder((int)LifeMat.Metal, new Vector3(-3.7f, 0f, 0.4f), 0.42f, 0.42f, 0.75f, 14, Quaternion.identity, true);
            b.Cylinder((int)LifeMat.Glow, new Vector3(-3.7f, 0.24f, 0.4f), 0.432f, 0.432f, 0.07f, 14, Quaternion.identity, false);
            b.Limb((int)LifeMat.Iron, new Vector3(-3.4f, 0.1f, 0.5f), new Vector3(-1.9f, 0.05f, 0.7f), 0.03f, 5);
            LookLifeProps.Crate(b, new Vector3(2.5f, 0f, 1.5f), 15f, 0.55f);
            LookLifeProps.Crate(b, new Vector3(3.25f, 0f, 1.35f), -20f, 0.7f);
            Vector3 lamp = LookLifeProps.LampPost(b, new Vector3(-2.7f, 0f, 1.7f), 110f, 2.7f);
            LookLifeProps.Finish(b, _root, "Salvage camp");
            LookLifeProps.Solid(_root, new Vector3(3.6f, 0.4f, -1.6f), new Vector3(2.4f, 0.8f, 2f));
            LookLifeProps.Solid(_root, new Vector3(2.9f, 0.35f, 1.4f), new Vector3(1.5f, 0.7f, 0.8f));
            Lamp(lamp, Warm, 10f, 2f);
            _sparks = true;
            _sparkAt = new Vector3(0.35f, 0.85f, 0.05f);
            yield return 0;
            LookActor welder = Person(LookJob.Repair, new Vector3(0.55f, 0f, 0.75f), 205f, "Salvager", SalvageLines, LookTool.Wrench);
            if (welder != null) welder.Asked = GiveScrap;
            yield return 0;
            LookActor boss = Person(LookJob.Lean, new Vector3(1.75f, 0f, 1.15f), -40f, "Crew boss", SalvageLines);
            if (boss != null) { boss.Asked = GiveScrap; boss.Watches = true; boss.Watch = World(0.3f, 1f, 0f); }
        }

        private bool GiveScrap(LookActor who)
        {
            if (_owner.GaveToday(Stop) || Game.Materials == null) return false;
            string[] parts = { "coolant_salt", "regulator_cog", "ash_resin" };
            Game.Materials.Add(parts[_random.Next(parts.Length)], 1, true);
            _owner.Gave(Stop);
            who.Say("We have too many of these. Take one.", 3.5f);
            return true;
        }
    }

    /// <summary>Bends the player into the push while he helps with the truck (after the normal animation).</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class LookPusher : MonoBehaviour
    {
        /// <summary>How much the push pose shows, 0 to 1.</summary>
        public float Weight;

        private void LateUpdate()
        {
            if (Weight <= 0.001f || Game.Player == null || Game.Player.Rig == null || Game.Player.IsDead || Game.Player.IsRagdolled || GameTime.Paused) return;
            LookActor.Apply(Game.Player.Rig, LookActorPose.Solve(LookJob.Push, Time.time, 0f, 1), Mathf.SmoothStep(0f, 1f, Weight), false);
        }
    }
}
