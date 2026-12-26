using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GrannyPractice
{
    internal static partial class Checkpoint
    {
        class ObjRec
        {
            public GameObject Go; public Transform T, Parent;
            public bool Active; public Vector3 Pos, Scale; public Quaternion Rot;
            public string Name, Tag; public int Layer;

            public void Io(Rw f)
            {
                f.Io(ref Active); f.Io(ref Pos); f.Io(ref Scale); f.Io(ref Rot); f.Io(ref Name); f.Io(ref Tag); f.Io(ref Layer);
            }
        }
        class BodyRec : Rec
        {
            public Rigidbody B; public Vector3 Vel, Spin; public bool Kinematic, Gravity;
            internal override Component Comp { get { return B; } }
            internal override void Io(Rw f)
            {
                bool now = Gravity;
                f.Io(ref Vel); f.Io(ref Spin); f.Io(ref Kinematic); f.Io(ref Gravity);
                if (oldFile && Gravity) Gravity = now;
            }
        }
        class OnOff<T> : Rec where T : Component
        {
            public T C; public bool On;
            internal override Component Comp { get { return C; } }
            internal override void Io(Rw f) { f.Io(ref On); }
        }
        class AnimState { public string Name; public float Time, Speed, Weight; }
        class AnimRec : Rec
        {
            public Animation A; public List<AnimState> Playing;
            internal override Component Comp { get { return A; } }
            internal override void Io(Rw f)
            {
                int n = Playing.Count;
                f.Io(ref n);
                if (!f.Writing) { Playing.Clear(); for (int i = 0; i < n; i++) Playing.Add(new AnimState()); }
                foreach (AnimState s in Playing) { f.Io(ref s.Name); f.Io(ref s.Time); f.Io(ref s.Speed); f.Io(ref s.Weight); }
                if (!f.Writing) Playing.RemoveAll(s => s.Weight <= 0f);
            }
        }
        class SoundRec : Rec
        {
            public AudioSource A; public bool Looping; public AudioClip Clip; public float Time, Volume, Pitch;
            internal override Component Comp { get { return A; } }
            internal override void Io(Rw f)
            {
                string clip = Clip == null ? null : Clip.name, now = clip;
                f.Io(ref Looping); f.Io(ref clip); f.Io(ref Time); f.Io(ref Volume); f.Io(ref Pitch);
                if (f.Writing) return;
                if (oldFile && Looping) Looping = Flags.Loop(A);
                if (clip == now) return;
                AudioClip found = clip == null ? null : f.Refs.FindClip(clip);
                if (clip == null || found != null) Clip = found; else Looping = false;
            }
        }
        class AgentRec : Rec
        {
            public NavMeshAgent A; public bool On, HasPath; public Vector3 Target; public float Speed, Offset;
            internal override Component Comp { get { return A; } }
            internal override void Io(Rw f) { f.Io(ref On); f.Io(ref HasPath); f.Io(ref Target); f.Io(ref Speed); f.Io(ref Offset); }
        }
        class PlayerRec : Rec
        {
            public CharacterController C; public bool On; public float Height; public Vector3 Center;
            internal override Component Comp { get { return C; } }
            internal override void Io(Rw f) { f.Io(ref On); f.Io(ref Height); f.Io(ref Center); }
        }
        class GraphicRec : Rec
        {
            public Graphic G; public Color Color, Shown; public TMP_Text Label; public string Text;
            internal override Component Comp { get { return G; } }
            internal override void Io(Rw f) { f.Io(ref Color); f.Io(ref Shown); f.Io(ref Text); }
        }
        class GroupRec : Rec
        {
            public CanvasGroup G; public float Alpha;
            internal override Component Comp { get { return G; } }
            internal override void Io(Rw f) { f.Io(ref Alpha); }
        }
        class CamRec { public Camera C; public float Fov; }
        class ParticleRec : Rec
        {
            public ParticleSystem P; public bool Playing;
            internal override Component Comp { get { return P; } }
            internal override void Io(Rw f) { f.Io(ref Playing); }
        }

        static List<ObjRec> objects;
        static HashSet<int> known;
        static List<GroupRec> groups;
        static readonly string[] livePrefs = { "Teddied", "Granny" };
        static int[] livePrefValues;
        static List<BodyRec> bodies;
        static List<OnOff<Behaviour>> behaviours;
        static List<OnOff<Collider>> colliders;
        static List<OnOff<Renderer>> renderers;
        static List<AnimRec> anims;
        static List<SoundRec> sounds;
        static List<AgentRec> agents;
        static List<PlayerRec> players;
        static List<GraphicRec> graphics;
        static List<CamRec> cams;
        static List<ParticleRec> particles;
        static List<ScriptData> scripts;
        static WeightController scale;
        static List<ItemSeedData> onScale;

        struct Hidden { public GameObject Go; public float At; }
        static readonly List<Hidden> toHide = new List<Hidden>();
        struct Started { public MonoBehaviour Owner; public Coroutine Routine; }
        static readonly List<Started> started = new List<Started>();
        static readonly List<Started> allStarted = new List<Started>();
        static bool reallyDestroy;
        // 1.1.0 saves are a bit broken
        static bool oldFile;
        static float settleUntil = -1;

        internal static bool Exists { get; private set; }
        internal static bool Settling { get { return Time.time < settleUntil; } }

        internal static void Clear()
        {
            Exists = false;
            if (scripts != null) foreach (ScriptData s in scripts) s.Free();
            objects = null; known = null; bodies = null; behaviours = null; colliders = null; renderers = null; anims = null;
            sounds = null; agents = null; players = null; graphics = null; cams = null; particles = null; scripts = null;
            scale = null; onScale = null; groups = null; livePrefValues = null;
            ClearMore();
            toHide.Clear(); started.Clear();
            settleUntil = -1;
        }

        internal static void NewScene() { Clear(); allStarted.Clear(); NewSceneMore(); }

        internal static bool DoorMoving()
        {
            foreach (AnimatedStuff a in UnityEngine.Object.FindObjectsOfType<AnimatedStuff>())
                if (a != null && a.gameObject.name == "ProcessState") return true;
            return false;
        }

        internal static void Take()
        {
            Stopwatch w = Stopwatch.StartNew();
            FlushHidden(true);
            Clear();
            objects = new List<ObjRec>(); known = new HashSet<int>(); bodies = new List<BodyRec>();
            behaviours = new List<OnOff<Behaviour>>(); colliders = new List<OnOff<Collider>>(); renderers = new List<OnOff<Renderer>>();
            anims = new List<AnimRec>(); sounds = new List<SoundRec>(); agents = new List<AgentRec>(); players = new List<PlayerRec>();
            groups = new List<GroupRec>(); graphics = new List<GraphicRec>(); cams = new List<CamRec>(); particles = new List<ParticleRec>(); scripts = new List<ScriptData>();

            GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (GameObject root in roots)
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject go = t.gameObject;
                    known.Add(go.GetInstanceID());
                    objects.Add(new ObjRec
                    {
                        Go = go, T = t, Parent = t.parent, Active = go.activeSelf,
                        Pos = t.localPosition, Rot = t.localRotation, Scale = t.localScale,
                        Name = go.name, Tag = go.tag, Layer = go.layer
                    });
                }
                foreach (Rigidbody b in root.GetComponentsInChildren<Rigidbody>(true))
                    bodies.Add(new BodyRec { B = b, Vel = b.velocity, Spin = b.angularVelocity, Kinematic = b.isKinematic, Gravity = Flags.Gravity(b) });
                foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
                    colliders.Add(new OnOff<Collider> { C = c, On = c.enabled });
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                    renderers.Add(new OnOff<Renderer> { C = r, On = r.enabled });
                foreach (Behaviour b in root.GetComponentsInChildren<Behaviour>(true))
                {
                    if (b == null) continue;
                    behaviours.Add(new OnOff<Behaviour> { C = b, On = b.enabled });
                    ScriptData s = ScriptData.From(b);
                    if (s != null) scripts.Add(s);
                }
                foreach (Animation a in root.GetComponentsInChildren<Animation>(true)) anims.Add(ReadAnim(a));
                foreach (AudioSource a in root.GetComponentsInChildren<AudioSource>(true))
                    sounds.Add(new SoundRec { A = a, Looping = a.isPlaying && Flags.Loop(a) && a.clip != null, Clip = a.clip, Time = a.time, Volume = a.volume, Pitch = a.pitch });
                foreach (NavMeshAgent a in root.GetComponentsInChildren<NavMeshAgent>(true))
                {
                    bool live = a.enabled && a.gameObject.activeInHierarchy && a.isOnNavMesh;
                    bool path = live && Flags.HasPath(a);
                    agents.Add(new AgentRec { A = a, On = a.enabled, HasPath = path, Target = path ? a.destination : Vector3.zero, Speed = a.speed, Offset = a.baseOffset });
                }
                foreach (CharacterController c in root.GetComponentsInChildren<CharacterController>(true))
                    players.Add(new PlayerRec { C = c, On = c.enabled, Height = c.height, Center = c.center });
                foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true))
                {
                    TMP_Text label = g.TryCast<TMP_Text>();
                    graphics.Add(new GraphicRec { G = g, Color = g.color, Shown = g.canvasRenderer.GetColor(), Label = label, Text = label == null ? null : label.text });
                }
                foreach (CanvasGroup g in root.GetComponentsInChildren<CanvasGroup>(true)) groups.Add(new GroupRec { G = g, Alpha = g.alpha });
                foreach (Camera c in root.GetComponentsInChildren<Camera>(true)) cams.Add(new CamRec { C = c, Fov = c.fieldOfView });
                foreach (ParticleSystem p in root.GetComponentsInChildren<ParticleSystem>(true)) particles.Add(new ParticleRec { P = p, Playing = p.isPlaying });
            }
            TakeMore(roots);
            Step("scale", ReadScale);
            livePrefValues = Array.ConvertAll(livePrefs, k => PlayerPrefs.GetInt(k));
            Exists = true;
            Plugin.L.LogInfo("Checkpoint: " + objects.Count + " objects, " + scripts.Count + " scripts, " + w.ElapsedMilliseconds + " ms");
        }

        static AnimRec ReadAnim(Animation a)
        {
            AnimRec rec = new AnimRec { A = a, Playing = new List<AnimState>() };
            if (!a.isPlaying) return rec;
            int n = a.GetStateCount();
            for (int i = 0; i < n; i++)
            {
                AnimationState s = a.GetStateAtIndex(i);
                if (s != null && Flags.Playing(s) && s.weight > 0f) rec.Playing.Add(new AnimState { Name = s.name, Time = s.time, Speed = s.speed, Weight = s.weight });
            }
            return rec;
        }

        static void ReadScale()
        {
            onScale = new List<ItemSeedData>();
            scale = UnityEngine.Object.FindObjectOfType<WeightController>();
            if (scale == null || scale.CurrentItems == null) return;
            foreach (ItemSeedData d in UnityEngine.Object.FindObjectsOfType<ItemSeedData>())
                if (scale.CurrentItems.Contains(d)) onScale.Add(d);
        }

        static void WriteScale()
        {
            if (scale == null || scale.CurrentItems == null) return;
            scale.CurrentItems.Clear();
            foreach (ItemSeedData d in onScale) if (d != null) scale.CurrentItems.Add(d);
        }

        internal static void Restore()
        {
            Stopwatch w = Stopwatch.StartNew();
            settleUntil = Time.time + 0.3f;
            toHide.Clear();

            Step("coroutines", StopNewCoroutines);
            Step("controllers off", () =>
            {
                foreach (PlayerRec p in players) if (p.C != null) p.C.enabled = false;
                foreach (AgentRec a in agents) if (a.A != null) a.A.enabled = false;
            });
            Step("parents", () =>
            {
                foreach (ObjRec o in objects)
                    if (o.Go != null && o.T.parent != o.Parent && (object.ReferenceEquals(o.Parent, null) || o.Parent != null)) o.T.SetParent(o.Parent, false);
            });
            Step("new objects", RemoveNewObjects);
            Step("on/off", () => Each(objects, o => { if (o.Go != null && o.Go.activeSelf != o.Active) o.Go.SetActive(o.Active); }));
            Step("animation stop", () => Each(anims, r => { if (r.A != null && r.Playing.Count == 0 && r.A.isPlaying) r.A.Stop(); }));
            Step("objects", () => Each(objects, o =>
            {
                if (o.Go == null) return;
                if (o.T.localPosition != o.Pos) o.T.localPosition = o.Pos;
                if (o.T.localRotation != o.Rot) o.T.localRotation = o.Rot;
                if (o.T.localScale != o.Scale) o.T.localScale = o.Scale;
                if (o.Go.name != o.Name) o.Go.name = o.Name;
                if (o.Go.tag != o.Tag) o.Go.tag = o.Tag;
                if (o.Go.layer != o.Layer) o.Go.layer = o.Layer;
            }));
            Step("colliders", () => Each(colliders, c => { if (c.C != null && c.C.enabled != c.On) c.C.enabled = c.On; }));
            Step("renderers", () => Each(renderers, c => { if (c.C != null && c.C.enabled != c.On) c.C.enabled = c.On; }));
            Step("physics sync", Physics.SyncTransforms);
            Step("hinges", RestoreHinges);
            Step("bodies", () => Each(bodies, r =>
            {
                if (r.B == null) return;
                if (r.B.isKinematic != r.Kinematic) r.B.isKinematic = r.Kinematic;
                if (Flags.Gravity(r.B) != r.Gravity) r.B.useGravity = r.Gravity;
                if (!r.Kinematic) { r.B.velocity = r.Vel; r.B.angularVelocity = r.Spin; }
            }));
            Step("animations", () => Each(anims, r =>
            {
                if (r.A == null || r.Playing.Count == 0 || !r.A.gameObject.activeInHierarchy) return;
                r.A.Stop();
                foreach (AnimState s in r.Playing)
                {
                    AnimationState st = r.A[s.Name];
                    if (st == null) continue;
                    st.enabled = true; st.weight = s.Weight; st.speed = s.Speed; st.time = s.Time;
                }
            }));
            Step("behaviours", () => Each(behaviours, c => { if (c.C != null && c.C.enabled != c.On) c.C.enabled = c.On; }));
            Step("agents", () => Each(agents, r =>
            {
                if (r.A == null) return;
                r.A.enabled = r.On;
                r.A.speed = r.Speed;
                r.A.baseOffset = r.Offset;
                if (!r.On || !r.A.gameObject.activeInHierarchy || !r.A.isOnNavMesh) return;
                r.A.velocity = Vector3.zero;
                if (r.HasPath) r.A.SetDestination(r.Target);
            }));
            Step("player", () => Each(players, r =>
            {
                if (r.C == null) return;
                r.C.height = r.Height; r.C.center = r.Center; r.C.enabled = r.On;
            }));
            Step("screen", () =>
            {
                Each(graphics, r =>
                {
                    if (r.G == null) return;
                    if (r.G.color != r.Color) r.G.color = r.Color;
                    r.G.canvasRenderer.SetColor(r.Shown);
                    r.G.CrossFadeColor(r.Shown, 0f, true, true, true);
                    if (r.Label != null && r.Label.text != r.Text) r.Label.text = r.Text;
                });
                Each(groups, r => { if (r.G != null && r.G.alpha != r.Alpha) r.G.alpha = r.Alpha; });
                Each(cams, r => { if (r.C != null) r.C.fieldOfView = r.Fov; });
            });
            Step("sounds", () => Each(sounds, r =>
            {
                if (r.A == null) return;
                if (!r.Looping) { if (r.A.isPlaying) r.A.Stop(); }
                if (r.A.clip != r.Clip) r.A.clip = r.Clip;
                r.A.volume = r.Volume; r.A.pitch = r.Pitch;
                if (r.Looping && !r.A.isPlaying && r.A.isActiveAndEnabled) { r.A.Play(); r.A.time = r.Time; }
            }));
            Step("particles", () => Each(particles, r =>
            {
                if (r.P == null || r.P.isPlaying == r.Playing) return;
                if (r.Playing) r.P.Play(false); else r.P.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }));
            RestoreMore();
            Step("scale", WriteScale);
            Step("prefs", () => { for (int i = 0; i < livePrefs.Length; i++) PlayerPrefs.SetInt(livePrefs[i], livePrefValues[i]); });
            Step("collision", () => { foreach (PlayerVsEnemyCollisionTrigger t in UnityEngine.Object.FindObjectsOfType<PlayerVsEnemyCollisionTrigger>()) t.TurnBackOn(); });
            Step("scripts", () => Each(scripts, s => { s.Revive(); s.Write(); }));
            Plugin.L.LogInfo("Rewind took " + w.ElapsedMilliseconds + " ms");
        }

        static void StopNewCoroutines()
        {
            foreach (Started s in started)
                if (s.Owner != null && s.Routine != null) s.Owner.StopCoroutine(s.Routine);
            started.Clear();
        }

        static void RemoveNewObjects()
        {
            List<GameObject> gone = new List<GameObject>();
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (known.Contains(t.gameObject.GetInstanceID())) continue;
                    Transform p = t.parent;
                    if (p == null || known.Contains(p.gameObject.GetInstanceID())) gone.Add(t.gameObject);
                }
            reallyDestroy = true;
            try { foreach (GameObject g in gone) { g.SetActive(false); UnityEngine.Object.Destroy(g); } }
            finally { reallyDestroy = false; }
        }

        static void Each<T>(List<T> list, Action<T> act)
        {
            int failed = 0; Exception first = null;
            foreach (T x in list) { try { act(x); } catch (Exception e) { failed++; if (first == null) first = e; } }
            if (failed > 0) Plugin.L.LogWarning(failed + "x " + typeof(T).Name + " could not be restored: " + first);
        }

        static void Step(string name, Action act)
        {
            try { act(); }
            catch (Exception e) { Plugin.L.LogError("Checkpoint step '" + name + "': " + e); }
        }

        internal static bool HideInstead(UnityEngine.Object obj, float delay)
        {
            if (reallyDestroy || !Practice.Active || !Identity.Ready || obj == null) return false;
            try
            {
                GameObject go = obj.TryCast<GameObject>();
                if (go == null) return SwitchOffInstead(obj);
                if (Keep(go))
                {
                    toHide.Add(new Hidden { Go = go, At = Time.time + delay });
                    return true;
                }
                List<Transform> save = null;
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                    if (Keep(t.gameObject) && !Keep(t.parent.gameObject))
                        (save ?? (save = new List<Transform>())).Add(t);
                if (save != null)
                    foreach (Transform t in save) { t.SetParent(null, true); t.gameObject.SetActive(false); }
            }
            catch (Exception e) { Practice.Oops("HideInstead", e); }
            return false;
        }

        static bool Keep(GameObject go)
        {
            int id = go.GetInstanceID();
            return Identity.Has(id) || (Exists && known.Contains(id));
        }

        internal static void FlushHidden(bool all = false)
        {
            for (int i = toHide.Count - 1; i >= 0; i--)
            {
                Hidden d = toHide[i];
                if (!all && Time.time < d.At) continue;
                toHide.RemoveAt(i);
                if (d.Go == null) continue;
                // or the scale keeps counting it
                foreach (ItemSeedData s in d.Go.GetComponentsInChildren<ItemSeedData>(true)) s.OnDestroy();
                d.Go.SetActive(false);
                Identity.MarkHidden(d.Go.GetInstanceID());
            }
        }

        internal static void CoroutineStarted(MonoBehaviour owner, Coroutine routine)
        {
            if (!Practice.Active || owner == null || routine == null) return;
            try
            {
                if (!ScriptData.IsGameScript(owner)) return;
                Started s = new Started { Owner = owner, Routine = routine };
                if (Exists) started.Add(s);
                if (allStarted.Count > 20000) allStarted.RemoveRange(0, 10000);
                allStarted.Add(s);
            }
            catch (Exception e) { Practice.Oops("CoroutineStarted", e); }
        }
    }
}
