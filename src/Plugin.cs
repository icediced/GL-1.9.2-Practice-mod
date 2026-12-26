using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace GrannyPractice
{
    [BepInPlugin(Id, "Granny Practice", Version)]
    public class Plugin : BasePlugin
    {
        public const string Id = "granny.legacy.practice";
        public const string Version = "1.2.2";

        internal static ManualLogSource L;

        internal static ConfigEntry<KeyCode> MenuKey, CheckpointKey, RewindKey, FreezeKey, SpeedKey;
        internal static ConfigEntry<KeyCode>[] AllKeys;
        internal static readonly string[] KeyTitles = { "Open menu", "Set checkpoint", "Rewind", "Freeze / unfreeze Granny", "Fast walking" };
        internal static ConfigEntry<float> SpeedMultiplier;
        internal static ConfigEntry<bool> UnfreezeOnRewind, AutoRewind;

        public override void Load()
        {
            L = Log;
            MenuKey = Config.Bind("Keys", "Menu", KeyCode.F6, "Opens the practice menu. F1, F2, F3 and R are used by GLSpeedrunMod.");
            CheckpointKey = Config.Bind("Keys", "SetCheckpoint", KeyCode.F7, "Sets the checkpoint.");
            RewindKey = Config.Bind("Keys", "Rewind", KeyCode.F8, "Goes back to the checkpoint.");
            FreezeKey = Config.Bind("Keys", "ToggleFreeze", KeyCode.F9, "Freezes / unfreezes Granny and Grandpa.");
            SpeedKey = Config.Bind("Keys", "ToggleSpeed", KeyCode.Mouse4, "Fast walking. Mouse4 = 'mouse 5' (front side button), Mouse3 = back side button.");
            AllKeys = new[] { MenuKey, CheckpointKey, RewindKey, FreezeKey, SpeedKey };
            SpeedMultiplier = Config.Bind("Settings", "SpeedMultiplier", 3f, "How fast 'fast walking' is.");
            UnfreezeOnRewind = Config.Bind("Settings", "UnfreezeOnRewind", true, "Granny starts moving as soon as you rewind.");
            AutoRewind = Config.Bind("Settings", "AutoRewind", true, "Rewind by itself after you escape. Getting caught always rewinds, otherwise a game over would lose the checkpoint.");

            Settings.GiveBack();
            Patches.Apply(new Harmony(Id));
            AddComponent<Practice>();
            L.LogInfo("Loaded. Menu key: " + MenuKey.Value);
        }
    }
}
