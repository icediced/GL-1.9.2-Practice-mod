using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace GrannyPractice
{
    internal static partial class Checkpoint
    {
        class HingeRec : Rec
        {
            public HingeJoint J; public bool Loose;
            internal override Component Comp { get { return J; } }
            internal override void Io(Rw f) { f.Io(ref Loose); }
        }
        class ColliderMore : Rec
        {
            public Collider C; public MeshCollider Mesh; public bool Trigger, Convex;
            internal override Component Comp { get { return C; } }
            internal override void Io(Rw f) { f.Io(ref Trigger); f.Io(ref Convex); }
        }
        class ObstacleRec : Rec
        {
            public NavMeshObstacle O; public bool Carving;
            internal override Component Comp { get { return O; } }
            internal override void Io(Rw f) { f.Io(ref Carving); }
        }
        class MuteRec : Rec
        {
            public AudioSource A; public bool Mute;
            internal override Component Comp { get { return A; } }
            internal override void Io(Rw f) { f.Io(ref Mute); }
        }
        class AnimatorRec : Rec
        {
            public Animator A; public bool Live; public int State; public float Time, Speed;
            internal override Component Comp { get { return A; } }
            internal override void Io(Rw f) { f.Io(ref Live); f.Io(ref State); f.Io(ref Time); f.Io(ref Speed); }
        }
        class FloorRec : Rec
        {
            public FloorPiece F; public bool Ignore;
            internal override Component Comp { get { return F; } }
            internal override void Io(Rw f) { f.Io(ref Ignore); }
        }
        class SpeedRec { public Animation A; public float[] Speeds; }
        class LookRec { public Renderer R; public Material First; }
        class MaterialRec { public Material M; public bool HasColor, HasTexture; public Color Color; public Texture Texture; }
        class ListRec { public Il2CppSystem.Collections.Generic.List<GameObject> List; public List<GameObject> Items; }

        static List<HingeRec> hinges;
        static List<ColliderMore> collidersMore;
        static List<ObstacleRec> obstacles;
        static List<MuteRec> mutes;
        static List<AnimatorRec> animators;
        static List<FloorRec> floors;
        static List<SpeedRec> speeds;
        static List<LookRec> looks;
        static List<MaterialRec> materials;
        static List<ListRec> lists;

        static readonly Dictionary<int, Rigidbody> loose = new Dictionary<int, Rigidbody>();
        // cant turn a hinge off so hang it on this
        static Rigidbody nothing;

        static void ClearMore()
        {
            hinges = null; collidersMore = null; obstacles = null; mutes = null; animators = null; floors = null;
            speeds = null; looks = null; materials = null; lists = null;
        }

        static void NewSceneMore() { loose.Clear(); nothing = null; }

        static bool SwitchOffInstead(UnityEngine.Object obj)
        {
            Collider c = obj.TryCast<Collider>();
            if (c != null)
            {
                if (!Keep(c.gameObject)) return false;
                c.enabled = false;
                return true;
            }
            Renderer r = obj.TryCast<Renderer>();
            if (r != null)
            {
                if (!Keep(r.gameObject)) return false;
                r.enabled = false;
                return true;
            }
            HingeJoint j = obj.TryCast<HingeJoint>();
            if (j == null || !Keep(j.gameObject)) return false;
            LetGo(j);
            return true;
        }

        static void LetGo(HingeJoint j)
        {
            int id = j.GetInstanceID();
            if (loose.ContainsKey(id)) return;
            if (nothing == null)
            {
                GameObject go = new GameObject("GrannyPractice hinge");
                UnityEngine.Object.DontDestroyOnLoad(go);
                nothing = go.AddComponent<Rigidbody>();
                nothing.useGravity = false;
                nothing.mass = 0.000001f;
                nothing.inertiaTensor = Vector3.one * 0.000001f;
            }
            loose[id] = j.connectedBody;
            j.connectedBody = nothing;
        }

        static void HoldAgain(HingeJoint j)
        {
            Rigidbody old;
            if (!loose.TryGetValue(j.GetInstanceID(), out old)) return;
            j.connectedBody = old;
            loose.Remove(j.GetInstanceID());
        }

        static void TakeMore(GameObject[] roots)
        {
            hinges = new List<HingeRec>(); collidersMore = new List<ColliderMore>(); obstacles = new List<ObstacleRec>(); mutes = new List<MuteRec>();
            animators = new List<AnimatorRec>(); floors = new List<FloorRec>(); speeds = new List<SpeedRec>(); looks = new List<LookRec>();
            materials = new List<MaterialRec>(); lists = new List<ListRec>();
            HashSet<int> seen = new HashSet<int>();
            int color = Shader.PropertyToID("_Color"), texture = Shader.PropertyToID("_MainTex");

            foreach (GameObject root in roots)
            {
                foreach (HingeJoint j in root.GetComponentsInChildren<HingeJoint>(true)) hinges.Add(new HingeRec { J = j, Loose = loose.ContainsKey(j.GetInstanceID()) });
                foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
                {
                    MeshCollider m = c.TryCast<MeshCollider>();
                    collidersMore.Add(new ColliderMore { C = c, Mesh = m, Trigger = Flags.Trigger(c), Convex = m != null && m.convex });
                }
                foreach (NavMeshObstacle o in root.GetComponentsInChildren<NavMeshObstacle>(true)) obstacles.Add(new ObstacleRec { O = o, Carving = Flags.Carving(o) });
                foreach (AudioSource a in root.GetComponentsInChildren<AudioSource>(true)) mutes.Add(new MuteRec { A = a, Mute = Flags.Mute(a) });
                foreach (Animator a in root.GetComponentsInChildren<Animator>(true)) animators.Add(ReadAnimator(a));
                foreach (FloorPiece p in root.GetComponentsInChildren<FloorPiece>(true))
                    if (p.SelfPiece != null && p.OtherPieces != null && p.OtherPieces.Length > 0 && p.OtherPieces[0] != null)
                        floors.Add(new FloorRec { F = p, Ignore = Flags.Ignoring(p.SelfPiece, p.OtherPieces[0]) });
                foreach (Animation a in root.GetComponentsInChildren<Animation>(true))
                {
                    float[] s = new float[a.GetStateCount()];
                    for (int i = 0; i < s.Length; i++) { AnimationState st = a.GetStateAtIndex(i); s[i] = st == null ? 1f : st.speed; }
                    speeds.Add(new SpeedRec { A = a, Speeds = s });
                }
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    Material m = r.sharedMaterial;
                    if (m == null) continue;
                    looks.Add(new LookRec { R = r, First = m });
                    if (!seen.Add(m.GetInstanceID())) continue;
                    MaterialRec rec = new MaterialRec { M = m, HasColor = m.HasProperty(color), HasTexture = m.HasProperty(texture) };
                    if (rec.HasColor) rec.Color = m.GetColor(color);
                    if (rec.HasTexture) rec.Texture = m.GetTexture(texture);
                    materials.Add(rec);
                }
                foreach (TranquilizerDropAll t in root.GetComponentsInChildren<TranquilizerDropAll>(true)) AddList(t.inside);
                foreach (HollowTraps t in root.GetComponentsInChildren<HollowTraps>(true)) AddList(t.currentTraps);
            }
        }

        static AnimatorRec ReadAnimator(Animator a)
        {
            AnimatorRec rec = new AnimatorRec { A = a, Speed = a.speed };
            if (!a.isActiveAndEnabled || a.runtimeAnimatorController == null || a.layerCount == 0) return rec;
            AnimatorStateInfo s = a.GetCurrentAnimatorStateInfo(0);
            rec.Live = true; rec.State = s.fullPathHash; rec.Time = s.normalizedTime;
            return rec;
        }

        static void AddList(Il2CppSystem.Collections.Generic.List<GameObject> l)
        {
            if (l == null) return;
            ListRec rec = new ListRec { List = l, Items = new List<GameObject>() };
            for (int i = 0; i < l.Count; i++) rec.Items.Add(l[i]);
            lists.Add(rec);
        }

        static void RestoreHinges()
        {
            Each(hinges, h =>
            {
                if (h.J == null) return;
                if (h.Loose) LetGo(h.J); else HoldAgain(h.J);
            });
        }

        static void RestoreMore()
        {
            Step("colliders 2", () => Each(collidersMore, r =>
            {
                if (r.C == null) return;
                if (r.Mesh != null && r.Mesh.convex != r.Convex)
                {
                    if (!r.Convex) r.C.isTrigger = false;
                    r.Mesh.convex = r.Convex;
                }
                if (Flags.Trigger(r.C) != r.Trigger) r.C.isTrigger = r.Trigger;
            }));
            Step("obstacles", () => Each(obstacles, r => { if (r.O != null && Flags.Carving(r.O) != r.Carving) r.O.carving = r.Carving; }));
            Step("mute", () => Each(mutes, r => { if (r.A != null && Flags.Mute(r.A) != r.Mute) r.A.mute = r.Mute; }));
            Step("animators", () => Each(animators, r =>
            {
                if (r.A == null) return;
                if (r.A.speed != r.Speed) r.A.speed = r.Speed;
                if (r.Live && r.A.isActiveAndEnabled) r.A.Play(r.State, 0, r.Time);
            }));
            Step("floor", () => Each(floors, r =>
            {
                if (r.F == null || r.F.SelfPiece == null) return;
                foreach (Collider o in r.F.OtherPieces) if (o != null) Physics.IgnoreCollision(r.F.SelfPiece, o, r.Ignore);
            }));
            Step("animation speeds", () => Each(speeds, r =>
            {
                if (r.A == null || r.A.GetStateCount() != r.Speeds.Length) return;
                for (int i = 0; i < r.Speeds.Length; i++)
                {
                    AnimationState st = r.A.GetStateAtIndex(i);
                    if (st != null && st.speed != r.Speeds[i]) st.speed = r.Speeds[i];
                }
            }));
            Step("looks", () => Each(looks, r => { if (r.R != null && r.First != null && r.R.sharedMaterial != r.First) r.R.sharedMaterial = r.First; }));
            int color = Shader.PropertyToID("_Color"), texture = Shader.PropertyToID("_MainTex");
            Step("materials", () => Each(materials, r =>
            {
                if (r.M == null) return;
                if (r.HasColor && r.M.GetColor(color) != r.Color) r.M.SetColor(color, r.Color);
                if (r.HasTexture && r.M.GetTexture(texture) != r.Texture) r.M.SetTexture(texture, r.Texture);
            }));
            Step("lists", () => Each(lists, r =>
            {
                r.List.Clear();
                foreach (GameObject g in r.Items) if (g != null) r.List.Add(g);
            }));
        }

        static void WriteMore(BinaryWriter w, Refs refs)
        {
            WriteList(w, hinges, refs); WriteList(w, collidersMore, refs); WriteList(w, obstacles, refs);
            WriteList(w, mutes, refs); WriteList(w, animators, refs); WriteList(w, floors, refs);
        }

        static void ReadMore(BinaryReader r, Dictionary<int, int> index, Refs refs)
        {
            if (oldFile) return;
            ReadList(r, hinges, index, refs); ReadList(r, collidersMore, index, refs); ReadList(r, obstacles, index, refs);
            ReadList(r, mutes, index, refs); ReadList(r, animators, index, refs); ReadList(r, floors, index, refs);
        }
    }
}
