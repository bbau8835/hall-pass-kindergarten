using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;

namespace HallPass
{
    class Place { public string Name, Tip; public Action Go; public bool Here; }
    class ItemInfo { public string Name; public Sprite Icon; public int Held; public bool Card; public Action Give, Take; }
    class Unlock { public string Name, Tip; public Func<int> Have; public int Total; public Action Do; }

    // One implementation per game. Everything the menu shows goes through this.
    interface IGame
    {
        string Title { get; }
        bool Ready { get; }
        bool Free { get; }          // walking around, nobody talking
        string Status { get; }
        float Money { get; }
        void AddMoney(float x);
        void EmptyPockets();
        int Apples { get; }
        void Refill();
        void SkipToBell();
        MonoBehaviour Player { get; }
        float WalkSpeed { get; set; }
        bool IsInteractable(Component c);
        void FinishText();
        void Unstick();
        void AfterDeath();          // keeps the revived player animated while the killer's scene plays out
        List<Place> Times();
        List<Place> Rooms();
        List<ItemInfo> Items();
        List<Unlock> Unlocks();
        string SavePath { get; }
        void SaveNow();
        void ReloadSave();
    }

    static class Core
    {
        public static readonly string[] Speeds = { "Normal", "Fast", "Very fast", "Zoomies" };
        static readonly float[] speedMul = { 1, 1.5f, 2.25f, 4 };
        public static readonly string[] Times = { "Half", "Normal", "1.5x", "2x", "3x" };
        static readonly float[] timeMul = { 0.5f, 1, 1.5f, 2, 3 };

        public static IGame Game;
        public static bool Bypass;          // set while the menu itself eats an apple
        static readonly K1 k1 = new K1();
        static readonly K2 k2 = new K2();
        static MonoBehaviour lastPlayer;
        static float baseSpeed, noclipScan;
        static bool timeTouched;
        static readonly List<Collider2D> passed = new List<Collider2D>();

        public static void Tick()
        {
            Game = k1.Ready ? (IGame)k1 : k2.Ready ? k2 : null;
            if (Input.GetKeyDown(KeyCode.F6)) Ui.Toggle();
            Ui.Tick();
            GameSpeed();
            if (Game == null) { lastPlayer = null; passed.Clear(); return; }
            Hotkeys();
            Walk();
            NoclipTick();
            if (Cfg.InstantText) Game.FinishText();
            Game.AfterDeath();
            if (Game == k2) k2.CardBattle();
        }

        static void Hotkeys()
        {
            if (Input.GetKeyDown(KeyCode.F1)) Money(1);
            if (Input.GetKeyDown(KeyCode.F2)) Money(5);
            if (Input.GetKeyDown(KeyCode.F3)) Money(10);
            if (Input.GetKeyDown(KeyCode.F4)) SetApples(!Cfg.Apples);
            if (Input.GetKeyDown(KeyCode.F5)) SetSpeed((Cfg.Speed + 1) % Speeds.Length);
            if (Input.GetKeyDown(KeyCode.F7)) SetNoclip(!Cfg.Noclip);
            if (Input.GetKeyDown(KeyCode.F8)) Unstick();
            if (Input.GetKeyDown(KeyCode.F9)) SetNoDeath(!Cfg.NoDeath);
        }

        static string OnOff(bool v) => v ? "ON" : "OFF";
        public static void Money(float x) { Game.AddMoney(x); Ui.Toast("+$" + x + ", you have $" + Game.Money.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)); }
        public static void SetApples(bool v) { Cfg.Apples = v; Ui.Toast("Unlimited apples: " + OnOff(v)); }
        public static void SetSpeed(int i) { Cfg.Speed = i; Ui.Toast("Walk speed: " + Speeds[i]); }
        public static void SetNoclip(bool v) { Cfg.Noclip = v; noclipScan = 0; Ui.Toast("Noclip: " + OnOff(v)); }
        public static void SetNoDeath(bool v) { Cfg.NoDeath = v; Ui.Toast("Can't die: " + OnOff(v)); }
        public static void Unstick() { Game.Unstick(); Ui.Toast("Unstuck"); }

