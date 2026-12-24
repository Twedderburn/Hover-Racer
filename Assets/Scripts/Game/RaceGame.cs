using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HoverRacer
{
    /// Builds the course and runs the menus, the races and the time trials.
    public partial class RaceGame : MonoBehaviour
    {
        enum Mode { Loading, Welcome, Main, Multi, Split, Find, Lobby, Courses, Cars, Settings, Race, Paused, Results }

        /// The show starts again when nobody has touched the controls for this long.
        const float IdleSeconds = 75f;
        const float PhysicsStep = 1f / 120f;
        const string CourseKey = "HoverRacer.Course", RivalsKey = "HoverRacer.Rivals", PaceKey = "HoverRacer.Pace";
        public const string AutoKey = "HoverRacer.AutoDrive";

        CraftTuning tuning;
        bool auto;
        Mode mode = Mode.Loading;
        /// true = race against eleven rivals, false = time trial against your own ghost.
        bool versus = true;
        /// true = the car screen was opened from the main menu, so Enter goes back instead of starting.
        bool browsing;
        /// The first drive, while it lasts. Then true when it has just ended.
        Lesson lesson;
        bool graduated;

        // The course that is built, and everything that belongs to it
        Transform world;
        int built = -1, course;
        Track track;
        HoverSim sim;
        LapRecorder laps;
        CraftView craft, ghost;
        readonly List<CraftView> rivals = new List<CraftView>();
        readonly List<Material> paints = new List<Material>();
        RaceField field;
        Camera cam;
        NightLook look;
        ShowCamera show;
        Showroom room;
        CarBody dressed;

        Mats mats;
        Garage garage;
        MusicPlayer music;
        Sounds sounds;
        Dials dials;
        readonly CourseMap[] maps = new CourseMap[Course.All.Length];
        /// Best laps by course and pace.
        readonly GhostLap[,] bests = new GhostLap[Course.All.Length, Pace.All.Length];
        int level = Rivals.Default, pace = Pace.Default;
        float Rate { get { return mode == Mode.Race || mode == Mode.Paused || mode == Mode.Results ? Pace.All[Speed].rate : 1f; } }
        /// The lesson is always on the slowest speed.
        int Speed { get { return lesson != null ? 0 : pace; } }
        Texture2D logo;

        CraftState before;
        CraftInput input;
        readonly ChaseView chase = new ChaseView();
        float accumulator, countdown, message, fade = 1f, idle, raceClock, fps = 60f;
        string messageText = "";
        int pick;
        /// Which settings page is open, and whether it was opened from a paused race.
        string page = "Settings";
        bool fromPause;
        /// Controls page: the column, and whether it is waiting for a key.
        int slot;
        bool listening;
        string note = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch() { new GameObject("Hover Racer").AddComponent<RaceGame>(); }

        IEnumerator Start()
        {
            auto = Application.isEditor && PlayerPrefs.GetInt(AutoKey, 0) == 1;
            Options.Load(!SelfCheck.Wanted); // the checks always measure the normal look
            if (!SelfCheck.Wanted) Keymap.Load();
            Application.runInBackground = Application.isEditor || SelfCheck.Wanted;
            if (SelfCheck.Wanted)
            {
                Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
                gameObject.AddComponent<SelfCheck>().game = this;
            }
            else if (!Application.isEditor)
            {
                Options.ApplyScreen();
                Options.ApplyFrames();
                Cursor.visible = false;
            }
            logo = Resources.Load<Texture2D>("UI/Logo");
            yield return null; // let the loading screen appear before the heavy work
            yield return null;

            tuning = Resources.Load<CraftTuning>("CraftTuning");
            if (tuning == null) tuning = ScriptableObject.CreateInstance<CraftTuning>();
            mats = new Mats();
            garage = new Garage(mats.car);
            dials = new Dials();
            music = new GameObject("Music").AddComponent<MusicPlayer>();
            music.transform.SetParent(transform, false);
            sounds = new GameObject("Sounds").AddComponent<Sounds>();
            sounds.transform.SetParent(transform, false);
            course = Mathf.Clamp(PlayerPrefs.GetInt(CourseKey, 0), 0, Course.All.Length - 1);
            if (auto) course = 0;
            level = SelfCheck.Wanted ? Rivals.Default : Mathf.Clamp(PlayerPrefs.GetInt(RivalsKey, Rivals.Default), 0, Rivals.All.Length - 1);
            pace = SelfCheck.Wanted ? Pace.Default : Mathf.Clamp(PlayerPrefs.GetInt(PaceKey, Pace.Default), 0, Pace.All.Length - 1);
            for (int i = 0; i < Course.All.Length; i++) for (int k = 0; k < Pace.All.Length; k++) bests[i, k] = auto ? null : LoadGhost(i, k);

            yield return Build();
            if (auto)
            {
                gameObject.AddComponent<AutoReport>().look = look;
                BeginRace();
            }
            else if (SelfCheck.Wanted) ShowTitle();
            else FirstScreen();
        }

        /// The first launch offers a driving lesson. After that the game opens on the main menu.
        void FirstScreen()
        {
            ShowTitle();
            graduated = false;
            if (!Lesson.Taught) Open(Mode.Welcome);
        }

        /// Takes the old course away and builds the chosen one.
        IEnumerator Build()
        {
            mode = Mode.Loading;
            music.PlayTitle();
            yield return null;
            ClearRivals();
            if (world != null) { Destroy(world.gameObject); yield return null; yield return Resources.UnloadUnusedAssets(); }
            world = new GameObject("Course").transform;
            world.SetParent(transform, false);
            built = course;
            track = Course.All[course].build();
            maps[course] = new CourseMap(track);
            CloseSecond();
            sim = new HoverSim(track, tuning);
            laps = new LapRecorder(track.Length, bests[course, pace]);
            show = new ShowCamera(track);
            string key = Course.All[course].Key;
            TrackView.Build(track, mats, world, key);
            NightLook.KeepSharp(world); // only the road exists so far
            if (key == "shibuya") TrackView.BuildGround(mats, world);
            yield return null;
            if (key == "shibuya") CityView.Build(new CityPlan(track), mats, world);
            else if (key == "sakura") new ForestView(track, mats, world);
            else if (key == "warehouse") new HallView(track, mats, world);
            else if (key == "satoyama") new VillageView(track, mats, world);
            else if (key == "undersea") new ReefView(track, mats, world);
            look = new NightLook(track, world, key);
            cam = look.camera;
            if (key == "sakura" || key == "undersea") // petals fall, bubbles rise
            {
                bool sea = key == "undersea";
                var petals = world.gameObject.AddComponent<FallingPetals>();
                petals.cam = cam; petals.material = mats.Named(sea ? "Bubble" : "FallingPetal");
                if (sea) { petals.drift = new Vector3(0.3f, 2.2f, 0.2f); petals.size = 0.55f; }
            }
            if (key == "satoyama")
            {
                var sky = world.gameObject.AddComponent<Backdrop>();
                sky.cam = cam; sky.Build(mats);
            }
            room = new Showroom(track, mats, world);
            craft = null; ghost = null; dressed = null;
            Dress();
            yield return null;
        }

        /// Puts the chosen body on the player's car and the ghost.
        void Dress()
        {
            if (dressed == garage.Now) return;
            if (craft != null) { Destroy(craft.Root.gameObject); Destroy(ghost.Root.gameObject); }
            dressed = garage.Now;
            craft = new CraftView("Craft", track, mats, dressed, false, world);
            ghost = new CraftView("Ghost", track, mats, dressed, true, world);
            NightLook.KeepSharp(craft.Root);
            NightLook.KeepSharp(ghost.Root);
            ghost.SetVisible(false);
        }

        void ClearRivals()
        {
            foreach (CraftView v in rivals) if (v != null && v.Root != null) Destroy(v.Root.gameObject);
            foreach (Material m in paints) garage.Scrap(m);
            rivals.Clear(); paints.Clear();
            field = null; looks.Clear();
        }

        void NewField()
        {
            int seed = lan != null ? lan.seed : auto ? 1 : Environment.TickCount;
            field = new RaceField(track, tuning, sim, seed, auto, Rivals.All[level], Pace.All[pace].rate, PeopleNames(), lan != null ? Mathf.Max(0, lan.Seat) : 0);
            before = sim.state;
            if (lan != null) Connect();
            if (looks.Count == 0) // the first start of this race: give everybody a car
            {
                var random = new System.Random(seed);
                var used = new HashSet<Vector2Int>();
                foreach (Racer r in field.people) { Vector2Int own = LookOf(r); looks[r.grid] = own; used.Add(own); }
                foreach (Racer r in field.cars)
                {
                    if (r.seat >= 0) continue;
                    Vector2Int look;
                    do { int body = random.Next(garage.bodies.Length); look = new Vector2Int(body, random.Next(garage.bodies[body].colours.Length)); } while (!used.Add(look));
                    looks[r.grid] = look;
                }
            }
            foreach (Racer r in field.cars) { r.body = looks[r.grid].x; r.colour = looks[r.grid].y; }
            if (rivals.Count > 0) return; // same rivals again
            foreach (Racer r in field.cars)
            {
                if (r == field.Player) continue;
                Material paint = garage.Copy(garage.bodies[r.body], garage.bodies[r.body].colours[r.colour]);
                paints.Add(paint);
                var v = new CraftView(r.name, track, mats, garage.bodies[r.body], false, world, paint);
                NightLook.KeepSharp(v.Root);
                rivals.Add(v);
            }
        }

        // ---- Used by SelfCheck ----

        public string CheckLine()
        {
            if (mode == Mode.Loading) return "loading";
            return mode + "  " + Course.All[course].name + "  " + Mathf.RoundToInt(sim.state.Speed * 3.6f) + " km/h  countdown " + countdown.ToString("0.00")
                + (field != null ? "  place " + field.Player.place + "  lap " + (sim.state.lap + 1) + "  touches " + field.touches : "") + "  " + look.LevelName + "  music " + music.Describe();
        }

        public bool Busy { get { return mode == Mode.Loading; } }
        public void CheckScreen(string name) { fade = 0f; Open((Mode)Enum.Parse(typeof(Mode), name)); }
        public void CheckCar(int body, int colour) { garage.PickBody(body); garage.PickColour(colour); }
        public void CheckCourse(int n) { course = n; }
        public void CheckLevels(int rivals, int speed, int row) { level = rivals; pace = speed; pick = row; }
        public void CheckRace(bool rivals) { auto = true; versus = rivals; Array.Clear(bests, 0, bests.Length); StartCoroutine(Go()); }
        public bool Finished { get { return mode == Mode.Results; } }
        public float CheckPlace { get { return Mathf.Repeat(sim.state.s, track.Length); } }
        public void CheckPage(string name, int row, int column = 0) { page = name; pick = row; slot = column; }
        public void CheckListen() { listening = true; }
        public bool CheckListening { get { return listening; } }
        public void CheckLight() { look.Apply(); }
        public void CheckFirst() { FirstScreen(); }
        public string CheckMode { get { return mode.ToString(); } }
        public Lesson CheckLesson { get { return lesson; } }
        public string CheckChoice { get { return Course.All[course].name + ", " + Rivals.All[level].name + ", " + Pace.All[pace].name; } }
        public float CheckPadSide { get { return Lesson.NextPad(track, sim.state).x - sim.state.x; } }
        /// For pictures: nothing drawn on top.
        public bool CheckBare;
        public void CheckResume() { Resume(); }

        // ---- Moving between screens ----

        void Open(Mode next)
        {
            bool stage = next == Mode.Cars;
            if (stage != (mode == Mode.Cars)) { room.SetVisible(stage); look.Indoors(stage); CityBlur.Skip = true; }
            mode = next;
            pick = 0; idle = 0f;
            if (stage) Dress();
        }

        /// keep: stay together with the other players.
        void ShowTitle(bool keep = false)
        {
            if (!keep) LeaveParty();
            CloseSecond();
            if (lan != null) lan.field = null;
            lesson = null;
            sounds.Hush();
            Open(Mode.Main);
            fade = 1f;
            ClearRivals();
            Dress();
            sim.tow = 0f; sim.power = 1f;
            sim.Reset();
            before = sim.state;
            accumulator = 0f; chase.Reset(sim.state);
            show.Reset();
            ghost.SetVisible(false);
            sounds.Nitro(false);
            music.Muffled = false;
            music.PlayTitle();
        }

        /// Builds the course if needed, then starts.
        IEnumerator Go()
        {
            room.SetVisible(false); look.Indoors(false);
            if (!SelfCheck.Wanted) { PlayerPrefs.SetInt(CourseKey, course); PlayerPrefs.SetInt(RivalsKey, level); PlayerPrefs.SetInt(PaceKey, pace); }
            if (built != course) yield return Build();
            BeginRace();
        }

        /// The first drive: alone on Shibuya Crossing, no countdown and no lap records.
        IEnumerator Learn()
        {
            versus = false; course = 0;
            room.SetVisible(false); look.Indoors(false);
            if (built != course) yield return Build();
            lesson = new Lesson(sim, track, sounds, Pace.All[0].rate);
            BeginRace();
        }

        void EndLesson()
        {
            bool first = !Lesson.Taught;
            Lesson.Taught = true;
            ShowTitle();
            graduated = true;
            versus = true;
            if (first) { level = 0; pace = 0; course = 0; } // an easy first race; the course screen shows both and can change them
            Open(Mode.Welcome);
        }

        void BeginRace()
        {
            Open(Mode.Race);
            Dress();
            fade = 1f; raceClock = 0f;
            CityBlur.Skip = true;
            music.Muffled = false;
            music.PlayRace(Course.All[course].Key);
            ClearRivals();
            Restart();
        }

        void Restart()
        {
            sim.tow = 0f; sim.power = 1f;
            sim.Reset();
            laps = new LapRecorder(track.Length, lesson != null || party == Party.Split ? null : bests[course, pace]);
            before = sim.state;
            if (versus) NewField(); else field = null;
            accumulator = 0f; countdown = lan != null ? Waiting : 3f; message = 0f;
            chase.Reset(sim.state);
            OpenSecond();
            sounds.Nitro(false);
            if (lesson != null) { lesson = new Lesson(sim, track, sounds, Pace.All[0].rate); countdown = 0f; }
        }

        void Resume() { mode = Mode.Race; music.Muffled = false; }

        void Results()
        {
            mode = Mode.Results; pick = 0; idle = 0f;
            music.Muffled = true;
            sounds.Nitro(false);
        }

        void Update()
        {
            if (lan != null) Network();
            if (mode == Mode.Loading) return;
            float dt = Time.deltaTime;
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
            fade = Mathf.MoveTowards(fade, 0f, Mathf.Min(Time.unscaledDeltaTime, 0.05f) * 1.1f);

            if (mode == Mode.Paused || mode == Mode.Settings && fromPause)
            {
                if (mode == Mode.Paused && PlayerInput.PausePressed()) Resume(); else Menu();
                if (lan == null || mode != Mode.Paused && mode != Mode.Settings) return; // the race stands still
                input = new CraftInput(); // on the network it goes on without us
                Racing(dt);
                return;
            }
            if (mode != Mode.Race)
            {
                Mode was = mode;
                Menu();
                if (mode != was) return;
                if (mode == Mode.Cars) { room.Drive(cam, garage.Now, dt); return; }
                Advance(dt, true); // the car keeps driving behind the menus
                if (mode == Mode.Results) Draw(dt); else DrawTitle(dt);
                return;
            }

            input = party == Party.Split ? Seats.Read(0) : PlayerInput.Read();
            if (second != null) second.racer.input = Seats.Read(1);
            raceClock += dt;
            bool touched = input.thrust > 0f || Mathf.Abs(input.steer) > 0.05f || input.brakeLeft > 0.05f || input.brakeRight > 0.05f;
            idle = touched || auto || party != Party.Alone ? 0f : idle + dt;
            if (idle > IdleSeconds) { ShowTitle(); return; }
            if (PlayerInput.PausePressed()) { Open(Mode.Paused); sounds.Hush(); music.Muffled = true; sounds.Nitro(false); return; }
            if (party == Party.Alone && PlayerInput.RestartPressed()) Restart();
            Racing(dt);
        }

        /// One frame of the race itself.
        void Racing(float dt)
        {
            message -= dt;
            if (second != null) second.message -= dt;
            if (countdown > 0f)
            {
                countdown = lan == null ? countdown - dt : lan.RaceTime < -50f ? Waiting : -lan.RaceTime;
                if (countdown <= 0f)
                {
                    sounds.Go();
                    if (lan != null) accumulator = Mathf.Min(0.5f, -countdown); // the same moment on every computer
                }
            }
            else Advance(dt, auto);
            sounds.Nitro(sim.state.burning || second != null && second.racer.sim.state.burning);
            Draw(dt);
            if (lesson != null) { lesson.Step(input, dt); if (lesson.Over) { EndLesson(); return; } }
            if (field != null && field.Player.finish > 0f && message <= 0f && (second == null || second.racer.finish > 0f && second.message <= 0f)) Results();
        }

        /// Runs the physics for this frame.
        void Advance(float dt, bool self)
        {
            accumulator += Mathf.Min(dt, lan != null ? 1f : 0.1f); // on the network nobody may win time by a hitch
            while (accumulator >= PhysicsStep)
            {
                accumulator -= PhysicsStep;
                bool racing = mode == Mode.Race;
                if (field != null)
                {
                    bool done = field.Player.finish > 0f;
                    field.Step(input, PhysicsStep);
                    before = field.Player.before;
                    chase.shake = Mathf.Max(chase.shake, Mathf.Clamp01(field.knock / 14f));
                    if (second != null && racing) StepSecond();
                    if (!done && field.Player.finish > 0f) Say(Place(field.Player.place));
                }
                else
                {
                    before = sim.state;
                    if (self) input = AutoDriver.Drive(sim.state, track, tuning);
                    sim.Step(input, PhysicsStep * Rate);
                }
                if (!racing) continue;
                if (lesson != null) { chase.shake = Mathf.Max(chase.shake, Mathf.Clamp01(sim.state.wallHit / 30f)); continue; }

                float lastBefore = laps.lastTime;
                bool record = laps.Tick(sim.state, PhysicsStep);
                bool over = field != null && field.Player.finish > 0f;
                if (record && party == Party.Split) Say(Dials.Clock(laps.lastTime)); // no records here: who knows who is driving
                else if (record)
                {
                    bests[course, pace] = laps.best;
                    if (!auto) SaveGhost();
                    if (!over) { Say("New best  " + Dials.Clock(laps.best.time)); sounds.NewBest(); }
                }
                else if (laps.lastTime != lastBefore && !over) Say(Dials.Clock(laps.lastTime));
                chase.shake = Mathf.Max(chase.shake, Mathf.Clamp01(sim.state.wallHit / 30f));
            }
        }

        void Say(string text) { messageText = text; message = 3f; }

        static string Place(int n) { return n + (n == 1 ? "st" : n == 2 ? "nd" : n == 3 ? "rd" : "th"); }

        // ---- Menus ----

        string[] Items()
        {
            switch (mode)
            {
                case Mode.Main: return new[] { "Race", "Time trial", "Multiplayer", "Learn to drive", "Cars", "Settings", "Quit" };
                case Mode.Welcome: return graduated ? new[] { "First race", "Main menu" } : new[] { "Learn to drive", "Skip" };
                case Mode.Settings:
                    if (page == "Video") return Lines(null, Options.Video);
                    if (page == "Graphics") return Lines("Preset", Options.Graphics);
                    if (page == "Audio") return new[] { "Music", "Effects", "Back" };
                    if (page == "Controls") return new string[Keymap.Names.Length + 2];
                    return new[] { "Video", "Graphics", "Controls", "Audio", "Back" };
                case Mode.Paused when lesson != null: return new[] { "Resume", "Start again", "Settings", "Skip the lesson" };
                case Mode.Paused when lan != null: return new[] { "Resume", "Settings", "Leave" };
                case Mode.Paused: return new[] { "Resume", versus ? "Restart race" : "Restart lap", "Settings", "Main menu" };
                case Mode.Multi: return new[] { "Split screen", "Host on this network", "Join on this network", "Your name", "Back" };
                case Mode.Split: return new[] { "Controls", "Choose a course", "Back" };
                case Mode.Lobby: return lan != null && lan.Hosting ? new[] { "Start the race", "Change course", "Change car", "Leave" } : new[] { "Change car", "Leave" };
                case Mode.Results when lan != null: return lan.Hosting ? new[] { "Back to the lobby", "Leave" } : new[] { "Leave" };
                case Mode.Results: return new[] { "Race again", "Choose a course", "Main menu" };
                default: return new string[0];
            }
        }

        static string[] Lines(string first, Option[] options)
        {
            var names = new List<string>();
            if (first != null) names.Add(first);
            foreach (Option o in options) names.Add(o.name);
            names.Add("Back");
            return names.ToArray();
        }

        string Setting(string item)
        {
            if (item == "Your name") return Nickname.Typing ? Nickname.Now + "_" : Nickname.Now;
            if (mode == Mode.Split && item == "Controls") return Seats.Name;
            if (mode != Mode.Settings) return null;
            if (item == "Preset") return Options.PresetName;
            Option option = Options.Find(item);
            if (option != null) return option.Text;
            if (item == "Music") return Mathf.RoundToInt(music.Volume * 100f).ToString();
            if (item == "Effects") return Mathf.RoundToInt(sounds.Volume * 100f).ToString();
            return null;
        }

        void Menu()
        {
            if (listening) { Listen(); return; }
            if (Nickname.Typing) { if (Nickname.Work()) sounds.Accept(); return; }
            Vector2Int step = PlayerInput.MenuStep();
            bool accept = PlayerInput.AcceptPressed(), back = PlayerInput.BackPressed();
            if (step != Vector2Int.zero) sounds.Move();
            if (accept) sounds.Accept();

            if (mode == Mode.Find) { FindMenu(step, accept, back); return; }
            if (mode == Mode.Courses)
            {
                int rows = versus ? 3 : 2;
                pick = (pick + step.y + rows) % rows;
                if (pick == 0) course = (course + step.x + Course.All.Length) % Course.All.Length;
                else if (pick == rows - 1) pace = Mathf.Clamp(pace + step.x, 0, Pace.All.Length - 1);
                else level = Mathf.Clamp(level + step.x, 0, Rivals.All.Length - 1);
                if (party == Party.Host && (accept || back && lan != null)) { ToLobby(); return; }
                if (accept) { browsing = false; chooser = 0; Open(Mode.Cars); }
                else if (back) Open(party == Party.Alone ? Mode.Main : party == Party.Split ? Mode.Split : Mode.Multi);
                return;
            }
            if (mode == Mode.Cars)
            {
                if (step.y != 0) garage.PickBody(garage.Body + step.y);
                if (step.x != 0) garage.PickColour(garage.Colour + step.x);
                if (party == Party.Split) { PickForTwo(accept, back); return; }
                if (lan != null) { if (accept || back) { lan.Look(garage.Body, garage.Colour); Dress(); Open(Mode.Lobby); show.Reset(); } return; }
                if (accept && !browsing) StartCoroutine(Go());
                else if (accept || back) { Dress(); Open(browsing ? Mode.Main : Mode.Courses); show.Reset(); }
                return;
            }

            string[] items = Items();
            pick = (pick + step.y + items.Length) % items.Length;
            if (mode == Mode.Settings && page == "Controls") { Controls(step, accept, back); return; }
            string now = items[pick];
            if (step.x != 0 && mode == Mode.Split && now == "Controls") Seats.Step(step.x);
            if (step.x != 0)
            {
                Option option = mode == Mode.Settings ? Options.Find(now) : null;
                if (option != null) option.Step(step.x);
                if (now == "Preset") Options.StepPreset(step.x);
                if (option != null || now == "Preset") { look.Apply(); Options.Save(); }
                if (now == "Music") music.Volume = Mathf.Round(music.Volume * 10f + step.x) / 10f;
                if (now == "Effects") sounds.Volume = Mathf.Round(sounds.Volume * 10f + step.x) / 10f;
            }
            if (back && mode == Mode.Settings) { Leave(); return; }
            if (back && (mode == Mode.Multi || mode == Mode.Split)) now = "Back";
            else if (!accept) return;
            if (PartyMenu(now)) return;
            if (mode == Mode.Settings && page == "Video" && Options.Waiting && now != "Back") { Options.ApplyScreen(); Options.Save(); return; }
            switch (now)
            {
                case "Race": versus = true; Open(Mode.Courses); break;
                case "Time trial": versus = false; Open(Mode.Courses); break;
                case "Learn to drive": StartCoroutine(Learn()); break;
                case "Skip": case "Skip the lesson": Lesson.Taught = true; versus = true; ShowTitle(); break;
                case "First race": versus = true; ShowTitle(); Open(Mode.Courses); break;
                case "Start again": Resume(); Restart(); break;
                case "Cars": browsing = true; Open(Mode.Cars); break;
                case "Settings": fromPause = mode == Mode.Paused; page = "Settings"; Open(Mode.Settings); break;
                case "Video": case "Graphics": case "Controls": case "Audio": page = now; pick = 0; slot = 0; note = ""; break;
                case "Back": Leave(); break;
                case "Quit": Quit(); break;
                case "Resume": Resume(); break;
                case "Restart race": case "Restart lap": Resume(); Restart(); break;
                case "Race again": BeginRace(); break;
                case "Choose a course": ShowTitle(true); Open(Mode.Courses); break;
                case "Main menu": ShowTitle(); break;
            }
        }

        /// One step back from a settings page.
        void Leave()
        {
            Options.ForgetScreen();
            if (page != "Settings") { pick = Array.IndexOf(new[] { "Video", "Graphics", "Controls", "Audio" }, page); page = "Settings"; return; }
            Open(fromPause ? Mode.Paused : Mode.Main);
            pick = fromPause ? (lan != null ? 1 : 2) : 5;
        }

        // ---- Key mapping ----

        void Controls(Vector2Int step, bool accept, bool back)
        {
            int n = Keymap.Names.Length;
            if (step.y != 0) note = "";
            slot = (slot + step.x + Keymap.Slots) % Keymap.Slots;
            if (pick < n && PlayerInput.ClearPressed()) { Keymap.Bind((Act)pick, slot, Keymap.None); Keymap.Save(); note = ""; return; }
            if (back || accept && pick == n + 1) { Leave(); return; }
            if (!accept) return;
            if (pick == n) { Keymap.Reset(); Keymap.Save(); note = "All controls are back to normal"; return; }
            listening = true; note = "";
        }

        /// Waits for the new key. Esc stops the waiting.
        void Listen()
        {
            if (PlayerInput.EscPressed()) { listening = false; return; }
            int code = Keymap.Heard(slot >= 2);
            if (code == Keymap.None) return;
            string loser = Keymap.Bind((Act)pick, slot, code);
            Keymap.Save();
            listening = false;
            note = loser == null ? "" : Keymap.Label((Act)pick, slot) + " no longer does " + loser.ToLowerInvariant();
            sounds.Accept();
        }

        void ControlScreen(float w, float h)
        {
            Side(w, h, 1f);
            Heading("Controls");
            float[] columns = { 480f, 740f, 1040f, 1320f };
            Display.Text("Keyboard", columns[0], 178f, 28f, Display.Dim);
            Display.Text("Controller", columns[2], 178f, 28f, Display.Dim);
            int n = Keymap.Names.Length;
            const float row = 66f;
            for (int i = 0; i < n + 2; i++)
            {
                float y = 238f + i * row + (i >= n ? 14f : 0f);
                bool on = i == pick;
                Color c = on ? Display.Cyan : Display.White;
                if (on) Display.Box(74f, y - 25f, 10f, 50f, Display.Cyan);
                Display.Text(i < n ? Keymap.Names[i] : i == n ? "Reset controls" : "Back", 110f, y, 44f, c, 0, true);
                for (int k = 0; k < Keymap.Slots && i < n; k++)
                {
                    bool here = on && k == slot;
                    float x = columns[k], wide = k < 2 ? 236f : 256f;
                    if (here) Display.Box(x - 22f, y - 29f, wide + 4f, 58f, Display.Cyan);
                    Display.Box(x - 20f, y - 27f, wide, 54f, new Color(0.02f, 0.05f, 0.09f, here ? 1f : 0.7f));
                    string label = here && listening ? (k < 2 ? "Press a key" : "Press a button") : Keymap.Label((Act)i, k);
                    if (label == "") label = "--";
                    Display.Text(label, x, y, 34f, here ? Display.Cyan : label == "--" ? Display.Dim : Display.White);
                }
            }
            if (note != "") Display.Text(note, columns[0] - 20f, 238f + n * row + 14f, 32f, Display.Soft);
            if (listening) Display.Keys("Esc", "Cancel");
            else Display.Keys("UpDown", "Move", "LeftRight", "Column", "Enter", "Change", "Del", "Clear", "Esc", "Back");
        }

        void SettingsScreen(float w, float h)
        {
            if (page == "Controls") { ControlScreen(w, h); return; }
            Side(w, h, 1f);
            Heading(page);
            List(110f, page == "Graphics" ? 150f : 200f, page == "Settings" || page == "Audio" ? 64f : page == "Video" ? 54f : 46f);
            if (page == "Settings") Display.Keys("UpDown", "Move", "Enter", "Open", "Esc", "Back");
            else if (page == "Video" && Options.Waiting) Display.Keys("Enter", "Use this display setting", "LeftRight", "Change", "Esc", "Back");
            else Display.Keys("UpDown", "Move", "LeftRight", "Change", "Esc", "Back");
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---- The 3D picture ----

        void DrawTitle(float dt)
        {
            float s, x, h, yaw;
            PoseCraft(dt, out s, out x, out h, out yaw);
            if (show.Drive(cam, s, x, h, dt)) CityBlur.Skip = true;
        }

        /// Blends the last two physics steps so motion is smooth at any frame rate.
        void Between(CraftState a, CraftState b, out float s, out float x, out float h, out float yaw)
        {
            float u = accumulator / PhysicsStep;
            float sa = a.s > b.s + track.Length * 0.5f ? a.s - track.Length : a.s;
            s = Mathf.Lerp(sa, b.s, u); x = Mathf.Lerp(a.x, b.x, u);
            h = Mathf.Lerp(a.h, b.h, u); yaw = Mathf.Lerp(a.yaw, b.yaw, u);
        }

        void PoseCraft(float dt, out float s, out float x, out float h, out float yaw)
        {
            CraftState b = sim.state;
            Between(before, b, out s, out x, out h, out yaw);
            craft.Pose(s, x, h, yaw, b.steer, input, b.boost, b.burning, dt);
            look.Follow(s, x, h);
        }

        void Draw(float dt)
        {
            float s, x, h, yaw;
            PoseCraft(dt, out s, out x, out h, out yaw);
            CraftState b = sim.state;

            if (field != null)
                for (int i = 0, k = 0; i < field.cars.Length; i++)
                {
                    Racer r = field.cars[i];
                    if (r == field.Player) continue;
                    float rs, rx, rh, ryaw;
                    CraftState c = r.sim.state;
                    Between(r.before, c, out rs, out rx, out rh, out ryaw);
                    rivals[k++].Pose(rs, rx, rh, ryaw, c.steer, new CraftInput { thrust = countdown > 0f ? 0f : 1f, steer = c.steer }, c.boost, c.burning, dt);
                }

            bool showGhost = field == null && laps.Running && laps.best != null && laps.lapTime < laps.best.time;
            ghost.SetVisible(showGhost);
            if (showGhost)
            {
                GhostSample g = laps.best.At(laps.lapTime);
                ghost.Pose(g.s, g.x, g.h, g.yaw, g.steer, new CraftInput { thrust = 1f }, 0f, false, dt);
            }

            chase.Follow(cam, track, b, s, x, yaw, second != null, dt);
            if (second != null) DrawSecond(dt);
            if (still.z == 0f) return;
            TrackFrame at = track.Sample(still.x); // a still camera beside the road
            cam.transform.position = at.pos + at.right * still.y + at.up * still.z;
            cam.transform.rotation = Quaternion.LookRotation(at.forward + at.right * still.w - at.up * 0.08f, at.up);
            cam.fieldOfView = 60f; CityBlur.Skip = true;
        }

        /// For the self-check: metres along the lap, metres right, metres up, and how far to look to the right.
        Vector4 still;
        public void CheckStill(float s, float x, float up, float right) { still = new Vector4(s, x, up, right); }

        // ---- The flat picture on top ----

        static readonly Color Night = new Color(0.016f, 0.02f, 0.05f);
        static Texture2D fromLeft, fromBottom;

        void OnGUI()
        {
            if (still.z != 0f || CheckBare) return;
            Display.Begin();
            float w = Display.Width, h = Display.Height;
            if (fromLeft == null) { fromLeft = Shadow(true); fromBottom = Shadow(false); }
            switch (mode)
            {
                case Mode.Loading: LoadingScreen(w, h); return;
                case Mode.Main: MainScreen(w, h); break;
                case Mode.Welcome: WelcomeScreen(w, h); break;
                case Mode.Multi: MultiScreen(w, h); break;
                case Mode.Split: SplitScreen(w, h); break;
                case Mode.Find: FindScreen(w, h); break;
                case Mode.Lobby: LobbyScreen(w, h); break;
                case Mode.Settings: SettingsScreen(w, h); break;
                case Mode.Courses: CourseScreen(w, h); break;
                case Mode.Cars: CarScreen(w, h); break;
                case Mode.Race: Hud(w, h); break;
                case Mode.Paused:
                    Display.Box(0f, 0f, w, h, new Color(Night.r, Night.g, Night.b, 0.66f));
                    Display.Text("Paused", 106f, 190f, 120f, Display.White, 0, true);
                    List(110f, 340f, 64f);
                    Display.Keys("UpDown", "Move", "Enter", "Select", "Esc", "Resume");
                    break;
                case Mode.Results: ResultScreen(w, h); break;
            }
            if (Options.Counter.at == 1) Display.Text(Mathf.RoundToInt(fps) + " fps", w - 40f, 40f, 24f, Display.White, 2);
            if (fade > 0f) Display.Box(0f, 0f, w, h, new Color(0f, 0f, 0.01f, fade));
        }

        static void Side(float w, float h, float share = 0.62f) { Display.Picture(fromLeft, 0f, 0f, w * share, h); }

        static void Heading(string s) { Display.Text(s, 110f, 88f, 40f, Display.Dim, 0, true); }

        void Logo(float x, float y, float width)
        {
            if (logo != null) Display.Picture(logo, x, y, width, width * logo.height / logo.width);
        }

        void LoadingScreen(float w, float h)
        {
            Display.Box(0f, 0f, w, h, Night);
            Logo(w * 0.5f - 400f, h * 0.5f - 300f, 800f);
            Display.Text(built < 0 ? "Loading" : Course.All[course].name, w * 0.5f, h * 0.5f + 230f, 40f, Display.Dim, 1, true);
        }

        void MainScreen(float w, float h)
        {
            Side(w, h);
            Logo(70f, 50f, 720f);
            List(110f, 475f, 60f);
            Display.Keys("Enter", "Select", "UpDown", "Move");
        }

        void WelcomeScreen(float w, float h)
        {
            Side(w, h);
            Logo(70f, 50f, 720f);
            Display.Text(graduated ? "You know the basics" : "First time here?", 110f, 610f, 44f, Display.Soft, 0, true);
            List(110f, 670f, 60f);
            Display.Keys("Enter", "Select", "UpDown", "Move");
        }

        /// The menu lines. The picked one is bigger and has a bright bar.
        void List(float x, float y, float size)
        {
            string[] items = Items();
            for (int i = 0; i < items.Length; i++)
            {
                bool on = i == pick;
                float s = on ? size * 1.5f : size;
                y += s * 0.56f;
                if (on) Display.Box(x - 36f, y - s * 0.46f, 10f, s * 0.92f, Display.Cyan);
                Color c = on ? Display.Cyan : new Color(1f, 1f, 1f, 0.82f);
                Display.Text(items[i], x, y, s, c, 0, true);
                string value = Setting(items[i]);
                if (value != null) 
                {
                    Display.Text(value, x + 620f, y, size * 0.8f, c, 0, true);
                    if (on) { Display.Arrow(x + 590f, y, 34f, 0f, c); Display.Arrow(x + 650f + Display.WidthOf(value, size * 0.8f), y, 34f, 180f, c); }
                }
                y += s * 0.56f;
            }
        }

        CourseMap MapOf(int n)
        {
            if (maps[n] == null) maps[n] = new CourseMap(Course.All[n].build());
            return maps[n];
        }

        void CourseScreen(float w, float h)
        {
            Course c = Course.All[course];
            CourseMap map = MapOf(course);
            Display.Backdrop(Resources.Load<Texture2D>("UI/Courses/" + c.Key));
            Side(w, h);
            Display.Picture(fromBottom, 0f, h * 0.55f, w, h * 0.45f);
            Heading(versus ? "Race: choose a course" : "Time trial: choose a course");
            Display.Kanji(c.Key, 110f, 212f, 54f, new Color32(0xff, 0x5a, 0x9e, 255));
            string[] name = c.name.Split(' ');
            Display.Text(name[0], 106f, 318f, 128f, Display.White, 0, true);
            if (name.Length > 1) Display.Text(name[1], 106f, 432f, 128f, Display.White, 0, true);
            Display.Text(c.about, 110f, 530f, 34f, Display.White, 0, false, 560f);
            float y = 655f;
            Display.Text((map.length / 1000f).ToString("0.0") + " km", 110f, y, 54f, Display.White, 0, true);
            Display.Text("Length", 110f, y + 44f, 26f, Display.Dim);
            Display.Text(versus ? RaceField.Laps.ToString() : bests[course, pace] != null ? Dials.Clock(bests[course, pace].time) : "--", 330f, y, 54f, Display.White, 0, true);
            Display.Text(versus ? "Laps" : "Your best lap", 330f, y + 44f, 26f, Display.Dim);
            if (versus) { Display.Text(RaceField.Size.ToString(), 480f, y, 54f, Display.White, 0, true); Display.Text("Cars", 480f, y + 44f, 26f, Display.Dim); }

            if (versus) Choice("Rivals", Rivals.All[level].name, level, Rivals.All.Length, 640f, 655f, pick == 1);
            Choice("Speed", Pace.All[pace].name, pace, Pace.All.Length, versus ? 1000f : 640f, 655f, pick == (versus ? 2 : 1));

            Display.Box(w - 480f, 80f, 390f, 390f, new Color(0.016f, 0.063f, 0.11f, 0.72f));
            map.Draw(w - 470f, 90f, 370f, 1f);
            for (int i = 0; i < Course.All.Length; i++)
                Display.Card(Resources.Load<Texture2D>("UI/Courses/" + Course.All[i].Key), 128f + i * 330f, h - 288f, 300f, 170f, i == course);
            Display.Keys("UpDown", versus ? "Course, rivals, speed" : "Course, speed", "LeftRight", "Change", "Enter", "Pick a car", "Esc", "Back");
        }

        /// One setting on the course screen: its name, the value with arrows, and a bar for each step.
        static void Choice(string name, string value, int at, int of, float x, float y, bool on)
        {
            Color c = on ? Display.Cyan : Display.White;
            Display.Box(x - 24f, y - 46f, 330f, 128f, new Color(0.016f, 0.063f, 0.11f, on ? 0.85f : 0.55f));
            if (on) Display.Box(x - 24f, y - 46f, 8f, 128f, Display.Cyan);
            Display.Text(value, x, y, 54f, c, 0, true);
            if (on && at > 0) Display.Arrow(x + 236f, y, 34f, 0f, c);
            if (on && at < of - 1) Display.Arrow(x + 276f, y, 34f, 180f, c);
            Display.Text(name, x, y + 38f, 26f, Display.Dim);
            for (int i = 0; i < of; i++) Display.Box(x + 100f + i * 48f, y + 34f, 42f, 8f, i <= at ? c : new Color(1f, 1f, 1f, 0.2f));
        }

        void CarScreen(float w, float h)
        {
            Side(w, h, 0.45f);
            Display.Picture(fromBottom, 0f, h * 0.62f, w, h * 0.38f);
            Heading(party == Party.Split ? "Player " + (chooser + 1) + ": choose a car" : "Choose a car");
            float y = 170f;
            for (int i = 0; i < garage.bodies.Length; i++)
            {
                CarBody b = garage.bodies[i];
                bool on = i == garage.Body;
                float s = on ? 110f : 54f;
                y += s * 0.56f;
                if (on) Display.Box(74f, y - 50f, 10f, 100f, Display.Cyan);
                Display.Text(b.name, 110f, y, s, on ? Display.White : new Color(1f, 1f, 1f, 0.7f), 0, true);
                Display.Kanji(b.id, 110f + Display.WidthOf(b.name, s) + (on ? 40f : 22f), y + s * 0.08f, on ? 44f : 28f, on ? (Color)new Color32(0xff, 0x5a, 0x9e, 255) : Display.Dim);
                y += s * 0.56f;
                if (on) { Display.Text(b.about, 112f, y + 22f, 30f, Display.Soft, 0, false, 620f); y += 84f; }
                y += 8f;
            }

            CarColour c = garage.Paint;
            int n = garage.Now.colours.Length;
            float step = Mathf.Min(142f, (w - 230f) / n), cw = step - 14f;
            Display.Text(c.name, 124f, h - 288f, 54f, Display.White, 0, true);
            Display.Text((garage.Colour + 1) + " / " + n, w - 110f, h - 288f, 40f, Display.Dim, 2, true);
            for (int i = 0; i < n; i++) Display.Card(garage.Picture(i), 124f + i * step, h - 236f, cw, 112f, i == garage.Colour);
            Display.Keys("UpDown", "Car", "LeftRight", "Colour", "Enter", browsing || lan != null ? "Done" : party == Party.Split && chooser == 0 ? "Next player" : "Start race", "Esc", "Back");
        }

        void Hud(float w, float h)
        {
            if (second != null) { SplitHud(w, h); return; }
            Tags(cam, field != null ? field.Player : null);
            dials.Draw(sim.state, input, lesson != null ? null : laps, MapOf(course), track.Length, field, tuning, Pace.All[Speed].rate, field != null ? field.Player : null);
            if (lesson != null) { lesson.Draw(w); return; }
            if (countdown > 50f) { Display.Lit("Waiting for the others", w * 0.5f, h * 0.36f, 90f, Display.White); return; }
            if (countdown > 0f) Display.Lit(Mathf.CeilToInt(countdown).ToString(), w * 0.5f, h * 0.36f, 220f, Display.White);
            else if (message > 0f) Display.Lit(messageText, w * 0.5f, h * 0.24f, 110f, new Color(1f, 1f, 1f, Mathf.Clamp01(message * 2f)));
        }

        void ResultScreen(float w, float h)
        {
            Display.Box(0f, 0f, w, h, new Color(Night.r, Night.g, Night.b, 0.6f));
            if (field == null) return;
            Racer me = field.Player;
            bool mixed = field.people.Count > 1;
            if (second != null && field.people[1].place < me.place) me = field.people[1]; // the better one of the two
            Heading(Course.All[course].name + ", " + Rivals.All[level].name + " rivals, " + Pace.All[pace].name + " speed");
            if (second != null) Display.Text(me.name, 112f, 134f, 44f, Display.Soft, 0, true);
            Display.Text(Place(me.place), 106f, 250f, 230f, me.place <= 3 ? Display.Cyan : Display.White, 0, true);
            Display.Text("Time", 112f, 390f, 28f, Display.Dim);
            Display.Text(me.finish > 0f ? Dials.Clock(me.finish) : "--", 112f, 432f, 54f, Display.White, 0, true);
            Display.Text("Best lap", 372f, 390f, 28f, Display.Dim);
            Display.Text(me.bestLap > 0f ? Dials.Clock(me.bestLap) : "--", 372f, 432f, 54f, Display.White, 0, true);
            List(110f, 560f, 60f);

            float x = w - 1010f, top = 110f, row = 69f;
            for (int i = 0; i < field.order.Count; i++)
            {
                Racer r = field.order[i];
                float y = top + i * row + row * 0.5f;
                bool us = mixed && second != null ? r.seat >= 0 : r == me;
                Display.Box(x, y - row * 0.5f + 3f, 900f, row - 6f, us ? new Color(0.25f, 0.88f, 1f, 0.26f) : new Color(1f, 1f, 1f, 0.07f));
                if (us) Display.Box(x, y - row * 0.5f + 3f, 8f, row - 6f, Display.Cyan);
                Display.Text((i + 1).ToString(), x + 64f, y, 42f, us ? Display.Cyan : Display.White, 1, true);
                CarBody b = garage.bodies[r.body];
                Display.Text(r.name, x + 120f, y, 38f, r.seat >= 0 && mixed ? Display.Cyan : Display.White);
                Display.Text(b.name, x + 360f, y, 28f, Display.Dim);
                string time = r.finish <= 0f ? "On track" : i == 0 ? Dials.Clock(r.finish) : "+" + (r.finish - field.order[0].finish).ToString("0.00");
                Display.Text(time, x + 870f, y, 38f, r.finish > 0f ? Display.White : Display.Dim, 2);
            }
            if (lan != null && !lan.Hosting) Display.Text("The host opens the lobby again", 112f, 700f, 30f, Display.Dim);
            Display.Keys("UpDown", "Move", "Enter", "Select");
        }

        static Texture2D Shadow(bool left)
        {
            var t = new Texture2D(left ? 64 : 1, left ? 1 : 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 64; i++)
            {
                float u = 1f - i / 63f;
                t.SetPixel(left ? i : 0, left ? 0 : i, new Color(Night.r, Night.g, Night.b, 0.94f * u * u * (3f - 2f * u)));
            }
            t.Apply();
            return t;
        }

        // ---- Ghosts ----

        static string GhostPath(int n, int pace) { return Path.Combine(Application.persistentDataPath, "ghost-" + Course.All[n].id + Pace.All[pace].mark + ".json"); }

        static GhostLap LoadGhost(int n, int pace)
        {
            try
            {
                if (!File.Exists(GhostPath(n, pace))) return null;
                GhostLap g = JsonUtility.FromJson<GhostLap>(File.ReadAllText(GhostPath(n, pace)));
                return g != null && g.samples != null && g.samples.Count > 1 ? g : null;
            }
            catch (Exception e) { Debug.LogWarning("Ghost not loaded: " + e.Message); return null; }
        }

        void SaveGhost()
        {
            try { File.WriteAllText(GhostPath(course, pace), JsonUtility.ToJson(laps.best)); }
            catch (Exception e) { Debug.LogWarning("Ghost not saved: " + e.Message); }
        }
    }
}
