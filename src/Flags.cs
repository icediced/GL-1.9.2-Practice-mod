using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using UnityEngine.AI;

namespace GrannyPractice
{
    // the normal getters for these return true way too often
    internal static class Flags
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate byte Ask(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate byte AskTwo(IntPtr a, IntPtr b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate byte AskNone();

        static readonly Ask playing = Find<Ask>("AnimationState::get_enabled"), gravity = Find<Ask>("Rigidbody::get_useGravity"),
            loop = Find<Ask>("AudioSource::get_loop"), mute = Find<Ask>("AudioSource::get_mute"), path = Find<Ask>("AI.NavMeshAgent::get_hasPath"),
            trigger = Find<Ask>("Collider::get_isTrigger"), carving = Find<Ask>("AI.NavMeshObstacle::get_carving");
        static readonly AskTwo ignore = Find<AskTwo>("Physics::GetIgnoreCollision");
        static readonly AskNone cursor = Find<AskNone>("Cursor::get_visible");

        static T Find<T>(string name) where T : Delegate { return IL2CPP.ResolveICall<T>("UnityEngine." + name); }
        static IntPtr P(Il2CppObjectBase o) { return IL2CPP.Il2CppObjectBaseToPtrNotNull(o); }

        internal static bool Playing(AnimationState s) { return playing(P(s)) != 0; }
        internal static bool Gravity(Rigidbody b) { return gravity(P(b)) != 0; }
        internal static bool Loop(AudioSource a) { return loop(P(a)) != 0; }
        internal static bool Mute(AudioSource a) { return mute(P(a)) != 0; }
        internal static bool HasPath(NavMeshAgent a) { return path(P(a)) != 0; }
        internal static bool Trigger(Collider c) { return trigger(P(c)) != 0; }
        internal static bool Carving(NavMeshObstacle o) { return carving(P(o)) != 0; }
        internal static bool Ignoring(Collider a, Collider b) { return ignore(P(a), P(b)) != 0; }
        internal static bool CursorVisible() { return cursor() != 0; }
    }
}
