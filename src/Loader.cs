using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GrannyPractice
{
    public partial class Practice
    {
        const float FastTime = 20f, SettleTime = 4f, GiveUpAfter = 45f;

        internal static bool Loading { get { return stage != Stage.None; } }
        internal static string LoadingName = "";

        enum Stage { None, StartGame, WaitForGame, Settle }
        static Stage stage;
        static Scenario scenario;
        static string wantSave, wantLoad;
        static float ready, giveUpAt, volume;
        static int settleFrames;

        internal static void AskSave(string name) { wantSave = name; }
        internal static void AskLoad(string name) { if (!Loading) wantLoad = name; }

        static void LoaderUpdate()
        {
            if (wantSave != null) { string n = wantSave; wantSave = null; if (Active) Save(n); }
            if (wantLoad != null) { string n = wantLoad; wantLoad = null; if (ModeOn) Open(n); }
            if (stage == Stage.WaitForGame) WaitForGame();
            else if (stage == Stage.Settle && --settleFrames <= 0)
            {
                StopLoading();
                DoRewind();
                Ui.Notify("Loaded: " + LoadingName);
            }
        }

        static void LoaderLateUpdate()
        {
            if (!Loading) return;
            if (stage == Stage.StartGame) { StartGame(); return; }
            if (AudioListener.volume > 0f) { volume = AudioListener.volume; AudioListener.volume = 0f; }
            if (stage == Stage.WaitForGame) Time.timeScale = FastTime;
        }

        static void Save(string name)
        {
            try
            {
                if (!Checkpoint.Exists) DoCheckpoint();
                if (!Checkpoint.Exists) return;
                name = Saves.FreeName(name);
                Saves.Write(name, Settings.Current, Checkpoint.Write);
                Ui.Notify("SAVED: " + name);
            }
            catch (Exception e) { Plugin.L.LogError("Save: " + e); Ui.Notify("Saving failed, see the log"); }
        }

        static void Open(string name)
        {
            try { scenario = Saves.Open(name); }
            catch (Exception e) { Plugin.L.LogError("Open " + name + ": " + e); Ui.Notify("Can't read this scenario"); return; }
            LoadingName = name;
            if (MenuOpen) CloseMenu();
            volume = AudioListener.volume;
            bool same = Active && Identity.Ready && welcomed && Settings.Current == scenario.Settings;
            Plugin.L.LogInfo("Loading '" + name + "', " + (same ? "same game" : "new game"));
            if (same) Apply(); else stage = Stage.StartGame;
        }

        static void StartGame()
        {
            try
            {
                Settings.Use(scenario.Settings);
                Paused.IsPaused = false;
                Time.timeScale = 1f;
                ready = 0f;
                giveUpAt = Time.unscaledTime + GiveUpAfter;
                stage = Stage.WaitForGame;
                SceneManager.LoadScene(GameScene);
            }
            catch (Exception e) { Plugin.L.LogError("StartGame: " + e); Fail(); }
        }

        static void WaitForGame()
        {
            if (Time.unscaledTime > giveUpAt) { Plugin.L.LogError("The game did not get ready in time"); Fail(); return; }
            if (!Active || !Identity.Ready) return;
            if (PlayerHasControl() && !WakingUp()) ready += Time.deltaTime; else ready = 0f;
            if (ready < SettleTime) return;
            if (Settings.Current != scenario.Settings) Plugin.L.LogWarning("Game was started with other choices: " + Settings.Current + " instead of " + scenario.Settings);
            welcomed = true;
            Apply();
        }

        static Days days;
        static bool WakingUp()
        {
            if (days == null) days = UnityEngine.Object.FindObjectOfType<Days>();
            if (days == null || days.PlayerBedAnim == null) return false;
            Transform bed = days.PlayerBedAnim.transform.parent;
            return bed != null && bed.gameObject.activeInHierarchy;
        }

        static void Apply()
        {
            try
            {
                Time.timeScale = 1f;
                Checkpoint.Read(scenario.Body, scenario.Old);
                Checkpoint.Restore();
                SetFrozen(true, false);
                settleFrames = 4;
                stage = Stage.Settle;
            }
            catch (Exception e)
            {
                Plugin.L.LogError("Load: " + e);
                Checkpoint.Clear();
                Fail();
            }
        }

        static void Fail()
        {
            StopLoading();
            Time.timeScale = 1f;
            Ui.Notify("Could not load the scenario, see the log");
        }

        static void StopLoading()
        {
            if (Loading && AudioListener.volume <= 0f) AudioListener.volume = volume;
            stage = Stage.None;
            scenario = null;
        }
    }
}
