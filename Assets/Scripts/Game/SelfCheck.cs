using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HoverRacer
{
    /// Runs when the demo starts with "-check": opens every screen, drives a race on every course, saves pictures
    /// and a report in the "check" folder next to the exe, then closes. Errors land in the report.
    /// "-only race" (or menus, courses) runs one part.
    public class SelfCheck : MonoBehaviour
    {
        public static bool Wanted { get { return !Application.isEditor && Array.IndexOf(Environment.GetCommandLineArgs(), "-check") >= 0; } }

        public RaceGame game;
        string folder, only = "";

        void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-only");
            if (at >= 0 && at + 1 < args.Length) only = args[at + 1];
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../check"));
            Directory.CreateDirectory(folder);
            File.WriteAllText(Report, SystemInfo.graphicsDeviceName + "  " + SystemInfo.graphicsDeviceType + "  ray tracing " + SystemInfo.supportsRayTracing + "\n");
            Application.logMessageReceived += (text, stack, type) => { if (type != LogType.Log) Write(type + ": " + text + (type == LogType.Exception ? "\n" + stack : "")); };
        }

        string Report { get { return Path.Combine(folder, "report" + (only == "" ? "" : "-" + only) + ".txt"); } }
        void Write(string line) { File.AppendAllText(Report, line + "\n"); }
        bool Part(string name) { return only == "" || only == name; }

        IEnumerator Shot(string name, float wait)
        {
            yield return new WaitForSecondsRealtime(wait);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return null;
            yield return null;
        }

        /// Presses real keys: maps J to thrust on the page itself, then drives with it.
        IEnumerator Keys()
        {
            Keyboard k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            game.CheckPage("Controls", (int)Act.Nitro, 0);
            yield return Shot("2-settings-controls", 0.4f);
            game.CheckPage("Controls", (int)Act.Thrust, 0);
            game.CheckListen();
            yield return Shot("2-settings-listen", 0.4f);
            yield return Press(k, Key.J);
            Write("keys: J bound to thrust " + (Keymap.Get(Act.Thrust, 0) == (int)Key.J) + ", stopped listening " + !game.CheckListening);
            InputSystem.QueueStateEvent(k, new KeyboardState(Key.J));
            yield return null; yield return null;
            bool drives = PlayerInput.Read().thrust > 0f;
            InputSystem.QueueStateEvent(k, new KeyboardState(Key.W));
            yield return null; yield return null;
            bool old = PlayerInput.Read().thrust > 0f;
            InputSystem.QueueStateEvent(k, new KeyboardState());
            yield return null;
            Write("keys: J drives " + drives + ", old key W still drives " + old);
            string loser = Keymap.Bind(Act.Nitro, 0, (int)Key.J); // a key can only do one thing
            Write("keys: J moved to nitro, taken from " + loser + ", thrust slot empty " + (Keymap.Get(Act.Thrust, 0) == Keymap.None));
            Keymap.Reset();
            Write("keys: reset gives W back " + (Keymap.Get(Act.Thrust, 0) == (int)Key.W));
        }

        /// Clean pictures for a web page: every car in every colour, and every course during a race.
        IEnumerator Pictures()
        {
            game.CheckBare = true;
            game.CheckScreen("Cars");
            for (int body = 0; body < 5; body++)
                for (int colour = 0; colour < (body == 0 ? 13 : 12); colour++)
                {
                    game.CheckCar(body, colour);
                    yield return Shot("p-car-" + body + "-" + colour, 0.35f);
                }
            float[] wait = { 5f, 4f, 5f, 6f, 5f, 6f, 5f };
            for (int i = 0; i < Course.All.Length; i++)
            {
                game.CheckCar(new[] { 0, 1, 3, 2, 4 }[i], new[] { 0, 0, 2, 1, 0 }[i]);
                game.CheckCourse(i);
                game.CheckRace(true);
                yield return Ready();
                for (int n = 0; n < wait.Length; n++) yield return Shot("p-" + Course.All[i].Key + "-" + n, wait[n]);
            }
            game.CheckBare = false;
        }

        /// Footage for a web page, one course at a time: a race from behind the car, then the title camera's shots. 5 is split screen.
        /// The game runs at 60 pictures a second however long each one takes; every second one is kept.
        IEnumerator Film(int n)
        {
            Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(1f);
            game.CheckBare = n < 5;
            if (n == 5) { game.CheckCourse(1); game.CheckSplit(); }
            else
            {
                game.CheckCar(new[] { 0, 1, 3, 2, 4 }[n], new[] { 0, 0, 2, 1, 0 }[n]);
                game.CheckCourse(n);
                game.CheckRace(true);
            }
            yield return Ready();
            Time.captureFramerate = 60;
            while (game.CheckField.clock <= (n == 5 ? 3f : 1.5f)) yield return null;
            yield return Reel("race" + n, n == 5 ? 10f : 18f);
            if (n < 5)
            {
                game.CheckPick("Leave");
                for (int i = 0; i < 90; i++) yield return null;
                yield return Reel("show" + n, 30f);
            }
            Time.captureFramerate = 0;
        }

        /// An empty road from the driver's height, at two places on the course.
        IEnumerator Fly(int n)
        {
            Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(1f);
            game.CheckBare = true;
            game.CheckCourse(n);
            game.CheckRace(false);
            yield return Ready();
            Time.captureFramerate = 60;
            while (game.CheckField == null && game.CheckMode != "Race") yield return null;
            for (int i = 0; i < 240; i++) yield return null; // the car itself drives on ahead
            float length = Course.All[n].build().Length;
            fly = new Vector2(length * 0.97f, 75f);
            yield return Reel("fly" + n + "a", 9f);
            fly = new Vector2(length * (n == 0 ? 0.62f : 0.5f), 75f);
            yield return Reel("fly" + n + "b", 9f);
            Time.captureFramerate = 0;
        }

        /// The landmarks, as a driver sees them: metres after the line, and how far the view turns to the right. Two for each landmark.
        static float[] Marks(string key)
        {
            return key == "sakura" ? new[] { 1470f, 0f, 1800f, 0f, 2720f, 0f, 2900f, 0f, 3480f, 0f, 3720f, -0.4f, 4640f, 0.25f, 5000f, -0.4f, 6600f, 0.3f, 7100f, -0.3f, 8270f, -0.3f, 8400f, -0.7f }
                :  key == "warehouse" ? new[] { 2110f, -0.3f, 2230f, -0.9f, 3090f, 0f, 3200f, 0.5f, 4060f, 0.2f, 4170f, -0.6f, 4980f, 0f, 5150f, 0.5f, 6090f, 0f, 6170f, -0.5f, 8900f, 0.3f, 8990f, 0.7f }
                :  key == "shibuya" ? new[] { 20f, 0f, 120f, 0.5f, 1180f, 0f, 1270f, 0f, 1780f, 0.1f, 2130f, 0.9f, 3440f, -0.2f, 3560f, -0.5f, 4600f, 0f, 4800f, 0f, 7740f, 0f, 7790f, 0f, 7790f, 0f }
                :  key == "undersea" ? new[] { 10f, 0f, 90f, 0f, 2540f, 0f, 2610f, 0.8f, 3440f, 0f, 3690f, -0.2f, 5480f, 0f, 5620f, 0f, 7200f, 0f, 7340f, -0.8f, 9040f, 0.2f, 9100f, 0.8f }
                :  key == "satoyama" ? new[] { 900f, 0f, 1040f, -0.3f, 2300f, 0f, 2700f, 0.3f, 4560f, -0.1f, 4760f, -0.8f, 6560f, 0.2f, 6850f, -0.3f, 7940f, 0.2f, 8080f, 0.6f, 9060f, 0f, 9300f, 0f } : new float[0];
        }

        /// Footage for a web page: a race from behind the car, then a short drive past each landmark.
        IEnumerator Places(int n)
        {
            Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(1f);
            game.CheckBare = true;
            game.CheckCar(new[] { 0, 1, 3, 2, 4 }[n], new[] { 0, 0, 2, 1, 0 }[n]);
            game.CheckCourse(n);
            game.CheckRace(true);
            yield return Ready();
            Time.captureFramerate = 60;
            while (game.CheckField.clock <= 1.5f) yield return null;
            yield return Reel("race" + n, 9f);
            game.CheckLift = 0.1f;
            float[] marks = Marks(Course.All[n].Key);
            for (int i = 0; i + 3 < marks.Length; i += 4)
            {
                // At least 200 m, so that there is speed in it
                look = new Vector4(Mathf.Max(0f, Mathf.Min(marks[i], marks[i + 2] - 200f)), marks[i + 1], marks[i + 2] + 20f, marks[i + 3]);
                for (int k = 0; k < 40; k++) { game.CheckStill(look.x, 0f, 7.5f, look.y); yield return null; }
                yield return Reel("place" + n + "-" + i / 4, 3.4f);
            }
            look = Vector4.zero;
            Time.captureFramerate = 0;
        }

        /// A drive past a landmark: from, view, to, view.
        Vector4 look;

        /// Where a flight starts, and its speed.
        Vector2 fly;

        IEnumerator Reel(string name, float seconds)
        {
            float length = fly.y > 0f ? game.CheckLength : 1f;
            string to = Path.Combine(folder, "film/" + name);
            Directory.CreateDirectory(to);
            for (int i = 0; i < seconds * 60f; i++)
            {
                if (fly.y > 0f) game.CheckStill((fly.x + fly.y * i / 60f) % length, 0f, 3.4f, 0f);
                if (look.z > 0f) { float u = i / (seconds * 60f); game.CheckStill(Mathf.Lerp(look.x, look.z, u), 0f, 7.5f, Mathf.SmoothStep(look.y, look.w, u)); }
                yield return new WaitForEndOfFrame();
                if (i % 2 != 0) continue;
                Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
                byte[] jpg = t.EncodeToJPG(93);
                string path = Path.Combine(to, (i / 2).ToString("0000") + ".jpg");
                System.Threading.ThreadPool.QueueUserWorkItem(_ => File.WriteAllBytes(path, jpg));
                Destroy(t);
            }
            Write(name + " " + seconds + " s");
        }

        /// Two people on one screen: the menus and both sets of keys with real presses, then a race that drives itself.
        IEnumerator Split()
        {
            Keyboard k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            game.CheckScreen("Main");
            yield return Press(k, Key.DownArrow); yield return Press(k, Key.DownArrow); yield return Press(k, Key.Enter);
            yield return Shot("m-multi", 1f);
            yield return Press(k, Key.Enter);
            while (Seats.Now != Seats.Plan.OneKeyboard) Seats.Step(1);
            yield return Shot("m-split", 0.6f);
            InputSystem.QueueStateEvent(k, new KeyboardState(Key.W, Key.D, Key.F, Key.Space, Key.UpArrow, Key.LeftArrow, Key.Period, Key.Slash));
            yield return null; yield return null;
            CraftInput a = game.CheckInput(0), b = game.CheckInput(1);
            Write("one keyboard, eight keys at once: player 1 " + (a.thrust == 1f && a.steer == 1f && a.brakeLeft == 1f && a.brakeRight == 0f && a.nitro) + ", player 2 " + (b.thrust == 1f && b.steer == -1f && b.brakeRight == 1f && b.brakeLeft == 0f && b.nitro));
            InputSystem.QueueStateEvent(k, new KeyboardState());
            yield return null;
            game.CheckScreen("Main"); game.CheckPick("Multiplayer"); game.CheckPick("Split screen"); // those keys moved the menu too
            Gamepad one = InputSystem.AddDevice<Gamepad>(), two = InputSystem.AddDevice<Gamepad>();
            yield return null;
            Seats.Pick();
            string plan = Seats.Name;
            InputSystem.QueueStateEvent(one, new GamepadState { leftStick = new Vector2(1f, 0f) }.WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.South));
            InputSystem.QueueStateEvent(two, new GamepadState { leftTrigger = 1f, rightTrigger = 1f }.WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.RightShoulder));
            yield return null; yield return null;
            a = game.CheckInput(0); b = game.CheckInput(1);
            Write("two made-up controllers, " + plan + ": player 1 " + (a.thrust == 1f && a.steer > 0.9f && !a.nitro) + ", player 2 " + (b.thrust == 0f && b.nitro && b.brakeLeft > 0.9f && b.brakeRight > 0.9f));
            yield return Shot("m-split-pads", 0.4f);
            InputSystem.RemoveDevice(one); InputSystem.RemoveDevice(two);
            game.CheckScreen("Main"); game.CheckPick("Multiplayer"); game.CheckPick("Split screen");
            yield return null;
            yield return Press(k, Key.DownArrow); yield return Press(k, Key.Enter); // Choose a course
            yield return Press(k, Key.Enter); // Shibuya
            yield return Shot("m-split-car1", 1f);
            yield return Press(k, Key.DownArrow); yield return Press(k, Key.Enter);
            yield return Shot("m-split-car2", 1f);
            yield return Press(k, Key.Enter);
            yield return Ready();
            yield return Shot("m-split-grid", 1.4f);
            while (game.CheckField.clock <= 0f) yield return null;
            InputSystem.QueueStateEvent(k, new KeyboardState(Key.UpArrow)); // only the second player drives
            yield return new WaitForSecondsRealtime(3f);
            float first = game.CheckField.people[0].sim.state.Speed, other = game.CheckField.people[1].sim.state.Speed;
            Write("only player 2 thrusts: player 1 " + (first * 3.6f).ToString("0") + " km/h, player 2 " + (other * 3.6f).ToString("0") + " km/h");
            InputSystem.QueueStateEvent(k, new KeyboardState());
            yield return null;
            yield return Press(k, Key.Escape);
            yield return Shot("m-split-pause", 0.5f);
            game.CheckScreen("Main");
            for (int n = 0; n < 2; n++)
            {
                game.CheckCourse(n);
                game.CheckSplit();
                yield return null;
                yield return Ready();
                yield return new WaitForSecondsRealtime(6f);
                for (int i = 0; i < 2; i++)
                {
                    int frame = Time.frameCount; float from = Time.realtimeSinceStartup;
                    yield return Shot("m-split-race-" + n + i, 6f);
                    Write("split " + ((Time.frameCount - frame) / (Time.realtimeSinceStartup - from)).ToString("0") + " fps  " + game.CheckLine() + "  player 2 place " + game.CheckField.people[1].place);
                }
            }
            Time.timeScale = 6f;
            float limit = Time.realtimeSinceStartup + 60f;
            while (!game.Finished && Time.realtimeSinceStartup < limit) yield return null;
            Time.timeScale = 1f;
            yield return Shot("m-split-results", 1f);
            Write((game.Finished ? "finished: " : "NOT FINISHED: ") + "player 1 " + game.CheckField.people[0].place + ", player 2 " + game.CheckField.people[1].place + ", cameras " + Camera.allCamerasCount);
            game.CheckAuto(false);
            yield return Press(k, Key.UpArrow); yield return Press(k, Key.Enter); // Main menu
            yield return new WaitForSecondsRealtime(0.5f);
            Write("afterwards: " + game.CheckMode + ", cameras " + Camera.allCamerasCount + ", full picture " + (Camera.main == null ? Camera.allCameras[0].rect.height : Camera.main.rect.height));
        }

        /// Two copies of the game on this computer: one is the host, the other joins. Started as two programs.
        IEnumerator Network(bool host)
        {
            Keyboard k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            Screen.SetResolution(960, 540, FullScreenMode.Windowed);
            while (Options.Preset > 0) Options.StepPreset(-1);
            game.CheckLight();
            string tag = host ? "l-host-" : "l-join-";
            float limit = Time.realtimeSinceStartup + 60f;
            game.CheckAuto(true);
            if (host)
            {
                game.CheckCar(2, 3);
                game.CheckHost(0);
                Write("host opens " + game.CheckMode);
                while (game.CheckLan.people.Count < 2 && Time.realtimeSinceStartup < limit) yield return null;
                yield return Shot(tag + "lobby", 3f);
                Write("people: " + string.Join(", ", game.CheckLan.people.ConvertAll(p => p.name)));
                game.CheckPick("Start the race");
            }
            else
            {
                game.CheckCar(4, 1);
                game.CheckJoin();
                yield return Shot(tag + "looking", 0.1f);
                while (game.CheckLan.found.Count == 0 && Time.realtimeSinceStartup < limit) yield return null;
                yield return Shot(tag + "found", 0.5f);
                Write("found " + game.CheckLan.found.Count + ": " + (game.CheckLan.found.Count > 0 ? game.CheckLan.found[0].name : ""));
                game.CheckEnter();
                yield return Shot(tag + "lobby", 1.2f);
            }
            while (game.CheckMode != "Race" && Time.realtimeSinceStartup < limit) yield return null;
            RaceField f = null;
            while ((f = game.CheckField) == null || f.clock <= 0f && Time.realtimeSinceStartup < limit) yield return null;
            Write("GO at " + System.DateTime.Now.ToString("HH:mm:ss.fff"));
            for (int i = 0; i < 3; i++)
            {
                yield return Shot(tag + "race-" + i, 9f);
                Write("clock " + f.clock.ToString("0.00") + "  " + string.Join("  ", f.people.ConvertAll(r => r.name + (r.remote ? " (net)" : "") + " P" + r.place + " " + r.Progress(f.Road).ToString("0") + " m")) + "  packets " + game.CheckLan.received + " bad " + game.CheckLan.bad);
            }
            if (!host) { yield return Press(k, Key.Escape); float at = f.clock; yield return Shot(tag + "pause", 1f); Write("the race goes on behind the pause menu: " + (f.clock > at + 0.8f)); game.CheckResume(); }
            else yield return new WaitForSecondsRealtime(3f);
            if (host) { game.CheckPick("Back to the lobby"); yield return new WaitForSecondsRealtime(4f); Write("host is in " + game.CheckMode); game.CheckPick("Leave"); Write("then in " + game.CheckMode); }
            else
            {
                limit = Time.realtimeSinceStartup + 12f;
                while (game.CheckMode != "Lobby" && Time.realtimeSinceStartup < limit) yield return null;
                Write("guest follows to " + game.CheckMode);
                while (game.CheckLan != null && Time.realtimeSinceStartup < limit) yield return null;
                yield return Shot(tag + "gone", 0.5f);
                Write("after the host left: " + game.CheckMode + ", network closed " + (game.CheckLan == null));
            }
            game.CheckAuto(false);
        }


        /// The other menus, and every step from a menu into a race.
        IEnumerator Television()
        {
            foreach (string s in new[] { "Welcome", "Multi", "Split" }) { game.CheckScreen(s); yield return Shot("tv-" + s, 0.8f); }
            game.CheckCar(2, 1); game.CheckScreen("Cars");
            yield return Shot("tv-cars", 2f);
            Options.Crt.at = 0;
            yield return Shot("tv-filter-off", 0.4f);
            Options.Crt.at = 1;
            game.CheckCourse(0);
            game.CheckRace(true);
            float from = Time.realtimeSinceStartup;
            for (int i = 0; i < 26; i++)
            {
                Write("step " + i + " at " + (Time.realtimeSinceStartup - from).ToString("0.00") + " s: " + game.CheckMode);
                yield return Shot("tv-step-" + i.ToString("00"), 0.07f);
            }
            yield return Shot("tv-race", 6f);
            Write(game.CheckLine());
            Write("sounds: " + game.CheckSounds);
            game.CheckAuto(false);
            game.CheckPick("Leave"); // out of the race
            game.CheckJoin(); yield return Shot("tv-find", 1.2f);
            game.CheckPick("Leave"); game.CheckHost(3); yield return Shot("tv-lobby", 1.2f);
        }

        /// The first launch, with real key presses from the welcome screen to the end of the lesson.
        IEnumerator First()
        {
            Keyboard k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            Lesson.Taught = false;
            game.CheckFirst();
            Write("first launch opens " + game.CheckMode);
            yield return Shot("0-welcome", 2f);
            yield return Press(k, Key.Enter); // Learn to drive
            yield return new WaitForSecondsRealtime(2.2f);
            Write("lesson started " + (game.CheckLesson != null) + " in " + game.CheckMode);
            yield return Shot("0-lesson-Thrust", 1f);
            Write("waits for the player: " + (game.CheckLesson.Now == Lesson.Part.Thrust && game.CheckLesson.Done < 0.1f));

            Lesson.Part seen = Lesson.Part.Thrust;
            float start = Time.realtimeSinceStartup, part = start;
            bool shot = true;
            while (game.CheckLesson != null && Time.realtimeSinceStartup < start + 110f)
            {
                Lesson l = game.CheckLesson;
                if (l.Now != seen) { Write("  " + seen + " done after " + (Time.realtimeSinceStartup - part).ToString("0.0") + " s"); seen = l.Now; part = Time.realtimeSinceStartup; shot = false; }
                float t = Time.realtimeSinceStartup - part;
                bool second = l.Done >= 0.5f;
                Key[] down = { };
                switch (l.Now)
                {
                    case Lesson.Part.Thrust: down = new[] { Key.W }; break;
                    case Lesson.Part.Steer: down = new[] { Key.W, second ? Key.D : Key.A }; break;
                    case Lesson.Part.Airbrakes: down = new[] { Key.W, second ? Key.RightArrow : Key.LeftArrow }; break;
                    case Lesson.Part.Brake: down = new[] { Key.S }; break;
                    case Lesson.Part.Pad: down = game.CheckPadSteer == 0 ? new[] { Key.W } : new[] { Key.W, game.CheckPadSteer < 0 ? Key.A : Key.D }; break;
                    case Lesson.Part.Nitro: down = new[] { Key.W, Key.LeftShift }; break;
                }
                if (t < 0.6f && l.Now != Lesson.Part.Thrust) down = new[] { Key.W }; // reading the words
                InputSystem.QueueStateEvent(k, new KeyboardState(down));
                if (!shot && t > 0.45f) { shot = true; yield return Shot("0-lesson-" + l.Now, 0f); }
                yield return null;
            }
            InputSystem.QueueStateEvent(k, new KeyboardState());
            yield return null;
            Write("lesson finished " + (game.CheckLesson == null) + " after " + (Time.realtimeSinceStartup - start).ToString("0") + " s, now in " + game.CheckMode + ", remembered " + Lesson.Taught);
            yield return Shot("0-ready", 1.5f);
            yield return Press(k, Key.Enter); // First race
            yield return Shot("0-first-race", 0.6f);
            Write("first race opens " + game.CheckMode + ": " + game.CheckChoice);
            game.CheckFirst();
            Write("second launch opens " + game.CheckMode);
            yield return Shot("0-main", 1.5f);

            Lesson.Taught = false; // the other way out: skip
            game.CheckFirst();
            yield return null;
            yield return Press(k, Key.DownArrow);
            yield return Press(k, Key.Enter);
            Write("skip opens " + game.CheckMode + ", remembered " + Lesson.Taught);
            game.CheckScreen("Main");
            for (int i = 0; i < 3; i++) yield return Press(k, Key.DownArrow); // Learn to drive
            yield return Press(k, Key.Enter);
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Press(k, Key.Escape);
            yield return Shot("0-lesson-paused", 0.5f);
            yield return Press(k, Key.DownArrow); yield return Press(k, Key.Enter);
            Write("replay from the menu, start again: " + game.CheckMode + ", step " + (game.CheckLesson != null ? game.CheckLesson.Now.ToString() : "none"));
            yield return Press(k, Key.Escape);
            yield return Press(k, Key.UpArrow); yield return Press(k, Key.Enter);
            Write("skip the lesson from pause opens " + game.CheckMode + ", lesson gone " + (game.CheckLesson == null));
            PlayerPrefs.DeleteKey("HoverRacer.Taught.Check");
        }

        /// Do the choices come back after a restart, and does the window change?
        IEnumerator Saving()
        {
            Options.Fog.at = 2; Options.Limit.at = 2; Options.Brightness.at = 7;
            Keymap.Bind(Act.Nitro, 1, (int)Key.N);
            Options.Save(); Keymap.Save();
            Options.Fog.at = 1; Options.Limit.at = 0; Options.Brightness.at = 5;
            Keymap.Reset();
            Options.Load(true); Keymap.Load();
            Write("saved: options " + (Options.Fog.at == 2 && Options.Limit.at == 2 && Options.Brightness.at == 7 && Options.PresetName == "Custom") + ", key " + (Keymap.Get(Act.Nitro, 1) == (int)Key.N));
            Options.Fog.at = 1; Options.Limit.at = 0; Options.Brightness.at = 5;
            Keymap.Reset();
            int small = System.Array.FindIndex(Options.Size.values, v => v.EndsWith(" x 720"));
            Write("sizes: " + string.Join(", ", Options.Size.values));
            if (small >= 0)
            {
                Options.Screens.at = 1; Options.Size.at = small;
                bool waits = Options.Waiting;
                Options.ApplyScreen();
                game.CheckPage("Video", 0);
                yield return Shot("2-settings-small", 1.5f);
                Write("window: waits for Enter " + waits + ", wanted " + Options.Size.Text + ", got " + Screen.width + " x " + Screen.height + " " + Screen.fullScreenMode);
                Options.Screens.at = 0; Options.Size.at = small;
                Options.ApplyScreen();
                yield return new WaitForSecondsRealtime(1.5f);
                Write("full screen: got " + Screen.width + " x " + Screen.height + " " + Screen.fullScreenMode);
                Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(1.5f);
            }
        }

        static IEnumerator Press(Keyboard k, Key key)
        {
            InputSystem.QueueStateEvent(k, new KeyboardState(key));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(k, new KeyboardState());
            yield return null; yield return null;
        }

        IEnumerator Ready()
        {
            yield return null;
            while (game.Busy) yield return null;
        }

        /// Cars at speed, with each effect that can smear them switched off in turn.
        IEnumerator Smear()
        {
            foreach (int n in new[] { 4, 0 })
            {
                game.CheckCourse(n); game.CheckRace(true); yield return Ready();
                game.CheckAuto(true);
                yield return new WaitForSecondsRealtime(7f);
                for (int i = 0; i < 6; i++)
                {
                    Options.Blur.at = i == 1 || i == 3 ? 0 : 2; Options.Edges.at = i == 2 || i == 3 ? 1 : 2;
                    CityBlur.Look = i == 4 ? 1 : i == 5 ? 2 : 0;
                    game.CheckLight();
                    yield return Shot("smear-" + n + "-" + new[] { "asis", "noblur", "notaa", "neither", "mask", "motion" }[i], 0.8f);
                }
                CityBlur.Look = 0;
                game.CheckLight();
                for (int i = 0; i < 4; i++) // flying past a slow car
                {
                    yield return new WaitForSecondsRealtime(1.2f);
                    game.CheckOvertake(true);
                    float limit = Time.realtimeSinceStartup + 3f;
                    while (game.CheckOvertake(false) > 14f - i * 3f && Time.realtimeSinceStartup < limit) yield return null;
                    yield return Shot("pass-" + n + "-" + i, 0f);
                }
            }
        }

        /// The car screen without words, for the small paint pictures in Resources/UI/Cars.
        IEnumerator Thumbs()
        {
            game.CheckBare = true;
            game.CheckScreen("Cars");
            yield return new WaitForSecondsRealtime(2f);
            for (int body = 0; body < 5; body++)
                for (int colour = 0; colour < game.CheckColours(body); colour++)
                {
                    game.CheckCar(body, colour);
                    yield return Shot("thumb-" + body + "-" + colour, 0.5f);
                }
            game.CheckBare = false;
        }

        /// Every car on the selection screen.
        IEnumerator Stage()
        {
            game.CheckScreen("Cars");
            for (int body = 0; body < 5; body++)
                foreach (int colour in new[] { 0, 1, 5 })
                {
                    game.CheckCar(body, colour);
                    yield return Shot("stage-" + body + "-" + colour, 0.8f);
                }
            for (int body = 0; body < 5; body++)
            {
                game.CheckCar(body, 1);
                foreach (float turn in new[] { 60f, 150f }) // round the car
                {
                    Showroom.Turn = turn;
                    yield return Shot("turn-" + body + "-" + turn, 0.8f);
                }
                Showroom.Turn = 0f;
                yield return new WaitForSecondsRealtime(1f);
                int first = Time.frameCount; float from = Time.realtimeSinceStartup;
                yield return new WaitForSecondsRealtime(4f);
                Write("car screen " + body + "  " + ((Time.frameCount - first) / (Time.realtimeSinceStartup - from)).ToString("0") + " fps");
            }
            for (int colour = 0; colour < game.CheckColours(0); colour++) // the painted skins
            {
                game.CheckCar(0, colour);
                yield return Shot("skin-" + colour, 0.8f);
            }
            Showroom.Turn = 0f;
        }

        /// Every boost zone on every course, as the driver sees it.
        IEnumerator Pads()
        {
            for (int n = 0; n < Course.All.Length; n++)
            {
                game.CheckCourse(n); game.CheckRace(false); yield return Ready();
                Track t = Course.All[n].build();
                for (int i = 0; i < t.pads.Count; i++)
                {
                    if (i > 0 && t.pads[i].s == t.pads[i - 1].s) continue;
                    game.CheckStill(t.pads[i].s - 45f, t.pads[i].x * 0.6f, 5f, 0f);
                    yield return Shot("pads-" + n + "-" + t.pads[i].s.ToString("00000"), 0.7f);
                }
                game.CheckStill(0f, 0f, 0f, 0f);
            }
        }

        /// The arrows and kerbs of the first corner, the first billboards, and the state of the driving sounds.
        IEnumerator Marks()
        {
            // Airbrake sound: real keys, at speed
            Keyboard k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            game.CheckCourse(4); game.CheckRace(false); yield return Ready();
            yield return new WaitForSecondsRealtime(3.2f);
            var thrust = (Key)Keymap.Get(Act.Thrust, 0); var flap = (Key)Keymap.Get(Act.AirbrakeLeft, 0);
            for (int i = 0; i < 90; i++) { InputSystem.QueueStateEvent(k, new KeyboardState(thrust)); yield return new WaitForSecondsRealtime(0.04f); }
            Write("thrust  " + game.CheckSounds);
            for (int i = 0; i < 20; i++) { InputSystem.QueueStateEvent(k, new KeyboardState(thrust, flap)); yield return new WaitForSecondsRealtime(0.04f); }
            Write("airbrake  " + game.CheckSounds);
            InputSystem.QueueStateEvent(k, new KeyboardState());
            foreach (int n in new[] { 1, 3, 4 })
            {
                game.CheckCourse(n);
                game.CheckRace(true);
                yield return Ready();
                game.CheckAuto(true);
                Track t = Course.All[n].build();
                float bend = 200f;
                while (bend < t.Length - 300f && Mathf.Abs(t.Sample(bend).curve) < 0.0036f) bend += 2f;
                yield return new WaitForSecondsRealtime(6f);
                Write(Course.All[n].Key + "  " + game.CheckSounds);
                game.CheckStill(bend - 115f, 0f, 5f, 0f); yield return Shot("arrows-" + n, 1f);
                game.CheckStill(bend + 10f, t.Sample(bend + 30f).curve > 0f ? 18f : -18f, 3f, 0f); yield return Shot("kerb-" + n, 1f);
                foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name.StartsWith("Marks ")) r.enabled = false;
                yield return Shot("kerb-" + n + "-old", 1f);
                foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name.StartsWith("Marks ")) r.enabled = true;
                game.CheckStill(35f, -8f, 4f, -0.55f); yield return Shot("ads-" + n, 1f);
                game.CheckStill(0f, 0f, 0f, 0f);
                yield return new WaitForSecondsRealtime(8f);
                Write(Course.All[n].Key + "  " + game.CheckSounds);
                game.CheckScreen("Paused");
                yield return new WaitForSecondsRealtime(1f);
                Write("paused  " + game.CheckSounds);
                game.CheckResume();
            }
        }

        /// Road markings, sparks and the car screen: each road picture with and without the markings, and what they cost.
        IEnumerator Road()
        {
            game.CheckScreen("Cars");
            for (int body = 0; body < 5; body++) { game.CheckCar(body, 0); yield return Shot("car-" + body, 0.9f); }
            game.CheckCar(1, 6); yield return Shot("car-1-dark", 1.2f);
            for (int n = 0; n < Course.All.Length; n++)
            {
                game.CheckCourse(n);
                game.CheckRace(true);
                yield return Ready();
                game.CheckAuto(true);
                Track t = Course.All[n].build();
                float bend = 300f;
                while (bend < t.Length - 300f && Mathf.Abs(t.Sample(bend).curve) < 0.006f) bend += 10f;
                var marks = new System.Collections.Generic.List<GameObject>();
                foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name.StartsWith("Marks ")) marks.Add(r.gameObject);
                float[] at = { 120f, bend - 45f };
                yield return new WaitForSecondsRealtime(4f);
                for (int i = 0; i < at.Length; i++)
                    for (int with = 0; with < 2; with++)
                    {
                        foreach (GameObject g in marks) g.SetActive(with == 1);
                        game.CheckStill(at[i], 3f, 3.6f, 0f);
                        yield return Shot("road-" + n + "-" + i + (with == 1 ? "-new" : "-old"), 1f);
                    }
                for (int turn = 0; turn < 6; turn++) // the same still view: off, on, off, on
                {
                    foreach (GameObject g in marks) g.SetActive(turn % 2 == 1);
                    yield return new WaitForSecondsRealtime(0.4f);
                    int first = Time.frameCount;
                    float from = Time.realtimeSinceStartup;
                    yield return new WaitForSecondsRealtime(1.6f);
                    Write(Course.All[n].Key + (turn % 2 == 1 ? "  new  " : "  old  ") + ((Time.frameCount - first) / (Time.realtimeSinceStartup - from)).ToString("0.0") + " fps");
                }
                game.CheckStill(0f, 0f, 0f, 0f);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("drive-" + n, 0f);
                game.CheckStrike(true); yield return Shot("hit-" + n + "-wall", 0.05f);
                yield return new WaitForSecondsRealtime(2.5f);
                game.CheckStrike(false); yield return Shot("hit-" + n + "-car", 0.05f);
            }
        }

        IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            yield return Ready();
            if (Part("menus"))
            {
                yield return Shot("1-main", 3f);
                Write("main: " + game.CheckLine());
                game.CheckScreen("Settings");
                yield return Shot("2-settings", 0.5f);
                foreach (string page in new[] { "Video", "Graphics", "Audio" })
                {
                    game.CheckPage(page, page == "Graphics" ? 1 : 0);
                    yield return Shot("2-settings-" + page.ToLowerInvariant(), 0.4f);
                }
                yield return Keys();
                yield return Saving();
                game.CheckScreen("Courses");
                for (int i = 0; i < Course.All.Length; i++)
                {
                    game.CheckCourse(i);
                    yield return Shot("3-courses-" + i, 0.4f);
                }
                game.CheckCourse(3);
                game.CheckLevels(0, 2, 1);
                yield return Shot("3-levels", 0.4f);
                game.CheckLevels(Rivals.Default, Pace.Default, 0);
                game.CheckCourse(0);
                game.CheckScreen("Cars");
                for (int body = 0; body < 5; body++)
                    for (int colour = 0; colour < 2; colour++)
                    {
                        game.CheckCar(body, colour * 6);
                        yield return Shot("4-car-" + body + "-" + colour, 1f);
                    }
            }
            if (Part("tv")) yield return Television();
            if (Part("first")) yield return First();
            if (only == "pictures") yield return Pictures();
            if (only.StartsWith("places")) yield return Places(int.Parse(only.Substring(6)));
            if (only.StartsWith("fly")) yield return Fly(int.Parse(only.Substring(3)));
            if (only.StartsWith("film")) yield return Film(int.Parse(only.Substring(4)));
            if (Part("split")) yield return Split();
            if (only == "lanhost" || only == "lanjoin") yield return Network(only == "lanhost");
            if (Part("race"))
            {
                game.CheckCar(1, 0);
                game.CheckCourse(0);
                game.CheckRace(true);
                yield return Ready();
                yield return Shot("5-grid", 1.6f);
                yield return new WaitForSecondsRealtime(1f);
                for (int i = 0; i < 8; i++)
                {
                    int first = Time.frameCount;
                    float from = Time.realtimeSinceStartup;
                    yield return Shot("6-race-" + i, 5f);
                    Write(Screen.width + "x" + Screen.height + "  " + ((Time.frameCount - first) / (Time.realtimeSinceStartup - from)).ToString("0") + " fps  " + game.CheckLine());
                }
                game.CheckScreen("Paused");
                yield return Shot("7-pause", 0.5f);
                game.CheckResume();
                Time.timeScale = 5f; // the rest of the race, fast, up to the flag
                float limit = Time.realtimeSinceStartup + 70f;
                while (!game.Finished && Time.realtimeSinceStartup < limit) yield return null;
                yield return new WaitForSecondsRealtime(2f);
                Time.timeScale = 1f;
                yield return Shot("8-results", 1f);
                Write((game.Finished ? "finished: " : "NOT FINISHED: ") + game.CheckLine());
            }
            if (Part("presets")) // the same half minute of Sakura Forest on each graphics preset
                for (int p = 0; p < 4; p++)
                {
                    while (Options.Preset > p) Options.StepPreset(-1);
                    while (Options.Preset < p) Options.StepPreset(1);
                    game.CheckCourse(1);
                    game.CheckRace(true);
                    yield return Ready();
                    game.CheckLight();
                    yield return new WaitForSecondsRealtime(8f);
                    int first = Time.frameCount;
                    float from = Time.realtimeSinceStartup;
                    yield return Shot("preset-" + p, 10f);
                    Write(Options.PresetName + "  " + ((Time.frameCount - first) / (Time.realtimeSinceStartup - from)).ToString("0") + " fps  " + game.CheckLine());
                }
            if (only == "road") yield return Road();
            if (only == "marks") yield return Marks();
            if (only == "pads") yield return Pads();
            if (only == "smear") yield return Smear();
            if (only == "stage") yield return Stage();
            if (only == "thumbs") yield return Thumbs();
            if (Part("courses"))
                for (int i = 1; i < Course.All.Length; i++)
                {
                    game.CheckCourse(i);
                    game.CheckRace(i % 2 == 0);
                    yield return Ready();
                    yield return Shot("9-course-" + i, 11f);
                    Write(game.CheckLine());
                }
            if (only == "shibuya" || only == "sakura" || only == "undersea" || only == "warehouse" || only == "satoyama") // one course, round the whole lap
            {
                game.CheckCourse(System.Array.FindIndex(Course.All, c => c.Key == only));
                yield return Shot(only + "-menu", 0.5f);
                game.CheckRace(true);
                yield return Ready();
                yield return Shot(only + "-grid", 1.6f);
                for (int i = 0; i < 9; i++)
                {
                    if (only == "sakura" && i == 7) // just before the road goes under its own bridge
                    {
                        float limit = Time.realtimeSinceStartup + 25f;
                        while ((game.CheckPlace < 8880f || game.CheckPlace > 8960f) && Time.realtimeSinceStartup < limit) yield return null;
                        yield return Shot("sakura-bridge", 0f);
                    }
                    int first = Time.frameCount;
                    float from = Time.realtimeSinceStartup;
                    yield return Shot(only + "-" + i, 6.4f);
                    Write(Screen.width + "x" + Screen.height + "  " + ((Time.frameCount - first) / (Time.realtimeSinceStartup - from)).ToString("0") + " fps  " + game.CheckLine());
                }
                if (only == "warehouse") // stills from the barrier, to see the people and the traffic
                {
                    float[] places = { 40f, 200f, 420f, 700f, 1500f, 2000f, 3000f, 4300f, 5900f, 6950f, 7750f, 9300f };
                    for (int i = 0; i < places.Length; i++)
                    {
                        game.CheckStill(places[i], i % 2 == 0 ? 24f : -24f, 5f, i % 2 == 0 ? 0.9f : -0.9f);
                        yield return Shot("still-" + i, 1.2f);
                    }
                    game.CheckStill(0f, 0f, 0f, 0f);
                }
                float[] marks = Marks(only);
                for (int i = 0; i < marks.Length; i += 2)
                {
                    game.CheckStill(marks[i], 0f, 4f, marks[i + 1]);
                    yield return Shot("mark-" + only + "-" + i / 2, 1.2f);
                }
                game.CheckStill(0f, 0f, 0f, 0f);
                game.CheckScreen("Cars");
                yield return Shot(only + "-cars", 1.5f);
                if (only != "shibuya") Write(Land.Report);
            }
            Write("done");
            Application.Quit();
        }
    }
}
