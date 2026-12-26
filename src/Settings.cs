using System;
using System.IO;
using System.Text;
using BepInEx;
using UnityEngine;

namespace GrannyPractice
{
    internal static class Settings
    {
        static readonly string[] keys =
        {
            "Arachno", "CURVERSION", "Chase", "Dark", "Diff", "EL", "Extras", "FlashL", "FlashLUnable", "FlashLightIsOn", "GameSeed",
            "GlitchesAndShit", "Grandpa", "Granny", "GrannyWP", "Holiday", "LightsHouse", "Limping", "MoreTraps", "PoisonTrap",
            "PresetChoosin", "RandomSeed", "RoboDesigns", "SPE", "SlendrinaEnemy", "Textures", "VARIETYOFF"
        };

        internal static string Current = "";

        static string BackupFile { get { return Path.Combine(Paths.ConfigPath, "GrannyPractice settings backup.txt"); } }

        internal static string Read(int? seed = null)
        {
            StringBuilder s = new StringBuilder();
            foreach (string k in keys)
            {
                string v = PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k).ToString() : "-";
                if (seed != null && k == "RandomSeed") v = "0";
                if (seed != null && k == "GameSeed") v = seed.Value.ToString();
                s.Append(k).Append('=').Append(v).Append(';');
            }
            return s.ToString();
        }

        static void Write(string settings)
        {
            foreach (string part in settings.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = part.Split('=');
                if (kv.Length != 2 || Array.IndexOf(keys, kv[0]) < 0) continue;
                int v;
                if (kv[1] == "-") PlayerPrefs.DeleteKey(kv[0]);
                else if (int.TryParse(kv[1], out v)) PlayerPrefs.SetInt(kv[0], v);
            }
        }

        internal static void Use(string settings)
        {
            if (!File.Exists(BackupFile)) File.WriteAllText(BackupFile, Read());
            Write(settings);
        }

        internal static void GiveBack()
        {
            try
            {
                if (!File.Exists(BackupFile)) return;
                Write(File.ReadAllText(BackupFile));
                PlayerPrefs.Save();
                File.Delete(BackupFile);
                Plugin.L.LogInfo("Your own game settings are back");
            }
            catch (Exception e) { Plugin.L.LogError("Giving back settings: " + e); }
        }
    }
}
