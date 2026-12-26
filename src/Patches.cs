using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace GrannyPractice
{
    internal static class Patches
    {
        const BindingFlags All = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        static Harmony h;

        internal static void Apply(Harmony harmony)
        {
            h = harmony;

            Hook(typeof(AI_Granny), "FixedUpdate", null, nameof(RunUnlessFrozen));
            Hook(typeof(AI_Granny), "OnTriggerStay", null, nameof(RunUnlessFrozen));
            Hook(typeof(AI_Grandpa), "FixedUpdate", null, nameof(RunUnlessFrozen));
            Hook(typeof(AI_Grandpa), "OnTriggerStay", null, nameof(RunUnlessFrozen));
            Hook(typeof(Eyes_Granny), "FixedUpdate", null, nameof(RunUnlessFrozen));
            Hook(typeof(Eyes_Grandpa), "FixedUpdate", null, nameof(RunUnlessFrozen));

            Hook(typeof(MobileFPS), "Update", null, nameof(SpeedBefore), nameof(SpeedAfter));

            Hook(typeof(Escapes), "EscapeDoor", null, nameof(OnEscape));
            Hook(typeof(Escapes), "EscapeCar", null, nameof(OnEscape));
            Hook(typeof(Escapes), "EscapeCellar", null, nameof(OnEscape));
            Hook(typeof(Escapes), "EscapeRobo", null, nameof(OnEscape));
            Hook(typeof(Days), "StartNew", null, nameof(OnCaught));
            Hook(typeof(Gameovers), "GameOverCall", null, nameof(OnCaught));

            Hook(typeof(ItemSpawn), "Update", null, nameof(OnItemSpawn));
            Hook(typeof(Paused), "RestartP", null, nameof(OnRestart));
            Hook(typeof(MainMenu), "Start", null, nameof(OnMainMenu));
            Hook(typeof(Menu_Seed), "Start", null, nameof(OnMainMenu));

            Hook(typeof(UnityEngine.Object), "Destroy", new[] { typeof(UnityEngine.Object) }, nameof(OnDestroy1));
            Hook(typeof(UnityEngine.Object), "Destroy", new[] { typeof(UnityEngine.Object), typeof(float) }, nameof(OnDestroy2));
            Hook(typeof(MonoBehaviour), "StartCoroutine", new[] { typeof(Il2CppSystem.Collections.IEnumerator) }, null, nameof(OnCoroutine));
            Hook(typeof(NoisyDrop), "OnTriggerEnter", null, nameof(RunUnlessSettling));
        }

        static void Hook(Type t, string method, Type[] args, string before, string after = null)
        {
            try
            {
                MethodInfo target = args == null ? AccessTools.Method(t, method) : AccessTools.Method(t, method, args);
                if (target == null) { Plugin.L.LogError("Hook target not found: " + t.Name + "." + method); return; }
                h.Patch(target,
                    before == null ? null : new HarmonyMethod(typeof(Patches).GetMethod(before, All)),
                    after == null ? null : new HarmonyMethod(typeof(Patches).GetMethod(after, All)));
            }
            catch (Exception e) { Plugin.L.LogError("Hook failed: " + t.Name + "." + method + ": " + e); }
        }

        static bool RunUnlessFrozen() { return !(Practice.Active && Practice.Frozen); }

        // items hit the floor again after a rewind, granny would hear it
        static bool RunUnlessSettling() { return !(Practice.Active && Checkpoint.Settling); }

        static void SpeedBefore(MobileFPS __instance, ref Vector3 __state)
        {
            if (Practice.Active && Practice.SpeedOn) __state = __instance.transform.position;
        }

        // game resets walk speed every frame so just move again
        static void SpeedAfter(MobileFPS __instance, Vector3 __state)
        {
            if (!Practice.Active || !Practice.SpeedOn || Paused.IsPaused) return;
            Vector3 now = __instance.transform.position;
            Vector3 step = new Vector3(now.x - __state.x, 0f, now.z - __state.z);
            float len = step.magnitude;
            if (len < 0.0001f || len > 1f) return;
            CharacterController c = __instance.characterController;
            if (c != null && c.enabled) c.Move(step * (Plugin.SpeedMultiplier.Value - 1f));
        }

        static bool OnEscape()
        {
            if (!Practice.Active) return true;
            Practice.Escaped();
            return false;
        }

        static bool OnCaught() { return !Practice.Caught(); }

        static void OnItemSpawn(ItemSpawn __instance)
        {
            if (!Practice.Active || __instance.Spawned) return;
            try { Identity.TrackItem(__instance); }
            catch (Exception e) { Practice.Oops("OnItemSpawn", e); }
        }

        static bool OnRestart() { return !Ui.Typing && !Ui.Binding && !Practice.Loading; }
        static void OnMainMenu() { Settings.GiveBack(); }

        static bool OnDestroy1(UnityEngine.Object __0) { return !Checkpoint.HideInstead(__0, 0f); }
        static bool OnDestroy2(UnityEngine.Object __0, float __1) { return !Checkpoint.HideInstead(__0, __1); }

        static void OnCoroutine(MonoBehaviour __instance, Coroutine __result) { Checkpoint.CoroutineStarted(__instance, __result); }
    }
}
