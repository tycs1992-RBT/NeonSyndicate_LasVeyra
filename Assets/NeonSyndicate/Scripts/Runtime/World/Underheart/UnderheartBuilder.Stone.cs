using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Dresses every cell of the Underheart in carved stone: pillars and vault ribs, plinth and cornice, door frames,
    /// niches, crystal veins, floor bands and hanging crystal lamps, placed by the pure UnderheartStonePlan and joined
    /// into one mesh per cell and material. Nothing here has collision and no real light is added. With the look off
    /// (or the kit files missing) nothing is built and the old rooms stay as they were.
    /// </summary>
    public sealed partial class UnderheartBuilder
    {
        /// <summary>How many kit pieces the stone dressing placed.</summary>
        public int StonePieces { get; private set; }

        /// <summary>True when the stone dressing is built in this session.</summary>
        public bool StoneOn { get { return UnderheartStone.Ready(); } }

        private UhStoneStyle StyleOfGroup(string group)
        {
            return UnderheartStonePlan.StyleOf(group, group == GroupEntrance ? UhTheme.Service : UhTheme.Portal);
        }

        /// <summary>
        /// What a plain block is made of in the stone look: poured concrete, white tile and marble become the region's own
        /// stone, and a glowing plate becomes a light that follows the eye (in these dark halls it burned as a white hole).
        /// </summary>
        private Material Cut(Material m)
        {
            if (m == null || !StoneOn) return m;
            if (m.name.StartsWith("Emissive ", System.StringComparison.Ordinal)) return UnderheartStone.Soft(m) ?? m;
            if (m != Mats.UhConcrete && m != Mats.UhConcreteFloor && m != Mats.UhTile && m != Mats.UhMarble) return m;
            return UnderheartStone.Block(StyleOfGroup(_group) ?? UnderheartStonePlan.Style(0)) ?? m;
        }

        /// <summary>The wall (0), floor (1) or ceiling (2) of a cell in its region's stone, or null to keep the old one.</summary>
        private Material StoneShell(UhCell c, int face)
        {
            if (!StoneOn) return null;
            return UnderheartStone.Shell(UnderheartStonePlan.StyleOf(c.Region, c.Theme), face);
        }

        /// <summary>Painted floor lines: with the stone look they are a dark inlay band, hazard stripes stay only at machines.</summary>
        private Material StripeMat
        {
            get
            {
                Material m = StoneOn ? UnderheartStone.Part(StyleOfGroup(_group) ?? UnderheartStonePlan.Style(0), "back") : null;
                return m != null ? m : Mats.UhStripes;
            }
        }

        /// <summary>Builds the stone of every cell (once, after rooms, props and lights exist).</summary>
        public void DressStone()
        {
            if (!StoneOn) return;
            Dictionary<int, List<UhStonePlace>> lamps = new Dictionary<int, List<UhStonePlace>>();
            foreach (LightRef l in Lights)
            {
                if (l == null || l.Light == null || l.WindowLit) continue;
                Vector3 p = Root.InverseTransformPoint(l.World);
                int index = L.CellAt(p.x, p.z, p.y, 0f);
                if (index < 0 || index >= L.Cells.Count) continue;
                List<UhStonePlace> hung = UnderheartStonePlan.Lamp(L.Cells[index], p);
                if (hung.Count == 0) continue;
                List<UhStonePlace> list;
                if (!lamps.TryGetValue(index, out list)) { list = new List<UhStonePlace>(); lamps[index] = list; }
                // Lights closer than 2.5 m share one lamp.
                bool close = false;
                foreach (UhStonePlace q in list) if (q.Part == UhStonePart.Lamp && (q.Pos - hung[0].Pos).sqrMagnitude < 6.25f) close = true;
                if (!close) list.AddRange(hung);
            }
            foreach (UhCell c in L.Cells)
            {
                UhStoneStyle s = UnderheartStonePlan.StyleOf(c.Region, c.Theme);
                if (s == null) continue;
                List<UhStoneRect> keep = new List<UhStoneRect>();
                foreach (UhHazard h in L.Hazards)
                    if (h.Cell == c.Index && h.Kind != UhHazardKind.Warm) keep.Add(new UhStoneRect { X0 = h.X0, Z0 = h.Z0, X1 = h.X1, Z1 = h.Z1 });
                List<UhStonePlace> places = UnderheartStonePlan.Plan(c, UnderheartStonePlan.Openings(c, L.Portals), s, keep);
                List<UhStonePlace> hung;
                if (lamps.TryGetValue(c.Index, out hung)) places.AddRange(hung);
                if (places.Count > 0) StoneCell(c, s, places);
            }
            Log.Info("UNDERHEART_04E stone: " + StonePieces + " pieces.");
        }

        private static bool SmallPart(UhStonePart p) { return p == UhStonePart.Plinth || p == UhStonePart.Border || p == UhStonePart.Line || p == UhStonePart.Chain; }

        private void StoneCell(UhCell c, UhStoneStyle s, List<UhStonePlace> places)
        {
            Dictionary<string, List<CombineInstance>> near = new Dictionary<string, List<CombineInstance>>(), far = new Dictionary<string, List<CombineInstance>>();
            int pieces = 0, triangles = 0;
            for (int i = 0; i < places.Count; i++)
            {
                UhStonePlace p = places[i];
                LookPart part = LookKit.Get(UnderheartStonePlan.PartName(p.Part, s.Family));
                if (part == null || part.Levels == null || part.Levels.Length == 0) continue;
                Matrix4x4 m = Matrix4x4.TRS(p.Pos, Quaternion.Euler(-p.Pitch, p.Yaw, 0f), p.Scale);
                triangles += Collect(near, part, 0, s, m);
                if (!SmallPart(p.Part)) Collect(far, part, part.Levels.Length - 1, s, m);
                pieces++;
            }
            if (pieces == 0) return;
            string group = GroupOf(c);
            GameObject root = new GameObject("Underheart stone / " + c.Id);
            root.transform.SetParent(Group(group), false);
            List<Renderer> nearR = Join(root.transform, "near", near, s), farR = Join(root.transform, "far", far, s);
            if (nearR.Count > 0 && farR.Count > 0)
            {
                LODGroup lod = root.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.22f, nearR.ToArray()), new LOD(0.012f, farR.ToArray()) });
                lod.RecalculateBounds();
            }
            StonePieces += pieces;
            RendererCount += nearR.Count;
            TriangleCount += triangles;
            UnderheartStone.Note(group, 1, pieces, triangles, nearR.Count);
        }

        /// <summary>Adds the slots of one level of a part that this region shows; answers with their triangles.</summary>
        private static int Collect(Dictionary<string, List<CombineInstance>> into, LookPart part, int level, UhStoneStyle s, Matrix4x4 m)
        {
            Mesh mesh = part.Levels[level];
            string[] slots = part.Slots[level];
            int triangles = 0;
            for (int i = 0; mesh != null && i < slots.Length; i++)
            {
                if (UnderheartStone.Part(s, slots[i]) == null) continue;
                List<CombineInstance> list;
                if (!into.TryGetValue(slots[i], out list)) { list = new List<CombineInstance>(); into[slots[i]] = list; }
                list.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = m });
                triangles += (int)(mesh.GetIndexCount(i) / 3);
            }
            return triangles;
        }

        private List<Renderer> Join(Transform parent, string level, Dictionary<string, List<CombineInstance>> slots, UhStoneStyle s)
        {
            List<Renderer> made = new List<Renderer>();
            foreach (KeyValuePair<string, List<CombineInstance>> kv in slots)
            {
                Material mat = UnderheartStone.Part(s, kv.Key);
                if (mat == null || kv.Value.Count == 0) continue;
                Mesh mesh = LookJoin.Pieces("Underheart stone " + s.Region + " " + kv.Key + " " + level, kv.Value);
                if (mesh == null || mesh.vertexCount == 0) continue;
                OwnedMeshes.Add(mesh);
                GameObject go = Shapes.MeshObject(kv.Key + " " + level, mesh, new[] { mat }, parent, false);
                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                made.Add(mr);
            }
            return made;
        }

        /// <summary>
        /// A sign in this world: a carved stone tablet (hung wood in the Lantern Refuge) with the old board's meaning in the
        /// Underheart's own words. With the look off it is the old painted board, word for word.
        /// </summary>
        public void StoneSign(string text, Vector3 at, float yaw, float width, float charSize, Color color)
        {
            UhStoneStyle s = StoneOn ? (StyleOfGroup(_group) ?? UnderheartStonePlan.Style(0)) : null;
            LookPart part = s != null ? LookKit.Get("under_sign") : null;
            Font font = (s != null ? UIHead.Font : null) ?? Mats.UIFont;
            // Pale cut stone with dark letters sunk into it; the Lantern Refuge keeps its hung wood and its gold.
            Material plate = s != null && s.Index != 1 ? LookMats.Masonry() : null;
            if (part == null || part.Levels == null || part.Levels.Length == 0 || font == null) { Sign(text, at, yaw, width, charSize, color); return; }
            NoteSign(at, yaw, width);
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            string[] slots = part.Slots[0];
            Material[] mats = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++) mats[i] = plate != null && slots[i] != "crystal" && slots[i] != "metal" ? plate : UnderheartStone.Part(s, slots[i]) ?? UnderheartStone.Part(s, "stone");
            GameObject board = Shapes.MeshObject("Underheart sign stone", part.Levels[0], mats, Group(_group), false);
            board.transform.localPosition = at - q * new Vector3(0f, 0f, 0.03f);
            board.transform.localRotation = q;
            board.transform.localScale = new Vector3(width + 0.3f, charSize * 9f + 0.3f, 1f);
            GameObject go = new GameObject("Underheart sign / " + text);
            go.transform.SetParent(Group(_group), false);
            go.transform.localPosition = at;
            go.transform.localRotation = q * Quaternion.Euler(0f, 180f, 0f);
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.text = UnderheartStonePlan.Words(text);
            tm.fontSize = 64;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = plate != null ? new Color(0.012f, 0.008f, 0.005f) : UnderheartStone.Inlay(s);
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = LookMats.Text(font);
            // Long names are cut smaller: letters never stand out over the tablet.
            float words = mr.localBounds.size.x;
            if (words > width - 0.1f && words > 0.01f) tm.characterSize = charSize * Mathf.Max(0.35f, (width - 0.1f) / words);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            RendererCount += 2;
        }

        /// <summary>The colour of a lamp in the stone look: most of its region's colour, at the old brightness.</summary>
        private Color StoneLamp(Color lamp)
        {
            UhStoneStyle s = StoneOn ? StyleOfGroup(_group) : null;
            if (s == null) return lamp;
            float top = Mathf.Max(lamp.r, Mathf.Max(lamp.g, lamp.b));
            return Color.Lerp(lamp, UnderheartStone.Light(s) * top, 0.65f);
        }
    }
}
