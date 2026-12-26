using System.Collections.Generic;
using UnityEngine;

namespace GrannyPractice
{
    internal static class Ui
    {
        internal static int Page;

        class Note { public string Text; public float Start; }
        static readonly List<Note> notes = new List<Note>();
        const float NoteTime = 4.5f, FadeTime = 1.5f;

        static GUIStyle label, button;
        static float k = 1f;

        static readonly Color Back = new Color(0.05f, 0.05f, 0.07f, 0.94f);
        static readonly Color Red = new Color(0.85f, 0.13f, 0.13f, 1f);
        static readonly Color Green = new Color(0.16f, 0.55f, 0.25f, 1f);
        static readonly Color Grey = new Color(0.18f, 0.18f, 0.22f, 1f);

        // GUI.Button doesnt get clicks in this game
        static bool clicked;
        static Vector2 mouse;

        internal static void ReadMouse()
        {
            Vector3 m = Input.mousePosition;
            mouse = new Vector2(m.x, Screen.height - m.y);
            clicked = Practice.MenuOpen && Input.GetMouseButtonDown(0);
        }

        internal static void Notify(string text)
        {
            notes.Add(new Note { Text = text, Start = Time.unscaledTime });
            if (notes.Count > 5) notes.RemoveAt(0);
        }

        internal static void Draw()
        {
            if (!Practice.ModeOn && !Practice.MenuOpen) { notes.Clear(); return; }
            if (label == null) MakeStyles();
            k = Screen.height / 1080f;
            GUI.depth = -1000;
            if (Practice.Loading) LoadingScreen();
            if (Practice.ModeOn) { Watermark(); Notes(); }
            if (Practice.MenuOpen) Menu();
            GUI.color = Color.white;
        }

        static void MakeStyles()
        {
            label = NewStyle();
            button = NewStyle();
            button.alignment = TextAnchor.MiddleCenter;
        }

        static GUIStyle NewStyle()
        {
            GUIStyle s = new GUIStyle();
            s.font = GUI.skin.font;
            s.fontStyle = FontStyle.Bold;
            s.wordWrap = false;
            s.normal.textColor = Color.white;
            s.hover.textColor = Color.white;
            s.active.textColor = Color.white;
            return s;
        }

        static Rect R(float x, float y, float w, float h) { return new Rect(x * k, y * k, w * k, h * k); }

        static void Box(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static void Text(Rect r, string s, int size, Color c, TextAnchor anchor)
        {
            label.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * k));
            label.alignment = anchor;
            GUI.color = new Color(0f, 0f, 0f, c.a * 0.9f);
            GUI.Label(new Rect(r.x + 2 * k, r.y + 2 * k, r.width, r.height), s, label);
            GUI.color = c;
            GUI.Label(r, s, label);
            GUI.color = Color.white;
        }

