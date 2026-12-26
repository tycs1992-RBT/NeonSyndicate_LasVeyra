using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Shows the pet effects without a fight, so pictures can be taken.</summary>
    public static partial class PetFx
    {
        private struct Later
        {
            public float Wait;
            public int What, Pet, Stage;
            public WarFamily Family;
            public Vector3 A, B, Dir;
            public float Size;
        }

        private static readonly List<Later> _later = new List<Later>(32);
        private static GameObject _debugAnchor;
        private static bool _debugAura;
        private static readonly float[] StageSize = { 1f, 1f, 1.4f, 1.8f };
        private static readonly float[] TagSeconds = { 1.5f, 5f, 0.8f, 2f, 1.5f };

        private static void ResetDebug()
        {
            _later.Clear();
            Kill(_debugAnchor);
            _debugAnchor = null;
            _debugAura = false;
        }

        /// <summary>Pieces, lanterns and rings alive, and how many found no place: one line for the debug page.</summary>
        public static string DebugCounts()
        {
            int tris = 0;
            for (int i = 0; i < Cap; i++)
            {
                Piece p = _pieces[i];
                if (p != null && p.Live && p.Shown && p.Filter != null && p.Filter.sharedMesh != null) tris += (int)(p.Filter.sharedMesh.GetIndexCount(0) / 3);
            }
            return "Pet effects: " + _live + " pieces, " + tris + " triangles, " + _dropped + " dropped";
        }

        /// <summary>
        /// 0 Own, 1 Far with its landing, 2 Tag with one link, 3 Spark (small and big), 4 the four signs, 5 Fold, the lantern
        /// and Unfold, 6 Aura (each call turns it on or off), 4 m in front of the player. Pet or family -1 shows all side by side.
        /// </summary>
        public static void DebugShow(int what, int pet, int family, int stage)
        {
            Vector3 origin = Vector3.zero, fwd = Vector3.forward;
            Transform player = Game.Player != null ? Game.Player.transform : null;
            if (player != null) { origin = player.position; fwd = Flat(player.forward); }
            else if (Camera.main != null) { origin = Camera.main.transform.position + Vector3.down * 1.6f; fwd = Flat(Camera.main.transform.forward); }
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            int st = Mathf.Clamp(stage, 0, 3);
            float size = StageSize[st];
            if (what == 6)
            {
                if (player == null) return;
                _debugAura = !_debugAura;
                Aura(player, (WarFamily)(family < 0 ? 0 : family & 3), 12f, _debugAura);
                return;
            }
            int p0 = pet < 0 ? 0 : Mathf.Clamp(pet, 0, 4), p1 = pet < 0 ? 4 : p0, f0 = family < 0 ? 0 : family & 3, f1 = family < 0 ? 3 : f0;
            // Signs, sparks and folding do not depend on the pet: one column per heart is enough.
            if (what >= 3) p1 = p0;
            int columns = (p1 - p0 + 1) * (f1 - f0 + 1), column = 0;
            float step = (what == 2 ? 9f : what == 4 ? 3f : 4.5f) * size;
            for (int p = p0; p <= p1; p++)
                for (int fi = f0; fi <= f1; fi++)
                {
                    WarFamily f = (WarFamily)fi;
                    Vector3 normal;
                    Vector3 spot = BattleFx.Ground(origin + fwd * (4f + (what == 2 ? 3f * size : 0f)) + right * ((column - (columns - 1) * 0.5f) * step), out normal);
                    column++;
                    Vector3 chest = spot + Vector3.up * 1.0f, mouth = spot - fwd * 4f + Vector3.up * 1.2f + right * 1.5f;
                    switch (what)
                    {
                        case 0:
                            Own(p, f, st, spot, chest, fwd, size);
                            break;
                        case 1:
                            Far(p, f, st, mouth, chest, 0.5f, size);
                            _later.Add(new Later { Wait = 0.5f, What = 1, Pet = p, Stage = st, Family = f, A = chest, Dir = fwd, Size = size });
                            break;
                        case 2:
                            Tag(p, f, st, spot - right * 2f, spot, fwd, size, TagSeconds[p]);
                            if (p >= 2) _later.Add(new Later { Wait = 0.3f, What = 2, Pet = p, Family = f, A = chest, B = chest + fwd * 4f + right * 2f, Size = size });
                            break;
                        case 3:
                            Spark(f, mouth, chest, false);
                            _later.Add(new Later { Wait = 0.8f, What = 3, Family = f, A = mouth, B = chest });
                            break;
                        case 4:
                            for (int s = 0; s < 4; s++) Sign(s, f, spot + Vector3.up * (1.2f + s * 0.75f * size), size);
                            break;
                        default:
                            {
                                float h = st == 0 ? 0.33f : st == 1 ? 1.0f : st == 2 ? 1.8f : 3.0f;
                                Vector3 shoulder = spot + Vector3.up * 1.5f - fwd * 1.5f;
                                Fold(spot + Vector3.up * (h * 0.5f), shoulder, f, h, 0.5f);
                                if (columns == 1)
                                {
                                    if (_debugAnchor == null) _debugAnchor = new GameObject("Pet effects debug shoulder");
                                    _debugAnchor.transform.position = shoulder;
                                    _later.Add(new Later { Wait = 0.5f, What = 4, Family = f });
                                    _later.Add(new Later { Wait = 2.0f, What = 5, Family = f });
                                }
                                _later.Add(new Later { Wait = 2.0f, What = 6, Family = f, A = shoulder, B = spot, Size = h });
                            }
                            break;
                    }
                }
        }

        private static void StepDebug(float dt)
        {
            for (int i = _later.Count - 1; i >= 0; i--)
            {
                Later l = _later[i];
                l.Wait -= dt;
                if (l.Wait > 0f) { _later[i] = l; continue; }
                _later.RemoveAt(i);
                switch (l.What)
                {
                    case 1: FarLand(l.Pet, l.Family, l.Stage, l.A, l.Dir, l.Size); break;
                    case 2: TagLink(l.Pet, l.Family, l.A, l.B, l.Size, l.Pet == 2 ? 0.8f : l.Pet == 3 ? 0.5f : 0.6f); break;
                    case 3: Spark(l.Family, l.A, l.B, true); break;
                    case 4: if (_debugAnchor != null) Lantern(_debugAnchor.transform, l.Family, true); break;
                    case 5: if (_debugAnchor != null) Lantern(_debugAnchor.transform, l.Family, false); break;
                    default: Unfold(l.A, l.B, l.Family, l.Size, 0.6f); break;
                }
            }
        }
    }
}
