// Hall Pass - mod menu for Kindergarten 1 and 2 (Unity 2020.3 Mono, BepInEx 5)
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace HallPass
{
    [BepInPlugin("dropprompt.hallpass", "Hall Pass", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Version = "1.0.0";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            Cfg.Load(Config);
            int ok = Hooks.Apply();
            var go = new GameObject("HallPass") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Runner>();
            Log.LogInfo("Hall Pass " + Version + " ready in " + Application.productName + ", " + ok + "/" + Hooks.Total + " hooks. Press F6.");
        }
    }

    // The game never touches this object, so the mod survives every scene change.
    public class Runner : MonoBehaviour
    {
        void Update() { Guard.Run("update", Core.Tick); }
        void OnGUI() { Guard.Run("menu", Ui.Draw); }
    }

    // Logs each different error once, so a bug can't flood the log or break the game.
    static class Guard
    {
        static readonly HashSet<string> seen = new HashSet<string>();
        public static void Run(string what, Action a) { try { a(); } catch (Exception e) { Report(what, e); } }
        public static void Report(string what, Exception e)
        {
            if (seen.Add(what + e.GetType().Name + e.StackTrace)) Plugin.Log.LogError(what + ": " + e);
        }
    }

    static class Cfg
    {
        static ConfigEntry<float> x, y;
        static ConfigEntry<int> speed;
        static ConfigEntry<bool> death, text, ach, buggs, tab;
        // Reset every launch on purpose: these change how the story moves.
        public static bool Apples, Noclip, Mana, Hearts;
        public static int Time = 1;

        public static float MenuX { get => x.Value; set => x.Value = value; }
        public static float MenuY { get => y.Value; set => y.Value = value; }
        public static int Speed { get => Mathf.Clamp(speed.Value, 0, Core.Speeds.Length - 1); set => speed.Value = value; }
        public static bool NoDeath { get => death.Value; set => death.Value = value; }
        public static bool InstantText { get => text.Value; set => text.Value = value; }
        public static bool BlockAchievements { get => ach.Value; set => ach.Value = value; }
        public static bool NoMugging { get => buggs.Value; set => buggs.Value = value; }
        public static bool FastForward { get => tab.Value; set => tab.Value = value; }

        public static void Load(ConfigFile c)
        {
            x = c.Bind("Menu", "X", -1f, "Menu position on a 1920x1080 screen. -1 means centered.");
            y = c.Bind("Menu", "Y", -1f, "");
            speed = c.Bind("Cheats", "WalkSpeed", 0, "0 normal, 1 fast, 2 very fast, 3 zoomies");
            death = c.Bind("Cheats", "CantDie", false, "");
            text = c.Bind("Cheats", "InstantText", false, "");
            ach = c.Bind("Cheats", "BlockAchievements", false, "");
            buggs = c.Bind("Cheats", "BuggsWontRobMe", true, "Kindergarten 1 only");
            tab = c.Bind("Cheats", "HoldTabToFastForward", true, "");
        }
    }

    // Private fields and methods of the game, looked up once.
    static class Ref
    {
        static readonly Dictionary<string, FieldInfo> fields = new Dictionary<string, FieldInfo>();
        static FieldInfo Find(object o, string n)
        {
            string k = o.GetType().FullName + "." + n;
            FieldInfo f;
            if (!fields.TryGetValue(k, out f)) fields[k] = f = AccessTools.Field(o.GetType(), n);
            if (f == null) throw new MissingFieldException(k);
            return f;
        }
        public static T Get<T>(object o, string n) => (T)Find(o, n).GetValue(o);
        public static void Set(object o, string n, object v) => Find(o, n).SetValue(o, v);
        // Fills the object the game already holds, since some menus keep their own reference to it.
        public static void CopyFields<T>(T from, T to) { foreach (var f in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Instance)) f.SetValue(to, f.GetValue(from)); }
        public static object Call(object o, string n) => AccessTools.Method(o.GetType(), n, Type.EmptyTypes).Invoke(o, null);
    }
}
