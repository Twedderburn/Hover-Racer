using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// What the menus and the race display look like: 80s cassette tape boxes on a television.
    /// The menus are laid out on a page of 1920 x 1080. Tape draws the parts, Tube puts them on the screen.
    public partial class RaceGame
    {
        Tube tube;
        bool staged;
        string shownScreen = "";

        // ---- The television ----

        /// These screens have the car from the showroom on them.
        static bool Staged(Mode m) { return m == Mode.Main || m == Mode.Welcome || m == Mode.Cars || m == Mode.Results; }

        void Stage(bool on)
        {
            if (staged == on) return;
            staged = on;
            room.SetVisible(on); look.Indoors(on);
            CityBlur.Skip = true;
        }

        /// Switches the picture off before a race. Nothing else happens until it is dark.
        IEnumerator SwitchOff()
        {
            mode = Mode.Loading;
            music.Muffled = true;
            sounds.TvOff();
            tube.Fall();
            while (tube.Off && !tube.Dark) yield return null;
        }

        IEnumerator Again()
        {
            yield return SwitchOff();
            BeginRace();
        }

        /// The camera draws straight onto the screen in a race, into a texture for the menus that show it, and not at all for the others.
        void LateUpdate()
        {
            if (tube == null || cam == null) return;
            tube.Fit();
            bool bare = CheckBare || still.z != 0f, direct = mode == Mode.Race || bare;
            bool on = direct || mode == Mode.Paused || staged && mode != Mode.Loading;
            Aim(cam, on, direct);
            if (second == null) return;
            if (staged) cam.rect = new Rect(0f, 0f, 1f, 1f); // the results need the whole picture for the car
            Aim(second.camera, on && !staged, direct);
        }

        static void Aim(Camera c, bool on, bool direct)
        {
            RenderTexture to = direct ? null : Tube.Scene;
            if (c.targetTexture != to) c.targetTexture = to;
            if (c.enabled != on) c.enabled = on;
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || tube == null || still.z != 0f || CheckBare) return;
            tube.Fit();
            Display.Begin();
            if (tube.Off)
            {
                tube.Falling();
                Display.Begin();
                if (tube.DarkFor > 1.2f) Tape.Text("LOADING", Display.Width * 0.5f, Display.Height * 0.5f, 18f, new Color(0.6f, 0.75f, 0.9f, 0.45f * Mathf.Clamp01(tube.DarkFor - 1.2f)), 1);
                return;
            }
            if (mode == Mode.Race)
            {
                float black = tube.Black;
                if (black > 0f) Display.Box(0f, 0f, Display.Width, Display.Height, new Color(0f, 0f, 0f, black));
                tube.Open();
                Hud(Display.Width, Display.Height);
                Counter();
                tube.Race();
                return;
            }
            string now = mode + page + chooser;
            if (now != shownScreen) { shownScreen = now; tube.Warm(0.75f); }
            tube.Open();
            Display.Page();
            switch (mode)
            {
                case Mode.Loading: LoadingScreen(); break;
                case Mode.Main: MainScreen(); break;
                case Mode.Welcome: WelcomeScreen(); break;
                case Mode.Multi: MultiScreen(); break;
                case Mode.Split: SplitScreen(); break;
                case Mode.Find: FindScreen(); break;
                case Mode.Lobby: LobbyScreen(); break;
                case Mode.Settings: SettingsScreen(); break;
                case Mode.Courses: CourseScreen(); break;
                case Mode.Cars: CarScreen(); break;
                case Mode.Paused: PauseScreen(); break;
                case Mode.Results: ResultScreen(); break;
            }
            Counter();
            tube.Menu(1f - fade);
        }

        void Counter()
        {
            if (Options.Counter.at == 1) Tape.Text(Mathf.RoundToInt(fps) + " FPS", 40f, 24f, 14f, mode == Mode.Race || mode == Mode.Cars || mode == Mode.Courses ? Tape.Cream : Tape.Red);
        }

        // ---- Parts ----

        static void Paper(string name) { Display.Picture(Resources.Load<Texture2D>("UI/Tape/" + name), 0f, 0f, 1920f, 1080f); }

        /// The black bar at the top.
        static void Top(string left, string right)
        {
            Tape.Show(left, 90f, 42f, 44f, Tape.Cream);
            Tape.Text(right, 1830f, 50f, 28f, Tape.Yellow, 2, 1100f);
        }

        static string Km(float metres) { return (metres / 1000f).ToString("0.0") + " KM"; }

        CourseMap MapOf(int n)
        {
            if (maps[n] == null) maps[n] = new CourseMap(Course.All[n].build());
            return maps[n];
        }

        // ---- The pages ----

        void LoadingScreen()
        {
            Tape.Box(0f, 0f, 1920f, 1080f, Tape.Ink);
            Tape.Show("HOVER", 960f, 330f, 120f, Tape.Cream, 1);
            Tape.Show("RACER", 960f, 480f, 120f, Tape.Cream, 1);
            for (int i = 0; i < 5; i++) Tape.Box(620f, 660f + i * 14f, 680f, 14.5f, Tape.Stripes[i]);
            Tape.Text(built < 0 ? "LOADING" : Course.All[course].name.ToUpperInvariant(), 960f, 790f, 22f, Tape.Cream, 1);
        }

        void MainScreen()
        {
            Paper("menu");
            tube.Car(1210f, 815f, 880f);
            Tape.Menu(90f, 56f, 570f, Items(), null, pick, "", "", 61f, 24f);
            Tape.Help(Tape.Ink, "Enter", "Select", "UpDown", "Move");
        }

        void WelcomeScreen()
        {
            Paper("menu");
            tube.Car(1210f, 815f, 880f);
            Tape.Menu(90f, 90f, 640f, Items(), null, pick, graduated ? "YOU KNOW THE BASICS" : "FIRST TIME HERE?", "", 88f, 28f);
            Tape.Help(Tape.Ink, "Enter", "Select", "UpDown", "Move");
        }

        void PauseScreen()
        {
            Display.Backdrop(Tube.Scene);
            Tape.Box(0f, 0f, 1920f, 1080f, new Color(0.04f, 0.03f, 0.055f, 0.45f));
            Tape.Bands(790f, 24f);
            string lap = lesson != null ? "" : field != null ? "LAP " + (Mathf.Clamp(sim.state.lap, 0, RaceField.Laps - 1) + 1) + "/" + RaceField.Laps : "LAP " + Mathf.Max(1, sim.state.lap + 1);
            string[] items = Items();
            Tape.Menu(90f, 190f, 640f, items, null, pick, "PAUSED", lap, items.Length > 4 ? 76f : 88f, 28f);
            Tape.Cassette(1240f, 300f);
            Tape.Show(field != null ? Place(field.Player.place).ToUpperInvariant() : lesson != null ? "LESSON" : "TIME TRIAL", 1290f, 596f, 40f, Tape.Yellow, 0, 270f);
            if (lesson == null) Tape.Show(Dials.Clock(laps.lapTime), 1780f, 596f, 40f, Tape.Cream, 2, 220f);
            Tape.Help(Tape.Cream, "UpDown", "Move", "Enter", "Select", "Esc", "Resume");
        }

        void SettingsScreen()
        {
            Paper("plain");
            string[] pages = { "Video", "Graphics", "Controls", "Audio", "Back" };
            bool open = page != "Settings";
            int at = open ? Array.IndexOf(pages, page) : pick;
            Tape.Menu(90f, 90f, 500f, pages, null, at, "SETTINGS");
            string shown = pages[at];
            int on = open ? pick : -1;
            if (shown == "Controls") ControlPage(on);
            else if (shown != "Back")
            {
                string[] items = shown == "Video" ? Lines(null, Options.Video) : shown == "Graphics" ? Lines("Preset", Options.Graphics) : new[] { "Music", "Effects", "Back" };
                Tape.Menu(670f, 90f, 960f, items, Setting, on, shown.ToUpperInvariant(), "SIDE " + "ABCD"[at], shown == "Graphics" ? 57f : 76f, shown == "Graphics" ? 21f : 24f);
            }
            if (!open) Tape.Help(Tape.Ink, "UpDown", "Move", "Enter", "Open", "Esc", "Back");
            else if (listening) Tape.Help(Tape.Ink, "Esc", "Cancel");
            else if (page == "Controls") Tape.Help(Tape.Ink, "Arrows", "Move", "Enter", "Change", "Del", "Clear", "Esc", "Back");
            else if (page == "Video" && Options.Waiting) Tape.Help(Tape.Ink, "Enter", "Use this display setting", "LeftRight", "Change", "Esc", "Back");
            else Tape.Help(Tape.Ink, "UpDown", "Move", "LeftRight", "Change", "Esc", "Back");
        }

        void ControlPage(int on)
        {
            const float x = 670f, w = 1160f, row = 60f;
            int n = Keymap.Names.Length;
            float y = Tape.Label(x, 90f, w, 52f + 46f + (n + 2) * row, "CONTROLS", "SIDE C") + 26f;
            float[] columns = { x + 380f, x + 550f, x + 730f, x + 915f };
            Tape.Text("KEYBOARD", columns[0], y + 10f, 14f, Tape.Red);
            Tape.Text("CONTROLLER", columns[2], y + 10f, 14f, Tape.Red);
            if (note != "" && on >= 0) Tape.Text(note.ToUpperInvariant(), x + w - 62f, y + 46f + (n + 1) * row - 8f, 14f, Tape.Grey, 2, 620f);
            y += 46f;
            for (int i = 0; i < n + 2; i++, y += row)
            {
                bool here = i == on;
                float m = y + row * 0.5f;
                if (here) Tape.Bar(x + 34f, y + 4f, w - 68f, row - 8f);
                Tape.Show((i < n ? Keymap.Names[i] : i == n ? "Reset controls" : "Back").ToUpperInvariant(), x + 62f, m - 10f, 20f, here ? Tape.Yellow : Tape.Ink, 0, 300f);
                for (int k = 0; k < Keymap.Slots && i < n; k++)
                {
                    bool cell = here && k == slot;
                    string label = cell && listening ? (k < 2 ? "Press a key" : "Press a button") : Keymap.Label((Act)i, k);
                    if (label == "") label = "--";
                    if (cell) Tape.Box(columns[k] - 14f, y + 10f, k < 2 ? 162f : 176f, row - 20f, Tape.Yellow, 6f);
                    Tape.Text(label.ToUpperInvariant(), columns[k], m - 8f, 16f, cell ? Tape.Ink : here ? Tape.Cream : Tape.Grey, 0, k < 2 ? 134f : 148f);
                }
            }
        }

        void CourseScreen()
        {
            Paper("course");
            Top(versus ? "RACE" : "TIME TRIAL", "CHOOSE A COURSE");
            Course c = Course.All[course];
            CourseMap map = MapOf(course);
            Tape.Box(850f, 176f, 980f, 480f, Tape.Ink, 20f);
            Tape.Picture(Resources.Load<Texture2D>("UI/Courses/" + c.Key), 866f, 192f, 948f, 448f, 10f);
            Tape.Box(1574f, 212f, 220f, 220f, new Color(0.067f, 0.067f, 0.067f, 0.82f), 10f);
            map.Draw(1584f, 222f, 200f, 1f);

            Tape.Box(90f, 176f, 700f, 480f, Tape.Ink, 18f);
            Tape.Box(104f, 190f, 672f, 452f, Tape.Card, 10f);
            Display.Kanji(c.Key, 160f, 250f, 40f, Tape.Red);
            string[] name = c.name.ToUpperInvariant().Split(' ');
            Tape.Show(name[0], 164f, 300f, 52f, Tape.Ink, 0, 560f);
            if (name.Length > 1) Tape.Show(name[1], 164f, 370f, 52f, Tape.Ink, 0, 560f);
            string[] facts = versus ? new[] { Km(map.length), RaceField.Laps + " LAPS", RaceField.Size + " CARS" } : new[] { Km(map.length), "BEST " + (bests[course, pace] != null ? Dials.Clock(bests[course, pace].time) : "--") };
            for (int i = 0; i < facts.Length; i++) Tape.Text(facts[i], new[] { 164f, 356f, 524f }[i], 478f, 20f, Tape.Ink);
            Tape.Lines(c.about.ToUpperInvariant(), 164f, 532f, 15f, 30f, 570f, Tape.Grey);

            if (versus) Choice("RIVALS", Rivals.All[level].name, level, Rivals.All.Length, 90f, pick == 1);
            Choice("SPEED", Pace.All[pace].name, pace, Pace.All.Length, versus ? 850f : 90f, pick == (versus ? 2 : 1));

            for (int i = 0; i < Course.All.Length; i++)
            {
                float x = 90f + i * 352f, y = 776f;
                if (i == course) Tape.Box(x - 12f, y - 12f, 356f, 214f, pick == 0 ? Tape.Red : Tape.Yellow, 18f);
                Tape.Box(x, y, 332f, 190f, Tape.Ink, 10f);
                Tape.Picture(Resources.Load<Texture2D>("UI/Courses/" + Course.All[i].Key), x + 8f, y + 8f, 316f, 174f, 6f, i == course ? 1f : 0.82f);
            }
            Tape.Help(Tape.Ink, "UpDown", versus ? "Course, rivals, speed" : "Course, speed", "LeftRight", "Change", "Enter", "Pick a car", "Esc", "Back");
        }

        /// One setting on the course page: its name, the value and a bar for each step.
        static void Choice(string name, string value, int at, int of, float x, bool on)
        {
            const float y = 680f, wide = 780f;
            if (on) Tape.Bar(x - 28f, y, 748f, 68f);
            Tape.Show(name, x, y + 21f, 26f, on ? Tape.Yellow : Tape.Ink, 0, 190f);
            Tape.Show(value.ToUpperInvariant(), x + 216f, y + 20f, 28f, on ? Tape.Cream : Tape.Red, 0, 240f);
            float step = Mathf.Min(62f, 200f / of);
            for (int i = 0; i < of; i++) Tape.Box(x + wide - 300f + i * step, y + 28f, step - 8f, 12f, i <= at ? Tape.Stripes[Mathf.Min(i, 4)] : on ? Tape.Grey : Tape.Pale, 4f);
        }

        void CarScreen()
        {
            Paper("cars");
            tube.Car(960f, 628f, 1060f);
            float x = 90f;
            for (int i = 0; i < garage.bodies.Length; i++) x += Tape.Show(garage.bodies[i].name, x, 48f, 32f, i == garage.Body ? Tape.Yellow : Tape.Cream) + 60f;
            Tape.Text(party == Party.Split ? "PLAYER " + (chooser + 1) : browsing ? "GARAGE" : "CHOOSE A CAR", 1830f, 54f, 22f, Tape.Yellow, 2);

            CarBody b = garage.Now;
            float w = Tape.Show(b.name, 84f, 176f, 140f, Tape.Ink, 0, 940f);
            Display.Kanji(b.id, 84f + w + 40f, 250f, 116f, Tape.Red);
            Tape.Lines(b.about.ToUpperInvariant(), 1440f, 196f, 18f, 36f, 400f, Tape.Ink);

            CarColour[] all = b.colours;
            float step = Mathf.Min(146f, 1752f / all.Length), wide = step - 16f;
            Tape.Text(garage.Paint.name.ToUpperInvariant(), 90f, 838f, 20f, Tape.Ink, 0, 700f);
            Tape.Text((garage.Colour + 1) + " / " + all.Length, 1826f, 838f, 20f, Tape.Ink, 2);
            for (int i = 0; i < all.Length; i++)
            {
                float cx = 90f + i * step, cy = 880f;
                if (i == garage.Colour) Tape.Box(cx - 9f, cy - 9f, wide + 18f, 128f, Tape.Red, 16f);
                Tape.Box(cx, cy, wide, 110f, Tape.Ink, 10f);
                Color main, accent;
                if (!string.IsNullOrEmpty(all[i].main) && ColorUtility.TryParseHtmlString(all[i].main, out main) && ColorUtility.TryParseHtmlString(all[i].accent, out accent))
                {
                    Tape.Box(cx + 8f, cy + 8f, wide - 16f, 50f, main, 4f);
                    Tape.Box(cx + 8f, cy + 42f, wide - 16f, 17f, accent);
                }
                else Tape.Picture(garage.Picture(i), cx + 8f, cy + 8f, wide - 16f, 51f, 4f);
                var reel = Resources.Load<Texture2D>("UI/Tape/reel");
                for (int k = 0; k < 2; k++) Display.Turned(reel, cx + wide * (k == 0 ? 0.3f : 0.7f), cy + 84f, 32f, 32f, i == garage.Colour ? Time.unscaledTime * 60f : 0f, Color.white);
            }
            Tape.Help(Tape.Ink, "UpDown", "Car", "LeftRight", "Colour", "Enter", browsing || lan != null ? "Done" : party == Party.Split && chooser == 0 ? "Next player" : "Start race", "Esc", "Back");
        }

        void ResultScreen()
        {
            Paper("results");
            string[] items = Items();
            float at = 90f;
            for (int i = 0; i < items.Length; i++) at += Tape.Show(items[i].ToUpperInvariant(), at, 1005f, 29f, i == pick ? Tape.Yellow : Tape.Cream) + 70f;
            Tape.Text(lan != null && !lan.Hosting ? "THE HOST OPENS THE LOBBY AGAIN" : "ARROWS  MOVE      ENTER  SELECT", 1830f, 1010f, 18f, Tape.Cream, 2, 1800f - at);
            if (field == null) return;
            tube.Car(490f, 790f, 590f);
            Racer me = field.Player;
            bool mixed = field.people.Count > 1;
            if (second != null && field.people[1].place < me.place) me = field.people[1]; // the better one of the two
            Tape.Show(Place(me.place).ToUpperInvariant(), 84f, 84f, 230f, Tape.Ink, 0, 620f);
            Tape.Text((second != null ? me.name.ToUpperInvariant() + ", " : "") + Course.All[course].name.ToUpperInvariant(), 90f, 350f, 28f, Tape.Ink, 0, 600f);
            Tape.Text((Rivals.All[level].name + " rivals, " + Pace.All[pace].name + " speed").ToUpperInvariant(), 90f, 398f, 20f, Tape.Ink, 0, 560f);
            Tape.Text("TIME", 90f, 454f, 20f, Tape.Red);
            Tape.Show(me.finish > 0f ? Dials.Clock(me.finish) : "--", 90f, 488f, 32f, Tape.Ink, 0, 240f);
            Tape.Text("BEST LAP", 370f, 454f, 20f, Tape.Red);
            Tape.Show(me.bestLap > 0f ? Dials.Clock(me.bestLap) : "--", 370f, 488f, 32f, Tape.Ink, 0, 210f);

            Tape.Box(980f, 60f, 850f, 860f, Tape.Ink, 18f);
            Tape.Box(994f, 74f, 822f, 832f, Tape.Red, 10f);
            Tape.Box(994f, 178f, 822f, 728f, Tape.Card, 10f);
            Tape.Box(994f, 178f, 822f, 20f, Tape.Card);
            for (int i = 0; i < field.order.Count; i++)
            {
                Racer r = field.order[i];
                bool first = i == 0, us = mixed && second != null ? r.seat >= 0 : r == me;
                float y = first ? 74f : 182f + (i - 1) * 65f, m = y + (first ? 52f : 32.5f), z = first ? 28f : 20f;
                if (us && !first) Tape.Bar(1012f, y + 5f, 786f, 55f);
                Color big = first ? Color.white : us ? Tape.Yellow : r.seat >= 0 && mixed ? Tape.Red : Tape.Ink, small = first ? Color.white : us ? Tape.Cream : Tape.Grey;
                Tape.Text((i + 1).ToString(), 1078f, m - z * 0.42f, z * 0.84f, small, 2);
                Tape.Show(r.name.ToUpperInvariant(), 1118f, m - z * 0.5f, z, big, 0, 262f);
                Tape.Text(garage.bodies[r.body].name, 1400f, m - 7.5f, 15f, small);
                if (r.finish <= 0f) Tape.Text("ON TRACK", 1756f, m - 7.5f, 15f, small, 2);
                else Tape.Show(first ? Dials.Clock(r.finish) : "+" + (r.finish - field.order[0].finish).ToString("0.00"), 1756f, m - z * 0.45f, z * 0.9f, big, 2);
            }
        }

        // ---- Several players ----

        void MultiScreen()
        {
            Paper("plain");
            Tape.Menu(90f, 90f, 1000f, Items(), Setting, pick, "MULTIPLAYER", "2 TO " + Lan.MostPeople + " PLAYERS", 88f, 26f);
            if (note != "") { Tape.Box(90f, 740f, 1000f, 84f, Tape.Red, 10f); Tape.Text(note.ToUpperInvariant(), 152f, 772f, 20f, Color.white, 0, 880f); }
            if (Nickname.Typing) Tape.Help(Tape.Ink, "Enter", "Keep", "Esc", "Stop");
            else Tape.Help(Tape.Ink, "Enter", "Select", "UpDown", "Move", "Esc", "Back");
        }

        void SplitScreen()
        {
            Paper("plain");
            Tape.Menu(90f, 60f, 1000f, Items(), Setting, pick, "SPLIT SCREEN", "2 PLAYERS", 70f, 25f);
            for (int seat = 0; seat < 2; seat++)
            {
                float x = 90f + seat * 660f;
                List<string> help = Seats.Help(seat);
                float y = Tape.Label(x, 470f, 620f, 40f + help.Count / 3 * 66f, "PLAYER " + (seat + 1), "SIDE " + "AB"[seat]) + 20f;
                for (int i = 0; i + 2 < help.Count; i += 3, y += 66f)
                {
                    Tape.Show(help[i].ToUpperInvariant(), x + 62f, y + 22f, 21f, Tape.Ink, 0, 240f);
                    float w = Tape.Key(help[i + 1], x + 300f, y + 33f, 15f, false);
                    if (help[i + 2] != "") Tape.Key(help[i + 2], x + 312f + w, y + 33f, 15f, false);
                }
            }
            if (Seats.Choice) Tape.Help(Tape.Ink, "Enter", "Select", "UpDown", "Move", "LeftRight", "Change", "Esc", "Back");
            else Tape.Help(Tape.Ink, "Enter", "Select", "UpDown", "Move", "Esc", "Back");
        }

        /// A list with three columns on a label.
        static void Row(float x, float y, float w, bool on, string left, string middle, string right, Color c)
        {
            if (on) Tape.Bar(x + 34f, y + 7f, w - 68f, 62f);
            Tape.Show(left.ToUpperInvariant(), x + 62f, y + 26f, 24f, on ? Tape.Yellow : Tape.Ink, 0, w * 0.40f);
            Tape.Text(middle.ToUpperInvariant(), x + w * 0.52f, y + 30f, 16f, on ? Tape.Cream : Tape.Grey, 0, w * 0.26f);
            Tape.Text(right.ToUpperInvariant(), x + w - 62f, y + 29f, 18f, on ? Tape.Cream : c, 2, w * 0.2f);
        }

        void FindScreen()
        {
            Paper("plain");
            int n = Mathf.Max(1, lan.found.Count);
            float y = Tape.Label(90f, 90f, 1100f, 52f + n * 76f, "RACES ON THIS NETWORK") + 26f;
            for (int i = 0; i < lan.found.Count; i++)
            {
                Lan.Found f = lan.found[i];
                Row(90f, y + i * 76f, 1100f, i == pick, f.name, Course.All[f.course].name, f.open ? f.people + " / " + Lan.MostPeople : "Racing", f.open ? Tape.Ink : Tape.Grey);
            }
            if (lan.found.Count == 0) Tape.Show("LOOKING FOR A HOST" + new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3), 152f, y + 26f, 24f, Tape.Ink);
            Tape.Help(Tape.Ink, "Enter", "Join", "UpDown", "Move", "Esc", "Back");
        }

        void LobbyScreen()
        {
            Paper("plain");
            bool here = lan.Together;
            string title = !here ? "JOINING" : lan.Hosting ? "YOUR RACE" : lan.people[0].name.ToUpperInvariant() + " IS THE HOST";
            Tape.Menu(90f, 90f, 700f, Items(), null, pick, title, "", 80f, 26f);
            if (here)
            {
                Course c = Course.All[lan.course];
                Tape.Show(c.name.ToUpperInvariant(), 90f, 640f, 56f, Tape.Ink, 0, 700f);
                Tape.Text((Rivals.All[lan.level].name + " rivals, " + Pace.All[lan.pace].name + " speed, " + RaceField.Laps + " laps").ToUpperInvariant(), 90f, 730f, 20f, Tape.Ink, 0, 700f);
                if (!lan.Hosting) Tape.Text("THE HOST STARTS THE RACE", 90f, 780f, 20f, Tape.Red);
                float y = Tape.Label(850f, 90f, 980f, 52f + Lan.MostPeople * 76f, "PLAYERS", lan.people.Count + " / " + Lan.MostPeople) + 26f;
                for (int i = 0; i < Lan.MostPeople; i++)
                {
                    if (i >= lan.people.Count) { Row(850f, y + i * 76f, 980f, false, "", "", "Free", Tape.Pale); continue; }
                    Lan.Person p = lan.people[i];
                    Row(850f, y + i * 76f, 980f, i == lan.Seat, p.name, garage.bodies[p.body].name, i == 0 ? "Host" : "Ready", i == 0 ? Tape.Red : Tape.Ink);
                }
            }
            Tape.Help(Tape.Ink, "Enter", "Select", "UpDown", "Move");
        }

        // ---- The race ----

        void Hud(float w, float h)
        {
            if (second != null) { SplitHud(w, h); return; }
            Tags(cam, field != null ? field.Player : null);
            dials.Draw(sim.state, input, lesson != null ? null : laps, MapOf(course), track.Length, field, Pace.All[Speed].rate, field != null ? field.Player : null);
            if (lesson != null) { lesson.Draw(w); return; }
            Middle(w, h, message, messageText, null);
        }

        /// The countdown and the messages.
        void Middle(float w, float h, float message, string text, Racer me)
        {
            if (countdown > 50f) Tape.Show("WAITING FOR THE OTHERS", w * 0.5f, h * 0.32f, 52f, Tape.Cream, 1);
            else if (countdown > 0f) Tape.Show(Mathf.Min(3, Mathf.CeilToInt(countdown)).ToString(), w * 0.5f, h * 0.26f, 170f, Tape.Light[2], 1);
            else if (me != null && me.finish > 0f) Tape.Show(Place(me.place).ToUpperInvariant(), w * 0.5f, h * 0.3f, 130f, Tape.Light[2], 1);
            else if (message > 0f) Tape.Show(text.ToUpperInvariant(), w * 0.5f, h * 0.21f, 62f, Tape.Fade(Tape.Cream, Mathf.Clamp01(message * 2f)), 1);
        }

        const float HalfSize = 0.62f;

        void SplitHud(float w, float h)
        {
            float rate = Pace.All[pace].rate;
            Display.Part(0f, 0.5f, HalfSize);
            Half(cam, field.Player, laps, dials, message, messageText, input, rate);
            Display.Part(0.5f, 0.5f, HalfSize);
            Half(second.camera, second.racer, second.laps, second.dials, second.message, second.messageText, second.racer.input, rate);
            Display.Whole();
            Tape.Box(0f, h * 0.5f - 3f, w, 6f, Tape.Cream);
        }

        void Half(Camera camera, Racer me, LapRecorder laps, Dials dials, float message, string text, CraftInput input, float rate)
        {
            Tags(camera, me);
            dials.Draw(me.sim.state, input, laps, MapOf(course), track.Length, field, rate, me);
            Middle(Display.Width, Display.Height, message, text, me);
        }

        /// Names above the cars of other people.
        void Tags(Camera camera, Racer me)
        {
            if (field == null || field.people.Count < 2) return;
            foreach (Racer r in field.people)
            {
                if (r == me) continue;
                CraftState c = r.sim.state;
                TrackFrame f = track.Sample(c.s);
                Vector3 p = Display.At(camera, f.pos + f.right * c.x + f.up * (c.h + 2.6f));
                if (p.z < 3f || p.z > 260f || p.x < 0f || p.x > Display.Width || p.y < 130f || p.y > Display.Height - 20f) continue;
                Tape.Show(r.name.ToUpperInvariant(), p.x, p.y - 10f, Mathf.Lerp(24f, 15f, p.z / 160f), Tape.Fade(Tape.Light[3], Mathf.Clamp01((260f - p.z) / 60f)), 1);
            }
        }
    }
}
