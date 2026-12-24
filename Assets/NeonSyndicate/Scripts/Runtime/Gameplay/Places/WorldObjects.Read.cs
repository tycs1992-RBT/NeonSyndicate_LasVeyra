using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What he uses by hand: steles that are read and echo chests, and the map marks of a beacon that burns.</summary>
    public sealed partial class WorldObjects
    {
        private const float TextSeconds = 20f, TextAway = 5f;

        private WorldThing _reading;
        private float _readFrom;
        private string _title = "", _text = "";
        private readonly List<WorldThing> _marks = new List<WorldThing>(64);
        private bool _marksDirty = true;

        // ================================================================== the prompt

        private void MakePrompt(WorldObject b)
        {
            Interactable it = Interactable.Create("Use", b.transform.position, 2f, "", () => Use(b), b.transform);
            it.DynamicPrompt = () => Words(b.Of);
            it.Condition = () => b.Of != null && Usable(b.Of) && !CombatDirector.InCombat;
            b.Prompt = it;
        }

        private static bool Usable(WorldThing t)
        {
            return t.Kind == ObjKind.Stele || (t.Kind == ObjKind.EchoChest && !t.Open && t.HeldBy == null);
        }

        private string Words(WorldThing t)
        {
            if (t == null) return "";
            if (t.Kind == ObjKind.EchoChest) return "Press E to open the echo chest";
            return t == _reading ? "Press E to step back" : "Press E to read the stele";
        }

        private void Use(WorldObject b)
        {
            WorldThing t = b.Of;
            if (t == null || !Usable(t)) return;
            if (t.Kind == ObjKind.EchoChest)
            {
                Tell(Struck, t.Spot);
                Open(t, t.Spot.Family);
                if (Game.Root != null) Game.Root.Autosave();
                return;
            }
            if (_reading == t) { CloseText(); return; }
            int n = SteleText.Of(t.Spot);
            _reading = t;
            _readFrom = Time.unscaledTime;
            _title = SteleText.Title(n);
            _text = SteleText.Text(n);
            BattleSave book = PlaceSystem.Book;
            bool first = (book.Steles & (1 << n)) == 0;
            book.Steles |= 1 << n;
            if (!t.Open) Open(t, t.Spot.Family);
            else ObjectSounds.Open(ObjKind.Stele, t.Spot.Family, t.Middle);
            if (first) Artifacts.Told("Steles", SteleText.Read(book.Steles));
        }

        // ================================================================== the words of a stele

        private void TickText(Vector3 me)
        {
            if (_reading == null) return;
            if (Time.unscaledTime - _readFrom > TextSeconds || Vector3.Distance(me, _reading.Spot.At) > TextAway || CombatDirector.InCombat) CloseText();
        }

        private void CloseText() { _reading = null; }

        private void DrawText(float w, float h)
        {
            if (_reading == null) return;
            float age = Time.unscaledTime - _readFrom, a = Mathf.Clamp01(age * 3f) * Mathf.Clamp01(TextSeconds - age);
            Color light = CrystalUi.Family(_reading.Spot.Family);
            float wide = 720f, tall = 178f;
            Rect r = new Rect(w * 0.5f - wide * 0.5f, h * 0.60f, wide, tall);
            CrystalUi.Panel(r, light, a);
            CrystalUi.Head(new Rect(r.x + 28f, r.y + 16f, wide - 56f, 34f), _title, 26, new Color(light.r, light.g, light.b, a), TextAnchor.MiddleLeft);
            UIKit.Text(new Rect(r.x + 28f, r.y + 54f, wide - 56f, tall - 70f), _text, 20, new Color(0.93f, 0.95f, 1f, a), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }

        // ================================================================== beacons

        /// <summary>Dots on the pause map for every thing near a beacon that burns, until it was opened.</summary>
        private void DrawMap(MapContext ctx)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_marksDirty) FindMarks();
            for (int i = 0; i < _marks.Count; i++)
            {
                WorldThing t = _marks[i];
                if (t.Open && t.Kind != ObjKind.DeadBeacon) continue;
                Vector2 s = ctx.ToScreen(t.Spot.At);
                if (s.x < 0f || s.y < 0f || s.x > ctx.Local.width || s.y > ctx.Local.height) continue;
                float size = t.Kind == ObjKind.DeadBeacon ? 20f : 14f;
                PageIcons.Crystal(PageIcons.Around(s, size), t.Spot.Family, t.Kind == ObjKind.DeadBeacon ? 1f : 0.85f);
            }
        }

        private void FindMarks()
        {
            _marksDirty = false;
            _marks.Clear();
            float far = WorldObjectTable.BeaconSees * WorldObjectTable.BeaconSees;
            for (int i = 0; i < _all.Count; i++)
            {
                WorldThing t = _all[i];
                if (t.Place >= 0 || t.Veil || t.Hidden || (t.Open && t.Kind != ObjKind.DeadBeacon) || t.HeldBy != null) continue;
                for (int k = 0; k < _all.Count; k++)
                {
                    WorldThing beacon = _all[k];
                    if (beacon.Kind != ObjKind.DeadBeacon || !beacon.Open || beacon.Place >= 0) continue;
                    if (MathUtil.FlatSqrDistance(beacon.Spot.At, t.Spot.At) > far) continue;
                    _marks.Add(t);
                    break;
                }
            }
        }

        /// <summary>
        /// Names everything near a point that one walks past: shut chests, nodes inside boulders and what stands only in the
        /// Veil, each with the colour of its family. The Veil Compass puts them on the map for a while.
        /// </summary>
        public void EachHidden(Vector3 at, float radius, Action<Vector3, Color> show)
        {
            if (show == null) return;
            for (int i = 0; i < _all.Count; i++)
            {
                WorldThing t = _all[i];
                if (t.Open || MathUtil.FlatSqrDistance(t.Spot.At, at) > radius * radius) continue;
                if (t.Kind == ObjKind.EchoChest || t.Hidden || (t.Veil && t.To == null)) show(t.Spot.At, BattleFx.Tint(t.Spot.Family));
            }
        }
    }
}
