using System;
using System.Threading;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sorting of the field: which copy is seen, at which level of detail, and which one only throws a shadow. It takes two to
    /// five thousandths of a second whenever the camera turns, so a worker does it while the main thread goes on. The answer comes
    /// a frame later; the worker looks ten degrees past every edge of the picture, so nothing is missing at the edges meanwhile.
    /// A cut of the camera cannot wait: then the main thread sorts by itself, as it does when no worker is free.
    /// </summary>
    public sealed partial class LookField
    {
        private const int Idle = 0, Queued = 1, Running = 2, Ready = 3, Dropped = 4;

        /// <summary>One sorting: the main thread fills it, one thread reads the cells and writes the Next batches, the main thread takes them.</summary>
        private sealed class Round
        {
            public Cell[] Cells = new Cell[512];
            public Kind[] Kinds = new Kind[512];
            public int CellCount, KindCount, State, Frame;
            public readonly Plane[] Planes = new Plane[6];
            public Vector3 Eye;
            public float Quality, Shadow;
            public string Error;
        }

        private static readonly WaitCallback Work = state =>
        {
            Round r = (Round)state;
            if (Interlocked.CompareExchange(ref r.State, Running, Queued) != Queued) return;
            try { Sort(r); }
            catch (Exception e) { r.Error = e.Message; }
            Volatile.Write(ref r.State, Ready);
        };

        private Round _round = new Round();
        private bool _sorted, _alone;
        private int _sweep;

        private static Batch[] Batches(int n)
        {
            Batch[] b = new Batch[n];
            for (int i = 0; i < n; i++) { b[i] = new Batch(); b[i].Clear(); }
            return b;
        }

        private void LateUpdate()
        {
            Camera cam = Game.Cam != null && Game.Cam.Cam != null ? Game.Cam.Cam : Camera.main;
            if (cam == null || !cam.isActiveAndEnabled || _cells.Count == 0 || !LookMats.On) return;
            Transform t = cam.transform;
            Vector3 eye = t.position, look = t.forward;
            // Rooms far above the street and the halls below it have no streets to draw.
            if (eye.y > 900f || eye.y < -60f) return;
            if (Volatile.Read(ref _round.State) == Ready) Take();
            float now = Time.unscaledTime, moved = (eye - _eye).sqrMagnitude, along = Vector3.Dot(look, _look), zoom = Mathf.Abs(cam.fieldOfView - _fov);
            if (_dirty || !_sorted || now >= _next || LookFieldRules.Again(moved, along, zoom))
            {
                bool here = !_sorted || _alone || LookFieldRules.Cut(moved, along, zoom);
                int state = Volatile.Read(ref _round.State);
                // Nobody took it up within two frames (the workers are busy at the start of the game): done here.
                if (state == Queued && Time.frameCount - _round.Frame > LookFieldRules.Patience) here = true;
                if (state != Idle && here) { Reclaim(); state = Idle; }
                if (state == Idle)
                {
                    Prepare(cam, eye, look, now);
                    if (here) { Sort(_round); Take(); }
                    else
                    {
                        _round.Frame = Time.frameCount;
                        Volatile.Write(ref _round.State, Queued);
                        if (!ThreadPool.QueueUserWorkItem(Work, _round)) { _alone = true; _dirty = true; Reclaim(); }
                    }
                }
            }
            Draw();
        }

        /// <summary>Gets the running sorting back: one that has not begun is dropped, one that runs is waited for (a few thousandths of a second at most).</summary>
        private void Reclaim()
        {
            if (Interlocked.CompareExchange(ref _round.State, Dropped, Queued) == Queued) { _round = new Round(); return; }
            SpinWait spin = new SpinWait();
            while (Volatile.Read(ref _round.State) == Running) spin.SpinOnce();
            if (Volatile.Read(ref _round.State) == Ready) Take();
        }

        /// <summary>Main thread: which owners are there, a copy of the list of cells, and everything else the worker may not ask the engine for.</summary>
        private void Prepare(Camera cam, Vector3 eye, Vector3 look, float now)
        {
            _eye = eye;
            _look = look;
            _fov = cam.fieldOfView;
            _next = now + 0.5f;
            _dirty = false;
            _shadow = Mathf.Min(QualitySettings.shadowDistance, SkyMath.ShadowDistance(Settings.Graphics));
            Round r = _round;
            r.Eye = eye;
            r.Shadow = _shadow;
            r.Quality = Settings.Graphics == GraphicsPreset.Ultra ? 1.35f : Settings.Graphics == GraphicsPreset.High ? 1f : 0.7f;
            r.Error = null;
            Matrix4x4 p = Matrix4x4.Perspective(Mathf.Min(150f, cam.fieldOfView + LookFieldRules.Slack), cam.aspect, cam.nearClipPlane, cam.farClipPlane);
            GeometryUtility.CalculateFrustumPlanes(p * cam.worldToCameraMatrix, r.Planes);
            for (int i = _holders.Count - 1; i >= 0; i--)
            {
                Holder h = _holders[i];
                h.Gone = h.T == null;
                h.Here = !h.Gone && h.T.gameObject.activeInHierarchy;
                if (h.Gone) { _holderOf.Remove(h.T); _holders.RemoveAt(i); }
            }
            // Cells whose owner is gone leave the list, a few at every sorting.
            for (int i = 0; i < 48 && _cells.Count > 0; i++)
            {
                if (--_sweep < 0 || _sweep >= _cells.Count) _sweep = _cells.Count - 1;
                if (_cells[_sweep].Of != null && _cells[_sweep].Of.Gone) { _copies -= _cells[_sweep].N; _cells.RemoveAt(_sweep); }
            }
            if (r.Cells.Length < _cells.Count) r.Cells = new Cell[Mathf.NextPowerOfTwo(_cells.Count)];
            _cells.CopyTo(r.Cells);
            r.CellCount = _cells.Count;
            if (r.Kinds.Length < _all.Count) r.Kinds = new Kind[Mathf.NextPowerOfTwo(_all.Count)];
            _all.CopyTo(r.Kinds);
            r.KindCount = _all.Count;
        }

        /// <summary>The square of the distance from the eye to the box of a cell, 0 inside it.</summary>
        private static float Away(Cell cell, Vector3 eye)
        {
            float x = Mathf.Max(0f, Mathf.Max(cell.Lo.x - eye.x, eye.x - cell.Hi.x)), y = Mathf.Max(0f, Mathf.Max(cell.Lo.y - eye.y, eye.y - cell.Hi.y)), z = Mathf.Max(0f, Mathf.Max(cell.Lo.z - eye.z, eye.z - cell.Hi.z));
            return x * x + y * y + z * z;
        }

        /// <summary>Main thread: the finished sorting is what the picture shows from now on.</summary>
        private void Take()
        {
            Round r = _round;
            Volatile.Write(ref r.State, Idle);
            if (r.Error != null)
            {
                if (!_alone) Log.Warn("The field could not be sorted beside the game (" + r.Error + "), it is sorted in the frame from now on.");
                _alone = true;
                _dirty = true;
                return;
            }
            for (int i = 0; i < r.KindCount; i++)
            {
                Kind k = r.Kinds[i];
                Batch[] b = k.Seen; k.Seen = k.SeenNext; k.SeenNext = b;
                b = k.Cast; k.Cast = k.CastNext; k.CastNext = b;
                b = k.Shade; k.Shade = k.ShadeNext; k.ShadeNext = b;
            }
            _sorted = true;
        }

        /// <summary>Any thread: reads the cells of the round and writes the Next batches, plain numbers only, nothing of the engine.</summary>
        private static void Sort(Round r)
        {
            for (int i = 0; i < r.KindCount; i++)
            {
                Kind k = r.Kinds[i];
                for (int l = 0; l < k.Levels; l++) { k.SeenNext[l].Clear(); k.CastNext[l].Clear(); k.ShadeNext[l].Clear(); }
            }
            Vector3 eye = r.Eye;
            float q = r.Quality, most = r.Shadow;
            Vector3 n0 = r.Planes[0].normal, n1 = r.Planes[1].normal, n2 = r.Planes[2].normal, n3 = r.Planes[3].normal, n4 = r.Planes[4].normal;
            float d0 = r.Planes[0].distance, d1 = r.Planes[1].distance, d2 = r.Planes[2].distance, d3 = r.Planes[3].distance, d4 = r.Planes[4].distance;
            for (int c = 0; c < r.CellCount; c++)
            {
                Cell cell = r.Cells[c];
                if (cell.Of != null && !cell.Of.Here) continue;
                float far = cell.Far * q, away = Away(cell, eye);
                if (away > far * far) continue;
                Vector3 mid = (cell.Lo + cell.Hi) * 0.5f, half = cell.Hi - mid;
                int side = 2;
                for (int p = 0; p < 5; p++)
                {
                    Vector3 n = r.Planes[p].normal;
                    float w = Mathf.Abs(n.x) * half.x + Mathf.Abs(n.y) * half.y + Mathf.Abs(n.z) * half.z, d = Vector3.Dot(n, mid) + r.Planes[p].distance;
                    if (d < -w) { side = 0; break; }
                    if (d < w) side = 1;
                }
                if (side == 0 && away > most * most) continue;
                // The main thread may add a copy meanwhile: the count first, never more than this array holds.
                Item[] items = cell.Items;
                int count = Mathf.Min(cell.N, items.Length);
                for (int i = 0; i < count; i++)
                {
                    Kind k = items[i].K;
                    if (k == null) continue;
                    Vector3 v = items[i].C;
                    float x = v.x - eye.x, y = v.y - eye.y, z = v.z - eye.z, b = items[i].R, s = items[i].S * q;
                    float reach = (k.Far.Cull < 0f ? -k.Far.Cull : k.Far.Cull) * s + b, dd = x * x + y * y + z * z;
                    if (dd > reach * reach || dd < k.Far.From * k.Far.From) continue;
                    bool seen = side == 2 || (side == 1 &&
                        n0.x * v.x + n0.y * v.y + n0.z * v.z + d0 > -b && n1.x * v.x + n1.y * v.y + n1.z * v.z + d1 > -b &&
                        n2.x * v.x + n2.y * v.y + n2.z * v.z + d2 > -b && n3.x * v.x + n3.y * v.y + n3.z * v.z + d3 > -b &&
                        n4.x * v.x + n4.y * v.y + n4.z * v.z + d4 > -b);
                    float dist = Mathf.Sqrt(dd) - b * 0.7f, shade = Mathf.Min(most, k.Far.Shadow * s);
                    if (!seen && dist > shade) continue;
                    int l = dist < k.Far.Near * s ? 0 : dist < k.Far.Mid * s ? 1 : dist < k.Far.Low * s ? 2 : 3;
                    if (l >= k.Levels) l = k.Levels - 1;
                    if (seen) (dist < shade ? k.CastNext[l] : k.SeenNext[l]).Add(ref items[i]);
                    else k.ShadeNext[Mathf.Min(l + 1, k.Levels - 1)].Add(ref items[i]);
                }
            }
        }
    }
}
