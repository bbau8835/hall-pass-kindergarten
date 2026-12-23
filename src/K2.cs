using System;
using System.Collections.Generic;
using System.Linq;
using KG2;

using UnityEngine;

namespace HallPass
{
    class K2 : IGame
    {
        static PlayerController p;
        static UIController u;
        static WorldEventManager w;
        static Monstermon_GameManager battle;
        static float battleScan;
        static PlayerController P { get { if (!p) p = UnityEngine.Object.FindObjectOfType<PlayerController>(); return p; } }
        static UIController U { get { if (!u) u = UnityEngine.Object.FindObjectOfType<UIController>(); return u; } }
        static WorldEventManager W { get { if (!w) w = UnityEngine.Object.FindObjectOfType<WorldEventManager>(); return w; } }
        static EnvironmentController E => EnvironmentController.Instance;
        static Rewired.Player Pad => Rewired.ReInput.players.GetPlayer(0);
        static readonly Dictionary<TimeOfDay, string> times = new Dictionary<TimeOfDay, string> {
            { TimeOfDay.BedroomTime, "Waking up" }, { TimeOfDay.SchoolYardTime, "Before school" }, { TimeOfDay.MorningTime, "Morning class" }, { TimeOfDay.LunchTime, "Lunch" },
            { TimeOfDay.RecessTime, "Recess" }, { TimeOfDay.SupportTime, "Study hall" }, { TimeOfDay.EndTime, "Going home" }, { TimeOfDay.LairTime, "Lair" },
            { TimeOfDay.Lair2Time, "Lair showdown" }, { TimeOfDay.EndOfWorldTime, "End of the world" } };
        static readonly Dictionary<Room, string> rooms = new Dictionary<Room, string> {
            { Room.BathroomBoy, "Boys' bathroom" }, { Room.BathroomGirl, "Girls' bathroom" }, { Room.DumbClassroom, "Ms. Applegate's class" }, { Room.ScienceClassroom, "Science class" },
            { Room.JanitorCloset, "Janitor's closet" }, { Room.Lounge, "Teachers' lounge" }, { Room.Office, "Principal's office" }, { Room.SideYard, "Side yard" }, { Room.SchoolYard, "Schoolyard" },
            { Room.Recess, "Playground" }, { Room.NuggetCave, "Nugget's cave" } };

        // How the player looked before anything bad happened to them.
        PlayerController seen;
        int[] layers;
        SpriteRenderer[] parts;
        RigidbodyConstraints2D limits;
        Room? arriving;
        List<ItemInfo> items;
        List<Item> itemIds;
        EnvironmentController itemsFrom;

        public string Title => "Kindergarten 2";
        public bool Ready => E && P && U && W && Ref.Get<UIController>(E, "mUIController") && P.GetRigidbody();
        public bool Free => P.GetPlayerState() == PlayerState.WalkState && !E.changing;
        public string Status => times[W.time] + "  -  " + Name(EnvironmentController.currentRoom);
        static string Name(Room r) { string s; return rooms.TryGetValue(r, out s) ? s : Core.Words(r.ToString()); }

        public float Money => E.money;
        public void AddMoney(float x) => E.GetMoney(x);
        public void EmptyPockets() { E.money = 0; U.UpdateMoney(0, false); }

        public int Apples => E.currentActions;
        public static bool EatPressed => Pad.GetButtonDown("Eat");
        bool NoApplesHere => W.time == TimeOfDay.EndTime || EnvironmentController.currentRoom == Room.Bedroom || EnvironmentController.currentRoom == Room.Lair ||
                             EnvironmentController.currentRoom == Room.Woods || EnvironmentController.currentRoom == Room.Pedestal;
        public void Refill() { if (NoApplesHere) return; E.currentActions = 5; U.RefreshApplePanel(); }
        public void SkipToBell()
        {
            if (NoApplesHere || E.GetFollowerName() != "null") { Ui.Toast("You can't skip time right now"); return; }
            E.currentActions = 1;
            Core.Bypass = true;
            try { E.DecreaseActions(); } finally { Core.Bypass = false; }
        }

        public MonoBehaviour Player => P;
        public float WalkSpeed { get => P.moveSpeed; set => P.moveSpeed = value; }
        public bool IsInteractable(Component c) => c.GetComponent<Interactable>();
        public void FinishText() { if (U.dialogueRunning && P.GetPlayerState() == PlayerState.DialogueState) U.CancelDialogue(); }

        void Remember()
        {
            if (seen == P) return;
            seen = P;
            parts = P.GetComponentsInChildren<SpriteRenderer>(true);
            layers = parts.Select(r => r.sortingOrder).ToArray();
            limits = P.GetRigidbody().constraints;
        }

