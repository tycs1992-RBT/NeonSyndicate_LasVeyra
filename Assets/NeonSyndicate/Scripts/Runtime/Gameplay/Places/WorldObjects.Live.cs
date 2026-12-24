using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What stays alive after it was opened: lifts and slabs that carry him, bridges that wilt, posts that go dark again, the
    /// beam of a prism, and the pull of an anchor ring. Only things that wear a body are looked at, and most of those are
    /// skipped by their kind.
    /// </summary>
    public sealed partial class WorldObjects
    {
        private const float StandSeconds = 0.6f, LiftSpeed = 7f, SlabSpeed = 6f, LiftTop = 0.85f, LiftAsleep = 0.35f, ReelSpeed = 26f;
        private static readonly Color BeamColor = new Color(0.45f, 0.75f, 1f);

        private WorldThing _pull;
        private Vector3 _pullFrom, _pullOver, _pullTo;
        private float _pullAt, _pullLong, _warnAt;

        // ================================================================== once a frame

        private void TickLive(PlayerController p, Vector3 me, float dt)
        {
            bool foot = !p.InVehicle && !p.IsDead && !p.IsRagdolled && p.Controller != null && p.Controller.enabled;
            for (int i = 0; i < _bodies.Count; i++)
            {
                WorldObject b = _bodies[i];
                WorldThing t = b.Of;
                if (t == null) continue;
                if (b.SolidsAt > 0f && Time.time >= b.SolidsAt)
                {
                    b.SolidsAt = 0f;
                    Solids(b, t);
                }
                switch (t.Kind)
                {
                    case ObjKind.DeadLift:
                    case ObjKind.PullSlab: if (t.Open) Ride(b, t, p, me, foot, dt); break;
                    case ObjKind.BridgeSeed: if (Wilts(t)) TickBridge(t, me, foot); break;
                    case ObjKind.ChainPosts:
                        if (t.Open || t.Step == 0 || Time.time < t.Until) break;
                        t.Step = 0;
                        ShowPosts(b, t);
                        ObjectSounds.Refuse(t.Kind, WarFamily.Storm, t.Middle);
                        break;
                    case ObjKind.Prism: TickBeam(b, t, dt); break;
                }
            }
        }

        // ================================================================== lifts and slabs

        /// <summary>The way of a lift (up) or a slab (over the gap in front of it), from its first end to its second, in the world. The thing it is linked to stands at the far end.</summary>
        private static Vector3 WayOf(WorldThing t)
        {
            if (t.Kind == ObjKind.DeadLift) return Vector3.up * (t.To != null ? Mathf.Clamp(t.To.Spot.At.y - t.Spot.At.y - LiftTop, 3f, 45f) : 12f);
            if (t.To == null) return Vector3.zero;
            Vector3 ahead = MathUtil.DirFromYaw(t.Spot.Yaw), to = t.To.Spot.At - t.Spot.At;
            return ahead * Mathf.Max(0f, Vector3.Dot(MathUtil.Flat(to), ahead) - 5f) + Vector3.up * to.y;
        }

        /// <summary>
        /// A lift or a slab waits until he stands on it for a moment, takes him to its other end, and comes to him when it is
        /// empty and he waits at the other one. It never comes down on his head.
        /// </summary>
        private void Ride(WorldObject b, WorldThing t, PlayerController p, Vector3 me, bool foot, float dt)
        {
            Vector3 way = WayOf(t);
            float far = way.magnitude, half = t.Kind == ObjKind.DeadLift ? 2f : 2.5f;
            if (b.Carrier == null) return;
            Vector3 l = Quaternion.Euler(0f, -t.Spot.Yaw, 0f) * (me - b.Carrier.position);
            bool on = foot && Mathf.Abs(l.x) < half && Mathf.Abs(l.z) < half && l.y > -0.5f && l.y < 0.8f;
            // It wakes: the floor of a lift comes half a metre up, with him on it.
            if (b.Risen < 1f)
            {
                float was = b.Risen;
                b.Risen = Mathf.Min(1f, b.Risen + dt / WorldObjectLook.OpenSeconds);
                float up = t.Kind == ObjKind.DeadLift ? (b.Risen - was) * (LiftTop - LiftAsleep) : 0f;
                if (on && up > 0f) p.Controller.Move(Vector3.up * up);
                SetFloor(b, t);
                return;
            }
            if (far < 0.5f) return;
            float now = Time.time;
            if (Mathf.Approximately(t.Way, t.Step))
            {
                if (!on)
                {
                    t.Until = 0f;
                    float here = Vector3.Distance(me, b.Carrier.position), there = Vector3.Distance(me, b.Carrier.position + way * (t.Step == 0 ? 1f : -1f));
                    if (there < 14f && there < here - 3f) t.Step = 1 - t.Step;
                    return;
                }
                if (t.Until < 0f) return;
                if (t.Until == 0f) { t.Until = now; return; }
                if (now - t.Until < StandSeconds) return;
                t.Until = -1f;
                t.Step = 1 - t.Step;
                BattleFx.Motes(t.Spot.Family, b.Carrier.position, Vector3.up, 2.4f, 1f, 0.07f, 0.6f, 10);
                ObjectSounds.Link(t.Spot.Family, b.Carrier.position, b.Carrier.position);
                return;
            }
            float before = t.Way, speed = (t.Kind == ObjKind.DeadLift ? LiftSpeed : SlabSpeed) / far;
            // Slow at both ends, so he is not thrown off.
            speed *= Mathf.Clamp(Mathf.Min(t.Way, 1f - t.Way) * far * 0.8f + 0.25f, 0.25f, 1f);
            t.Way = Mathf.MoveTowards(t.Way, t.Step, speed * dt);
            Vector3 move = way * (t.Way - before);
            bool under = foot && !on && move.y < 0f && Mathf.Abs(l.x) < half + 0.4f && Mathf.Abs(l.z) < half + 0.4f && l.y < 0f && l.y > -2.6f;
            if (under) { t.Way = before; t.Step = 1; return; }
            if (on && move.y >= 0f) p.Controller.Move(move);
            SetFloor(b, t);
            if (on && move.y < 0f) p.Controller.Move(move);
        }

        /// <summary>Puts the floor of a lift or a slab, and the part of its look, where they belong now.</summary>
        private static void SetFloor(WorldObject b, WorldThing t)
        {
            bool lift = t.Kind == ObjKind.DeadLift;
            t.Moved = t.Open ? WayOf(t) * t.Way : Vector3.zero;
            float top = lift ? Mathf.Lerp(LiftAsleep, LiftTop, t.Open ? b.Risen : 0f) : 0f;
            if (b.Carrier != null) b.Carrier.position = t.Spot.At + t.Moved + Vector3.up * top;
            if (b.Mover == null || !t.Open || b.Risen < 1f) return;
            b.Mover.localPosition = Quaternion.Euler(0f, -t.Spot.Yaw, 0f) * t.Moved + Vector3.up * (lift ? 0.55f : 0f);
            // The physics follow the picture at once while something moves.
            Physics.SyncTransforms();
        }

        /// <summary>He called a slab with Void: it comes to the bank he stands on.</summary>
        private void Call(WorldThing t, WarFamily by)
        {
            if (!t.Open) Open(t, by);
            Vector3 way = WayOf(t);
            BattleFx.Inward(WarFamily.Void, t.Middle, 2.6f, 14, 0.09f);
            if (way.sqrMagnitude < 0.25f) return;
            Vector3 me = Game.PlayerPosition;
            t.Step = MathUtil.FlatSqrDistance(me, t.Spot.At) <= MathUtil.FlatSqrDistance(me, t.Spot.At + way) ? 0 : 1;
            t.Until = 0f;
        }

        // ================================================================== bridges

        /// <summary>True for a grown bridge that will wilt again.</summary>
        private static bool Wilts(WorldThing t) { return t.Open && t.Step > 0 && t.Step < WorldObjectTable.BridgeForGood; }

        private void Grow(WorldThing t)
        {
            t.Step++;
            t.Until = Time.time + WorldObjectTable.BridgeSeconds;
            Open(t, WarFamily.Glass);
            if (t.Step >= WorldObjectTable.BridgeForGood && Game.Hud != null) Game.Hud.Notify("This bridge stays.", 3f);
        }

        private void TickBridge(WorldThing t, Vector3 me, bool foot)
        {
            float now = Time.time;
            Vector3 l = PlacePlanner.ToLocal(t.Spot.At, t.Spot.Yaw, me);
            // It never wilts under his feet.
            if (foot && Mathf.Abs(l.x) < 1.9f && l.z > -0.6f && l.z < WorldObjectTable.BridgeLong + 0.8f && l.y > -0.8f && l.y < 3.5f) t.Until = Mathf.Max(t.Until, now + 3f);
            float left = t.Until - now;
            if (left > 6f) return;
            if (left > 0f)
            {
                if (now < _warnAt) return;
                _warnAt = now + Mathf.Lerp(0.35f, 1f, left / 6f);
                BattleFx.Shards(WarFamily.Glass, PlacePlanner.ToWorld(t.Spot.At, t.Spot.Yaw, new Vector3(0f, 0f, 2f + 8f * Mathf.Repeat(now * 0.37f, 1f))), Vector3.down, 1.4f, 0.8f, 0.07f, 0.6f, 5);
                return;
            }
            t.Open = false;
            for (int i = 0; i < 5; i++) BattleFx.Shards(WarFamily.Glass, PlacePlanner.ToWorld(t.Spot.At, t.Spot.Yaw, new Vector3(0f, 0f, 1.5f + i * 2.2f)), Vector3.down, 2f, 1f, 0.09f, 0.7f, 6);
            ObjectSounds.Dig(WarFamily.Glass, t.Middle, 1);
            if (t.Body != null) Dress(t.Body, t);
        }

        // ================================================================== posts and beams

        private void LightPosts(WorldThing t, Vector3 at, float reach)
        {
            int more = WorldObjectTable.PostsHit(t.Spot, at, reach, t.Step);
            if (more == 0) return;
            if (t.Step == 0) t.Until = Time.time + WorldObjectTable.PostSeconds;
            t.Step |= more;
            if (t.Body != null) ShowPosts(t.Body, t);
            if (t.Step == (1 << WorldObjectTable.Posts) - 1) { Open(t, WarFamily.Storm); return; }
            ObjectSounds.Dig(WarFamily.Storm, at, 0);
            BattleFx.Glint(at, WarFamily.Storm, 2.2f, 6f, 0.2f);
        }

        /// <summary>The crystal of each struck post burns, the others are dark.</summary>
        private static void ShowPosts(WorldObject b, WorldThing t)
        {
            Transform body = b.Look != null ? b.Look.transform.Find("Body") : null;
            for (int i = 0; body != null && i < WorldObjectTable.Posts; i++)
            {
                Transform key = body.Find("Key " + i);
                MeshRenderer r = key != null ? key.GetComponent<MeshRenderer>() : null;
                if (r != null) r.sharedMaterials = WorldObjectLook.KeySkin((int)WarFamily.Storm, t.Open || (t.Step & (1 << i)) != 0);
            }
        }

        /// <summary>A strike turns the head of a prism by 45 degrees.</summary>
        private void Turn(WorldThing t)
        {
            t.Step = (t.Step + 1) % 8;
            t.Way = 0f;
            ObjectSounds.Dig(WarFamily.Glass, t.Middle, 0);
            BattleFx.Motes(WarFamily.Glass, t.Middle, Vector3.up, 1.4f, 1f, 0.06f, 0.5f, 6);
            if (t.Body != null) ShowBeam(t.Body, t);
        }

        /// <summary>True when the head looks at the lock it is linked to.</summary>
        private static bool OnLock(WorldThing t)
        {
            return t.To != null && Mathf.Abs(Mathf.DeltaAngle(t.Spot.Yaw - 45f * t.Step, MathUtil.YawOf(MathUtil.Flat(t.To.Spot.At - t.Spot.At)))) < 8f;
        }

        private void TickBeam(WorldObject b, WorldThing t, float dt)
        {
            float want = -45f * t.Step;
            if (b.Mover != null)
            {
                b.Turned = Mathf.MoveTowardsAngle(b.Turned, want, 240f * dt);
                b.Mover.localRotation = Quaternion.Euler(0f, b.Turned, 0f);
            }
            if (t.Open || t.Step == 0 || !OnLock(t) || Mathf.Abs(Mathf.DeltaAngle(b.Turned, want)) > 2f) return;
            t.Way += dt;
            if (t.Way < WorldObjectTable.BeamSeconds) return;
            Open(t, WarFamily.Glass);
            // The eye it shone on opens with it.
            if (t.To.Kind == ObjKind.BeamLock && !t.To.Open) Open(t.To, WarFamily.Glass);
        }

        /// <summary>The line of light of a prism: to its lock when it looks there, else to the first wall. Dark until the first strike.</summary>
        private static void ShowBeam(WorldObject b, WorldThing t)
        {
            bool on = t.Step != 0 || t.Open;
            if (!on)
            {
                if (b.Beam != null) b.Beam.SetActive(false);
                return;
            }
            if (b.Beam == null)
            {
                b.Beam = Shapes.MeshObject("Beam", Shapes.CubeMesh, new[] { Mats.Emissive(BeamColor, 1.6f) }, b.transform, false);
                b.Beam.layer = Layers.World;
            }
            Vector3 from = t.Spot.At + Vector3.up * 2f, way = MathUtil.DirFromYaw(t.Spot.Yaw - 45f * t.Step);
            float long_ = 24f;
            RaycastHit wall;
            if (OnLock(t))
            {
                Vector3 to = t.To.Spot.At + Vector3.up * 1.65f - from;
                long_ = to.magnitude;
                way = to.normalized;
            }
            else if (Physics.Raycast(from + way * 0.9f, way, out wall, long_, Layers.WorldMask, QueryTriggerInteraction.Ignore)) long_ = wall.distance + 0.9f;
            b.Beam.transform.SetPositionAndRotation(from + way * (long_ * 0.5f), Quaternion.LookRotation(way));
            b.Beam.transform.localScale = new Vector3(0.07f, 0.07f, long_);
            b.Beam.SetActive(true);
        }

        // ================================================================== the pull of a ring

        /// <summary>The ring high above him or the slab out there that he looks at, near enough and with nothing in between.</summary>
        private WorldThing Aimed(PlayerController p)
        {
            if (Game.Cam == null) return null;
            Transform cam = Game.Cam.transform;
            Vector3 eye = cam.position, look = cam.forward, chest = p.ChestPosition;
            WorldThing best = null;
            float most = WorldObjectTable.PullCone;
            for (int i = 0; i < _bodies.Count; i++)
            {
                WorldThing t = _bodies[i].Of;
                if (t == null || (t.Kind != ObjKind.AnchorRing && t.Kind != ObjKind.PullSlab) || t.HeldBy != null) continue;
                Vector3 at = t.Middle;
                float far = Vector3.Distance(chest, at);
                if (t.Kind == ObjKind.AnchorRing ? far > WorldObjectTable.RingReach || at.y < chest.y + 2.5f : far > WorldObjectTable.SlabReach || far < 7f) continue;
                float dot = Vector3.Dot(look, (at - eye).normalized);
                if (dot <= most || !Free(chest, t)) continue;
                most = dot;
                best = t;
            }
            return best;
        }

        /// <summary>A Void strike while he looks at a ring or a slab. False when there is none, then the strike does what it always does.</summary>
        private bool Reel(PlayerController p)
        {
            WorldThing t = Aimed(p);
            if (t == null) return false;
            Hit(t, WarFamily.Void, t.Middle, 1f);
            return true;
        }

        /// <summary>The ring pulls him up to it and over the edge it hangs under.</summary>
        private void Reel(PlayerController p, WorldThing t)
        {
            if (_pull != null || p.InVehicle || p.IsDead || p.IsRagdolled || p.Controller == null || !p.Controller.enabled) return;
            Vector3 front = MathUtil.DirFromYaw(t.Spot.Yaw), over = t.Spot.At + Vector3.up * 3.6f - front * 1.5f;
            RaycastHit floor;
            // The real floor behind the edge; without one he is only brought up to the ring.
            _pullTo = Physics.Raycast(over, Vector3.down, out floor, 4.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && floor.normal.y > 0.6f ? floor.point + Vector3.up * 0.05f : t.Spot.At + front * 1.3f + Vector3.up * 0.4f;
            if (!t.Open) Open(t, WarFamily.Void);
            _pull = t;
            _pullFrom = p.transform.position;
            _pullOver = t.Spot.At + front * 1.5f + Vector3.up * 3.2f;
            _pullAt = 0f;
            _pullLong = Mathf.Clamp((Vector3.Distance(_pullFrom, _pullOver) + Vector3.Distance(_pullOver, _pullTo)) / ReelSpeed, 0.35f, 1.4f);
            BattleFx.Inward(WarFamily.Void, t.Middle, 1.6f, 12, 0.08f);
            ObjectSounds.Link(WarFamily.Void, p.ChestPosition, t.Middle);
            Pad.Rumble(0.3f, 0.5f, 0.15f);
        }

        private void TickPull(PlayerController p, float dt)
        {
            if (_pull == null) return;
            _pullAt += dt / _pullLong;
            if (p.InVehicle || p.IsDead || p.IsRagdolled || p.Controller == null || !p.Controller.enabled || !Game.IsPlaying) { EndPull(); return; }
            float u = Mathf.Clamp01(_pullAt), e = u * u * (3f - 2f * u);
            Vector3 want = Vector3.Lerp(Vector3.Lerp(_pullFrom, _pullOver, e), Vector3.Lerp(_pullOver, _pullTo, e), e), by = want - p.transform.position;
            p.Controller.Move(by);
            p.HangAt(0f);
            if (u < 1f) return;
            // Something stood in the way: he is set on the edge, never dropped beside it.
            if ((p.transform.position - _pullTo).sqrMagnitude > 1.5f && _pull.Body != null) p.Teleport(_pullTo, p.Yaw);
            EndPull();
        }

        private void EndPull() { _pull = null; }
    }
}
