using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace GrannyPractice
{
    internal sealed unsafe class ScriptData : Rec
    {
        const int FieldStatic = 0x10;

        sealed class Layout
        {
            public readonly List<int> ValueAt = new List<int>(), ValueSize = new List<int>(), RefAt = new List<int>();
            public readonly List<IntPtr> RefField = new List<IntPtr>();
            public readonly List<bool> Setting = new List<bool>();
            public readonly List<IntPtr> RefClass = new List<IntPtr>();
            public int Bytes;
            public uint Check = 2166136261;
            public void Mix(string s) { foreach (char c in s) Check = (Check ^ c) * 16777619; }
        }

        static readonly Dictionary<IntPtr, Layout> layouts = new Dictionary<IntPtr, Layout>();
        static readonly HashSet<string> skip = new HashSet<string> { "KeyBindManage", "Paused" };

        Behaviour owner;
        GameObject reviveOn;
        Layout layout;
        byte[] values;
        IntPtr[] refs;
        IntPtr[] handles;

        internal override Component Comp { get { return owner; } }

        internal override void Io(Rw f)
        {
            if (f.Writing)
            {
                f.W.Write(layout.Check); f.W.Write(values);
                foreach (IntPtr r in refs) f.Refs.Write(f.W, r);
                return;
            }
            if (f.R.ReadUInt32() != layout.Check) return;
            byte[] read = f.R.ReadBytes(values.Length);
            int o = 0;
            for (int i = 0; i < layout.ValueAt.Count; i++)
            {
                if (!layout.Setting[i]) Buffer.BlockCopy(read, o, values, o, layout.ValueSize[i]);
                o += layout.ValueSize[i];
            }
            for (int i = 0; i < refs.Length; i++)
            {
                IntPtr r = f.Refs.Read(f.R, refs[i], layout.RefClass[i]);
                if (r == refs[i]) continue;
                if (handles[i] != IntPtr.Zero) IL2CPP.il2cpp_gchandle_free(handles[i]);
                handles[i] = r == IntPtr.Zero ? IntPtr.Zero : IL2CPP.il2cpp_gchandle_new(r, false);
                refs[i] = r;
            }
        }

        internal static bool IsGameScript(MonoBehaviour b) { return GetLayout(IL2CPP.il2cpp_object_get_class(b.Pointer)) != null; }

        internal static ScriptData From(Behaviour b)
        {
            Layout l = GetLayout(IL2CPP.il2cpp_object_get_class(b.Pointer));
            if (l == null) return null;
            ScriptData d = new ScriptData { owner = b, reviveOn = b.TryCast<ItemSeedData>() != null ? b.gameObject : null, layout = l, values = new byte[l.Bytes], refs = new IntPtr[l.RefAt.Count], handles = new IntPtr[l.RefAt.Count] };
            byte* p = (byte*)b.Pointer;
            int o = 0;
            for (int i = 0; i < l.ValueAt.Count; i++)
            {
                Marshal.Copy((IntPtr)(p + l.ValueAt[i]), d.values, o, l.ValueSize[i]);
                o += l.ValueSize[i];
            }
            for (int i = 0; i < d.refs.Length; i++)
            {
                IntPtr r = *(IntPtr*)(p + l.RefAt[i]);
                d.refs[i] = r;
                if (r != IntPtr.Zero) d.handles[i] = IL2CPP.il2cpp_gchandle_new(r, false);
            }
            return d;
        }

        internal void Revive()
        {
            if (owner == null && reviveOn != null) owner = reviveOn.AddComponent<ItemSeedData>();
        }

        internal void Write()
        {
            if (owner == null) return;
            IntPtr obj = owner.Pointer;
            byte* p = (byte*)obj;
            int o = 0;
            for (int i = 0; i < layout.ValueAt.Count; i++)
            {
                Marshal.Copy(values, o, (IntPtr)(p + layout.ValueAt[i]), layout.ValueSize[i]);
                o += layout.ValueSize[i];
            }
            for (int i = 0; i < refs.Length; i++)
                if (*(IntPtr*)(p + layout.RefAt[i]) != refs[i])
                    IL2CPP.il2cpp_field_set_value(obj, layout.RefField[i], (void*)refs[i]);
        }

        internal void Free()
        {
            for (int i = 0; i < handles.Length; i++)
                if (handles[i] != IntPtr.Zero) { IL2CPP.il2cpp_gchandle_free(handles[i]); handles[i] = IntPtr.Zero; }
        }

        static Layout GetLayout(IntPtr klass)
        {
            Layout l;
            if (layouts.TryGetValue(klass, out l)) return l;
            if (ImageName(klass) == "Assembly-CSharp.dll" && !skip.Contains(Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(klass))))
            {
                l = new Layout();
                for (IntPtr k = klass; k != IntPtr.Zero && ImageName(k) == "Assembly-CSharp.dll"; k = IL2CPP.il2cpp_class_get_parent(k)) AddFields(l, k);
            }
            layouts[klass] = l;
            return l;
        }

        static string ImageName(IntPtr klass) { return Marshal.PtrToStringAnsi(IL2CPP.il2cpp_image_get_name(IL2CPP.il2cpp_class_get_image(klass))); }

        static void AddFields(Layout l, IntPtr klass)
        {
            IntPtr iter = IntPtr.Zero, f;
            string cls = Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(klass));
            while ((f = IL2CPP.il2cpp_class_get_fields(klass, ref iter)) != IntPtr.Zero)
            {
                uint attrs = 0;
                if (((int)IL2CPP.il2cpp_field_get_flags(f) & FieldStatic) != 0) continue;
                int at = (int)IL2CPP.il2cpp_field_get_offset(f);
                IntPtr type = IL2CPP.il2cpp_field_get_type(f);
                IntPtr fk = IL2CPP.il2cpp_class_from_type(type);
                string name = Marshal.PtrToStringAnsi(IL2CPP.il2cpp_field_get_name(f));
                l.Mix(name + "@" + at);
                if (IL2CPP.il2cpp_class_is_valuetype(fk))
                {
                    if (IL2CPP.il2cpp_class_has_references(fk)) continue;
                    int size = IL2CPP.il2cpp_class_value_size(fk, ref attrs);
                    l.ValueAt.Add(at); l.ValueSize.Add(size); l.Setting.Add(cls == "MobileFPS" && name == "cameraRotationSpeed"); l.Bytes += size;
                }
                else { l.RefAt.Add(at); l.RefField.Add(f); l.RefClass.Add(fk); }
            }
        }
    }
}
