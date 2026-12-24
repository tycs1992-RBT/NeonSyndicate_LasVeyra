using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// How the things of the world are seen: 48 bodies that stand in for the nearest ones (one new look a frame at most), plain
    /// shapes drawn in batches for the farther ones, and the small sign over a thing that says which crystal opens it.
    /// </summary>
    public sealed partial class WorldObjects
    {
        private const float NearFrom = 60f, DropFrom = 68f, FarFrom = 220f;
        private const int MostBodies = 48, MostBatches = 25, MostInBatch = 64;

        /// <summary>Things of one kind, family and state that are drawn together.</summary>
        private sealed class Batch
        {
            public int Key, Count;
            public Mesh Mesh;
            public Material Skin;
            public readonly Matrix4x4[] At = new Matrix4x4[MostInBatch];
        }

        private readonly List<WorldObject> _bodies = new List<WorldObject>(MostBodies);
        private readonly WorldThing[] _wish = new WorldThing[MostBodies];
        private readonly float[] _wishFar = new float[MostBodies];
        private readonly Batch[] _batch = new Batch[MostBatches];
        private readonly int[] _opened = new int[WorldObjectTable.Kinds];
        private int _wakes, _batches;

        // ================================================================== bodies

        /// <summary>Notes a thing that is near enough for a body, the nearest first.</summary>
        private void Wish(WorldThing t, float far)
        {
            int at = _wakes < MostBodies ? _wakes++ : far < _wishFar[MostBodies - 1] ? MostBodies - 1 : -1;
            if (at < 0) return;
            while (at > 0 && _wishFar[at - 1] > far)
            {
                _wish[at] = _wish[at - 1];
                _wishFar[at] = _wishFar[at - 1];
                at--;
            }
            _wish[at] = t;
            _wishFar[at] = far;
        }

        /// <summary>Gives bodies to the nearest things that have none, until one new look had to be made.</summary>
        private void WakeOne()
        {
            bool made = false;
            int i = 0;
            for (; i < _wakes && !made; i++)
            {
                WorldThing t = _wish[i];
                if (t.Body != null || t.Hidden) continue;
                WorldObject b = BodyFor(t, _wishFar[i]);
                if (b == null) { i = _wakes; break; }
                made = Wear(b, t);
            }
            if (i == 0) return;
            for (int k = i; k < _wakes; k++) { _wish[k - i] = _wish[k]; _wishFar[k - i] = _wishFar[k]; }
            _wakes -= i;
            // The plain shapes of what just got a body go with the next look round.
            if (_wakes == 0) _poll = Mathf.Min(_poll, 0.05f);
        }

        /// <summary>A free body, best one that wears the right look already; when all are taken the farthest gives way to a nearer thing.</summary>
        private WorldObject BodyFor(WorldThing t, float far)
        {
            WorldObject free = null, farthest = null;
            float most = far + 4f;
            Vector3 me = Game.PlayerPosition;
            for (int i = 0; i < _bodies.Count; i++)
            {
                WorldObject b = _bodies[i];
                if (b.Of == null)
                {
                    if (b.Look != null && b.LookKind == t.Kind && b.LookFamily == t.Spot.Family) return b;
                    if (free == null || b.Look == null) free = b;
                    continue;
                }
                float d = Away(b.Of, me);
                if (d > most) { most = d; farthest = b; }
            }
            if (_bodies.Count < MostBodies)
            {
                GameObject go = new GameObject("World object");
                go.layer = Layers.World;
                go.transform.SetParent(_root, false);
                go.SetActive(false);
                WorldObject made = go.AddComponent<WorldObject>();
                _bodies.Add(made);
                return made;
            }
            if (free != null) return free;
            if (farthest != null) LetGo(farthest);
            return farthest;
        }

        /// <summary>A body takes the place of a thing. True when a new look had to be made for it.</summary>
        private bool Wear(WorldObject b, WorldThing t)
        {
            b.Of = t;
            t.Body = b;
            if (t.Wild) FeelGround(t);
            bool made = b.Look == null || b.LookKind != t.Kind || b.LookFamily != t.Spot.Family;
            if (made)
            {
                if (b.Look != null) Destroy(b.Look);
                b.Look = WorldObjectLook.Make(t.Kind, t.Spot.Family, t.Open);
                b.Look.transform.SetParent(b.transform, false);
                b.LookKind = t.Kind;
                b.LookFamily = t.Spot.Family;
                string mover = t.Kind == ObjKind.DeadLift ? "Lift" : t.Kind == ObjKind.PullSlab ? "Slab" : t.Kind == ObjKind.Prism ? "Head" : null;
                b.Mover = mover != null ? b.Look.transform.Find(mover) : null;
            }
            b.transform.SetPositionAndRotation(t.Spot.At, Quaternion.Euler(0f, t.Spot.Yaw, 0f));
            b.gameObject.name = "Object " + t.Spot.Id + " " + t.Kind;
            b.gameObject.SetActive(true);
            Dress(b, t);
            return made;
        }

        /// <summary>
        /// The plan knows the ground of the wilds well; the last few centimetres come from the ground itself. A chest inside of
        /// the ice, a cage or a boulder takes the height of what holds it: a ray would find the top of the holder.
        /// </summary>
        private static void FeelGround(WorldThing t)
        {
            WorldThing same = SameSpot(t.To, t) ? t.To : null;
            for (WorldThing l = t.Lock; l != null && same == null; l = l.NextLock) if (SameSpot(l, t)) same = l;
            if (same != null && (same.Body != null || !same.Wild))
            {
                t.Spot.At.y = same.Spot.At.y;
                t.Wild = same.Wild;
                return;
            }
            float y;
            if (!CreatureDirector.GroundAt(t.Spot.At, 25f, out y) || Mathf.Abs(y - t.Spot.At.y) >= 2.5f) return;
            t.Spot.At.y = y;
            t.Wild = false;
        }

        private static bool SameSpot(WorldThing o, WorldThing t) { return o != null && MathUtil.FlatSqrDistance(o.Spot.At, t.Spot.At) < 0.25f; }

        /// <summary>A body goes back into the pool with its look.</summary>
        private void LetGo(WorldObject b)
        {
            if (b.Of == null) return;
            b.Of.Body = null;
            b.Of = null;
            if (b.Prompt != null) b.Prompt.gameObject.SetActive(false);
            if (b.Beam != null) b.Beam.SetActive(false);
            b.SolidsAt = 0f;
            b.gameObject.SetActive(false);
        }

        /// <summary>Puts a body at rest as its thing stands: look, solid boxes, floor, head, posts, prompt.</summary>
        private void Dress(WorldObject b, WorldThing t)
        {
            b.SolidsAt = 0f;
            b.Risen = t.Open ? 1f : 0f;
            WorldObjectLook.Set(b.Look, t.Kind, t.Spot.Family, t.Open);
            Solids(b, t);
            if (t.Kind == ObjKind.Prism)
            {
                if (t.Open && t.To != null) t.Step = WorldObjectTable.Turns(t.Spot, t.To.Spot.At);
                b.Turned = -45f * t.Step;
                if (b.Mover != null) b.Mover.localRotation = Quaternion.Euler(0f, b.Turned, 0f);
                ShowBeam(b, t);
            }
            else if (b.Beam != null) b.Beam.SetActive(false);
            if (t.Kind == ObjKind.ChainPosts && t.Step != 0) ShowPosts(b, t);
            bool hand = WorldObjectTable.ByHand(t.Kind);
            if (hand && b.Prompt == null) MakePrompt(b);
            if (b.Prompt == null) return;
            b.Prompt.gameObject.SetActive(hand);
            b.Prompt.Radius = t.Kind == ObjKind.Stele ? 2.3f : 1.9f;
            b.Prompt.transform.position = t.Spot.At + MathUtil.DirFromYaw(t.Spot.Yaw) * 0.7f;
        }

        /// <summary>The solid boxes of a thing as it stands now. The floor of a lift or a slab is a box of its own that moves.</summary>
        private static void Solids(WorldObject b, WorldThing t)
        {
            Bounds[] solid = WorldObjectLook.Solid(t.Kind, t.Open);
            bool moves = t.Kind == ObjKind.DeadLift || t.Kind == ObjKind.PullSlab;
            int used = 0;
            if (!moves)
                for (int i = 0; i < solid.Length; i++)
                {
                    if (used == b.Boxes.Count) b.Boxes.Add(b.gameObject.AddComponent<BoxCollider>());
                    BoxCollider box = b.Boxes[used++];
                    box.center = solid[i].center;
                    box.size = solid[i].size;
                    box.enabled = true;
                }
            for (int i = used; i < b.Boxes.Count; i++) b.Boxes[i].enabled = false;
            if (b.Carrier == null && moves)
            {
                b.Carrier = new GameObject("Floor").transform;
                b.Carrier.gameObject.layer = Layers.World;
                b.Carrier.SetParent(b.transform, false);
                b.CarrierBox = b.Carrier.gameObject.AddComponent<BoxCollider>();
            }
            if (b.Carrier == null) return;
            b.Carrier.gameObject.SetActive(moves);
            if (!moves) return;
            b.CarrierBox.size = solid.Length > 0 ? solid[0].size : Vector3.one;
            b.CarrierBox.center = new Vector3(0f, -b.CarrierBox.size.y * 0.5f, 0f);
            SetFloor(b, t);
        }

        // ================================================================== from afar

        /// <summary>One more plain shape for the batches of this half second.</summary>
        private void ShowFar(WorldThing t)
        {
            int family = (int)t.Spot.Family & 3, key = (int)t.Kind * 16 + family * 2 + (t.Open ? 1 : 0);
            Batch b = null;
            for (int i = 0; i < _batches && b == null; i++) if (_batch[i].Key == key) b = _batch[i];
            if (b == null)
            {
                if (_batches == MostBatches) return;
                b = _batch[_batches] ?? (_batch[_batches] = new Batch { Key = -1 });
                _batches++;
                if (b.Key != key || b.Mesh == null)
                {
                    b.Key = key;
                    b.Mesh = WorldObjectLook.Far(t.Kind, family, t.Open, out b.Skin);
                }
                b.Count = 0;
            }
            if (b.Count < MostInBatch) b.At[b.Count++] = Matrix4x4.TRS(t.Spot.At + t.Moved, Quaternion.Euler(0f, t.Spot.Yaw, 0f), Vector3.one);
        }

        private void DrawFar(Vector3 me)
        {
            Bounds round = new Bounds(me, new Vector3(520f, 400f, 520f));
            for (int i = 0; i < _batches; i++)
            {
                Batch b = _batch[i];
                if (b.Count == 0 || b.Mesh == null || b.Skin == null) continue;
                RenderParams rp = new RenderParams(b.Skin)
                {
                    layer = Layers.World, worldBounds = round, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true,
                    lightProbeUsage = LightProbeUsage.Off, motionVectorMode = MotionVectorGenerationMode.Camera
                };
                Graphics.RenderMeshInstanced(rp, b.Mesh, 0, b.At, b.Count, 0);
            }
        }

        // ================================================================== the sign over a thing

        private static readonly string[] _keyText = new string[4];
        private static float _keyAt = -9f;

        private static void ResetView()
        {
            for (int i = 0; i < _keyText.Length; i++) _keyText[i] = null;
            _keyAt = -9f;
        }

        private void DrawOverlay(float w, float h)
        {
            if (Event.current.type != EventType.Repaint || Game.Player == null || Game.Cam == null || Game.Cam.Cam == null) return;
            DrawText(w, h);
            if (!Game.IsPlaying || Game.Cam.InCinematic) return;
            Vector3 me = Game.PlayerPosition;
            bool calm = !CombatDirector.InCombat;
            WorldThing aimed = calm && Act.Bare && GauntletRules.Family(Gauntlets.Main) == WarFamily.Void ? Aimed(Game.Player) : null;
            for (int i = 0; i < _bodies.Count; i++)
            {
                WorldThing t = _bodies[i].Of;
                if (t == null) continue;
                if (Time.time < t.SignUntil) DrawSign(t, t.Sign, 1f, true);
                else if (t == aimed) DrawSign(t, WarFamily.Void, 0.95f, false);
                else if (calm && !t.Open && t.HeldBy == null) DrawHint(t, me);
            }
        }

        /// <summary>The quiet sign near a thing he does not know yet: off after three of its kind.</summary>
        private void DrawHint(WorldThing t, Vector3 me)
        {
            if (_opened[(int)t.Kind] >= WorldObjectTable.KnowsKind) return;
            WarFamily needs;
            if (t.Kind == ObjKind.Node) needs = WorldObjectTable.Better(t.Spot.Family);
            else if (!WorldObjectTable.Needs(t.Spot, out needs)) return;
            float far = Vector3.Distance(t.Middle, me + Vector3.up);
            if (far < WorldObjectTable.SignFrom + 1.5f) DrawSign(t, needs, Mathf.Lerp(0.6f, 0.85f, Mathf.Clamp01((WorldObjectTable.SignFrom + 1.5f - far) / 1.5f)), false);
            else if (far < WorldObjectTable.SeenFrom && !Physics.Linecast(Game.Cam.transform.position, SignAt(t), Layers.WorldMask, QueryTriggerInteraction.Ignore))
                DrawSign(t, needs, 0.8f * Mathf.Clamp01((WorldObjectTable.SeenFrom - far) / 6f), false, false);
        }

        /// <summary>
        /// The crystal a thing wants, over it. On a wheel lock the crystal it shows stands beside it with the arrow of the
        /// wheel. The button joins until he opened two things of that family.
        /// </summary>
        private void DrawSign(WorldThing t, WarFamily needs, float alpha, bool big, bool near = true)
        {
            Vector3 at = SignAt(t);
            Vector3 sp = Game.Cam.Cam.WorldToScreenPoint(at);
            if (sp.z <= 0.1f) return;
            float k = UIKit.Scale, x = sp.x / k, y = (Screen.height - sp.y) / k, size = big ? 44f : near ? 32f : 30f;
            bool wheel = t.Kind == ObjKind.WheelLock || t.Kind == ObjKind.Node;
            float left = wheel ? x - size * 0.75f : x;
            Rect r = PageIcons.Around(new Vector2(left, y), size);
            Color light = CrystalUi.Family(needs);
            UIKit.Rect(new Rect((wheel ? x - size * 1.4f : x - size * 0.65f), y - size * 0.62f, wheel ? size * 2.8f : size * 1.3f, size * 1.24f), new Color(0.03f, 0.04f, 0.08f, 0.42f * alpha));
            PageIcons.Crystal(r, needs, alpha);
            if (wheel)
            {
                // Beats: an arrow from the crystal he needs to the one the lock shows.
                for (int i = 0; i < 5; i++) UIKit.Rect(new Rect(x - 6f + i * 2.4f, y - (5 - i) * 1.5f, 2.6f, (5 - i) * 3f), new Color(light.r, light.g, light.b, 0.9f * alpha));
                PageIcons.Crystal(PageIcons.Around(new Vector2(x + size * 0.75f, y), size * 0.72f), t.Spot.Family, 0.75f * alpha);
            }
            if (!near || WorldObjectTable.Taught(PlaceSystem.Book.PlaceTaught, needs) >= WorldObjectTable.KnowsFamily) return;
            UIKit.Text(new Rect(x - 130f, y + size * 0.62f, 260f, 22f), ButtonFor(needs), big ? 17 : 15, new Color(0.94f, 0.96f, 1f, alpha), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        /// <summary>Where the sign of a thing stands: a hand over it.</summary>
        private static Vector3 SignAt(WorldThing t)
        {
            return t.Spot.At + t.Moved + Vector3.up * (t.Kind == ObjKind.PullSlab ? 1.6f : Mathf.Min(3.4f, WorldObjectLook.Size(t.Kind).y + 0.35f));
        }

        /// <summary>The button that gives him this crystal now, in a few words. Worked out twice a second.</summary>
        private static string ButtonFor(WarFamily f)
        {
            if (Time.unscaledTime - _keyAt > 0.5f || _keyText[(int)f] == null)
            {
                _keyAt = Time.unscaledTime;
                for (int i = 0; i < 4; i++) _keyText[i] = FindButton((WarFamily)i);
            }
            return _keyText[(int)f];
        }

        private static string FindButton(WarFamily f)
        {
            bool pad = Pad.Connected && Pad.LastUsed;
            string strike = pad ? Pad.Tag(PadButton.RB) : "[LMB]";
            if (Act.Bare)
            {
                if (GauntletRules.Family(Gauntlets.Main) == f) return strike;
                if (Gauntlets.Two && GauntletRules.Family(Gauntlets.Off) == f) return (pad ? Pad.Tag(PadButton.West) : "[R]") + " then " + strike;
            }
            for (int i = 0; i < QuickPowerRules.Slots; i++)
            {
                int power = ArmWeapons.QuickPower(i);
                if (power < 0 || CrystalPowerRules.FamilyOf(power) != f) continue;
                return pad ? Pad.Tag(i == 0 ? PadButton.DLeft : i == 1 ? PadButton.DUp : i == 2 ? PadButton.DRight : PadButton.DDown) : "[" + (i + 1) + "]";
            }
            return pad ? "hold " + Pad.Tag(PadButton.LB) + " + " + Pad.Tag(PadButton.DRight) : "hold [Y]";
        }
    }
}
