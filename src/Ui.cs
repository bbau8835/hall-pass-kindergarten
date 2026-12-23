using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace HallPass
{
    // The menu. Sizes are for a 1920x1080 screen and scale with the real one.
    static class Ui
    {
        const float W = 1280, H = 700, Pad = 22;
        static readonly string[] tabs = { "Cheats", "Items", "Places", "Unlocks" };

        static readonly Color Ink = C(0x1b1b22), Slate = C(0x2a3040), Chalk = C(0xf3f0e4), Faint = C(0x9aa3b8), Yellow = C(0xffd84a), Red = C(0xf28b82), Green = C(0xb9dd7b),
            Blue = C(0xa9dcea), Purple = C(0xd3b6ee), Paper = C(0xf5f2e8), Lime = C(0xd5e66a), KeyBg = C(0x3a4154), Grey = C(0xcfcfc8);

        public static bool Open, MouseOver;
        static bool everOpened, dragging;
        static Vector2 grab, mouse;
        static int tab;
        static float s = 1, toastUntil, bornAt = -1, fontScan;
        static Rect panel;
        static string toast = "", tip = "", confirm = "";
        static float confirmUntil;
        static Font font;
        static GUIStyle hand, plain;
        static EventType ev;
        static int button;
        static readonly Dictionary<string, Texture2D> paper = new Dictionary<string, Texture2D>();
        static Texture2D apple;
        static GameObject blocker;
        static RectTransform blockerRect;

        static Color C(int rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, 1);

        public static void Toggle() { Open = !Open; everOpened = true; dragging = false; confirm = ""; }
        public static void Toast(string t) { toast = t; toastUntil = Time.unscaledTime + 2.5f; }

        public static void Tick()
        {
            if (bornAt < 0) bornAt = Time.unscaledTime;
            Layout();
            var m = Input.mousePosition;
            MouseOver = Open && (dragging || panel.Contains(new Vector2(m.x, Screen.height - m.y)));
            Block();
        }

        static void Layout()
        {
            s = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            float w = Screen.width / s, h = Screen.height / s;
            if (Cfg.MenuX < 0) { Cfg.MenuX = (w - W) / 2; Cfg.MenuY = (h - H) / 2; }
            float x = Mathf.Clamp(Cfg.MenuX, 0, Mathf.Max(0, w - W)), y = Mathf.Clamp(Cfg.MenuY, 0, Mathf.Max(0, h - H));
            panel = new Rect(x * s, y * s, W * s, H * s);
        }

        // An invisible sheet behind the menu, so clicks don't land on the game's own buttons.
        static void Block()
        {
            if (!blocker)
            {
                if (!Open) return;
                blocker = new GameObject("HallPassBlocker") { hideFlags = HideFlags.HideAndDontSave };
                UnityEngine.Object.DontDestroyOnLoad(blocker);
                var canvas = blocker.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32000;
                blocker.AddComponent<GraphicRaycaster>();
                var child = new GameObject("sheet") { hideFlags = HideFlags.HideAndDontSave };
                child.transform.SetParent(blocker.transform, false);
                child.AddComponent<Image>().color = new Color(0, 0, 0, 0);
                blockerRect = child.GetComponent<RectTransform>();
                blockerRect.anchorMin = blockerRect.anchorMax = blockerRect.pivot = new Vector2(0, 1);
            }
            if (blocker.activeSelf != Open) blocker.SetActive(Open);
            if (!Open) return;
            blockerRect.anchoredPosition = new Vector2(panel.x, -panel.y);
            blockerRect.sizeDelta = panel.size;
        }

        // ------------------------------------------------------------ frame
        public static void Draw()
        {
            var e = Event.current;
            ev = e.type;
            button = e.button;
            mouse = e.mousePosition;
            if (ev != EventType.Repaint && ev != EventType.MouseDown && ev != EventType.MouseUp && ev != EventType.MouseDrag) return;
            Styles();
            if (Open)
            {
                if (ev == EventType.MouseUp) dragging = false;
                if (ev == EventType.MouseDrag && dragging) { Cfg.MenuX = Mathf.Max(0, (mouse.x - grab.x) / s); Cfg.MenuY = Mathf.Max(0, (mouse.y - grab.y) / s); Layout(); }
                Menu();
                if (ev == EventType.MouseDown && panel.Contains(mouse)) e.Use();
            }
            if (ev != EventType.Repaint) return;
            if (Time.unscaledTime < toastUntil) Banner(toast);
            else if (!everOpened && Time.unscaledTime - bornAt < 15) Banner("Hall Pass is on. Press F6");
            GUI.color = Color.white;
        }

        static void Styles()
        {
            if (hand == null)
            {
                hand = new GUIStyle { wordWrap = false, clipping = TextClipping.Overflow };
                plain = new GUIStyle { wordWrap = false, clipping = TextClipping.Overflow, fontStyle = FontStyle.Bold };
                hand.normal.textColor = plain.normal.textColor = Color.white;
            }
            if (font || Time.unscaledTime < fontScan) return;
            fontScan = Time.unscaledTime + 1;
            // Borrow the game's own handwriting.
            foreach (var f in Resources.FindObjectsOfTypeAll<Font>()) if (f.name == "Crayawn") { font = f; break; }
            hand.font = font;
        }

        static void Banner(string t)
        {
            float w = Mathf.Max(320, t.Length * 16 + 80);
            var r = new Rect((Screen.width / s - w) / 2 * s, 96 * s, w * s, 58 * s);
            Sheet(r, Yellow, false);
            Text(r, t, Ink, 36, TextAnchor.MiddleCenter);
        }

        static Rect R(float x, float y, float w, float h) => new Rect(panel.x + x * s, panel.y + y * s, w * s, h * s);

        static void Menu()
        {
            if (ev == EventType.Repaint) tip = "";
            Sheet(panel, Slate, false);
            var g = Core.Game;
            Text(R(Pad + 6, 14, 300, 60), "Hall Pass", Yellow, 62);
            Text(R(Pad + 214, 16, 460, 30), g == null ? Application.productName : g.Title, Chalk, 36);
            Text(R(Pad + 214, 48, 460, 26), g == null ? "Load a file to start" : g.Status, Faint, 30);
            for (int i = 0; i < tabs.Length; i++)
            {
                var r = R(W - Pad - (tabs.Length - i) * 138, 24, 130, 46);
                bool over = Over(r);
                Sheet(r, i == tab ? Yellow : over ? Chalk : Grey, false);
                Text(r, tabs[i], Ink, 35, TextAnchor.MiddleCenter);
                if (Click(r)) { tab = i; confirm = ""; return; }
            }
            if (g == null) Text(R(0, 0, W, H), "Pick a save file and start a day. The cheats turn on when you wake up.", Chalk, 36, TextAnchor.MiddleCenter);
            else if (tab == 0) Cheats(g);
            else if (tab == 1) Items(g);
            else if (tab == 2) Places(g);
            else Unlocks(g);
            Text(R(Pad + 6, H - 46, W - 260, 34), tip != "" ? tip : "Point at something to see what it does. Drag the top to move the menu.", tip != "" ? Chalk : Faint, 30);
            Text(R(W - 260, H - 46, 236, 34), "F6 closes this", Faint, 30, TextAnchor.MiddleRight);
            if (ev == EventType.MouseDown && button == 0 && R(0, 0, W, 86).Contains(mouse)) { dragging = true; grab = mouse - panel.position; }
        }

        // ----------------------------------------------------------- cheats
        static float colX, colW, y;

        static void Card(string title, Color c, int rows)
        {
            float h = 62 + rows * 58 + 8;
            Sheet(R(colX, y, colW, h), c, true);
            Text(R(colX + 16, y + 10, colW - 32, 40), title, Ink, 42);
            y += 62;
        }
        static void EndCard() => y += 20;

        static void Cheats(IGame g)
        {
            bool two = g is K2;
            colW = (W - Pad * 2 - 14 * 3) / 4;
            colX = Pad; y = 96;
            Card("Money", Lime, two ? 4 : 5);
            Btn("+$1", "F1", "One more dollar.", () => Core.Money(1));
            Btn("+$5", "F2", "Five more dollars.", () => Core.Money(5));
            Btn("+$10", "F3", "Ten more dollars.", () => Core.Money(10));
            Btn("Back to $0", "", "Empty your pockets.", () => { g.EmptyPockets(); Toast("You're broke"); });
            if (!two) Tog("Buggs won't rob me", "", "Normally Buggs takes half if you show up with more than $3.", Cfg.NoMugging, v => Cfg.NoMugging = v);
            EndCard();

            colX += colW + 14; y = 96;
            Card("Apples", Red, 3);
            Tog("Unlimited apples", "F4", "Talking and buying are free. Eat one yourself (Enter) when you want time to pass.", Cfg.Apples, Core.SetApples);
            Btn("Refill apples", "", "Get this period's apples back.", () => { g.Refill(); Toast("Apples refilled"); });
            Btn("Skip to the bell", "", "End this period right now.", () => Core.WhenFree(g.SkipToBell)());
            EndCard();
            if (two)
            {
                Card("Card battles", Purple, 3);
                Btn("Win this battle", "", "Wins the Monstermon battle you're in.", K2.WinBattle);
                Tog("Endless mana", "", "Your mana is always full in Monstermon battles.", Cfg.Mana, v => Cfg.Mana = v);
                Tog("Can't lose hearts", "", "You always have 10 hearts in Monstermon battles.", Cfg.Hearts, v => Cfg.Hearts = v);
                EndCard();
            }

            colX += colW + 14; y = 96;
            Card("You", Green, 5);
            Pick("Walk speed", "F5", "How fast you walk.", Core.Speeds, Cfg.Speed, Core.SetSpeed);
            Tog("Can't die", "F9", "You get back up instead of dying. The story might not know what to do with you.", Cfg.NoDeath, Core.SetNoDeath);
            Tog("Noclip", "F7", "Walk through walls, furniture and the hall monitor. You can't talk to him while it's on.", Cfg.Noclip, Core.SetNoclip);
            Btn("Unstick me", "F8", "If you can't move, this closes any talking and puts you by a door.", Core.Unstick);
            EndCard();

            colX += colW + 14; y = 96;
            Card("Game", Blue, 5);
            Pick("Game speed", "", "Speeds up everything, cutscenes too.", Core.Times, Cfg.Time, v => Cfg.Time = v);
            Tog("Fast-forward", "Tab", "Hold Tab to run the game at 4x.", Cfg.FastForward, v => Cfg.FastForward = v);
            Tog("Instant text", "", "Lines show up all at once instead of being typed out.", Cfg.InstantText, v => Cfg.InstantText = v);
            Tog("Block achievements", "", "Stops Steam achievements while it's on, so you can earn them for real later.", Cfg.BlockAchievements, v => Cfg.BlockAchievements = v);
            EndCard();
        }

        static Rect Row() { var r = R(colX + 12, y, colW - 24, 50); y += 58; return r; }

        static void Key(Rect r, string k)
        {
            if (k == "") return;
            var b = new Rect(r.xMax - 48 * s, r.y + 12 * s, 38 * s, 26 * s);
            Fill(b, KeyBg);
            Text(b, k, Chalk, 15, TextAnchor.MiddleCenter, plain);
        }

        static void Btn(string label, string key, string about, Action a)
        {
            var r = Row();
            Sheet(r, Over(r, about) ? Yellow : Paper, false);
            Text(Inset(r, 16), label, Ink, 36);
            Key(r, key);
            if (Click(r)) a();
        }

        static void Tog(string label, string key, string about, bool on, Action<bool> set)
        {
            var r = Row();
            if (Over(r, about)) Fill(r, new Color(1, 1, 1, 0.35f));
            var b = new Rect(r.x + 4 * s, r.y + 9 * s, 32 * s, 32 * s);
            Sheet(b, Paper, false);
            if (on) Apple(new Rect(r.x + 1 * s, r.y + 4 * s, 38 * s, 40 * s));
            Text(Inset(r, 46), label, Ink, 36);
            Key(r, key);
            if (Click(r)) set(!on);
        }

        static void Pick(string label, string key, string about, string[] o, int i, Action<int> set)
        {
            var r = Row();
            Text(Inset(r, 6), label, Ink, 36);
            Key(r, key);
            r = Row();
            r.y -= 6 * s;
            var left = new Rect(r.x, r.y, 44 * s, r.height);
            var right = new Rect(r.xMax - 44 * s, r.y, 44 * s, r.height);
            Sheet(r, Over(r, about) ? Yellow : Paper, false);
            Text(left, "<", Ink, 36, TextAnchor.MiddleCenter);
            Text(right, ">", Ink, 36, TextAnchor.MiddleCenter);
            Text(r, o[i], Ink, 36, TextAnchor.MiddleCenter);
            if (Click(left)) set((i + o.Length - 1) % o.Length);
            else if (Click(r)) set((i + 1) % o.Length);
        }

        // ------------------------------------------------------------ items
        static void Items(IGame g)
        {
            var list = g.Items();
            Sheet(R(Pad, 96, W - Pad * 2, H - 156), Blue, true);
            Text(R(Pad + 18, 106, 800, 40), "Click to get one. Right-click to drop one.", Ink, 38);
            float x = Pad + 18, top = 156;
            bool cards = false;
            foreach (var it in list)
            {
                if (it.Card && !cards) { cards = true; x = Pad + 18; top += 74; Text(R(x, top - 6, 400, 40), "Monstermon cards", Ink, 38); top += 42; }
                if (x + 64 > W - Pad - 14) { x = Pad + 18; top += 71; }
                var r = R(x, top, 64, 64);
                x += 70.7f;
                bool over = Over(r, it.Name + (it.Held > 0 ? "  (holding " + it.Held + ")" : ""));
                Sheet(r, over ? Yellow : it.Held > 0 ? Lime : Paper, false);
                Icon(new Rect(r.x + 3 * s, r.y + 3 * s, r.width - 6 * s, r.height - 6 * s), it.Icon);
                if (it.Held > 1) Text(new Rect(r.x, r.y, r.width - 9 * s, r.height - 4 * s), it.Held.ToString(), Ink, 28, TextAnchor.LowerRight);
                if (Click(r)) { it.Give(); return; }
                if (Click(r, 1)) { it.Take(); return; }
            }
        }

        // ----------------------------------------------------------- places
        static void Places(IGame g)
        {
            float half = (W - Pad * 2 - 14) / 2;
            Grid("What time is it?", Lime, g.Times(), Pad, half);
            Grid("Go to a room", Green, g.Rooms(), Pad + half + 14, half);
        }

        static void Grid(string title, Color c, List<Place> list, float x, float w)
        {
            int rows = (list.Count + 1) / 2;
            Sheet(R(x, 96, w, 74 + rows * 54), c, true);
            Text(R(x + 18, 106, w, 40), title, Ink, 42);
            float bw = (w - 36 - 10) / 2;
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                var r = R(x + 18 + i % 2 * (bw + 10), 156 + i / 2 * 54, bw, 46);
                Sheet(r, Over(r, p.Here ? "You're here." : p.Tip) ? Yellow : p.Here ? Grey : Paper, false);
                Text(Inset(r, 16), p.Name + (p.Here ? "  (here)" : ""), Ink, 35);
                if (Click(r) && !p.Here) { p.Go(); return; }
            }
        }

        // ---------------------------------------------------------- unlocks
        static void Unlocks(IGame g)
        {
            var list = g.Unlocks();
            float w = 760;
            Sheet(R(Pad, 96, w, 78 + list.Count * 60), Purple, true);
            Text(R(Pad + 18, 106, w, 40), "Unlock for this save file", Ink, 38);
            for (int i = 0; i < list.Count; i++)
            {
                var u = list[i];
                int have = u.Have();
                bool done = have >= u.Total;
                float ry = 160 + i * 60;
                Text(R(Pad + 18, ry, 330, 46), u.Name, Ink, 37);
                Text(R(Pad + 350, ry, 160, 46), have + " / " + u.Total, Ink, 37);
                var r = R(Pad + w - 236, ry, 218, 46);
                Sheet(r, done ? Grey : Over(r, u.Tip) ? Yellow : Paper, false);
                Text(r, done ? "Got them all" : "Unlock all", Ink, 35, TextAnchor.MiddleCenter);
                if (!done && Click(r)) { Core.RunUnlock(u); return; }
            }
            float x = Pad + w + 14, bw = W - Pad - x;
            Sheet(R(x, 96, bw, 220), Blue, true);
            Text(R(x + 18, 106, bw, 40), "Undo", Ink, 38);
            if (!Core.HasBackup)
            {
                Text(R(x + 18, 156, bw, 34), "Your save gets backed up", Ink, 34);
                Text(R(x + 18, 190, bw, 34), "before the first unlock.", Ink, 34);
                return;
            }
            Text(R(x + 18, 156, bw, 34), "Backup from", Ink, 34);
            Text(R(x + 18, 190, bw, 34), Core.BackupDate, Ink, 34);
            var b = R(x + 18, 240, bw - 36, 50);
            bool sure = confirm == "undo" && Time.unscaledTime < confirmUntil;
            Sheet(b, Over(b, "Puts the backup back. Anything you did in this file since then is lost.") ? Yellow : sure ? Red : Paper, false);
            Text(b, sure ? "Click again to be sure" : "Put my old save back", Ink, 35, TextAnchor.MiddleCenter);
            if (!Click(b)) return;
            if (sure) { confirm = ""; Core.UndoUnlocks(); }
            else { confirm = "undo"; confirmUntil = Time.unscaledTime + 4; }
        }

        // ---------------------------------------------------------- drawing
        static Rect Inset(Rect r, float x) => new Rect(r.x + x * s, r.y, r.width - x * s, r.height);
        static bool Click(Rect r, int b = 0) => ev == EventType.MouseDown && button == b && r.Contains(mouse);
        static bool Over(Rect r, string about = null)
        {
            if (dragging || !r.Contains(mouse)) return false;
            if (about != null && ev == EventType.Repaint) tip = about;
            return true;
        }

        static void Fill(Rect r, Color c)
        {
            if (ev != EventType.Repaint) return;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
        }

        static void Text(Rect r, string t, Color c, float size, TextAnchor a = TextAnchor.MiddleLeft, GUIStyle st = null)
        {
            if (ev != EventType.Repaint) return;
            st = st ?? hand;
            // The stand-in font is wider than the game's handwriting.
            st.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * s * (st == hand && !font ? 0.62f : 1)));
            st.alignment = a;
            GUI.color = c;
            GUI.Label(r, t, st);
        }

        static void Icon(Rect r, Sprite sp)
        {
            if (ev != EventType.Repaint || !sp) return;
            var t = sp.texture;
            var u = sp.textureRect;
            float k = Mathf.Min(r.width / u.width, r.height / u.height), w = u.width * k, h = u.height * k;
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(new Rect(r.center.x - w / 2, r.center.y - h / 2, w, h), t, new Rect(u.x / t.width, u.y / t.height, u.width / t.width, u.height / t.height));
        }

        // Lined paper with a wobbly marker outline, like the games' own text boxes.
        static void Sheet(Rect r, Color c, bool lines)
        {
            if (ev != EventType.Repaint) return;
            int w = Mathf.Max(4, Mathf.RoundToInt(r.width)), h = Mathf.Max(4, Mathf.RoundToInt(r.height));
            string k = w + "x" + h + (lines ? "l" : "") + ColorUtility.ToHtmlStringRGB(c);
            Texture2D t;
            if (!paper.TryGetValue(k, out t) || !t)
            {
                if (paper.Count > 200) { foreach (var old in paper.Values) UnityEngine.Object.Destroy(old); paper.Clear(); }
                paper[k] = t = MakeSheet(w, h, c, lines, k.GetHashCode());
            }
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(Mathf.Round(r.x), Mathf.Round(r.y), w, h), t);
        }

        static Texture2D MakeSheet(int w, int h, Color c, bool lines, int seed)
        {
            var rng = new System.Random(seed);
            float amp = Mathf.Min(3f * s, h * 0.05f), thick = Mathf.Max(1.5f, (Mathf.Min(w, h) > 90 * s ? 4.5f : 3f) * s);
            float[] top = Wobble(w, amp, rng), bottom = Wobble(w, amp, rng), left = Wobble(h, amp, rng), right = Wobble(h, amp, rng);
            Color32 body = c, rule = Color.Lerp(c, Ink, 0.14f), ink = Ink;
            float gap = 34 * s;
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
            {
                int fromTop = h - 1 - j;
                Color32 fill = lines && fromTop > gap && fromTop % gap < 1.6f * s ? rule : body;
                for (int i = 0; i < w; i++)
                {
                    float d = Mathf.Min(Mathf.Min(i - left[j], w - 1 - i - right[j]), Mathf.Min(fromTop - top[i], j - bottom[i]));
                    if (d <= 0) continue;
                    Color32 q = d < thick ? ink : d < thick + 1 ? Color32.Lerp(ink, fill, d - thick) : fill;
                    q.a = (byte)(d < 1 ? 255 * d : 255);
                    px[j * w + i] = q;
                }
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        static float[] Wobble(int n, float amp, System.Random rng)
        {
            var a = new float[n];
            float step = 26 * s, from = (float)rng.NextDouble(), to = (float)rng.NextDouble();
            int seg = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / step - seg;
                if (t >= 1) { seg++; t -= 1; from = to; to = (float)rng.NextDouble(); }
                a[i] = Mathf.Lerp(from, to, t * t * (3 - 2 * t)) * amp;
            }
            return a;
        }

        static readonly string[] art = {
            "......KK......", ".....KGGK.....", ".KKK.KGK.KKK..", "KRRRKKKKKRRRK.", "KRRWRRRRRRRRK.", "KRWWRRRRRRRRRK", "KRWRRRRRRRRRRK",
            "KRRRRRRRRRRRRK", "KRRRRRRRRRRRRK", ".KRRRRRRRRRDK.", ".KRRRRRRRRDDK.", "..KRRRRRRDDK..", "...KRRRRDDK...", "....KKKKKK...." };

        static void Apple(Rect r)
        {
            if (ev != EventType.Repaint) return;
            if (!apple)
            {
                apple = new Texture2D(14, 14, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
                for (int j = 0; j < 14; j++)
                    for (int i = 0; i < 14; i++)
                    {
                        char q = art[j][i];
                        apple.SetPixel(i, 13 - j, q == 'K' ? Ink : q == 'R' ? C(0xe03a2f) : q == 'D' ? C(0xb3241f) : q == 'G' ? C(0x5db13a) : q == 'W' ? C(0xffb3a8) : new Color(0, 0, 0, 0));
                    }
                apple.Apply();
            }
            GUI.color = Color.white;
            GUI.DrawTexture(r, apple);
        }
    }
}
