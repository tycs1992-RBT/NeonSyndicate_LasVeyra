using System; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection;
/// PetRaw.exe runtimeDll outFolder [today]: builds the plain body of every pet in every stage without Unity (PetStageLooks), prints its measures in metres and writes a raw file for Blender:
/// int nv nt nb | V nv*3 float (x y z of the game) | palette nv*2 float | slot nv int (0 hide 1 belly 2 crystal 3 glow 4 claw 5 accent 6 membrane 7 mouth 255 other) | bone index nv*4 int | weight nv*4 float | T nt*3 int | bones: parent int, x y z float, name length int, name
public static class PetRaw
{
    static string[] _folders;
    static Assembly Find(object s, ResolveEventArgs e) { string n = new AssemblyName(e.Name).Name + ".dll"; foreach (string f in _folders) { string p = Path.Combine(f, n); if (File.Exists(p)) return Assembly.LoadFrom(p); } return null; }
    public static int Main(string[] a)
    {
        _folders = File.ReadAllLines("C:/games/NeonSyndicate_LookRevamp/Builds/LookTools/run5/otest/folders.txt").Where(x => x.Trim().Length > 0).ToArray();
        AppDomain.CurrentDomain.AssemblyResolve += Find; return Go(a);
    }
    static object F(object o, string n) { Type t = o.GetType(); FieldInfo f = t.GetField(n); return f != null ? f.GetValue(o) : t.GetProperty(n).GetValue(o, null); }
    static float X(object v, string n) { return (float)v.GetType().GetField(n).GetValue(v); }
    static int Go(string[] a)
    {
        CultureInfo c = CultureInfo.InvariantCulture; Assembly dll = Assembly.LoadFrom(a[0]); bool today = a.Length > 2 && a[2] == "today"; string only = a.Length > 3 ? a[3] : "";
        Type fac = dll.GetType("NeonSyndicate.CompanionBodyFactory"), looks = dll.GetType("NeonSyndicate.PetStageLooks"), build = dll.GetType("NeonSyndicate.CreatureBuilder");
        foreach (string key in new[] { "quartz_guide", "ash_warden", "storm_skimmer", "neon_jackal", "violet_wyvern" })
        {
            if (only.Length > 0 && only != key) continue;
            for (int st = 0; st < (today ? 1 : 4); st++)
            {
                object body;
                if (today) body = fac.GetMethod("BuildNow").Invoke(null, new object[] { key, 11, 0, "", 1 });
                else { object look = looks.GetMethod("For").Invoke(null, new object[] { key, 11, st }); body = build.GetMethods().First(m => m.Name == "Build" && m.GetParameters().Length == 2 && m.GetParameters()[0].ParameterType.Name == "CreatureLook").Invoke(null, new object[] { look, 1 }); }
                object k = F(body, "Look"), sk = F(body, "Skeleton"), mesh = F(body, "Mesh"); IList V = (IList)F(mesh, "Vertices"), P = (IList)F(mesh, "Palette"), W = (IList)F(mesh, "Weights"), T = (IList)F(mesh, "Triangles"), names = (IList)F(sk, "Names"), par = (IList)F(sk, "Parents");
                string[] cells = { "Hide", "Belly", "Crystal", "Glow", "Claw", "Accent", "Membrane", "Mouth" }; List<int[]> cell = new List<int[]>(); foreach (string n in cells) { object v = F(k, n); Type vt = v.GetType(); cell.Add(new[] { (int)vt.GetProperty("x").GetValue(v, null), (int)vt.GetProperty("y").GetValue(v, null) }); }
                MethodInfo pal = dll.GetType("NeonSyndicate.Tex").GetMethod("PaletteUV"); List<float[]> uv = cell.Select(q => { object v = pal.Invoke(null, new object[] { q[1], q[0] }); return new[] { X(v, "x"), X(v, "y") }; }).ToList();
                float[] lo = { 9e9f, 9e9f, 9e9f }, hi = { -9e9f, -9e9f, -9e9f }; string path = Path.Combine(a[1], "raw_" + key + "_" + st + ".bin");
                using (BinaryWriter w = new BinaryWriter(File.Create(path)))
                {
                    w.Write(V.Count); w.Write(T.Count / 3); w.Write(names.Count);
                    foreach (object v in V) { float[] q = { X(v, "x"), X(v, "y"), X(v, "z") }; for (int i = 0; i < 3; i++) { w.Write(q[i]); lo[i] = Math.Min(lo[i], q[i]); hi[i] = Math.Max(hi[i], q[i]); } }
                    foreach (object v in P) { w.Write(X(v, "x")); w.Write(X(v, "y")); }
                    foreach (object v in P) { float x = X(v, "x"), y = X(v, "y"); int s = 255; for (int i = 0; i < uv.Count; i++) if (Math.Abs(uv[i][0] - x) < .004f && Math.Abs(uv[i][1] - y) < .004f) { s = i; break; } w.Write(s); }
                    foreach (object b in W) { Type bt = b.GetType(); for (int i = 0; i < 4; i++) w.Write((int)bt.GetProperty("boneIndex" + i).GetValue(b, null)); }
                    foreach (object b in W) { Type bt = b.GetType(); for (int i = 0; i < 4; i++) w.Write((float)bt.GetProperty("weight" + i).GetValue(b, null)); }
                    foreach (int t in T) w.Write(t);
                    MethodInfo mp = sk.GetType().GetMethod("ModelPosition"); for (int i = 0; i < names.Count; i++) { object v = mp.Invoke(sk, new object[] { i }); w.Write((int)par[i]); w.Write(X(v, "x")); w.Write(X(v, "y")); w.Write(X(v, "z")); byte[] nb = System.Text.Encoding.ASCII.GetBytes((string)names[i]); w.Write(nb.Length); w.Write(nb); }
                }
                Func<string, string> bone = n => { MethodInfo mp = sk.GetType().GetMethod("ModelPosition"); int i = (int)F(sk, n); if (i < 0) return "-"; object v = mp.Invoke(sk, new object[] { i }); return X(v, "y").ToString("0.00", c) + "@" + X(v, "z").ToString("0.00", c); };
                Console.WriteLine(string.Format(c, "{0} {1}: high {2:0.00} long {3:0.00} wide {4:0.00} | height {5:0.00} radius {6:0.00} | pelvis {7} chest {8} head {9} | bones {10} corners {11}", key, today ? "today" : st.ToString(), hi[1], hi[2] - lo[2], hi[0] - lo[0], (float)F(body, "Height"), (float)F(body, "Radius"), bone("Pelvis"), bone("Chest"), bone("Head"), names.Count, V.Count));
            }
        }
        return 0;
    }
}
