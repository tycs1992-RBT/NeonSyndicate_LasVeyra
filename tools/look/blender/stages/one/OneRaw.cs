using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using System.Text; using NeonSyndicate; using UnityEngine;
/// OneRaw.exe outFolder: for each of the five pets writes raw_one_ARCHETYPE.bin, his plain body on the skeleton of the one body (OneBodyRig: his 47 bones, a jaw, two wings, a tail) in the format of
/// PetRaw.cs (stage_raw.read reads it, slots are all 0), and poses_ARCHETYPE.bin: int poses, int bones, then per pose int length, name, bones * 12 float (rows of a 3 by 4 matrix, game axes: rest pose to pose).
public static class OneRaw
{
    static string[] _folders;
    static Assembly Find(object s, ResolveEventArgs e) { string n = new AssemblyName(e.Name).Name + ".dll"; foreach (string f in _folders) { string p = Path.Combine(f, n); if (File.Exists(p)) return Assembly.LoadFrom(p); } return null; }
    public static int Main(string[] a)
    {
        _folders = File.ReadAllLines("C:/games/NeonSyndicate_LookRevamp/Builds/LookTools/run5/otest/folders.txt").Where(x => x.Trim().Length > 0).ToArray();
        AppDomain.CurrentDomain.AssemblyResolve += Find; return Go(a[0]);
    }
    static void Text(BinaryWriter w, string t) { byte[] b = Encoding.UTF8.GetBytes(t); w.Write(b.Length); w.Write(b); }
    static int Go(string folder)
    {
        CultureInfo c = CultureInfo.InvariantCulture; Appearance look = Appearance.Malik(); RigLayout rig = RigLayout.From(look); BodyData d = BodyBuilder.Build(look, rig, 2);
        foreach (string key in new[] { BondIds.QuartzGuide, BondIds.AshWarden, BondIds.StormSkimmer, BondIds.NeonJackal, BondIds.VioletWyvern })
        {
            Vector3[] local = OneBodyRig.Local(key, rig), at = OneBodyRig.Rest(key, rig); int n = OneBodyRig.Count;
            using (BinaryWriter w = new BinaryWriter(File.Create(Path.Combine(folder, "raw_one_" + key + ".bin"))))
            {
                w.Write(d.Vertices.Count); w.Write(d.Triangles.Count / 3); w.Write(n);
                for (int i = 0; i < d.Vertices.Count; i++)
                {
                    BoneWeight b = d.Weights[i]; Vector3 p = d.Vertices[i];
                    p += (at[b.boneIndex0] - rig.World[b.boneIndex0]) * b.weight0 + (at[b.boneIndex1] - rig.World[b.boneIndex1]) * b.weight1 + (at[b.boneIndex2] - rig.World[b.boneIndex2]) * b.weight2 + (at[b.boneIndex3] - rig.World[b.boneIndex3]) * b.weight3;
                    w.Write(p.x); w.Write(p.y); w.Write(p.z);
                }
                foreach (Vector2 v in d.Palette) { w.Write(v.x); w.Write(v.y); }
                foreach (Vector2 v in d.Palette) w.Write(0);
                foreach (BoneWeight b in d.Weights) { w.Write(b.boneIndex0); w.Write(b.boneIndex1); w.Write(b.boneIndex2); w.Write(b.boneIndex3); }
                foreach (BoneWeight b in d.Weights) { w.Write(b.weight0); w.Write(b.weight1); w.Write(b.weight2); w.Write(b.weight3); }
                foreach (int t in d.Triangles) w.Write(t);
                for (int i = 0; i < n; i++) { w.Write(OneBodyRig.Parent[i]); w.Write(at[i].x); w.Write(at[i].y); w.Write(at[i].z); Text(w, OneBodyRig.Names[i]); }
            }
            List<string> names = new List<string>(); List<Matrix4x4[]> all = new List<Matrix4x4[]>();
            Pose(names, all, "stand", rig, local, at, p => p, new OneBodyMove { WaveSize = .3f }, 60);
            Pose(names, all, "ready", rig, local, at, p => { p.Ready = 1f; return p; }, new OneBodyMove { WaveSize = .3f, Open = .25f }, 60);
            Pose(names, all, "run", rig, local, at, p => { p.Velocity = new Vector3(0f, 0f, 7f); return p; }, new OneBodyMove { WaveSize = .8f, Lift = 20f }, 100);
            Pose(names, all, "punch", rig, local, at, p => { p.Ready = 1f; p.AttackT = .42f; p.AttackAnim = MeleeAnim.Jab; return p; }, new OneBodyMove { WaveSize = .3f, Open = .5f, Jaw = .6f }, 60);
            Pose(names, all, "aim", rig, local, at, p => { p.Aiming = true; p.Ready = 1f; return p; }, new OneBodyMove { WaveSize = .3f, Open = .3f }, 60);
            Pose(names, all, "hover", rig, local, at, p => { p.Grounded = false; p.Travel = TravelPose.Hover; p.TravelBlend = 1f; return p; }, new OneBodyMove { Open = 1f, Beat = 1.2f, BeatSize = 1f, WaveSize = .6f }, 60);
            Pose(names, all, "fly", rig, local, at, p => { p.Grounded = false; p.Travel = TravelPose.Fly; p.TravelBlend = 1f; p.TravelLean = new Vector3(70f, 0f, 0f); p.Velocity = new Vector3(0f, 0f, 25f); return p; }, new OneBodyMove { Open = 1f, Beat = 2.6f, BeatSize = .5f, Prone = 1f, WaveSize = .6f }, 60);
            Pose(names, all, "roar", rig, local, at, p => { p.Ready = 1f; return p; }, new OneBodyMove { Open = 1f, Beat = .6f, BeatSize = .6f, Jaw = 1f, WaveSize = 1f, Lift = 30f }, 60);
            using (BinaryWriter w = new BinaryWriter(File.Create(Path.Combine(folder, "poses_" + key + ".bin"))))
            {
                w.Write(names.Count); w.Write(n);
                for (int k = 0; k < names.Count; k++) { Text(w, names[k]); for (int i = 0; i < n; i++) for (int r = 0; r < 3; r++) for (int q = 0; q < 4; q++) w.Write(all[k][i][r, q]); }
            }
            Console.WriteLine(key + ": " + string.Join(" ", new[] { RigLayout.UpperArmR, RigLayout.ThighR, RigLayout.Head, OneBodyRig.Jaw, OneBodyRig.WingR, OneBodyRig.WingR + 3, OneBodyRig.Tail, OneBodyRig.Tail + 5 }.Select(i => OneBodyRig.Names[i] + "(" + at[i].x.ToString("0.00", c) + "," + at[i].y.ToString("0.00", c) + "," + at[i].z.ToString("0.00", c) + ")").ToArray()));
            // The folded and the spread wing in numbers: the highest and lowest joint, how far out and back.
            foreach (string which in new[] { "stand", "hover", "fly" }) { Matrix4x4[] m = all[names.IndexOf(which)]; Vector3 tip = m[OneBodyRig.WingR + 3].MultiplyPoint3x4(OneBodyRig.WingTip * rig.Scale), wrist = m[OneBodyRig.WingR + 2].MultiplyPoint3x4(at[OneBodyRig.WingR + 2]), tail = m[OneBodyRig.Tail + 5].MultiplyPoint3x4(OneBodyRig.TailTip * rig.Scale); Console.WriteLine("  " + which + " wing wrist " + wrist.ToString("0.00", c) + " tip " + tip.ToString("0.00", c) + " tail end " + tail.ToString("0.00", c)); }
        }
        return 0;
    }
    static void Pose(List<string> names, List<Matrix4x4[]> all, string name, RigLayout rig, Vector3[] local, Vector3[] at, Func<PoseInput, PoseInput> make, OneBodyMove move, int frames)
    {
        HumanoidPose pose = new HumanoidPose(rig); Vector3 root = Vector3.zero;
        for (int k = 0; k < frames; k++) { PoseInput p = make(PoseInput.Idle()); p.RootPosition = root; pose.Solve(ref p, 1f / 60f); root += p.Velocity / 60f; }
        int n = OneBodyRig.Count; Quaternion[] turn = new Quaternion[n]; Vector3[] scale = new Vector3[n]; Matrix4x4[] world = new Matrix4x4[n], skin = new Matrix4x4[n];
        for (int i = 0; i < n; i++) { turn[i] = i < pose.Local.Length ? pose.Local[i] : QMath.Identity; scale[i] = Vector3.one; }
        OneBodyRig.Pose(move, turn, scale);
        for (int i = 0; i < n; i++)
        {
            Matrix4x4 l = Trs(i == 0 ? pose.HipsPosition : local[i], turn[i], scale[i]); world[i] = OneBodyRig.Parent[i] < 0 ? l : world[OneBodyRig.Parent[i]] * l;
            Matrix4x4 back = Matrix4x4.identity; back.m03 = -at[i].x; back.m13 = -at[i].y; back.m23 = -at[i].z; skin[i] = world[i] * back;
        }
        names.Add(name); all.Add(skin);
    }
    static Matrix4x4 Trs(Vector3 p, Quaternion q, Vector3 s)
    {
        Vector3 x = q * Vector3.right * s.x, y = q * Vector3.up * s.y, z = q * Vector3.forward * s.z; Matrix4x4 m = Matrix4x4.identity;
        m.m00 = x.x; m.m10 = x.y; m.m20 = x.z; m.m01 = y.x; m.m11 = y.y; m.m21 = y.z; m.m02 = z.x; m.m12 = z.y; m.m22 = z.z; m.m03 = p.x; m.m13 = p.y; m.m23 = p.z; return m;
    }
}
