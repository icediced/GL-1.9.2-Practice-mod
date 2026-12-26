using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GrannyPractice
{
    internal static class Identity
    {
        static readonly Dictionary<int, string> keyOf = new Dictionary<int, string>();
        static readonly Dictionary<string, GameObject> byKey = new Dictionary<string, GameObject>();
        static readonly Dictionary<int, int> itemPart = new Dictionary<int, int>();
        static readonly HashSet<int> hidden = new HashSet<int>();

        internal static bool Ready { get; private set; }

        internal static void Clear()
        {
            keyOf.Clear(); byKey.Clear(); itemPart.Clear(); hidden.Clear();
            Ready = false;
        }

        internal static bool Has(int id) { return keyOf.ContainsKey(id); }
        internal static string KeyOf(int id) { string k; return keyOf.TryGetValue(id, out k) ? k : null; }
        internal static void MarkHidden(int id) { hidden.Add(id); }
        internal static bool WasHidden(int id) { return hidden.Contains(id); }

        internal static void Scan()
        {
            Clear();
            KeyMaker m = new KeyMaker();
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject go = t.gameObject;
                    Transform p = t.parent;
                    string k = m.Make(p == null ? "" : keyOf[p.gameObject.GetInstanceID()], go.name);
                    keyOf[go.GetInstanceID()] = k;
                    byKey[k] = go;
                }
            Ready = true;
            Plugin.L.LogInfo("Scanned " + byKey.Count + " objects");
        }

        internal static Dictionary<string, GameObject> Alive()
        {
            Dictionary<string, GameObject> d = new Dictionary<string, GameObject>();
            foreach (KeyValuePair<string, GameObject> p in byKey) if (p.Value != null) d[p.Key] = p.Value;
            return d;
        }

        internal static void TrackItem(ItemSpawn spawner)
        {
            int i = 0;
            foreach (Transform t in spawner.GetComponentsInChildren<Transform>(true)) itemPart[t.gameObject.GetInstanceID()] = i++;
        }

        internal static bool IsItem(int id) { return itemPart.ContainsKey(id); }

        internal static string Recipe(GameObject go)
        {
            if (go.GetComponentInChildren<Collider>(true) == null) return null;
            bool visible = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                if (r != null && r.TryCast<ParticleSystemRenderer>() == null) { visible = true; break; }
            if (!visible) return null;
            int part;
            if (itemPart.TryGetValue(go.GetInstanceID(), out part)) return "item:" + part;
            return "prefab:" + go.name.Replace("(Clone)", "").Trim();
        }

        static Dictionary<string, List<GameObject>> prefabs;
        internal static void ForgetPrefabs() { prefabs = null; }

        internal static GameObject Make(string recipe, int size)
        {
            GameObject source = null;
            int part = -1;
            if (recipe.StartsWith("item:"))
            {
                part = int.Parse(recipe.Substring(5));
                if (Practice.Inv == null || Practice.Inv.ItemsPrefab == null) return null;
                Transform[] all = Practice.Inv.ItemsPrefab.GetComponentsInChildren<Transform>(true);
                if (part >= 0 && part < all.Length) source = all[part].gameObject;
            }
            else source = FindPrefab(recipe.Substring(7), size);
            if (source == null) return null;
            GameObject go = UnityEngine.Object.Instantiate<GameObject>(source);
            if (part >= 0) itemPart[go.GetInstanceID()] = part;
            return go;
        }

        static GameObject FindPrefab(string name, int size)
        {
            if (prefabs == null)
            {
                prefabs = new Dictionary<string, List<GameObject>>();
                foreach (GameObject g in Resources.FindObjectsOfTypeAll<GameObject>())
                {
                    if (g == null) continue;
                    List<GameObject> l;
                    if (!prefabs.TryGetValue(g.name, out l)) prefabs[g.name] = l = new List<GameObject>();
                    l.Add(g);
                }
            }
            List<GameObject> found;
            if (!prefabs.TryGetValue(name, out found)) return null;
            GameObject best = null;
            int bestScore = int.MaxValue;
            foreach (GameObject g in found)
            {
                if (g == null) continue;
                int score = Math.Abs(g.GetComponentsInChildren<Transform>(true).Length - size) * 4;
                if (g.scene.IsValid()) score += 2;
                if (g.transform.parent != null) score += 1;
                if (score < bestScore) { bestScore = score; best = g; }
            }
            return best;
        }
    }
}
