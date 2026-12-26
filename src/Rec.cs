using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace GrannyPractice
{
    internal sealed class Rw
    {
        internal readonly BinaryWriter W;
        internal readonly BinaryReader R;
        internal readonly Refs Refs;
        internal bool Writing { get { return W != null; } }
        internal Rw(BinaryWriter w, Refs refs) { W = w; Refs = refs; }
        internal Rw(BinaryReader r, Refs refs) { R = r; Refs = refs; }

        internal void Io(ref bool v) { if (Writing) W.Write(v); else v = R.ReadBoolean(); }
        internal void Io(ref int v) { if (Writing) W.Write(v); else v = R.ReadInt32(); }
        internal void Io(ref float v) { if (Writing) W.Write(v); else v = R.ReadSingle(); }
        internal void Io(ref Vector3 v) { Io(ref v.x); Io(ref v.y); Io(ref v.z); }
        internal void Io(ref Quaternion v) { Io(ref v.x); Io(ref v.y); Io(ref v.z); Io(ref v.w); }
        internal void Io(ref Color v) { Io(ref v.r); Io(ref v.g); Io(ref v.b); Io(ref v.a); }
        internal void Io(ref string v)
        {
            if (Writing) { W.Write(v != null); if (v != null) W.Write(v); }
            else v = R.ReadBoolean() ? R.ReadString() : null;
        }
    }

    internal abstract class Rec
    {
        internal abstract Component Comp { get; }
        internal abstract void Io(Rw f);
    }

    internal sealed unsafe class Refs
    {
        internal Dictionary<int, int> IndexOf;
        internal GameObject[] Objects;

        const byte Null = 0, Object = 1, Part = 2, Text = 3, Asset = 4, Keep = 5;

        static readonly Dictionary<IntPtr, string> names = new Dictionary<IntPtr, string>();
        readonly Dictionary<int, List<IntPtr>> parts = new Dictionary<int, List<IntPtr>>();
        readonly Dictionary<IntPtr, Dictionary<string, UnityEngine.Object>> assets = new Dictionary<IntPtr, Dictionary<string, UnityEngine.Object>>();

        internal static string ClassName(IntPtr klass)
        {
            string s;
            if (!names.TryGetValue(klass, out s)) names[klass] = s = Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(klass));
            return s;
        }

        internal static string ClassName(Component c) { return ClassName(IL2CPP.il2cpp_object_get_class(c.Pointer)); }

        static bool Is<T>(IntPtr klass) { return IL2CPP.il2cpp_class_is_assignable_from(Il2CppClassPointerStore<T>.NativeClassPtr, klass); }

        List<IntPtr> PartsOf(GameObject go)
        {
            List<IntPtr> l;
            int id = go.GetInstanceID();
            if (parts.TryGetValue(id, out l)) return l;
            l = new List<IntPtr>();
            foreach (Component c in go.GetComponents<Component>()) if (c != null) l.Add(c.Pointer);
            parts[id] = l;
            return l;
        }

        internal void Write(BinaryWriter w, IntPtr r)
        {
            if (r == IntPtr.Zero) { w.Write(Null); return; }
            IntPtr klass = IL2CPP.il2cpp_object_get_class(r);
            if (klass == Il2CppClassPointerStore<string>.NativeClassPtr) { w.Write(Text); w.Write(IL2CPP.Il2CppStringToManaged(r)); return; }
            if (!Is<UnityEngine.Object>(klass)) { w.Write(Keep); return; }
            UnityEngine.Object o = new UnityEngine.Object(r);
            if (o == null) { w.Write(Null); return; }

            int at;
            if (Is<GameObject>(klass))
            {
                if (IndexOf.TryGetValue(o.GetInstanceID(), out at)) { w.Write(Object); w.Write(at); }
                else w.Write(Keep);
                return;
            }
            if (Is<Component>(klass))
            {
                GameObject go = new Component(r).gameObject;
                if (!IndexOf.TryGetValue(go.GetInstanceID(), out at)) { w.Write(Keep); return; }
                int nth = 0;
                foreach (IntPtr p in PartsOf(go))
                {
                    if (p == r) break;
                    if (IL2CPP.il2cpp_object_get_class(p) == klass) nth++;
                }
                w.Write(Part); w.Write(at); w.Write(ClassName(klass)); w.Write(nth);
                return;
            }
            w.Write(Asset); w.Write(o.name ?? "");
        }

        internal IntPtr Read(BinaryReader r, IntPtr now, IntPtr fieldClass)
        {
            switch (r.ReadByte())
            {
                case Null: return IntPtr.Zero;
                case Text:
                    string s = r.ReadString();
                    return now != IntPtr.Zero && IL2CPP.Il2CppStringToManaged(now) == s ? now : IL2CPP.ManagedStringToIl2Cpp(s);
                case Object:
                    GameObject go = Objects[r.ReadInt32()];
                    return go == null ? now : go.Pointer;
                case Part:
                    GameObject owner = Objects[r.ReadInt32()];
                    string cls = r.ReadString();
                    int nth = r.ReadInt32();
                    if (owner == null) return now;
                    foreach (IntPtr p in PartsOf(owner))
                        if (ClassName(IL2CPP.il2cpp_object_get_class(p)) == cls && nth-- == 0) return p;
                    return now;
                case Asset:
                    string name = r.ReadString();
                    if (now != IntPtr.Zero && Is<UnityEngine.Object>(IL2CPP.il2cpp_object_get_class(now)))
                    {
                        UnityEngine.Object cur = new UnityEngine.Object(now);
                        if (cur != null && cur.name == name) return now;
                    }
                    UnityEngine.Object found = FindAsset(fieldClass, name);
                    return found == null ? now : found.Pointer;
                default: return now;
            }
        }

        internal UnityEngine.Object FindAsset(IntPtr klass, string name)
        {
            Dictionary<string, UnityEngine.Object> d;
            if (!assets.TryGetValue(klass, out d))
            {
                assets[klass] = d = new Dictionary<string, UnityEngine.Object>();
                if (Is<UnityEngine.Object>(klass))
                    foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(Il2CppType.TypeFromPointer(klass)))
                        if (o != null) d.TryAdd(o.name, o);
            }
            UnityEngine.Object found;
            return d.TryGetValue(name, out found) ? found : null;
        }

        internal AudioClip FindClip(string name)
        {
            UnityEngine.Object o = FindAsset(Il2CppClassPointerStore<AudioClip>.NativeClassPtr, name);
            return o == null ? null : o.TryCast<AudioClip>();
        }
    }
}
