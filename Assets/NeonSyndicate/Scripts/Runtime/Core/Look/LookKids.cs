using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp children: the children of the town with real faces, hair and tailored clothes (tools/look/blender/kids.py). A child
    /// is one skinned mesh on the bones of the rig it already has, so walking, sitting, waving and its place beside the grown-up stay as
    /// they were. Under the clothes there is nothing: the clothes are the body. When a file is missing, when the clothes do not
    /// cover everything or when the look is off, the child keeps the body it had before. Luma, Malik's daughter, has a body of her
    /// own that is found by her name.
    /// </summary>
    public static class LookKids
    {
        /// <summary>One child as it came out of Blender, with the meshes and materials made from it.</summary>
        internal sealed class Kid
        {
            public KidLook Look;
            public Color Hair;
            public string[] Slots;
            public Mesh[] Levels;
            public Texture2D Picture;
            public readonly Material[] Cloths = new Material[LookKidsRules.Sets], Skins = new Material[LookKidsRules.Shades], Hairs = new Material[LookKidsRules.Shades];
        }

        private static readonly float[] Tones = { 1f, 0.92f, 1.06f }, HairTones = { 1f, 0.76f, 1.25f };
        private static readonly Dictionary<string, Kid> Kids = new Dictionary<string, Kid>(StringComparer.Ordinal);
        private static Shader _skin, _hair;
        private static bool _tried;
        private static GameObject _row;
        private static CharacterBase _passed;

        /// <summary>Forgets every loaded child (called from GameExtras.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Kids.Clear();
            _skin = _hair = null;
            _tried = false;
            _row = null;
            _passed = null;
        }

        // ---------------------------------------------------------------- hooks in LiveCastVisual

        /// <summary>
        /// Called first by LiveCastVisual.Attach for every new body. Dresses a child and says true; false (and nothing changed) for
        /// everyone else, with the look off or without the files. A story gives a person its name right after the body was built, so
        /// somebody small who is no child by age waits for it until the first frame (LookKidBody.Start): that is how Luma is found.
        /// </summary>
        public static bool Attach(CharacterBase owner)
        {
            if (owner == null || owner.IsPlayer || owner.Rig == null || owner == _passed) return false;
            Appearance look = owner.Rig.Look;
            if (look.Creature != HumanoidCreature.None) return false;
            if (look.Age == AgeClass.Child) return LookKidBody.Dress(owner.gameObject, owner.Rig, owner.Anim);
            return owner.Rig.Scale <= LookKidsRules.NamedUpTo && LookMats.On && LookKidBody.Wait(owner);
        }

        /// <summary>Somebody small who turned out to be nobody special gets what everyone else gets.</summary>
        internal static void Pass(CharacterBase owner)
        {
            _passed = owner;
            try { LiveCastVisual.Attach(owner); }
            finally { _passed = null; }
        }

        /// <summary>True when this person is a dressed child that a camera sees now (its old body is off and never reports it).</summary>
        public static bool Seen(CharacterBase actor)
        {
            LookKidBody body;
            return actor != null && actor.TryGetComponent(out body) && body.Seen;
        }

        // ---------------------------------------------------------------- the files

        /// <summary>The child for a look of the table, loaded once, or null when it cannot be shown.</summary>
        internal static Kid Of(KidLook who)
        {
            if (who == null || !LookMats.On || !Ready()) return null;
            Kid kid;
            if (Kids.TryGetValue(who.Name, out kid)) return kid;
            Kids[who.Name] = null;
            try { kid = Load(who); }
            catch (Exception e)
            {
                Log.Exception("Look children: " + who.Name, e);
                kid = null;
            }
            Kids[who.Name] = kid;
            return kid;
        }

        private static bool Ready()
        {
            if (!_tried)
            {
                _tried = true;
                _skin = Resources.Load<Shader>("Look/Shaders/LookSkin");
                _hair = Resources.Load<Shader>("Look/Shaders/LookHair");
                if (_skin != null && !_skin.isSupported) _skin = null;
                if (_hair != null && !_hair.isSupported) _hair = null;
            }
            return _skin != null && _hair != null;
        }

        private static Kid Load(KidLook who)
        {
            TextAsset asset = Resources.Load<TextAsset>("Look/Kids/kids_" + who.Name);
            Texture2D picture = Resources.Load<Texture2D>("Look/Faces/face_kids_" + who.Name);
            if (asset == null || picture == null) { Log.Warn("Look children: no files for " + who.Name + "; these children keep their old body."); return null; }
            using (BinaryReader r = new BinaryReader(new MemoryStream(asset.bytes)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "LKK1") throw new InvalidDataException("not an LKK1 file");
                float rig = r.ReadSingle();
                for (int i = 0; i < 3; i++) r.ReadSingle();
                Kid kid = new Kid { Look = who, Picture = picture, Hair = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), 1f) };
                KidCover cover = (KidCover)r.ReadInt32();
                if (Mathf.Abs(rig - who.Rig) > 0.001f) throw new InvalidDataException("made for another size");
                if (cover != KidCover.All) { Log.Warn("Look children: the clothes of " + who.Name + " leave something open (" + cover + "); these children keep their old body."); return null; }
                Matrix4x4[] bind = new Matrix4x4[RigLayout.BodyBoneCount];
                for (int i = 0; i < bind.Length; i++)
                    bind[i] = Matrix4x4.TRS(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), Quaternion.Euler(0f, 0f, LookKidsRules.Turn(i)), Vector3.one).inverse;
                kid.Slots = new string[r.ReadInt32()];
                for (int i = 0; i < kid.Slots.Length; i++) kid.Slots[i] = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                kid.Levels = new Mesh[r.ReadInt32()];
                for (int i = 0; i < kid.Levels.Length; i++) kid.Levels[i] = Read(r, bind, "Look child " + who.Name + " " + i);
                return kid;
            }
        }

        private static Vector3 Small(BinaryReader r) { return new Vector3(r.ReadSByte() / 127f, r.ReadSByte() / 127f, r.ReadSByte() / 127f); }

        private static Mesh Read(BinaryReader r, Matrix4x4[] bind, string name)
        {
            int points = r.ReadInt32();
            int[] count = { r.ReadInt32(), r.ReadInt32(), r.ReadInt32() };
            Vector3[] at = new Vector3[points], normal = new Vector3[points];
            Vector4[] tangent = new Vector4[points];
            Vector2[] uv = new Vector2[points];
            Color32[] colour = new Color32[points];
            BoneWeight[] weight = new BoneWeight[points];
            for (int i = 0; i < points; i++)
            {
                at[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                normal[i] = Small(r).normalized;
                r.ReadSByte();
                Vector3 t = Small(r).normalized;
                tangent[i] = new Vector4(t.x, t.y, t.z, r.ReadSByte() < 0 ? -1f : 1f);
                uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                colour[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                BoneWeight w = new BoneWeight { boneIndex0 = r.ReadByte(), boneIndex1 = r.ReadByte(), boneIndex2 = r.ReadByte(), boneIndex3 = r.ReadByte() };
                w.weight0 = r.ReadByte() / 255f;
                w.weight1 = r.ReadByte() / 255f;
                w.weight2 = r.ReadByte() / 255f;
                w.weight3 = r.ReadByte() / 255f;
                weight[i] = w;
            }
            int[][] parts = new int[count.Length][];
            for (int s = 0; s < parts.Length; s++)
            {
                parts[s] = new int[count[s]];
                for (int i = 0; i < parts[s].Length; i++) parts[s][i] = r.ReadUInt16();
            }
            // The cloth shader wants its own sideways direction, the same one the weave is laid along.
            int[] cloth = parts[0];
            for (int i = 0; i < cloth.Length; i++)
            {
                Vector3 side = LookWardrobe.Side(normal[cloth[i]]);
                tangent[cloth[i]] = new Vector4(side.x, side.y, side.z, 1f);
            }
            Mesh mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.vertices = at;
            mesh.normals = normal;
            mesh.tangents = tangent;
            mesh.uv = uv;
            mesh.colors32 = colour;
            mesh.SetUVs(1, at);
            mesh.SetUVs(2, normal);
            mesh.boneWeights = weight;
            mesh.bindposes = bind;
            mesh.subMeshCount = parts.Length;
            for (int s = 0; s < parts.Length; s++) mesh.SetTriangles(parts[s], s, false);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        // ---------------------------------------------------------------- colours

        /// <summary>Cloth, skin and hair for a child of this seed. Children with the same look and dyes share them. Null when the cloth cannot be drawn.</summary>
        internal static Material[] Materials(Kid kid, int seed)
        {
            bool own = kid.Look.Person != null;
            int set = own ? 0 : LookKidsRules.SetOf(seed), shade = own ? 0 : LookKidsRules.ShadeOf(seed);
            if (kid.Cloths[set] == null) kid.Cloths[set] = LookWardrobe.KidCloth(kid.Look, kid.Slots, set);
            if (kid.Cloths[set] == null) return null;
            if (kid.Skins[shade] == null)
            {
                float k = Tones[shade];
                Material m = new Material(_skin) { name = "Look child skin " + kid.Look.Name, hideFlags = HideFlags.DontSave };
                m.SetTexture("_BaseMap", kid.Picture);
                m.SetTexture("_PoreN", LookMats.Map("Leather", "N"));
                m.SetVector("_Tone", new Vector4(k, k, k, 1f));
                m.SetFloat("_Face", 1f);
                // A child's skin is fine: the pores are smaller than on a grown-up.
                m.SetFloat("_Pores", 30f);
                m.SetFloat("_Lift", 0.92f);
                kid.Skins[shade] = m;
            }
            if (kid.Hairs[shade] == null)
            {
                float k = HairTones[shade];
                Material m = new Material(_hair) { name = "Look child hair " + kid.Look.Name, hideFlags = HideFlags.DontSave };
                m.SetVector("_Tone", new Vector4(kid.Hair.r * k, kid.Hair.g * k, kid.Hair.b * k, 1f));
                kid.Hairs[shade] = m;
            }
            return new[] { kid.Cloths[set], kid.Skins[shade], kid.Hairs[shade] };
        }

        // ---------------------------------------------------------------- pictures

        /// <summary>
        /// Debug: every child and Luma twice in a row four metres in front of the player, once standing (it waves) and once walking on the
        /// spot. A second call takes them away again.
        /// </summary>
        public static string Row()
        {
            if (_row != null)
            {
                UnityEngine.Object.Destroy(_row);
                _row = null;
                return "The row of children is gone again.";
            }
            if (Game.Player == null) return "No player yet.";
            Transform who = Game.Player.transform;
            Vector3 ahead = Game.Cam != null ? Game.Cam.FlatForward : MathUtil.Flat(who.forward);
            ahead = ahead.sqrMagnitude < 0.01f ? Vector3.forward : ahead.normalized;
            Vector3 right = new Vector3(ahead.z, 0f, -ahead.x);
            _row = new GameObject("Look children row");
            int dressed = 0, all = LookKidsRules.Everyone.Length * 2;
            for (int i = 0; i < all; i++)
            {
                KidLook look = LookKidsRules.Everyone[i / 2];
                bool walks = (i & 1) == 1;
                Appearance a = look == LookKidsRules.Luma ? Appearance.Luma() : Appearance.Child(new System.Random(40 + i));
                a.Female = look.Girl;
                a.Height = look.Rig;
                GameObject go = new GameObject("Row " + look.Name + (walks ? " walking" : " standing"));
                go.transform.SetParent(_row.transform, false);
                Vector3 at = PedManager.Ground(who.position + ahead * 4f + right * ((i - (all - 1) * 0.5f) * 0.8f));
                go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, MathUtil.YawOf(-ahead) + (walks ? 55f : 0f), 0f));
                HumanoidRig rig = HumanoidRig.Build(go, a, BodyFactory.AmbientDetail);
                HumanoidAnimator anim = go.AddComponent<HumanoidAnimator>();
                anim.Rig = rig;
                if (LookKidBody.Dress(go, rig, anim, look)) dressed++;
                if (walks) anim.Velocity = go.transform.forward * 1f;
                else anim.Greet();
            }
            return dressed + " of " + all + " children wear their new look" + (LookMats.On ? "." : " (the look is off).") + " Call it again to remove them.";
        }

        /// <summary>Debug: brings the player to the nearest real child of the town and says how many there are.</summary>
        public static string Go()
        {
            if (Game.Player == null || Game.Root == null) return "No player yet.";
            NpcController best = null;
            float near = float.MaxValue;
            int count = 0, dressed = 0;
            foreach (NpcController n in NpcController.All)
            {
                if (n == null || n.Rig == null || !n.isActiveAndEnabled || (n.Rig.Look.Age != AgeClass.Child && LookKidsRules.Named(n.DisplayName) == null)) continue;
                LookKidBody body;
                count++;
                if (n.TryGetComponent(out body)) dressed++;
                float d = (n.transform.position - Game.Player.transform.position).sqrMagnitude;
                if (d >= near) continue;
                near = d;
                best = n;
            }
            if (best == null) return "No child is out right now. Walk on for a moment, or call LookKids.Row().";
            // In front of the child, looking at it.
            if (Game.Cam != null) Game.Cam.Yaw = MathUtil.YawOf(-best.transform.forward);
            Game.Root.TeleportPlayer(best.transform.position + best.transform.forward * 2.4f);
            return count + " children are out, " + dressed + " of them in their new look. The nearest was " + Mathf.Sqrt(near).ToString("0") + " m away.";
        }
    }
}