        // Runs a button that moves time or rooms, only while nobody is talking.
        public static Action WhenFree(Action a) => () =>
        {
            if (!Game.Free) { Ui.Toast("Finish what you're doing first (or press F8)"); return; }
            a();
        };

        static void Walk()
        {
            var p = Game.Player;
            if (p != lastPlayer) { lastPlayer = p; baseSpeed = Game.WalkSpeed; noclipScan = 0; passed.Clear(); }
            float want = baseSpeed * speedMul[Cfg.Speed];
            if (Game.WalkSpeed != want)
            {
                Game.WalkSpeed = want;
                // Without this the player can skip through thin walls at high speed.
                var rb = p.GetComponent<Rigidbody2D>();
                if (rb) rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }
        }

        static void GameSpeed()
        {
            float want = timeMul[Cfg.Time];
            if (Cfg.FastForward && Input.GetKey(KeyCode.Tab)) want = 4;
            if (want != 1) { if (Time.timeScale != want) Time.timeScale = want; timeTouched = true; }
            else if (timeTouched) { Time.timeScale = 1; timeTouched = false; }
        }

        // Walls, furniture and the hall monitor stop being solid. People and doors
        // stay solid, because bumping into them is how the game lets you use them.
        static void NoclipTick()
        {
            if (!Cfg.Noclip && passed.Count == 0) return;
            var mine = Game.Player.GetComponent<BoxCollider2D>();
            if (!mine) return;
            if (!Cfg.Noclip)
            {
                foreach (var c in passed) if (c) Physics2D.IgnoreCollision(mine, c, false);
                passed.Clear();
                return;
            }
            if (Time.unscaledTime < noclipScan) return;
            noclipScan = Time.unscaledTime + 0.5f;
            passed.RemoveAll(c => !c);
            foreach (var c in UnityEngine.Object.FindObjectsOfType<Collider2D>())
            {
                if (c == mine || passed.Contains(c)) continue;
                bool monitor = c.name.Contains("HallMonitor");
                if (!monitor && (c.isTrigger || Game.IsInteractable(c))) continue;
                Physics2D.IgnoreCollision(mine, c, true);
                passed.Add(c);
            }
        }

        // ------------------------------------------------------- save backup
        // Kept next to the mod, outside the folder that Steam Cloud syncs.
        static string BackupPath => Path.Combine(Path.Combine(Paths.ConfigPath, "HallPassBackups"), Path.GetFileName(Game.SavePath));
        public static bool HasBackup => File.Exists(BackupPath);
        public static string BackupDate => File.GetLastWriteTime(BackupPath).ToString("MMM d, h:mm tt", System.Globalization.CultureInfo.InvariantCulture);

        public static void RunUnlock(Unlock u)
        {
            if (!HasBackup)
            {
                Game.SaveNow();
                Directory.CreateDirectory(Path.GetDirectoryName(BackupPath));
                File.Copy(Game.SavePath, BackupPath);
                File.SetLastWriteTime(BackupPath, DateTime.Now);
            }
            u.Do();
            Game.SaveNow();
            Ui.Toast(u.Name + ": unlocked");
        }

        public static void UndoUnlocks()
        {
            File.Copy(BackupPath, Game.SavePath, true);
            File.Delete(BackupPath);
            Game.ReloadSave();
            Ui.Toast("Your old save is back");
        }

        // "PassBookStairs" -> "Pass Book Stairs"
        public static string Words(string s)
        {
            var b = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && (char.IsUpper(s[i]) && !char.IsUpper(s[i - 1]) || char.IsDigit(s[i]) && !char.IsDigit(s[i - 1]))) b.Append(' ');
                b.Append(s[i]);
            }
            return b.ToString();
        }
    }
}
