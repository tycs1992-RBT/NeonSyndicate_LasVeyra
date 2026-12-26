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
        private int _type, _method, _thing, _wait;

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
            // The heavy things first while nothing moves; while he walks one now and then.
            if (_wait > 0) _wait--;
            else if (NextThing()) { more = true; if (Game.IsPlaying) _wait = FirstUseRules.WalkGap; }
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

        /// <summary>Builds one mesh or one sound now. False when all are there.</summary>
        private bool NextThing()
        {
            int shapes = (int)HandShape.Count * 2, styles = Enum.GetValues(typeof(ArmKind)).Length, sounds = HandSounds.Kinds * HandSounds.Families;
            if (_thing >= shapes + styles + sounds) return false;
            int i = _thing++;
            try
            {
                if (i < shapes) HandLight.Hand((HandShape)(i / 2), i % 2 == 1);
                else if (i < shapes + styles) HandLight.Weapon((ArmKind)(i - shapes));
                else HandSounds.Clip((HandSound)((i - shapes - styles) / HandSounds.Families), (WarFamily)((i - shapes - styles) % HandSounds.Families));
                Things++;
            }
            catch (Exception e) { Log.Warn("First use: thing " + i + " (" + e.Message + ")."); }
            return true;
        }
    }
}