        // Undoes every death animation the game has: shot, zapped, poisoned, burned,
        // stung, beheaded, exploded.
        public void Revive()
        {
            Remember();
            P.StopAllCoroutines();
            var a = P.GetComponentInChildren<Animator>();
            a.speed = 1;
            a.Rebind();
            a.Update(0);
            P.dontTurnAround = false;
            P.SetOverrideMovement(false);
            var rb = P.GetRigidbody();
            rb.velocity = Vector2.zero;
            rb.constraints = limits;
            for (int i = 0; i < parts.Length; i++) if (parts[i]) parts[i].sortingOrder = layers[i];
            P.headSpriteRenderer.enabled = true;
            P.SetShadowEnabled(true);
            P.SetColliderEnabled(true);
            foreach (Transform t in P.transform) if (t.name.StartsWith("particleFire")) UnityEngine.Object.Destroy(t.gameObject);
            foreach (var n in new[] { "PlayerHeadBloodStream", "PlayerNeckBloodStream", "PlayerHeadBloodExplosion" })
            {
                var g = GameObject.Find(n);
                if (g) g.GetComponent<ParticleSystem>().Stop();
            }
            Guard.Run("bees", () => AudioController.instance.StopSound("Bees"));
            var s = E.saveFile;
            P.GetFaceSprites(s.CurrentHairStyle == 28 ? Season() : s.CurrentHairStyle);
            if (EnvironmentController.currentRoom == Room.Gym) P.ApplyOutfit(P.gymClothes);
            else P.ApplyOutfit(s.CurrentOutfit == 28 ? Season() : s.CurrentOutfit);
            U.CloseAllForReset();
            U.dialogueRunning = false;
            P.SetInteractable(null);
            P.OverridePlayerState(PlayerState.WalkState);
            UnityEngine.Object.FindObjectOfType<CameraController>().ClearTarget();
        }

        static int Season() { int m = DateTime.Now.Month; return m >= 3 && m <= 5 ? 32 : m >= 6 && m <= 8 ? 34 : m >= 9 && m <= 11 ? 30 : 28; }

        public void CheatDeath() { Revive(); Ui.Toast("You should be dead. If you're stuck, open Places."); }

        public void AfterDeath()
        {
            Remember();
            // A room you teleport into may have no door from where you were, which
            // leaves the player at its center. Move them to a real door.
            if (arriving == null || E.changing || EnvironmentController.currentRoom != arriving) return;
            arriving = null;
            ToDoor();
        }

        void ToDoor()
        {
            var room = E.GetCurrentRoomEventManager();
            var doors = room ? room.transform.Find("PlayerPos") : null;
            if (doors && doors.childCount > 0) P.transform.position = doors.GetChild(0).position;
        }

        public void Unstick()
        {
            var s = P.GetPlayerState();
            if (s == PlayerState.PauseState || s == PlayerState.AssignmentsState || s == PlayerState.MonstermonState || E.changing) return;
            Revive();
            ToDoor();
        }

        public List<Place> Times()
        {
            var l = new List<Place>();
            l.Add(new Place { Name = "New day", Tip = "Start the day over in bed. This doesn't count as a finished day.", Go = Core.WhenFree(() => { U.CloseAllForReset(); U.FadeOutWorld(); }) });
            foreach (var t in new[] { TimeOfDay.SchoolYardTime, TimeOfDay.MorningTime, TimeOfDay.LunchTime, TimeOfDay.RecessTime, TimeOfDay.SupportTime, TimeOfDay.EndTime, TimeOfDay.LairTime, TimeOfDay.Lair2Time })
            {
                var time = t;
                bool been = E.saves.ContainsKey(t);
                if ((t == TimeOfDay.LairTime || t == TimeOfDay.Lair2Time) && !been) continue;
                l.Add(new Place { Name = times[t], Here = W.time == t, Go = Core.WhenFree(() => JumpTo(time)),
                    Tip = t == TimeOfDay.EndTime ? "Skip to the end of the day." : been ? "You've been here today, so this rewinds the story to then. You keep your money." : "Skip ahead. Anything you would have done before then just doesn't happen." });
            }
            return l;
        }

        static void JumpTo(TimeOfDay t)
        {
            if (!E.saves.ContainsKey(t)) { E.FadeOutScene(t); return; }
            float money = E.money;
            E.ResetRoom(t);
            E.money = money;
        }

