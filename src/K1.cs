using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using KG1;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HallPass
{
    class K1 : IGame
    {
        static PlayerController P => PlayerController.instance;
        static EnvironmentController E => EnvironmentController.Instance;
        static UIController U => UIController.instance;
        static readonly Dictionary<Room, string> times = new Dictionary<Room, string> {
            { Room.Bedroom, "Waking up" }, { Room.SchoolYard, "Before school" }, { Room.Classroom1, "Morning class" }, { Room.Office, "Morning class" },
            { Room.Cafeteria, "Lunch" }, { Room.ClassroomLunch, "Lunch" }, { Room.Recess, "Recess" }, { Room.Classroom2, "Show and tell" },
            { Room.SchoolYardEndDay, "Going home" }, { Room.Lair, "The end" } };
        static readonly Dictionary<Room, string> rooms = new Dictionary<Room, string> {
            { Room.Bedroom, "Bedroom" }, { Room.SchoolYard, "Schoolyard" }, { Room.Classroom1, "Classroom" }, { Room.Classroom2, "Classroom" }, { Room.ClassroomLunch, "Classroom" },
            { Room.Cafeteria, "Cafeteria" }, { Room.Recess, "Playground" }, { Room.Bathroom, "Bathroom" }, { Room.Office, "Principal's office" }, { Room.Hallway, "Hallway" },
            { Room.Closet, "Janitor's closet" }, { Room.NuggetCave, "Nugget's cave" }, { Room.Lair, "Lair" }, { Room.SchoolYardEndDay, "Schoolyard" } };

        float revived = -99;
        List<ItemInfo> items;

        public string Title => "Kindergarten";
        public bool Ready => P && E && U;
        public bool Free => P.GetPlayerState() == PlayerState.WalkState && U.GetUIState() == UIController.UIState.None;
        public string Status => Name(times, E.furthestRoom) + "  -  " + Name(rooms, EnvironmentController.currentRoom);
        static string Name(Dictionary<Room, string> d, Room r) { string s; return d.TryGetValue(r, out s) ? s : r.ToString(); }

        public float Money => P.money;
        public void AddMoney(float x) => P.GetMoney(x);
        public void EmptyPockets() { P.money = 0; U.UpdateMoneyText(false); }

        static Dictionary<Room, int> Actions => Ref.Get<Dictionary<Room, int>>(E, "mActions");
        public int Apples { get { int n; return Actions.TryGetValue(E.furthestRoom, out n) ? n : 0; } }
        static int Full(Room r) => r == Room.Bedroom ? 3 : r == Room.ClassroomLunch ? 2 : r == Room.Classroom2 ? 1 : 5;
        public void Refill()
        {
            if (!Actions.ContainsKey(E.furthestRoom)) return;
            Actions[E.furthestRoom] = Full(E.furthestRoom);
            U.SetActionsLeft(Full(E.furthestRoom));
        }
        public void SkipToBell()
        {
            if (P.lockActions || !Actions.ContainsKey(E.furthestRoom)) { Ui.Toast("You can't skip time in this room"); return; }
            Actions[E.furthestRoom] = 1;
            Core.Bypass = true;
            try { E.DecreaseActions(); } finally { Core.Bypass = false; }
        }

        public MonoBehaviour Player => P;
        public float WalkSpeed { get => P.moveSpeed; set => P.moveSpeed = value; }
        public bool IsInteractable(Component c) => c.GetComponent<Interactable>();

        // Same steps the game runs when you press Space during a line.
        public void FinishText()
        {
            if (U.GetUIState() != UIController.UIState.DialogueRunning || P.GetPlayerState() != PlayerState.DialogueState || U.pausePanel.IsOpen) return;
            var line = Ref.Get<System.Collections.IEnumerator>(U, "mDialogueCoroutine");
            if (line == null) return;
            U.StopCoroutine(line);
            U.SetUIState(UIController.UIState.DialogueFinished);
            U.mDialogueText.maxVisibleCharacters = 99999;
            U.SetFace(Ref.Get<Sprite>(U, "mBaseFace"));
            U.face.transform.DORotate(Vector3.zero, 0.1f);
            U.StartCoroutine(U.ShowOptions());
        }

        // Stands the player back up. Uses the game's own "restart room" cleanup, but
        // keeps what you're carrying and leaves the real restart point alone.
        public void Revive()
        {
            float money = Ref.Get<float>(P, "mStoreMoney");
            var tex = Ref.Get<PlayerController.TextureBlock>(P, "mStoreTextureBlock");
            var bag = Ref.Get<List<Item>>(P, "mStoreInventory");
            var bagCopy = new List<Item>(bag);
            P.StorePlayerValues();
            P.ResetPlayerValues();
            Ref.Set(P, "mStoreMoney", money);
            Ref.Set(P, "mStoreTextureBlock", tex);
            bag.Clear();
            bag.AddRange(bagCopy);
            var gun = GameObject.Find("PrincipalShooting");
            if (gun && gun.GetComponent<MeshRenderer>().enabled)
            {
                gun.GetComponent<MeshRenderer>().enabled = false;
                var pr = UnityEngine.Object.FindObjectOfType<Principal>();
                if (pr) pr.GetComponent<Renderer>().enabled = true;
            }
            foreach (var n in new[] { "PlayerBloodStream", "PlayerBloodSplat" })
            {
                var g = GameObject.Find(n);
                if (g) g.GetComponent<ParticleSystem>().Stop();
            }
            var cam = UnityEngine.Object.FindObjectOfType<CameraFollow>();
            if (cam) cam.overrideCamera = false;
            U.ForceResetUI();
            P.playerState = PlayerState.WalkState;
            P.storedState = PlayerState.WalkState;
            P.SetDepth();
        }

        public void CheatDeath() { Revive(); revived = Time.time; Ui.Toast("You should be dead. If you're stuck, open Places."); }

        // A killer's scene keeps slowing the player's animation down for a few seconds.
        public void AfterDeath()
        {
            if (Time.time - revived > 6 || P.GetPlayerState() == PlayerState.DeadState) return;
            var sk = P.GetSkeleton();
            if (sk && sk.timeScale < 1.5f) sk.timeScale = 1.5f;
        }

        public void Unstick()
        {
            if (P.GetPlayerState() == PlayerState.PauseState) return;
            Revive();
            Ref.Call(E, "InitializePlayerPos");
        }

        public List<Place> Times()
        {
            var l = new List<Place>();
            Action<Room, string> add = (r, tip) => l.Add(new Place { Name = times[r], Tip = tip, Here = E.furthestRoom == r, Go = Core.WhenFree(() => JumpTo(r)) });
            l.Add(new Place { Name = "New day", Tip = "Start the day over in bed. This doesn't count as a finished day.", Go = () => { Revive(); U.LoadKG1(); } });
            add(Room.SchoolYard, "Go to the schoolyard before class.");
            add(Room.Classroom1, "Go to morning class.");
            add(Room.Cafeteria, "Go to lunch.");
            add(Room.Recess, "Go to recess.");
            add(Room.Classroom2, "Go to show and tell.");
            add(Room.SchoolYardEndDay, "Finish the day and keep the cards you're holding.");
            return l;
        }

        static void JumpTo(Room r)
        {
            // The game only starts morning class properly when it thinks you came from the schoolyard.
            if (r == Room.Classroom1) E.furthestRoom = Room.SchoolYard;
            E.GetRooms();
            E.ChangeEnvironment(r);
        }

        public List<Place> Rooms()
        {
            var l = new List<Place>();
            foreach (var r in new[] { Room.Hallway, Room.Bathroom, Room.Closet, Room.NuggetCave })
            {
                var room = r;
                l.Add(new Place { Name = rooms[r], Tip = "Sneak in without a pass.", Here = EnvironmentController.currentRoom == r, Go = Core.WhenFree(() => E.ChangeEnvironment(room)) });
            }
            return l;
        }

        public List<ItemInfo> Items()
        {
            if (items == null)
            {
                items = new List<ItemInfo>();
                var cards = new HashSet<string>(Enum.GetNames(typeof(MonsterMon)));
                foreach (Item i in Enum.GetValues(typeof(Item)))
                {
                    var icon = i == Item.None || i == Item.End ? null : Resources.Load("KG1/Items/" + i, typeof(Sprite)) as Sprite;
                    if (!icon) continue;
                    var it = i;
                    items.Add(new ItemInfo { Name = Core.Words(i.ToString()), Icon = icon, Card = cards.Contains(i.ToString()), Give = () => Give(it), Take = () => { if (P.mInventory.Contains(it)) P.UseItem(it); } });
                }
            }
            int n = 0;
            foreach (Item i in Enum.GetValues(typeof(Item)))
            {
                if (n >= items.Count) break;
                if (items[n].Name == Core.Words(i.ToString())) items[n++].Held = P.GetItemCount(i);
            }
            return items;
        }

        static void Give(Item i)
        {
            if (P.mInventory.Count >= U.inventoryBar.childCount) { Ui.Toast("Your pockets are full"); return; }
            P.GetItem(i);
            Ui.Toast(i == Item.BlueEyesGoldDragon ? "Careful, finishing the day with this rolls the credits" : "Got " + Core.Words(i.ToString()));
        }

        public List<Unlock> Unlocks()
        {
            var s = E.saveFile;
            return new List<Unlock> {
                new Unlock { Name = "Monstermon cards", Tip = "Every card in your collection.", Total = Enum.GetNames(typeof(MonsterMon)).Length, Have = () => s.Monstermon.Distinct().Count(),
                    Do = () => { foreach (var n in Enum.GetNames(typeof(MonsterMon))) if (!s.Monstermon.Contains(n)) { s.Monstermon.Add(n); s.newMonstermon.Add(n); } } },
                new Unlock { Name = "Bedroom items", Tip = "The special items you can bring to school. They show up the next time you wake up.", Total = 6,
                    Have = () => new[] { s.UnlockedKeyMold, s.UnlockedFlower, s.UnlockedLunchPass, s.UnlockedPhone, s.UnlockedKey, s.UnlockedNote }.Count(b => b),
                    Do = () => s.UnlockedKeyMold = s.UnlockedFlower = s.UnlockedLunchPass = s.UnlockedPhone = s.UnlockedKey = s.UnlockedNote = true },
                new Unlock { Name = "Hints", Tip = "Every hint in the pause menu. They show up the next time you wake up.", Total = s.hints.Length, Have = () => s.hints.Count(b => b),
                    Do = () => { for (int i = 0; i < s.hints.Length; i++) s.hints[i] = true; } } };
        }

        public string SavePath => SaveLoadFile.GenerateFilePathKG1(E.saveFile.SaveSlot);
        public void SaveNow() => E.saveFile.SaveGame();
        public void ReloadSave() => Ref.CopyFields(E.saveFile.LoadSave(E.saveFile.SaveSlot), E.saveFile);
    }
}
