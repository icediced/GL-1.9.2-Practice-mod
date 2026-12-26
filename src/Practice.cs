using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace GrannyPractice
{
    public partial class Practice : MonoBehaviour
    {
        public Practice(IntPtr ptr) : base(ptr) { }

        const string MenuScene = "Menu", GameScene = "Scene";

        internal static bool ModeOn;
        internal static bool InMenu, InGame;
        internal static bool Active { get { return ModeOn && InGame; } }
        internal static bool Frozen, SpeedOn, MenuOpen;

        internal static Inventory Inv;
        internal static PickRay Pick;
        internal static MobileFPS Fps;
        internal static PlayerStatus Status;
        internal static EnemyController Enemies;
        static AI_Granny granny;
        static AI_Grandpa grandpa;

        static int sceneHandle = -1;
        static float sceneTime;
        static bool welcomed, idleGranny, idleGrandpa;
        static bool wantCheckpoint, wantRewind;
        static float rewindAt = -1f, quitAt = -1f, attemptStart;
        static CursorLockMode oldLock;
        static bool oldVisible;

        void Update()
        {
            try
            {
                TrackScene();
                Keys();
                Ui.ReadMouse();
                Ui.ReadText();
                Ui.ReadBind();
                LoaderUpdate();
                if (!Active) return;
                if (Loading) { if (Frozen) HoldEnemies(); return; }
                Welcome();
                if (Frozen) HoldEnemies();
                if (quitAt > 0 && Time.unscaledTime >= quitAt) { quitAt = -1; LeaveToMenu(); return; }
                if (rewindAt > 0 && Time.unscaledTime >= rewindAt) { rewindAt = -1; wantRewind = true; }
                if (wantCheckpoint) { wantCheckpoint = false; DoCheckpoint(); }
                if (wantRewind) { wantRewind = false; DoRewind(); }
            }
            catch (Exception e) { Oops("Update", e); }
        }

        void LateUpdate()
        {
            try
            {
                if (Active) Checkpoint.FlushHidden();
                LoaderLateUpdate();
                if (MenuOpen) { FreeCursor(); if (InGame) Time.timeScale = 0f; }
            }
            catch (Exception e) { Oops("LateUpdate", e); }
        }

        void OnGUI()
        {
            try { Ui.Draw(); }
            catch (Exception e) { Oops("OnGUI", e); }
        }

        static float lastOops = -99;
        internal static void Oops(string where, Exception e)
        {
            if (Time.unscaledTime - lastOops < 2f) return;
            lastOops = Time.unscaledTime;
            Plugin.L.LogError(where + ": " + e);
        }

        static void TrackScene()
        {
            Scene s = SceneManager.GetActiveScene();
            if (s.handle != sceneHandle)
            {
                sceneHandle = s.handle;
                sceneTime = Time.unscaledTime;
                string n = s.name;
                InMenu = n == MenuScene;
                InGame = n == GameScene;
                if (MenuOpen) { MenuOpen = false; Ui.StopTyping(); BlockGameUi(false); }
                welcomed = idleGranny = idleGrandpa = false;
                SpeedOn = wantCheckpoint = wantRewind = false;
                rewindAt = quitAt = -1;
                Frozen = Active;
                Inv = null; Pick = null; Fps = null; Status = null; Enemies = null; granny = null; grandpa = null;
                Checkpoint.NewScene();
                Identity.Clear();
                if (Loading && !InGame) StopLoading();
                Plugin.L.LogInfo("Scene: " + n + "  practice=" + ModeOn);
                if (Active)
                {
                    SeedManager seeds = UnityEngine.Object.FindObjectOfType<SeedManager>();
                    Settings.Current = Settings.Read(seeds == null ? (int?)null : seeds.Seed);
                    Identity.Scan();
                }
            }
            if (Active && (Inv == null || Fps == null || Enemies == null || Pick == null || Status == null)) FindThings();
        }

        static void FindThings()
        {
            if (Inv == null) Inv = UnityEngine.Object.FindObjectOfType<Inventory>();
            if (Pick == null) Pick = UnityEngine.Object.FindObjectOfType<PickRay>();
            if (Fps == null) Fps = UnityEngine.Object.FindObjectOfType<MobileFPS>();
            if (Status == null) Status = UnityEngine.Object.FindObjectOfType<PlayerStatus>();
            if (Enemies == null) Enemies = UnityEngine.Object.FindObjectOfType<EnemyController>();
            if (Inv == null && Pick != null) Inv = Pick.Inventory;
            if (Enemies == null && Pick != null) Enemies = Pick.EnemyControl;
            if (Status == null && Pick != null) Status = Pick.PlayerStatus;
            if (Enemies != null)
            {
                if (granny == null && Enemies.Granny != null) granny = Enemies.Granny.GetComponent<AI_Granny>();
                if (grandpa == null && Enemies.Grandpa != null) grandpa = Enemies.Grandpa.GetComponent<AI_Grandpa>();
            }
        }

        static bool PlayerHasControl()
        {
            return Fps != null && Fps.enabled && Fps.isAllowedToMove && Fps.AbleToMove
                && (Status == null || (!Status.Killed && !Status.IsJumpscared));
        }

        static void Welcome()
        {
            if (welcomed) return;
            if (!PlayerHasControl() && Time.unscaledTime - sceneTime < 20f) return;
            welcomed = true;
            Ui.Notify("Practice mode is ON, set up checkpoint now");
        }

        static void Keys()
        {
            if (Loading || Ui.Binding) return;
            if (Input.GetKeyDown(Plugin.MenuKey.Value)) ToggleMenu();

            if (MenuOpen && InGame && !Paused.IsPaused) CloseMenu();

            if (!Active || (Paused.IsPaused && !MenuOpen)) return;
            if (Input.GetKeyDown(Plugin.CheckpointKey.Value)) wantCheckpoint = true;
            if (Input.GetKeyDown(Plugin.RewindKey.Value)) wantRewind = true;
            if (Input.GetKeyDown(Plugin.FreezeKey.Value)) SetFrozen(!Frozen, true);
            if (!MenuOpen && Input.GetKeyDown(Plugin.SpeedKey.Value)) SetSpeed(!SpeedOn);
        }

        internal static void SetSpeed(bool on)
        {
            SpeedOn = on;
            Ui.Notify(on ? "Fast walking ON (x" + Plugin.SpeedMultiplier.Value.ToString("0.#") + ")" : "Fast walking OFF");
        }

        internal static void AskCheckpoint() { wantCheckpoint = true; }
        internal static void AskRewind() { wantRewind = true; }

        internal static void ToggleMenu()
        {
            if (MenuOpen) { CloseMenu(); return; }
            if (InGame)
            {
                if (Paused.IsPaused) { Ui.Notify("Close the pause menu first"); return; }
                oldLock = Cursor.lockState;
                oldVisible = Flags.CursorVisible();
                Paused.IsPaused = true;
                Time.timeScale = 0f;
            }
            Ui.Page = 0;
            Saves.Refresh();
            MenuOpen = true;
            BlockGameUi(true);
        }

        static EventSystem gameUi;
        static void BlockGameUi(bool block)
        {
            if (block)
            {
                gameUi = EventSystem.current;
                if (gameUi != null) gameUi.enabled = false;
            }
            else
            {
                if (gameUi != null) gameUi.enabled = true;
                gameUi = null;
            }
        }

        internal static void CloseMenu()
        {
            if (!MenuOpen) return;
            MenuOpen = false;
            Ui.StopTyping();
            BlockGameUi(false);
            if (!InGame) return;
            Paused.IsPaused = false;
            Time.timeScale = 1f;
            Cursor.lockState = oldLock;
            Cursor.visible = oldVisible;
        }

        static void FreeCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        static void LeaveToMenu()
        {
            Time.timeScale = 1f;
            Paused.IsPaused = false;
            FreeCursor();
            SceneManager.LoadScene(MenuScene);
        }

        internal static void SetFrozen(bool on, bool tell)
        {
            Frozen = on;
            idleGranny = idleGrandpa = false;
            if (!on)
            {
                Release(granny != null ? granny.Agent : null);
                Release(grandpa != null ? grandpa.Agent : null);
            }
            if (tell) Ui.Notify(on ? "Granny is FROZEN" : "Granny is UNFROZEN");
        }

        static void HoldEnemies()
        {
            if (granny != null)
            {
                bool there = granny.gameObject.activeInHierarchy;
                if (there) { Hold(granny.Agent); if (!idleGranny) Idle(granny.Anim, granny.Idle); }
                idleGranny = there;
            }
            if (grandpa != null)
            {
                bool there = grandpa.gameObject.activeInHierarchy;
                if (there) { Hold(grandpa.Agent); if (!idleGrandpa) Idle(grandpa.Anim, grandpa.Idle); }
                idleGrandpa = there;
            }
        }

        static void Hold(NavMeshAgent a)
        {
            if (a == null || !a.enabled || !a.isOnNavMesh) return;
            if (!a.isStopped) a.isStopped = true;
            a.velocity = Vector3.zero;
        }

        static void Release(NavMeshAgent a)
        {
            if (a != null && a.enabled && a.gameObject.activeInHierarchy && a.isOnNavMesh) a.isStopped = false;
        }

        static void Idle(Animation anim, AnimationClip idle)
        {
            if (anim != null && idle != null) anim.CrossFade(idle.name);
        }

        static void DoCheckpoint()
        {
            if (!PlayerHasControl()) { Ui.Notify("Can't set a checkpoint right now (wait until you can walk)"); return; }
            if (Checkpoint.DoorMoving()) { Ui.Notify("A door or drawer is still moving, try again in a second"); return; }
            bool viaMenu = MenuOpen;
            if (viaMenu) CloseMenu();
            Checkpoint.Take();
            attemptStart = Time.time;
            Ui.Notify("CHECKPOINT SET - press " + Ui.KeyName(Plugin.RewindKey) + " to rewind to it");
        }

        static void DoRewind()
        {
            if (!Checkpoint.Exists) { Ui.Notify("No checkpoint yet - press " + Ui.KeyName(Plugin.CheckpointKey) + " to set one"); return; }
            if (MenuOpen) CloseMenu();
            rewindAt = quitAt = -1;
            Checkpoint.Restore();
            Paused.IsPaused = false;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SpeedOn = false;
            SetFrozen(Frozen && !Plugin.UnfreezeOnRewind.Value, false);
            attemptStart = Time.time;
            Ui.Notify(Frozen ? "Rewound (Granny is frozen, " + Ui.KeyName(Plugin.FreezeKey) + " to unfreeze)" : "Rewound - GO!");
        }

        internal static void Escaped()
        {
            if (rewindAt > 0 || quitAt > 0) return;
            string msg = "ESCAPED!";
            if (Checkpoint.Exists) msg += "  " + (Time.time - attemptStart).ToString("0.00") + "s since checkpoint";
            Ui.Notify(msg);
            if (!Checkpoint.Exists) { Ui.Notify("No checkpoint was set, going back to the main menu"); quitAt = Time.unscaledTime + 3f; }
            else if (Plugin.AutoRewind.Value) rewindAt = Time.unscaledTime + 1.5f;
            else Ui.Notify("Press " + Ui.KeyName(Plugin.RewindKey) + " to rewind");
        }

        internal static bool Caught()
        {
            if (!Active || !Checkpoint.Exists) return false;
            Ui.Notify("CAUGHT after " + (Time.time - attemptStart).ToString("0.00") + "s");
            wantRewind = true;
            return true;
        }
    }
}