        public List<Place> Rooms()
        {
            var l = new List<Place>();
            foreach (var m in Ref.Get<RoomEventManager[]>(E, "mRooms"))
            {
                if (!m || m.room == Room.Bedroom || m.room == Room.Sanctum || m.room == Room.Pedestal || m.room == Room.Lair) continue;
                var r = m.room;
                l.Add(new Place { Name = Name(r), Tip = "Go straight there. If kids aren't allowed in, someone might kick you out.", Here = EnvironmentController.currentRoom == r,
                    Go = Core.WhenFree(() => { arriving = m.transform.Find("PlayerPos/From" + EnvironmentController.currentRoom) ? (Room?)null : r; E.FadeOutRoom(r); }) });
            }
            return l.OrderBy(x => x.Name).ToList();
        }

        public List<ItemInfo> Items()
        {
            if (items == null || itemsFrom != E)
            {
                itemsFrom = E;
                items = new List<ItemInfo>();
                itemIds = new List<Item>();
                foreach (Item i in Enum.GetValues(typeof(Item)))
                {
                    // A few unused items have no picture, and the game breaks if you hold them.
                    var icon = i == Item.None || i == Item.Deck ? null : E.GetItemSprite(i);
                    if (!icon) continue;
                    var it = i;
                    itemIds.Add(i);
                    items.Add(new ItemInfo { Name = Core.Words(i.ToString()), Icon = icon, Give = () => Give(it), Take = () => { if (E.inventory.Contains(it)) E.UseItem(it); } });
                }
            }
            for (int n = 0; n < items.Count; n++) items[n].Held = E.inventory.Count(x => x == itemIds[n]);
            return items;
        }

        static void Give(Item i)
        {
            // One slot more than the bar holds would stop the next room from loading.
            if (E.inventory.Count >= Ref.Get<Transform>(U, "mItemPanel").childCount) { Ui.Toast("Your pockets are full"); return; }
            E.GetItem(i);
            Ui.Toast("Got " + Core.Words(i.ToString()));
        }

        public List<Unlock> Unlocks()
        {
            var s = E.saveFile;
            return new List<Unlock> {
                new Unlock { Name = "Monstermon cards", Tip = "Every card. Build your deck in the bedroom.", Total = s.Monstermon.Length, Have = () => s.Monstermon.Count(b => b), Do = () => All(s.Monstermon) },
                new Unlock { Name = "Outfits and hair", Tip = "Everything in the bedroom wardrobe.", Total = s.Outfits.Length, Have = () => s.Outfits.Count(b => b), Do = () => All(s.Outfits) },
                new Unlock { Name = "Bedroom items", Tip = "The special items you can bring to school. They show up the next time you wake up.", Total = 8, Have = () => s.GetUnlockedItemsArray().Count(b => b),
                    Do = () => s.UnlockedToolBelt = s.UnlockedPin = s.UnlockedAPlus = s.UnlockedPlushie = s.UnlockedLaser = s.UnlockedChemical = s.UnlockedRemote = s.UnlockedBomb = true } };
        }
        static void All(bool[] a) { for (int i = 0; i < a.Length; i++) a[i] = true; }

        public string SavePath => SaveLoadFile.GenerateFilePathKG2(E.saveFile.SaveSlot);
        public void SaveNow() => E.saveFile.SaveGame();
        public void ReloadSave() => Ref.CopyFields(E.saveFile.LoadSave(E.saveFile.SaveSlot), E.saveFile);

        // ------------------------------------------------- Monstermon battles
        public static bool InBattle => battle;

        public void CardBattle()
        {
            if (!battle)
            {
                if (P.GetPlayerState() != PlayerState.MonstermonState || Time.unscaledTime < battleScan) return;
                battleScan = Time.unscaledTime + 0.5f;
                battle = UnityEngine.Object.FindObjectOfType<Monstermon_GameManager>();
                if (!battle) return;
            }
            if (Cfg.Mana && Ref.Get<int>(battle, "playerMana") < 5) { Ref.Set(battle, "playerMana", 5); Ref.Call(battle, "RefreshPlayerMana"); }
            if (Cfg.Hearts && Ref.Get<int>(battle, "playerHP") < 10) { Ref.Set(battle, "playerHP", 10); Ref.Call(battle, "RefreshPlayerHP"); }
        }

        public static void WinBattle()
        {
            if (!battle) { Ui.Toast("Start a card battle first"); return; }
            if (battle.menuResult.activeSelf || battle.menuTutorial.activeSelf) return;
            battle.StopAllCoroutines();
            Ref.Set(battle, "opponentHP", 0);
            Ref.Call(battle, "RefreshOpponentHP");
            battle.StartCoroutine((System.Collections.IEnumerator)Ref.Call(battle, "Victory"));
        }
    }
}
