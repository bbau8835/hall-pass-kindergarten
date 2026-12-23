using System;
using HarmonyLib;

namespace HallPass
{
    static class Hooks
    {
        public static int Total;
        static int ok;
        static Harmony h;

        public static int Apply()
        {
            h = new Harmony("dropprompt.hallpass");
            Total = ok = 0;
            Hook(typeof(KG1.EnvironmentController), "DecreaseActions", Type.EmptyTypes, nameof(Apple1));
            Hook(typeof(KG2.EnvironmentController), "DecreaseActions", Type.EmptyTypes, nameof(Apple2));
            Hook(typeof(KG1.UIController), "ShowDeath", new[] { typeof(string), typeof(string) }, nameof(Death1));
            Hook(typeof(KG2.UIController), "CallDeath", new[] { typeof(int) }, nameof(Death2));
            Hook(typeof(KG1.PlayerController), "HandleInput", Type.EmptyTypes, nameof(Click));
            Hook(typeof(KG2.PlayerController), "HandleInput", Type.EmptyTypes, nameof(Click));
            Hook(typeof(KG1.InputManager), "IsInteractPressed", Type.EmptyTypes, null, nameof(ClickResult));
            Hook(typeof(KG1.Buggs), "StealMoney", Type.EmptyTypes, nameof(Mugging));
            Hook(typeof(SteamScript), "UnlockAchievement", new[] { typeof(string) }, nameof(Achievement));
            Hook(typeof(SteamScript), "SetStatNumber", new[] { typeof(string), typeof(int) }, nameof(Achievement));
            return ok;
        }

        // Each hook stands alone, so a game update that breaks one leaves the rest working.
        static void Hook(Type t, string name, Type[] args, string prefix, string postfix = null)
        {
            Total++;
            try
            {
                var m = AccessTools.Method(t, name, args);
                if (m == null) { Plugin.Log.LogWarning("not found: " + t.FullName + "." + name); return; }
                h.Patch(m, prefix == null ? null : new HarmonyMethod(typeof(Hooks), prefix), postfix == null ? null : new HarmonyMethod(typeof(Hooks), postfix));
                ok++;
            }
            catch (Exception e) { Plugin.Log.LogError("hook " + t.FullName + "." + name + ": " + e); }
        }

        // Returning false skips the game's own code.
        // With unlimited apples, talking and buying are free. Eating one yourself
        // still moves time, because parts of the story wait for that.
        static bool Apple1(KG1.EnvironmentController __instance)
        {
            if (!Cfg.Apples || Core.Bypass || KG1.InputManager.Instance.IsActionPressed()) return true;
            __instance.waitForNextAction = false;
            return false;
        }
        static bool Apple2() => !Cfg.Apples || Core.Bypass || K2.EatPressed;

        static bool Death1(string s)
        {
            // "Don't blend Billy" is Billy dying, not you.
            var g = Core.Game as K1;
            if (!Cfg.NoDeath || g == null || s.Contains("Billy")) return true;
            try { g.CheatDeath(); return false; }
            catch (Exception e) { Guard.Report("can't die", e); return true; }
        }
        static bool Death2()
        {
            var g = Core.Game as K2;
            if (!Cfg.NoDeath || g == null) return true;
            try { g.CheatDeath(); return false; }
            catch (Exception e) { Guard.Report("can't die", e); return true; }
        }

        // Left click is the games' "use" button, so clicks on the menu must not reach them.
        static bool Click() => !Ui.MouseOver;
        static void ClickResult(ref bool __result) { if (Ui.MouseOver) __result = false; }

        static bool Mugging() => !Cfg.NoMugging;
        static bool Achievement() => !Cfg.BlockAchievements;
    }
}
