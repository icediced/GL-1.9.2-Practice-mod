using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace GrannyPractice
{
    internal static partial class Checkpoint
    {
        internal static void Write(BinaryWriter w)
        {
            List<ObjRec> use = new List<ObjRec>();
            List<string> keys = new List<string>(), recipes = new List<string>();
            List<int> parents = new List<int>(), sizes = new List<int>();
            Dictionary<int, int> index = new Dictionary<int, int>();
            HashSet<int> left = new HashSet<int>();
            Dictionary<int, string> keyOf = new Dictionary<int, string>();
            KeyMaker maker = new KeyMaker();
            int spawned = 0;

            foreach (ObjRec o in objects)
            {
                if (o.Go == null) continue;
                int id = o.Go.GetInstanceID();
                int parent = -1, parentId = 0;
                if (!object.ReferenceEquals(o.Parent, null))
                {
                    parentId = o.Parent == null ? 0 : o.Parent.gameObject.GetInstanceID();
                    if (parentId == 0 || !index.TryGetValue(parentId, out parent)) parent = -2;
                }
                string key = Identity.KeyOf(id), recipe = null;
                if (key == null)
                {
                    bool insideNew = parent >= 0 && Identity.KeyOf(parentId) == null && !Identity.IsItem(id);
                    if (left.Contains(parentId) || (!o.Active && Identity.WasHidden(id))) { left.Add(id); continue; }
                    if (insideNew) key = maker.Make(keyOf[parentId], o.Name);
                    else
                    {
                        recipe = Identity.Recipe(o.Go);
                        if (recipe == null) { left.Add(id); continue; }
                        key = "+" + spawned++;
                    }
                }
                else if (o.Name.EndsWith("(Clone)")) recipe = Identity.Recipe(o.Go);

                index[id] = use.Count;
                keyOf[id] = key;
                use.Add(o); keys.Add(key); recipes.Add(recipe); parents.Add(parent);
                sizes.Add(recipe == null ? 0 : o.Go.GetComponentsInChildren<Transform>(true).Length);
            }

            Refs refs = new Refs { IndexOf = index };
            Rw f = new Rw(w, refs);
            w.Write(use.Count);
            for (int i = 0; i < use.Count; i++)
            {
                string recipe = recipes[i];
                w.Write(keys[i]); f.Io(ref recipe); w.Write(parents[i]); w.Write(sizes[i]);
                use[i].Io(f);
            }
            foreach (int v in livePrefValues) w.Write(v);
            WriteList(w, bodies, refs); WriteList(w, behaviours, refs); WriteList(w, colliders, refs); WriteList(w, renderers, refs);
            WriteList(w, anims, refs); WriteList(w, sounds, refs); WriteList(w, agents, refs); WriteList(w, players, refs);
            WriteList(w, graphics, refs); WriteList(w, groups, refs); WriteList(w, particles, refs); WriteList(w, scripts, refs);

            List<int> scaleItems = new List<int>();
            foreach (ItemSeedData d in onScale) { int at; if (d != null && index.TryGetValue(d.gameObject.GetInstanceID(), out at)) scaleItems.Add(at); }
            w.Write(scaleItems.Count);
            foreach (int at in scaleItems) w.Write(at);
            WriteMore(w, refs);
            Plugin.L.LogInfo("Saved " + use.Count + " objects, " + spawned + " of them spawned");
        }

        static IEnumerable<KeyValuePair<(int, string, int), T>> Places<T>(List<T> list, Dictionary<int, int> index) where T : Rec
        {
            Dictionary<(int, string), int> count = new Dictionary<(int, string), int>();
            foreach (T r in list)
            {
                Component c = r.Comp;
                if (c == null) continue;
                int at;
                if (!index.TryGetValue(c.gameObject.GetInstanceID(), out at)) continue;
                string kind = Refs.ClassName(c);
                int n;
                count.TryGetValue((at, kind), out n);
                count[(at, kind)] = n + 1;
                yield return new KeyValuePair<(int, string, int), T>((at, kind, n), r);
            }
        }

        static void WriteList<T>(BinaryWriter w, List<T> list, Refs refs) where T : Rec
        {
            MemoryStream m = new MemoryStream();
            BinaryWriter one = new BinaryWriter(m);
            Rw f = new Rw(one, refs);
            foreach (KeyValuePair<(int, string, int), T> p in Places(list, refs.IndexOf))
            {
                m.SetLength(0);
                p.Value.Io(f);
                one.Flush();
                w.Write(p.Key.Item1); w.Write(p.Key.Item2); w.Write(p.Key.Item3);
                w.Write((int)m.Length); w.Write(m.GetBuffer(), 0, (int)m.Length);
            }
            w.Write(-1);
        }

        internal static void Read(BinaryReader r, bool old)
        {
            oldFile = old;
            Stopwatch time = Stopwatch.StartNew();
            List<Started> stop = new List<Started>(allStarted);
            FlushHidden(true);

            int n = r.ReadInt32();
            GameObject[] go = new GameObject[n];
            ObjRec[] saved = new ObjRec[n];
            int[] parents = new int[n];
            Dictionary<string, GameObject> live = Identity.Alive();
            int made = 0, missing = 0;
            string firstMissing = null;
            Rw f = new Rw(r, null);
            Identity.ForgetPrefabs();
            for (int i = 0; i < n; i++)
            {
                string key = r.ReadString(), recipe = null;
                f.Io(ref recipe);
                parents[i] = r.ReadInt32();
                int size = r.ReadInt32();
                saved[i] = new ObjRec();
                saved[i].Io(f);
                if (!live.TryGetValue(key, out go[i]) && recipe != null)
                {
                    try
                    {
                        go[i] = Identity.Make(recipe, size);
                        if (go[i] != null) { made++; NameParts(go[i], key, live); }
                    }
                    catch (Exception e) { Plugin.L.LogWarning("Could not make " + recipe + ": " + e); }
                }
                if (go[i] == null) { missing++; if (firstMissing == null) firstMissing = key + (recipe == null ? "" : " (" + recipe + ")"); }
            }
            Identity.ForgetPrefabs();

            Take();
            started.AddRange(stop);
            allStarted.Clear();

            Dictionary<int, int> index = new Dictionary<int, int>();
            for (int i = 0; i < n; i++) if (go[i] != null) index[go[i].GetInstanceID()] = i;

            List<ObjRec> keep = new List<ObjRec>();
            HashSet<int> remove = new HashSet<int>();
            foreach (ObjRec o in objects)
            {
                int id = o.Go.GetInstanceID(), at;
                if (index.TryGetValue(id, out at))
                {
                    ObjRec s = saved[at];
                    s.Go = o.Go; s.T = o.T;
                    int p = parents[at];
                    s.Parent = p == -1 ? null : p >= 0 && go[p] != null ? go[p].transform : o.Parent;
                    keep.Add(s);
                }
                else if (Identity.Has(id)) { o.Active = false; keep.Add(o); }
                else
                {
                    bool parentGone = !object.ReferenceEquals(o.Parent, null) && remove.Contains(o.Parent.gameObject.GetInstanceID());
                    if (parentGone || o.Name.EndsWith("(Clone)") || Identity.IsItem(id) || o.Go.GetComponent<Collider>() != null)
                    { remove.Add(id); known.Remove(id); }
                    else keep.Add(o);
                }
            }
            objects = keep;

            for (int i = 0; i < livePrefValues.Length; i++) livePrefValues[i] = r.ReadInt32();
            Refs refs = new Refs { Objects = go };
            ReadList(r, bodies, index, refs); ReadList(r, behaviours, index, refs); ReadList(r, colliders, index, refs); ReadList(r, renderers, index, refs);
            ReadList(r, anims, index, refs); ReadList(r, sounds, index, refs); ReadList(r, agents, index, refs); ReadList(r, players, index, refs);
            ReadList(r, graphics, index, refs); ReadList(r, groups, index, refs); ReadList(r, particles, index, refs); ReadList(r, scripts, index, refs);

            onScale.Clear();
            for (int i = r.ReadInt32(); i > 0; i--)
            {
                GameObject g = go[r.ReadInt32()];
                ItemSeedData d = g == null ? null : g.GetComponent<ItemSeedData>();
                if (d != null) onScale.Add(d);
            }
            ReadMore(r, index, refs);
            Plugin.L.LogInfo("Loaded " + n + " objects: " + made + " made again, " + remove.Count + " removed, " + missing + " not found"
                + (missing > 0 ? " (first: " + firstMissing + ")" : "") + ", " + time.ElapsedMilliseconds + " ms");
        }

        static void NameParts(GameObject root, string rootKey, Dictionary<string, GameObject> live)
        {
            Dictionary<int, string> keyOf = new Dictionary<int, string>();
            KeyMaker maker = new KeyMaker();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                GameObject g = t.gameObject;
                string k = g == root ? rootKey : maker.Make(keyOf[t.parent.gameObject.GetInstanceID()], g.name);
                keyOf[g.GetInstanceID()] = k;
                live.TryAdd(k, g);
            }
        }

        static void ReadList<T>(BinaryReader r, List<T> list, Dictionary<int, int> index, Refs refs) where T : Rec
        {
            Dictionary<(int, string, int), T> live = new Dictionary<(int, string, int), T>();
            foreach (KeyValuePair<(int, string, int), T> p in Places(list, index)) live[p.Key] = p.Value;
            int at, failed = 0;
            Exception first = null;
            while ((at = r.ReadInt32()) >= 0)
            {
                string kind = r.ReadString();
                int nth = r.ReadInt32();
                byte[] data = r.ReadBytes(r.ReadInt32());
                T rec;
                if (!live.TryGetValue((at, kind, nth), out rec)) continue;
                try { rec.Io(new Rw(new BinaryReader(new MemoryStream(data)), refs)); }
                catch (Exception e) { failed++; if (first == null) first = e; }
            }
            if (failed > 0) Plugin.L.LogWarning(failed + "x " + typeof(T).Name + " could not be read: " + first);
        }
    }
}
