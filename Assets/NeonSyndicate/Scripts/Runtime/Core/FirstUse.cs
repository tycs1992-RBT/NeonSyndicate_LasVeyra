using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The first time a hand move, an effect or a sound is used, the engine has to translate its code, build its mesh and compute
    /// its samples: up to a thirtieth of a second in that one frame, a stumble in the first fight. This does it beforehand, a
    /// little in every frame from the loading screen on, very little while he walks about and nothing while he fights. It ends by
    /// itself when everything is ready.
    /// </summary>
    public sealed class FirstUse : MonoBehaviour
    {
        private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private readonly List<Type> _types = new List<Type>();
        private readonly List<MethodBase> _methods = new List<MethodBase>();
        private readonly Stopwatch _watch = new Stopwatch();
        private int _type, _method, _thing = -3, _wait;

        /// <summary>What was made ready so far, for the debug page and the tests: methods, meshes and sounds, and the time it took.</summary>
        public static int Methods, Things;
        public static float Spent;
        public static bool Finished;

        public static void ResetStatics()
        {
            Methods = Things = 0;
            Spent = 0f;
            Finished = false;
        }

        /// <summary>Starts the work on this object (the battle effects ask for it when the game loads).</summary>
        public static void Begin(GameObject host)
        {
            if (host == null || host.GetComponent<FirstUse>() != null) return;
            ResetStatics();
            host.AddComponent<FirstUse>();
        }

        private void Awake()
        {
            try
            {
                foreach (Type t in typeof(FirstUse).Assembly.GetTypes())
                {
                    if (t.IsInterface || t.IsEnum || t.ContainsGenericParameters || t.FullName == null) continue;
                    string name = t.Namespace == null ? t.FullName : t.FullName.Substring(t.Namespace.Length + 1);
                    if (FirstUseRules.Wanted(name)) _types.Add(t);
                }
            }
            catch (Exception e) { Log.Warn("First use: the list of the fight could not be read (" + e.Message + ")."); }
        }

        private void Update()
        {
            float most = FirstUseRules.Budget(Game.IsPlaying, CombatDirector.InCombat);
            if (most <= 0f) return;
            _watch.Restart();
            bool more = false;
            // The heavy things first, several in a frame while nothing moves; while he walks one now and then.
            if (_wait > 0) _wait--;
            else if (NextThing())
            {
                more = true;
                if (Game.IsPlaying) _wait = FirstUseRules.WalkGap;
                else while (_watch.Elapsed.TotalMilliseconds < most && NextThing()) { }
            }
            while (_watch.Elapsed.TotalMilliseconds < most && NextMethod()) more = true;
            Spent += (float)_watch.Elapsed.TotalMilliseconds;
            if (more || _wait > 0 || _type < _types.Count) return;
            Finished = true;
            Log.Info("First use: " + Methods + " methods and " + Things + " meshes and sounds of the fight are ready (" + Spent.ToString("0") + " ms, spread out).");
            Destroy(this);
        }

        /// <summary>Translates one method now. False when none is left.</summary>
        private bool NextMethod()
        {
            while (_method >= _methods.Count)
            {
                if (_type >= _types.Count) return false;
                _methods.Clear();
                _method = 0;
                Type t = _types[_type++];
                try
                {
                    _methods.AddRange(t.GetMethods(All));
                    _methods.AddRange(t.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly));
                }
                catch (Exception e) { Log.Warn("First use: " + t.Name + " (" + e.Message + ")."); }
            }
            MethodBase m = _methods[_method++];
            if (m.IsAbstract || m.ContainsGenericParameters || (m.Attributes & MethodAttributes.PinvokeImpl) != 0
                || (m.GetMethodImplementationFlags() & (MethodImplAttributes.InternalCall | MethodImplAttributes.Runtime | MethodImplAttributes.Native)) != 0) return true;
            // Asking for its address makes the runtime translate it.
            try { m.MethodHandle.GetFunctionPointer(); Methods++; }
            catch (Exception) { }
            return true;
        }

        private const int GloveParts = 6, GloveLevels = 3, CrewPieces = 2;

        /// <summary>One part of the gauntlets of a family, so that changing the pair in front waits for nothing.</summary>
        private static void GlovePart(int i)
        {
            int family = i / (GloveParts * GloveLevels), part = i / GloveLevels % GloveParts;
            string name = part == 0 ? LookGloveRules.Cuff(family) : part == 1 ? LookGloveRules.Back(family) : part == 2 ? LookGloveRules.Segment(family)
                : part == 3 ? LookGloveRules.Tip(family) : part == 4 ? LookGloveRules.Heart(family) : LookGloveRules.Crest(family);
            Solid(name, i % GloveLevels);
        }

        /// <summary>One piece of the carved gauntlets that an enemy crew of a family wears.</summary>
        private static void CrewPart(int i)
        {
            ArmPiece[] list = LookArmRules.Crew((WarFamily)(i / (CrewPieces * GloveLevels)));
            int piece = i / GloveLevels % CrewPieces;
            if (piece >= list.Length) return;
            Solid(list[piece].Part, i % GloveLevels);
            if (i % GloveLevels == 0) Skins(list[piece].Part);
        }

        /// <summary>Reads a carved part and makes its mesh, when the part exists.</summary>
        private static void Solid(string name, int level)
        {
            if (LookGear.Get(name, level) != null) LookGear.Solid(name, level);
        }

        /// <summary>The surfaces of a carved part, which are made with its first wearer.</summary>
        private static void Skins(string name)
        {
            GearPart part = LookGear.Get(name, 0);
            if (part == null || part.Slots == null) return;
            for (int i = 0; i < part.Slots.Length; i++) LookArmShape.Skin(part.Slots[i]);
        }

        private static readonly VehicleClass[] Wardens = { VehicleClass.Police, VehicleClass.PoliceSUV, VehicleClass.Enforcer };

        /// <summary>One whole car of the wardens and its siren, built and thrown away while nothing moves: its parts stay ready for the first that drives up.</summary>
        private static void Car(int i)
        {
            if (Game.Audio != null && i < 2) Game.Audio.PrepareLoop(i == 0 ? SfxId.Siren : SfxId.SirenYelp);
            VehicleDef d = Game.IsPlaying ? null : VehicleDb.FirstOfClass(Wardens[i]);
            if (d == null || d.Paints == null || d.Paints.Length == 0) return;
            // Far below the world, gone at the end of the frame (switched off it would keep its own meshes for ever).
            GameObject go = new GameObject("First use car");
            go.transform.position = new Vector3(0f, -5000f, 0f);
            try { VehicleModels.Build(d, go.transform, d.Paints[0]); }
            finally { Destroy(go); }
        }

        /// <summary>Builds one mesh or one sound now. False when all are there.</summary>
        private bool NextThing()
        {
            int shapes = (int)HandShape.Count * 2, styles = Enum.GetValues(typeof(ArmKind)).Length, sounds = HandSounds.Kinds * HandSounds.Families;
            int gloves = LookGloveRules.Families * GloveParts * GloveLevels, crew = LookGloveRules.Families * CrewPieces * GloveLevels;
            int all = BattleFx.FirstShapes + shapes + styles + sounds + gloves + crew + SwarmSounds.All + HordeBossSounds.All;
            if (_thing >= all) return false;
            int i = _thing++;
            try
            {
                if (i < 0) Car(i + Wardens.Length);
                else if (i < BattleFx.FirstShapes) BattleFx.FirstShape(i);
                else if ((i -= BattleFx.FirstShapes) < shapes) HandLight.Hand((HandShape)(i / 2), i % 2 == 1);
                else if ((i -= shapes) < styles) HandLight.Weapon((ArmKind)i);
                else if ((i -= styles) < sounds) HandSounds.Clip((HandSound)(i / HandSounds.Families), (WarFamily)(i % HandSounds.Families));
                else if ((i -= sounds) < gloves) GlovePart(i);
                else if ((i -= gloves) < crew) CrewPart(i);
                else if ((i -= crew) < SwarmSounds.All) SwarmSounds.Prepare(i);
                else HordeBossSounds.Prepare(i - SwarmSounds.All);
                Things++;
            }
            catch (Exception e) { Log.Warn("First use: thing " + (_thing - 1) + " (" + e.Message + ")."); }
            return true;
        }
    }
}