        static bool Button(Rect r, string s, Color c, int size = 22)
        {
            bool hover = r.Contains(mouse);
            Box(r, hover ? Color.Lerp(c, Color.white, 0.18f) : c);
            button.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * k));
            GUI.Label(r, s, button);
            if (!hover || !clicked) return false;
            clicked = false;
            Plugin.L.LogInfo("Button: " + s);
            return true;
        }

        static void Watermark()
        {
            float right = Screen.width / k;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.5f);
            Color c = Color.Lerp(new Color(1f, 0.15f, 0.15f, 1f), new Color(1f, 0.65f, 0.1f, 1f), pulse);
            Box(R(right - 330, 18, 310, 62), new Color(0f, 0f, 0f, 0.55f));
            Box(R(right - 24, 18, 4, 62), c);
            Text(R(right - 330, 20, 296, 36), "PRACTICE MODE", 30, c, TextAnchor.MiddleRight);
            string sub = "not a valid run";
            if (Practice.Active)
                sub = (Practice.Frozen ? "granny frozen" : "granny active") + (Practice.SpeedOn ? " | fast" : "") + (Checkpoint.Exists ? " | checkpoint" : "") + " | not a valid run";
            Text(R(right - 330, 54, 296, 22), sub, 15, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleRight);
        }

        static void Notes()
        {
            float now = Time.unscaledTime;
            notes.RemoveAll(n => now - n.Start > NoteTime);
            float right = Screen.width / k, y = 1080 - 90;
            for (int i = notes.Count - 1; i >= 0; i--)
            {
                float a = Mathf.Clamp01((NoteTime - (now - notes[i].Start)) / FadeTime);
                Text(R(right - 1030, y, 1000, 40), notes[i].Text, 26, new Color(1f, 1f, 1f, a), TextAnchor.MiddleRight);
                y -= 42;
            }
        }

        static float X, Y, W;

        static void Menu()
        {
            float sw = Screen.width / k;
            if ((!Practice.ModeOn && !(Page == 3 && Practice.InMenu)) || (Page == 1 && !Practice.Active)) Page = 0;
            W = Page != 0 ? 1000 : 640;
            float h = Page == 3 ? 586 : Page != 0 ? 830 : Practice.Active ? 758 : !Practice.InMenu ? 330 : Practice.ModeOn ? 470 : 400;
            X = (sw - W) / 2; Y = (1080 - h) / 2;

            Box(R(X - 3, Y - 3, W + 6, h + 6), Red);
            Box(R(X, Y, W, h), Back);
            Text(R(X + 24, Y + 14, 500, 44), "GRANNY PRACTICE", 32, Color.white, TextAnchor.MiddleLeft);
            if (Button(R(X + W - 58, Y + 16, 40, 40), "X", Red)) { Practice.CloseMenu(); return; }

            if (Page == 3) KeysPage();
            else if (Page == 2) ScenariosPage();
            else if (!Practice.Active) ModePage();
            else if (Page == 1) ItemsPage();
            else MainPage();
        }

        static void ModePage()
        {
            float y = Y + 90;
            if (Practice.InMenu)
            {
                if (Button(R(X + 24, y, W - 48, 70), "Practice mode: " + (Practice.ModeOn ? "ON" : "OFF"), Practice.ModeOn ? Green : Grey, 28))
                {
                    Practice.ModeOn = !Practice.ModeOn;
                    if (Practice.ModeOn) Notify("Practice mode is ON - pick your settings and press play");
                }
                Text(R(X + 24, y + 90, W - 48, 30), "1. Turn it on here   2. Choose preset, difficulty, seed", 20, Color.white, TextAnchor.MiddleCenter);
                Text(R(X + 24, y + 122, W - 48, 30), "3. Press play and set up your checkpoint", 20, Color.white, TextAnchor.MiddleCenter);
                Text(R(X + 24, y + 170, W - 48, 30), "No coins or achievements are earned from escapes in practice mode", 17, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);
                if (Practice.ModeOn && Button(R(X + 24, y + 220, W - 48, 60), "SAVED SCENARIOS", Grey, 24)) { OpenScenarios(); return; }
                if (Button(R(X + 24, y + (Practice.ModeOn ? 290 : 220), W - 48, 60), "KEYBINDS", Grey, 24)) OpenKeys();
            }
            else
            {
                Text(R(X + 24, y, W - 48, 60), "Practice mode is OFF", 30, Color.white, TextAnchor.MiddleCenter);
                Text(R(X + 24, y + 70, W - 48, 40), "Go to the main menu to turn it on", 22, Color.white, TextAnchor.MiddleCenter);
            }
        }

        static void MainPage()
        {
            float y = Y + 80, w = W - 48, half = (w - 12) / 2;
            if (Button(R(X + 24, y, w, 64), "SET CHECKPOINT   [" + KeyName(Plugin.CheckpointKey) + "]", Green, 26)) Practice.AskCheckpoint();
            y += 76;
            if (Button(R(X + 24, y, w, 64), "REWIND   [" + KeyName(Plugin.RewindKey) + "]", Checkpoint.Exists ? Red : Grey, 26)) Practice.AskRewind();
            y += 76;
            if (Button(R(X + 24, y, half, 56), "SPAWN ITEMS", Grey, 24)) { Page = 1; return; }
            if (Button(R(X + 24 + half + 12, y, half, 56), "SCENARIOS", Grey, 24)) { OpenScenarios(); return; }
            y += 68;
            if (Button(R(X + 24, y, w, 56), "KEYBINDS", Grey, 24)) { OpenKeys(); return; }
            y += 80;

            if (Button(R(X + 24, y, w, 50), "Granny: " + (Practice.Frozen ? "FROZEN" : "MOVING") + "   [" + KeyName(Plugin.FreezeKey) + "]", Practice.Frozen ? Green : Red))
                Practice.SetFrozen(!Practice.Frozen, false);
            y += 60;
            Toggle(R(X + 24, y, w, 50), "Unfreeze Granny when I rewind", Plugin.UnfreezeOnRewind);
            y += 60;
            Toggle(R(X + 24, y, w, 50), "Auto-rewind after escaping", Plugin.AutoRewind);
            y += 60;

            if (Button(R(X + 24, y, half, 50), "Fast walk: " + (Practice.SpeedOn ? "ON" : "OFF") + " [" + KeyName(Plugin.SpeedKey) + "]", Practice.SpeedOn ? Green : Grey, 20))
                Practice.SetSpeed(!Practice.SpeedOn);
            float x2 = X + 24 + half + 12;
            if (Button(R(x2, y, 60, 50), "-", Grey)) Speed(-0.5f);
            Text(R(x2 + 60, y, half - 120, 50), "speed x" + Plugin.SpeedMultiplier.Value.ToString("0.0"), 20, Color.white, TextAnchor.MiddleCenter);
            if (Button(R(x2 + half - 60, y, 60, 50), "+", Grey)) Speed(0.5f);
            y += 66;
            Text(R(X + 24, y, w, 28), "The game is paused while this menu is open", 16, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
        }

        static void Toggle(Rect r, string text, BepInEx.Configuration.ConfigEntry<bool> e)
        {
            if (Button(r, text + ": " + (e.Value ? "YES" : "NO"), e.Value ? Green : Grey)) e.Value = !e.Value;
        }

        static void Speed(float d) { Plugin.SpeedMultiplier.Value = Mathf.Clamp(Plugin.SpeedMultiplier.Value + d, 1.5f, 6f); }

        static int binding = -1;
        static KeyCode[] codes;

        internal static bool Binding { get { return binding >= 0; } }
        static void OpenKeys() { StopTyping(); Page = 3; }

        internal static string KeyName(BepInEx.Configuration.ConfigEntry<KeyCode> e)
        {
            KeyCode c = e.Value;
            if (c == KeyCode.None) return "no key";
            if (c == KeyCode.Mouse0) return "Left click";
            if (c == KeyCode.Mouse1) return "Right click";
            if (c == KeyCode.Mouse2) return "Middle click";
            if (c > KeyCode.Mouse2 && c <= KeyCode.Mouse6) return "Mouse " + (c - KeyCode.Mouse0 + 1);
            if (c >= KeyCode.Alpha0 && c <= KeyCode.Alpha9) return (c - KeyCode.Alpha0).ToString();
            return c.ToString();
        }

        internal static void ReadBind()
        {
            if (!Binding) return;
            if (!Practice.MenuOpen || Input.GetKeyDown(KeyCode.Escape)) { binding = -1; return; }
            if (codes == null) codes = (KeyCode[])System.Enum.GetValues(typeof(KeyCode));
            foreach (KeyCode c in codes)
            {
                if (c == KeyCode.None || c == KeyCode.Mouse0 || c > KeyCode.Mouse6 || !Input.GetKeyDown(c)) continue;
                BepInEx.Configuration.ConfigEntry<KeyCode> mine = Plugin.AllKeys[binding];
                KeyCode old = mine.Value;
                binding = -1;
                foreach (BepInEx.Configuration.ConfigEntry<KeyCode> other in Plugin.AllKeys)
                    if (other != mine && other.Value == c) other.Value = old;
                mine.Value = c;
                return;
            }
        }

        static void KeysPage()
        {
            if (Button(R(X + 370, Y + 16, 180, 40), "< Back", Grey)) { StopTyping(); Page = 0; return; }
            float y = Y + 84, w = W - 48;
            Text(R(X + 24, y, w, 30), "Click a key, then press the new key or mouse button. A key that is already used here swaps.", 19, Color.white, TextAnchor.MiddleLeft);
            y += 48;
            for (int i = 0; i < Plugin.AllKeys.Length; i++)
            {
                Text(R(X + 24, y, 500, 54), Plugin.KeyTitles[i], 24, Color.white, TextAnchor.MiddleLeft);
                bool now = binding == i;
                if (Button(R(X + 24 + w - 400, y, 400, 54), now ? "Press a key..." : KeyName(Plugin.AllKeys[i]), now ? Red : Grey, 24)) { binding = now ? -1 : i; return; }
                y += 64;
            }
            y += 8;
            if (Button(R(X + 24, y, 300, 50), "Reset all keys", Grey, 20))
            {
                binding = -1;
                foreach (BepInEx.Configuration.ConfigEntry<KeyCode> e in Plugin.AllKeys) e.Value = (KeyCode)e.DefaultValue;
                return;
            }
            Text(R(X + 344, y, w - 320, 50), "R and F1 - F3 are already used by GLSpeedrunMod", 17, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft);
        }

        const int Rows = 10;
        static int first;
        static string typed, renaming, deleting;

        internal static bool Typing { get { return typed != null; } }
        internal static void StopTyping() { typed = renaming = deleting = null; binding = -1; }

        static void OpenScenarios() { StopTyping(); first = 0; Page = 2; }

        internal static void ReadText()
        {
            if (!Typing) return;
            foreach (char c in Input.inputString)
            {
                if (c == '\b') { if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1); }
                else if (c == '\n' || c == '\r') { FinishTyping(); return; }
                else if (typed.Length < Saves.MaxName && Saves.Allowed(c)) typed += c;
            }
        }

        static void FinishTyping()
        {
            string name = typed, old = renaming;
            if (name.Trim().Length == 0) return;
            StopTyping();
            if (old == null) { Practice.AskSave(name); return; }
            try { Saves.Rename(old, name); }
            catch (System.Exception e) { Plugin.L.LogError("Rename: " + e); Notify("Renaming failed"); Saves.Refresh(); }
        }

        static void ScenariosPage()
        {
            if (Button(R(X + 370, Y + 16, 180, 40), "< Back", Grey)) { StopTyping(); Page = 0; return; }
            float y = Y + 80, w = W - 48;
            if (Typing)
            {
                Box(R(X + 24, y, w - 300, 60), Color.white);
                Box(R(X + 27, y + 3, w - 306, 54), Back);
                string caret = Time.unscaledTime % 1f < 0.5f ? "|" : "";
                Text(R(X + 40, y, w - 330, 60), typed.Length == 0 ? "Type a name" + caret : typed + caret, 26, new Color(1, 1, 1, typed.Length == 0 ? 0.5f : 1f), TextAnchor.MiddleLeft);
                if (Button(R(X + 24 + w - 288, y, 138, 60), "OK", typed.Trim().Length > 0 ? Green : Grey, 24)) { FinishTyping(); return; }
                if (Button(R(X + 24 + w - 138, y, 138, 60), "Cancel", Grey, 24)) { StopTyping(); return; }
            }
            else if (!Practice.Active)
                Text(R(X + 24, y, w, 60), "Click a scenario to play it. New ones are saved inside a game.", 22, Color.white, TextAnchor.MiddleCenter);
            else if (Button(R(X + 24, y, w, 60), Checkpoint.Exists ? "SAVE MY CHECKPOINT AS A SCENARIO" : "SAVE THIS MOMENT AS A SCENARIO", Green, 24))
            { StopTyping(); typed = ""; return; }
            y += 80;

            List<string> list = Saves.List;
            if (first >= list.Count) first = System.Math.Max(0, (list.Count - 1) / Rows * Rows);
            if (list.Count == 0) Text(R(X + 24, y + 200, w, 40), "Nothing saved yet", 24, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter);
            for (int i = first; i < list.Count && i < first + Rows; i++)
            {
                string name = list[i];
                if (Button(R(X + 24, y, w - 300, 50), name, Grey, 24)) { Practice.AskLoad(name); return; }
                if (Button(R(X + 24 + w - 288, y, 138, 50), "Rename", Grey, 20)) { StopTyping(); renaming = name; typed = name; return; }
                if (Button(R(X + 24 + w - 138, y, 138, 50), deleting == name ? "Sure?" : "Delete", deleting == name ? Red : Grey, 20))
                {
                    if (deleting != name) { StopTyping(); deleting = name; return; }
                    StopTyping();
                    try { Saves.Delete(name); }
                    catch (System.Exception e) { Plugin.L.LogError("Delete: " + e); Notify("Deleting failed"); Saves.Refresh(); }
                    return;
                }
                y += 58;
            }
            if (list.Count <= Rows) return;
            y = Y + 760;
            if (first > 0 && Button(R(X + 24, y, 160, 46), "< Previous", Grey, 20)) { first -= Rows; return; }
            Text(R(X + 24, y, w, 46), (first / Rows + 1) + " / " + ((list.Count - 1) / Rows + 1), 20, Color.white, TextAnchor.MiddleCenter);
            if (first + Rows < list.Count && Button(R(X + 24 + w - 160, y, 160, 46), "Next >", Grey, 20)) first += Rows;
        }

        static void LoadingScreen()
        {
            Box(new Rect(0, 0, Screen.width, Screen.height), Color.black);
            Text(R(Screen.width / k / 2 - 700, 480, 1400, 60), "Loading: " + Practice.LoadingName, 40, Color.white, TextAnchor.MiddleCenter);
        }

        static void ItemsPage()
        {
            if (Button(R(X + 370, Y + 16, 180, 40), "< Back", Grey)) { Page = 0; return; }
            Text(R(X + 570, Y + 16, 350, 40), "drops right in front of you", 18, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft);
            List<Items.Entry> list = Items.All;
            const int cols = 4;
            float cw = (W - 48 - 10 * (cols - 1)) / cols;
            for (int i = 0; i < list.Count; i++)
            {
                Rect r = R(X + 24 + (i % cols) * (cw + 10), Y + 78 + (i / cols) * 49, cw, 42);
                if (Button(r, list[i].Name, Grey, 18)) Items.Spawn(list[i]);
            }
        }
    }
}
