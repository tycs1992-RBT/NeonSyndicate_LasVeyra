using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The four signs over the pet, folding into a lantern and back, the lantern at the shoulder and the master's ring.</summary>
    public static partial class PetFx
    {
        private const int Hangers = 2, Rings = 2;

        private sealed class Hung
        {
            public Transform Owner, Body, GlowT;
            public GameObject Go;
            public MeshFilter StoneF, CoreF;
            public MeshRenderer StoneR, CoreR, GlowR;
            public WarFamily Family;
            public bool On;
            public float Shown, Age;
        }

        private sealed class Zone
        {
            public Transform Owner;
            public GameObject Go;
            public MeshRenderer Rend;
            public WarFamily Family;
            public bool On, Foot;
            public float Radius, Shown, Inside, Floor, NextFloor, Age;
        }

        private static readonly Hung[] _hung = new Hung[Hangers];
        private static readonly Zone[] _zones = new Zone[Rings];
        private static Zone _foot;

        private static void ResetFold()
        {
            for (int i = 0; i < Hangers; i++) { if (_hung[i] != null) Kill(_hung[i].Go); _hung[i] = null; }
            for (int i = 0; i < Rings; i++) { if (_zones[i] != null) Kill(_zones[i].Go); _zones[i] = null; }
            if (_foot != null) Kill(_foot.Go);
            _foot = null;
        }

        /// <summary>
        /// A flat sign of light over the pet for one second, facing the camera, on a soft dark plate so it reads by day:
        /// 0 guard plate, 1 star burst, 2 split shard, 3 rising arrow. Half a metre times size.
        /// </summary>
        public static void Sign(int sign, WarFamily f, Vector3 head, float size)
        {
            float wide = 0.5f * Mathf.Clamp(size, 0.3f, 4f);
            Vector3 to = head + Vector3.up * (0.3f * wide);
            Piece back = Take(SignBack(), BackMat, head, Quaternion.identity, Vector3.one * wide, 0f, 1.0f);
            if (back != null) { back.Face = true; back.In = 0.12f; back.Out = 0.2f; back.To = to; }
            Piece p = Light(SignMesh(sign), f, false, 1.7f, head, Quaternion.identity, Vector3.one * wide, 0f, 1.0f);
            if (p != null)
            {
                p.Face = true;
                p.Env = Pop;
                p.In = 0.12f;
                p.Out = 0.2f;
                p.To = to;
                p.Rend.sortingOrder = 1;
            }
            BattleFx.Motes(f, head, Vector3.up, 1.6f, 1f, 0.05f * wide * 2f, 0.6f, 6);
        }

        /// <summary>The body breaks into 20 shards that swell for a blink and fly into the shoulder point.</summary>
        public static void Fold(Vector3 chest, Vector3 shoulder, WarFamily f, float height, float seconds)
        {
            float h = Mathf.Clamp(height, 0.2f, 12f), life = Mathf.Max(0.1f, seconds);
            Piece p = Crystal(LShell, f, chest, Quaternion.Euler(0f, Random.value * 360f, 0f), Vector3.one * (h * 1.15f), 0f, life, Fade);
            Shape(p, 0f, 0f, Vector3.one * (0.12f * Mathf.Min(h, 1.5f)));
            Move(p, chest, shoulder, 0f, 420f, false);
            for (int k = 0; k < 2 && p != null; k++) { p.Hurry = true; p = p.Twin; }
            Halo(f, chest, h * 1.2f, 0f, 0.14f);
            BattleFx.Motes(f, chest, Vector3.up, 2f, 1f, 0.06f, 0.5f, 8);
            Piece trail = Streak(f, chest, shoulder, 0.2f, life * 0.5f, life * 0.6f, true);
            if (trail != null) trail.In = 0.3f;
            Halo(f, shoulder, 0.6f, life * 0.9f, 0.16f);
        }

        /// <summary>A streak from the shoulder to the floor and a shell of shards that opens to the given height and falls away.</summary>
        public static void Unfold(Vector3 shoulder, Vector3 feet, WarFamily f, float height, float seconds)
        {
            float h = Mathf.Clamp(height, 0.2f, 12f), life = Mathf.Max(0.15f, seconds), fall = life * 0.25f;
            Streak(f, shoulder, feet, 0.22f + 0.05f * h, 0f, fall + 0.1f, true);
            Vector3 mid = feet + Vector3.up * (h * 0.5f);
            Piece p = Crystal(LShell, f, mid, Quaternion.Euler(0f, Random.value * 360f, 0f), Vector3.one * Mathf.Max(0.43f, 0.15f * h), fall, life - fall, Fade);
            for (Piece q = p; q != null; q = q.Twin) q.Scale = Vector3.one * (0.15f * h);
            Shape(p, 0f, 0f, new Vector3(h * 1.5f, h * 1.2f, h * 1.5f));
            Move(p, mid, mid, 0f, -300f, false);
            if (p != null) p.Break = 0.6f * h;
            Piece star = Light(FloorStar(), f, true, 1.5f, feet + Vector3.up * 0.05f, Quaternion.identity, Vector3.one * (0.4f * h), fall, 0.2f);
            if (star != null) { star.ScaleTo = Vector3.one * (1.0f * h); star.In = 0.05f; star.Out = 0.7f; }
            if (h > 1.4f)
            {
                Piece cracks = Light(Cracks(), f, false, 1.1f, feet + Vector3.up * 0.04f, Quaternion.identity, new Vector3(0.5f * h, 1f, 0.5f * h), fall, 0.8f);
                if (cracks != null) { cracks.ScaleTo = new Vector3(0.9f * h, 1f, 0.9f * h); cracks.In = 0.05f; cracks.Out = 0.5f; }
            }
            Halo(f, mid, h * 1.3f, fall, 0.16f);
            BattleFx.Glint(mid, f, 2.6f, 4f + 2f * h, 0.2f);
        }

        /// <summary>
        /// The folded pet: a crystal 0.18 m with a glow 0.4 m that bobs above and behind the right shoulder. Off lets it shrink
        /// away; off without a shoulder puts out every lantern.
        /// </summary>
        public static void Lantern(Transform shoulder, WarFamily f, bool on)
        {
            if (shoulder == null)
            {
                if (!on) for (int i = 0; i < Hangers; i++) if (_hung[i] != null) _hung[i].On = false;
                return;
            }
            Transform root = Root;
            if (root == null) return;
            int slot = -1;
            for (int i = 0; i < Hangers; i++) if (_hung[i] != null && _hung[i].Owner == shoulder) { slot = i; break; }
            if (slot < 0)
            {
                if (!on) return;
                for (int i = 0; i < Hangers; i++) if (_hung[i] == null || _hung[i].Go == null || (!_hung[i].On && _hung[i].Shown <= 0f)) { slot = i; break; }
                if (slot < 0) slot = 0;
            }
            Hung h = _hung[slot];
            if (h == null || h.Go == null)
            {
                h = new Hung { Go = new GameObject("Pet lantern") };
                h.Go.transform.SetParent(root, false);
                h.StoneR = BattleFx.Part("Stone", h.Go.transform, null, null);
                h.Body = h.StoneR.transform;
                h.StoneF = h.StoneR.GetComponent<MeshFilter>();
                h.CoreR = BattleFx.Part("Core", h.Body, null, null);
                h.CoreF = h.CoreR.GetComponent<MeshFilter>();
                h.GlowR = BattleFx.Part("Glow", h.Go.transform, BattleFx.Square(), null);
                h.GlowT = h.GlowR.transform;
                _hung[slot] = h;
            }
            h.Owner = shoulder;
            h.On = on;
            if (on) h.Family = f;
            if (on)
            {
                h.StoneF.sharedMesh = Stone(LGem, f);
                h.StoneR.sharedMaterial = BattleFx.Stone(f);
                h.CoreF.sharedMesh = Core(LGem, f);
                h.CoreR.sharedMaterial = BattleFx.Lit(f);
                h.GlowR.sharedMaterial = BattleFx.Glow(f);
                h.Go.SetActive(true);
            }
        }

        /// <summary>The glow of a lantern: deeper than the light of the effects, so that glass stays blue and does not turn white.</summary>
        private static Color LanternLight(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1.0f, 0.30f, 0.06f);
                case WarFamily.Storm: return new Color(0.10f, 0.80f, 0.76f);
                case WarFamily.Void: return new Color(0.48f, 0.16f, 1.0f);
                default: return new Color(0.14f, 0.52f, 0.95f);
            }
        }

        /// <summary>The thin toothed ring on the floor round a Master, brighter while the player stands inside it.</summary>
        public static void Aura(Transform master, WarFamily f, float radius, bool on)
        {
            if (master == null) return;
            Transform root = Root;
            if (root == null) return;
            int slot = -1;
            for (int i = 0; i < Rings; i++) if (_zones[i] != null && _zones[i].Owner == master) { slot = i; break; }
            if (slot < 0)
            {
                if (!on) return;
                for (int i = 0; i < Rings; i++) if (_zones[i] == null || _zones[i].Go == null || (!_zones[i].On && _zones[i].Shown <= 0f)) { slot = i; break; }
                if (slot < 0) slot = 0;
            }
            Zone z = _zones[slot];
            if (z == null || z.Go == null)
            {
                z = new Zone { Go = new GameObject("Pet master ring") };
                z.Go.transform.SetParent(root, false);
                z.Rend = BattleFx.Part("Ring", z.Go.transform, AuraRing(), LightMat);
                z.Floor = master.position.y;
                _zones[slot] = z;
            }
            z.Owner = master;
            z.On = on;
            if (on)
            {
                z.Family = f;
                z.Radius = Mathf.Max(1f, radius);
                z.NextFloor = 0f;
                z.Go.SetActive(true);
            }
        }

        /// <summary>
        /// The ring of light on the ground under a pet that fights, in the colour of its heart: friend, not foe, at one look, also
        /// for one that flies over the fight. With on false it fades.
        /// </summary>
        public static void Foot(Transform pet, WarFamily f, float radius, bool on)
        {
            if (!on)
            {
                if (_foot != null) _foot.On = false;
                return;
            }
            Transform root = Root;
            if (pet == null || root == null) return;
            if (_foot == null || _foot.Go == null)
            {
                _foot = new Zone { Go = new GameObject("Pet foot ring"), Foot = true };
                _foot.Go.transform.SetParent(root, false);
                _foot.Rend = BattleFx.Part("Ring", _foot.Go.transform, FootRing(), LightMat);
            }
            if (_foot.Owner != pet) _foot.NextFloor = 0f;
            _foot.Owner = pet;
            _foot.Family = f;
            _foot.Radius = Mathf.Max(0.3f, radius);
            _foot.On = true;
            if (!_foot.Go.activeSelf) _foot.Go.SetActive(true);
        }

        private static void StepFold(float dt)
        {
            Camera cam = null;
            bool asked = false;
            for (int i = 0; i < Hangers; i++)
            {
                Hung h = _hung[i];
                if (h == null || h.Go == null || !h.Go.activeSelf) continue;
                if (h.Owner == null) h.On = false;
                h.Shown = Mathf.MoveTowards(h.Shown, h.On ? 1f : 0f, dt * 6f);
                if (!h.On && h.Shown <= 0f) { h.Go.SetActive(false); h.Owner = null; continue; }
                h.Age += dt;
                if (h.Owner != null)
                {
                    Vector3 fwd = Game.Player != null ? Game.Player.transform.forward : h.Owner.forward;
                    fwd = Flat(fwd);
                    // Beside his head, not behind his hair: the camera behind him has to see it.
                    h.Go.transform.position = h.Owner.position + Vector3.up * (0.37f + 0.04f * Mathf.Sin(h.Age * 2.4f)) - fwd * 0.10f + new Vector3(fwd.z, 0f, -fwd.x) * 0.13f;
                }
                float pop = h.On && h.Shown < 1f ? 1f + 0.5f * Mathf.Sin(h.Shown * Mathf.PI) : 1f;
                h.Body.localScale = Vector3.one * (0.22f * h.Shown * pop);
                h.Body.localRotation = Quaternion.Euler(8f, h.Age * 70f, 0f);
                if (!asked) { asked = true; cam = Camera.main; }
                if (cam != null) h.GlowT.rotation = cam.transform.rotation;
                h.GlowT.localScale = Vector3.one * (0.42f * h.Shown * (0.92f + 0.08f * Mathf.Sin(h.Age * 5f)));
                // A small light that hangs before his picture all the time: at the full strength of an effect it was a white ball beside his head.
                if (_block == null) _block = new MaterialPropertyBlock();
                Color soft = LanternLight(h.Family);
                soft.a = 1f;
                _block.SetColor(IdBase, soft);
                _block.SetColor(IdTint, soft);
                _block.SetColor(IdColor, soft);
                h.GlowR.SetPropertyBlock(_block);
            }
            for (int i = 0; i < Rings; i++) StepZone(_zones[i], dt);
            StepZone(_foot, dt);
        }

        private static void StepZone(Zone z, float dt)
        {
            if (z == null || z.Go == null || !z.Go.activeSelf) return;
            if (z.Owner == null) z.On = false;
            z.Shown = Mathf.MoveTowards(z.Shown, z.On ? 1f : 0f, dt * 2.5f);
            if (!z.On && z.Shown <= 0f) { z.Go.SetActive(false); z.Owner = null; return; }
            z.Age += dt;
            bool inside = false;
            if (z.Owner != null)
            {
                Vector3 at = z.Owner.position;
                z.NextFloor -= dt;
                if (z.NextFloor <= 0f)
                {
                    // A Master that flies hovers metres up: the ring stays on the floor under it.
                    z.NextFloor = z.Foot ? 0.1f : 0.25f;
                    RaycastHit hit;
                    if (Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out hit, 12f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) z.Floor = hit.point.y;
                    else z.Floor = at.y;
                }
                at.y = z.Floor + 0.08f;
                z.Go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, z.Age * (z.Foot ? 24f : 5f), 0f));
                if (Game.Player != null && !z.Foot)
                {
                    Vector3 off = Game.Player.transform.position - at;
                    off.y = 0f;
                    inside = off.sqrMagnitude < z.Radius * z.Radius;
                }
            }
            z.Inside = Mathf.MoveTowards(z.Inside, inside ? 1f : 0f, dt * 3f);
            z.Go.transform.localScale = new Vector3(z.Radius * (0.6f + 0.4f * z.Shown), 1f, z.Radius * (0.6f + 0.4f * z.Shown));
            if (_block == null) _block = new MaterialPropertyBlock();
            Color c = Color.Lerp(BattleFx.Tint(z.Family), BattleFx.Hot(z.Family), z.Inside * 0.5f);
            float k = z.Shown * ((z.Foot ? 0.85f : 0.45f) + 0.75f * z.Inside + 0.08f * Mathf.Sin(z.Age * 2f));
            Color paint = new Color(c.r * k, c.g * k, c.b * k, Mathf.Clamp01(k));
            _block.SetColor(IdBase, paint);
            _block.SetColor(IdTint, paint);
            _block.SetColor(IdColor, paint);
            z.Rend.SetPropertyBlock(_block);
        }
    }
}
