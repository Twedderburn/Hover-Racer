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
            tube = new Tube();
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
            sparks = new GameObject("Sparks").AddComponent<Sparks>();
            sparks.transform.SetParent(transform, false);
            sparks.material = mats.Named("Spark");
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
            if (key == "shibuya") TrackView.BuildGround(mats, world);
            yield return null;
            HallView hall = null;
            if (key == "shibuya") CityView.Build(track, new CityPlan(track), mats, world);
            else if (key == "sakura") new ForestView(track, mats, world);
            else if (key == "warehouse") hall = new HallView(track, mats, world);
            else if (key == "satoyama") new VillageView(track, mats, world);
            else if (key == "undersea") new ReefView(track, mats, world);
            look = new NightLook(track, world, key);
            cam = look.camera;
            CityBlur.Own.Clear();
            if (key == "sakura" || key == "undersea") // petals fall, bubbles rise
            {
                bool sea = key == "undersea";
                var petals = world.gameObject.AddComponent<FallingPetals>();
                petals.cam = cam; petals.material = mats.Named(sea ? "Bubble" : "FallingPetal");
                if (sea) { petals.drift = new Vector3(0.3f, 2.2f, 0.2f); petals.size = 0.55f; }
            }
            if (hall != null)
            {
                look.Evening(hall);
                var sky = world.gameObject.AddComponent<Backdrop>();
                sky.cam = cam; sky.Sunset(mats, hall.SunYaw);
            }
            if (key == "satoyama")
            {
                var sky = world.gameObject.AddComponent<Backdrop>();
                sky.cam = cam; sky.Build(mats);
            }
            room = new Showroom(track, mats, world);
            staged = false;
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
        /// Which way a learner steers for the next pad: along the road, and a little towards the pad. -1, 0 or 1.
        public int CheckPadSteer
        {
            get
            {
                BoostPad p = Lesson.NextPad(track, sim.state);
                float far = Mathf.Repeat(p.s - sim.state.s, track.Length);
                float turn = Mathf.Clamp((p.x - sim.state.x) / Mathf.Max(60f, far * 0.5f), -0.3f, 0.3f) - sim.state.yaw;
                return turn > 0.03f ? 1 : turn < -0.03f ? -1 : 0;
            }
        }
        /// For pictures: nothing drawn on top.
        public bool CheckBare;
        public int CheckColours(int body) { return garage.bodies[body].colours.Length; }
        public float CheckLength { get { return track.Length; } }
        public void CheckResume() { Resume(); }

        // ---- Moving between screens ----

        void Open(Mode next)
        {
            bool race = mode == Mode.Race;
            Stage(Staged(next));
            mode = next;
            pick = 0; idle = 0f;
            if (next == Mode.Cars) Dress();
            if (race && next == Mode.Paused) { tube.Warm(1f); sounds.TvWarm(); }
        }

        /// keep: stay together with the other players.
        void ShowTitle(bool keep = false)
        {
            if (!keep) LeaveParty();
            CloseSecond();
            if (lan != null) lan.field = null;
            lesson = null;
            sounds.Hush(); sparks.Clear();
            if (mode == Mode.Loading || mode == Mode.Race || mode == Mode.Paused) sounds.TvWarm();
            Open(Mode.Main);
            tube.Warm(1f);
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
            yield return SwitchOff();
            Stage(false);
            if (!SelfCheck.Wanted) { PlayerPrefs.SetInt(CourseKey, course); PlayerPrefs.SetInt(RivalsKey, level); PlayerPrefs.SetInt(PaceKey, pace); }
            if (built != course) yield return Build();
            BeginRace();
        }

        /// The first drive: alone on Shibuya Crossing, no countdown and no lap records.
        IEnumerator Learn()
        {
            yield return SwitchOff();
            versus = false; course = 0;
            Stage(false);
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
            fade = 0f; raceClock = 0f;
            tube.Rise(); sounds.TvFade();
            CityBlur.Skip = true;
            music.Muffled = false;
            music.PlayRace(Course.All[course].Key);
            ClearRivals();
            Restart();
        }

        void Restart()
        {
            sparks.Clear();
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
            Open(Mode.Results);
            tube.Warm(1f); sounds.TvWarm();
            sparks.Clear();
            music.Muffled = true;
            sounds.Nitro(false);
        }

        void Update()
        {
            if (tube != null && sounds != null) tube.Tick(sounds);
            if (lan != null) Network();
            if (mode == Mode.Loading) return;
            float dt = Time.deltaTime;
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
            fade = Mathf.MoveTowards(fade, 0f, Mathf.Min(Time.unscaledDeltaTime, 0.05f) * 1.8f);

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
                if (mode == Mode.Results) Advance(dt, true); // the others drive on to the flag
                if (staged) room.Drive(cam, garage, CheckBare ? 0f : dt);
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
                countdown = lan == null ? tube.Awake ? countdown - dt : countdown : lan.RaceTime < -50f ? Waiting : -lan.RaceTime;
                if (countdown <= 0f)
                {
                    sounds.Go();
                    if (lan != null) accumulator = Mathf.Min(0.5f, -countdown); // the same moment on every computer
                }
            }
            else Advance(dt, auto);
            sounds.Nitro(sim.state.burning || second != null && second.racer.sim.state.burning);
            sounds.Drive(second == null ? sim.state.Speed : Mathf.Max(sim.state.Speed, second.racer.sim.state.Speed), input);
            Passing();
            sparks.Step(dt);
            Draw(dt);
            if (lesson != null) { lesson.Step(input, dt); if (lesson.Over) { EndLesson(); return; } }
            if (field != null && field.Player.finish > 0f && message <= 0f && (second == null || second.racer.finish > 0f && second.message <= 0f)) Results();
        }

        Sparks sparks;
        readonly float[] gaps = new float[RaceField.Size], heard = new float[RaceField.Size];

        /// Sparks and the sound of a hit, after each physics step.
        void Strike(CraftState c, float knock, Racer who)
        {
            TrackFrame f = track.Sample(c.s);
            float side = Mathf.Sign(c.x), limit = Track.HalfWidth - HoverSim.CraftHalfWidth;
            bool touching = Mathf.Abs(c.x) >= limit - 0.01f;
            Vector3 middle = f.pos + f.right * c.x + f.up * c.h;
            if (touching && (c.wallHit > 3f || c.Speed > 30f && UnityEngine.Random.value < 0.2f)) // a hit, or a scrape along the wall
            {
                float strength = Mathf.Clamp01(c.wallHit / 30f);
                bool hard = c.wallHit > 3f;
                sparks.Burst(f, middle + f.right * (side * 1.8f) + f.forward * UnityEngine.Random.Range(-1.5f, 2f), f.right * -side, c.vForward, strength, hard);
                if (hard) sounds.Hit(strength, false);
            }
            if (knock <= 1.5f || field == null) return;
            Racer other = null;
            float near = 64f;
            foreach (Racer r in field.cars)
            {
                if (r == who) continue;
                float along = Mathf.DeltaAngle(0f, (r.sim.state.s - c.s) / track.Length * 360f) / 360f * track.Length, across = r.sim.state.x - c.x;
                if (along * along + across * across < near) { near = along * along + across * across; other = r; }
            }
            if (other == null) return;
            CraftState o = other.sim.state;
            TrackFrame g = track.Sample(o.s);
            Vector3 to = g.pos + g.right * o.x + g.up * o.h - middle;
            float force = Mathf.Clamp01(knock / 14f);
            sparks.Burst(f, middle + to * 0.5f, -to.normalized, c.vForward, force, true);
            sounds.Hit(force, true);
        }

        /// A whoosh when a rival goes by, or when the player goes by a rival.
        void Passing()
        {
            if (field == null) return;
            float mine = field.Player.Progress(track);
            for (int i = 0; i < field.cars.Length; i++)
            {
                Racer r = field.cars[i];
                if (r == field.Player) continue;
                float gap = r.Progress(track) - mine, was = gaps[i], across = r.sim.state.x - sim.state.x;
                gaps[i] = gap;
                float faster = Mathf.Abs(r.sim.state.vForward - sim.state.vForward);
                if (countdown > 0f || gap * was >= 0f || Mathf.Abs(gap - was) > 20f || Mathf.Abs(across) > 14f || faster < 3f || Time.time - heard[i] < 2f) continue;
                heard[i] = Time.time; // two cars that keep swapping places make one sound, not ten
                sounds.Pass(across / 8f, Mathf.Clamp01(faster / 25f));
            }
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
                Strike(sim.state, field != null ? field.knock : 0f, field != null ? field.Player : null);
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
            if (step.y != 0) sounds.Move(); else if (step.x != 0) sounds.Turn();
            if (accept) sounds.Accept(); else if (back) sounds.Back();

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
            pick = (pick + step.y + (mode == Mode.Results ? step.x : 0) + items.Length) % items.Length; // the results have their choices side by side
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
                case "Race again": StartCoroutine(Again()); break;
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

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---- The 3D picture ----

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
            CityBlur.Own[cam] = craft;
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
            cam.transform.rotation = Quaternion.LookRotation(at.forward + at.right * still.w + at.up * CheckLift, at.up);
            cam.fieldOfView = 60f; CityBlur.Skip = true;
        }

        /// For the self-check: metres along the lap, metres right, metres up, and how far to look to the right.
        Vector4 still;

        /// How far the still camera looks up.
        public float CheckLift = -0.08f;
        public string CheckSounds { get { return sounds.State; } }

        /// A slow car close ahead, a little to the side. Returns how far ahead the closest one is after that.
        public float CheckOvertake(bool start)
        {
            float near = 1e9f;
            foreach (Racer r in field.cars)
            {
                if (r == field.Player) continue;
                if (start && r == field.cars[field.Player == field.cars[0] ? 1 : 0])
                {
                    CraftState c = sim.state;
                    c.s = Mathf.Repeat(c.s + 90f, track.Length); c.x += c.x > 0f ? -6f : 6f; c.vForward *= 0.25f; c.vSide = 0f; c.boost = 0f; c.burning = false;
                    r.sim.state = c; r.before = c;
                }
                if (r != field.cars[field.Player == field.cars[0] ? 1 : 0]) continue;
                near = Mathf.Repeat(r.sim.state.s - sim.state.s + track.Length * 0.5f, track.Length) - track.Length * 0.5f;
            }
            return near;
        }

        /// A made-up hit: against the nearest wall, or against the nearest car.
        public void CheckStrike(bool wall)
        {
            CraftState c = sim.state;
            if (wall) { c.x = (c.x < 0f ? -1f : 1f) * (Track.HalfWidth - HoverSim.CraftHalfWidth); c.wallHit = 24f; sim.state = c; before = c; chase.Reset(c); }
            else if (field != null) // a rival right beside the player
                foreach (Racer r in field.cars)
                    if (r != field.Player) { CraftState o = c; o.x += c.x > 0f ? -2.8f : 2.8f; r.sim.state = r.before = o; break; }
            Strike(c, wall ? 0f : 12f, field != null ? field.Player : null);
        }

        public void CheckStill(float s, float x, float up, float right) { still = new Vector4(s, x, up, right); }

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
