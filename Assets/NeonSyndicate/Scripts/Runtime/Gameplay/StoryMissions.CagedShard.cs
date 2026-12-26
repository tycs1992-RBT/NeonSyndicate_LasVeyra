using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Heat Mirrors (m01): the Glass Jury cut the heart shard out of Jax Calder's forge as tithe for the Warden. It sits in a
    /// cage on a skyride in Glass Heights. Malik breaks the guard, the Giant Hand breaks the cage, and the shard rides home
    /// with him at his shoulder. Nothing is stolen: the skyride stays where it stands. No checkpoints, as before.
    /// </summary>
    public static partial class StoryMissions
    {
        /// <summary>Where the Glass Jury skyride stands (the same street as before).</summary>
        public static Vector3 SkyridePlace() { return MissionManager.RoadNear(MissionManager.WalkPointIn(District.GlassHeights, 3)); }

        private static IEnumerator M01(MissionContext c)
        {
            yield return c.Talk("Jax Calder", "So you are the one with the glowing eye. Jax. I mend rides and I forge what goes on a fist. I do not mend people.",
                "Malik", "I need a place where nobody finds my daughter. And hands that can keep her there.",
                "Jax Calder", "Then earn both. The Glass Jury cut the heart shard out of my forge. Tithe for the Warden, they said. It sits caged on a skyride in Glass Heights.",
                "Jax Calder", "No blade opens that cage. A big enough hand might. And watch the storm drains: things with too many legs came up the night you did.");
            StoryHands.CheckKit(c.Def.Id);
            Vector3 ridePos = SkyridePlace();
            float yaw = MissionManager.RoadYawNear(ridePos);
            Vehicle ride = c.Car(VehicleDb.Find("Vanta Arrow"), ridePos, yaw, new Color(0.06f, 0.16f, 0.24f));
            ride.Locked = true;
            ride.NoEntry = true;
            ride.Invulnerable = true;
            c.Protected.Add(ride);
            c.KeepVehiclesOnPass = false;
            float w = Mathf.Max(1.4f, ride.Def.Width), l = Mathf.Max(3f, ride.Def.Length), h = Mathf.Max(1f, ride.Def.Height);
            ShardCage cage = ShardCage.Create(ride.transform, new Vector3(0f, h + 0.95f, -l * 0.2f), new Vector3(w * 0.95f, 1.8f, l * 0.5f), 901);
            cage.GrowShard(1.5f);
            c.Objects.Add(cage.gameObject);
            GangDef jury = Gangs.Get(6);
            System.Random r = new System.Random(5);
            List<NpcController> guards = new List<NpcController>();
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 gp = OpenGround(c, ridePos + turn * new Vector3(i == 2 ? -3.4f : 3.4f, 0f, i == 2 ? 0f : i * 3.4f - 1.7f), ridePos);
                NpcController g = c.Enemy(gp, WeaponId.Fists, Gangs.Look(jury, r), 90f);
                g.DisplayName = i == 0 ? "Glass Jury cage warden" : "Glass Jury thrall";
                g.FightAs(i == 0 ? CrewKind.Warder : i == 1 ? CrewKind.Striker : CrewKind.Caster, WarFamily.Glass, 0);
                g.GuardAt(gp);
                g.SetState(NpcState.Idle);
                guards.Add(g);
            }
            yield return c.Reach(OpenGround(c, ridePos + turn * new Vector3(-8f, 0f, -2f), ridePos), 26f, guards, "Find the Glass Jury skyride in Glass Heights. The heart shard is caged on its back.");
            foreach (NpcController g in guards) if (g != null && !g.IsDead) g.Attack(c.Player);
            yield return c.KillAll(guards, "Break the Glass Jury guard around the skyride.", "Glass Jury");
            yield return BreakCage(c, cage);
            GameObject shard = cage.TakeShard();
            ShardCompanion follow = null;
            if (shard != null)
            {
                shard.transform.SetParent(c.M.transform, true);
                c.Objects.Add(shard);
                follow = shard.AddComponent<ShardCompanion>();
                ShardLight glow = ShardLight.Put(shard, 0.6f, 901);
                if (glow != null) glow.Ribbon(0.6f);
            }
            Line("Malik", "Easy. I have you. Let us get you home.", 3.5f);
            // The Jury sends two more after its tithe. They can be outrun or broken; they are no gate.
            List<NpcController> after = Squad(c, ridePos + turn * new Vector3(0f, 0f, 30f), 2, 4f, new[] { WeaponId.Fists }, 90f, rr => Gangs.Look(jury, rr), 17);
            for (int i = 0; i < after.Count; i++)
            {
                after[i].DisplayName = "Glass Jury tithe hunter";
                after[i].FightAs(i == 0 ? CrewKind.Striker : CrewKind.Caster, WarFamily.Glass, 0);
                after[i].Attack(c.Player);
            }
            Vector3 forge = MissionManager.PoiPos("Jax Calder Customs", MissionManager.PoiPos("Jax Calder", Vector3.zero));
            // He stands where Jax waited in the beginning, so that the two talk face to face.
            yield return c.DriveTo(MissionManager.PoiPos("Jax Calder", forge), 9f, "Bring the heart shard home to Jax's forge. It rides at your shoulder.", null);
            yield return ExitVehicleStep(c, "Get off the ride.");
            yield return c.Talk("Jax Calder", "Listen to that. My fire has its voice back. I thought I would be hammering cold iron for the rest of my days.",
                "Jax Calder", "You and the girl have a friend with a hot forge now. When your hands want better iron, ride into my workshop.",
                "Luma (phone)", "Dad, I felt you carry it. The stone sings louder every time you bring something home. It wants you in the sky.");
            // It stayed at his shoulder through the talk; now it flies into the forge and the forge flares.
            if (shard != null)
            {
                if (follow != null) Object.Destroy(follow);
                StoryHands.Free(shard, forge + Vector3.up * 1.6f, 0f, c, false);
                FreedShard last = shard.GetComponent<FreedShard>();
                if (last != null) last.Flare = true;
                yield return c.Wait(1.8f);
            }
            StoryHands.Pay(c.Def.Id, 901);
        }

        /// <summary>The Giant Hand breaks the cage: the use button at the cage calls it, since nobody sways there.</summary>
        private static IEnumerator BreakCage(MissionContext c, ShardCage cage)
        {
            HandWatch watch = new HandWatch();
            c.WaitsBreak(new List<ShardCage> { cage });
            Blip blip = c.BlipOn(cage.transform, StoryHandRules.Tint(HandMove.GiantHand), "Shard cage");
            bool asked = false;
            Interactable grab = Interactable.Create("Mission interact", cage.transform.position, 3.6f, "Press E to break the cage with the Giant Hand", () => asked = true, cage.transform);
            grab.Priority = Interactable.QuestPriority;
            grab.HeightTolerance = 4f;
            c.Objects.Add(grab.gameObject);
            GiantHand hand = null;
            float t = 0f;
            while (cage != null && cage.IsAlive)
            {
                watch.Tick();
                float d = MathUtil.FlatDistance(cage.transform.position, Game.PlayerPosition);
                if (!asked && watch.Did(HandMove.GiantHand) && d <= StoryHandRules.PlateReach * 1.6f) asked = true;
                if (asked)
                {
                    if (hand == null)
                    {
                        if (grab != null) { Object.Destroy(grab.gameObject); grab = null; }
                        hand = HandFx.Grab(ArmWeapons.Tone(Gauntlets.Main));
                        hand.Reach(ArmWeapons.HandPoint(c.Player, false), cage.transform, 1.2f, StoryHandRules.GiantSeconds * 0.6f);
                        ArmWeapons.Did(HandMove.GiantHand, Gauntlets.Main);
                        t = 0f;
                    }
                    t += Time.deltaTime;
                    hand.Hold(cage.transform.position, cage.transform.rotation);
                    if (t >= StoryHandRules.GiantSeconds)
                    {
                        hand.Drop();
                        hand = null;
                        cage.Break();
                    }
                }
                else
                {
                    c.Target(cage.transform.position);
                    c.Objective("Break the cage: Giant Hand (" + (PadWords.Active ? MoveBook.PadNames("Y") : "E") + " at the skyride)");
                }
                yield return null;
            }
            if (hand != null) hand.Drop();
            if (grab != null) Object.Destroy(grab.gameObject);
            c.RemoveBlip(blip);
            c.ClearTarget();
            yield return c.Wait(0.8f);
        }
    }

    /// <summary>A cage of dark iron with one heart shard in it. Only the Giant Hand breaks it.</summary>
    public sealed class ShardCage : MonoBehaviour, IDamageable, IStoryWalkThing
    {
        private bool _broken;

        public bool IsAlive { get { return !_broken; } }

        /// <summary>Builds the cage on a parent (a vehicle), its middle and size in the parent's space.</summary>
        public static ShardCage Create(Transform parent, Vector3 middle, Vector3 size, int seed)
        {
            GameObject root = StoryHands.Cage(parent, middle, size, 1, seed);
            return root.AddComponent<ShardCage>();
        }

        /// <summary>Blades, bolts and blasts only strike sparks from it.</summary>
        public void TakeDamage(DamageInfo info)
        {
            if (!_broken && Game.Fx != null) Game.Fx.Sparks(info.Point, Vector3.up * 3f, 4);
        }

        public void WalkBreak() { Break(); }

        /// <summary>The hand closes: roof and bars fly apart, the shard is free.</summary>
        public void Break()
        {
            if (_broken) return;
            _broken = true;
            StoryHands.BurstCage(transform);
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            BattleSounds.Play(BattleSounds.Clip.WardBreak, StoryHands.Mine(), transform.position, 0.9f, 0.9f);
            CombatDirector.HitStop(calm ? 0.03f : 0.09f);
            if (Game.Cam != null) Game.Cam.Shake(calm ? 0.15f : 0.4f);
            Pad.Rumble(1f, 0.8f, 0.28f);
        }

        /// <summary>Hands the shard over (it leaves the cage), or null.</summary>
        /// <summary>Makes the shard in the cage this many times as big (it grows from its lower point).</summary>
        public void GrowShard(float times)
        {
            GameObject s = TakeShard();
            if (s != null) s.transform.localScale *= times;
        }

        public GameObject TakeShard()
        {
            foreach (Transform child in transform) if (child.name == "Heart shard") return child.gameObject;
            return null;
        }
    }

    /// <summary>
    /// The freed heart shard: it flies in an arc to his right shoulder, shrinks to the size of a companion on the way and
    /// stays beside that shoulder (never before the camera) on foot, on any ride and through the talk.
    /// </summary>
    public sealed class ShardCompanion : MonoBehaviour
    {
        /// <summary>Metres it is tall at his shoulder, seconds of the arc to it.</summary>
        public const float Tall = 0.6f, Arc = 0.9f;
        private Vector3 _speed, _from, _big, _small;
        private float _t;
        private bool _started;

        private Vector3 Want(PlayerController p)
        {
            return p.ChestPosition + p.transform.right * 0.62f + Vector3.up * (0.05f + 0.05f * Mathf.Sin(Time.time * 2.4f)) - p.transform.forward * 0.12f;
        }

        private void LateUpdate()
        {
            PlayerController p = Game.Player;
            if (p == null) return;
            if (!_started)
            {
                _started = true;
                _from = transform.position;
                _big = transform.localScale;
                Renderer r = GetComponent<Renderer>();
                float now = r != null ? r.bounds.size.y : Tall;
                _small = _big * (Tall / Mathf.Max(0.05f, now));
            }
            _t += Time.deltaTime;
            Vector3 want = Want(p);
            transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            if (_t < Arc)
            {
                // An arc over his head, from the cage to the shoulder.
                float k = QMath.Smooth01(_t / Arc);
                Vector3 mid = Vector3.Lerp(_from, want, 0.5f) + Vector3.up * 2.2f;
                transform.position = Vector3.Lerp(Vector3.Lerp(_from, mid, k), Vector3.Lerp(mid, want, k), k);
                transform.localScale = Vector3.Lerp(_big, _small, k);
                return;
            }
            transform.localScale = _small;
            // Left far behind (a fast ride, a teleport): it is simply there again.
            if ((want - transform.position).sqrMagnitude > 900f) transform.position = want;
            else transform.position = Vector3.SmoothDamp(transform.position, want, ref _speed, 0.12f);
        }
    }
}
