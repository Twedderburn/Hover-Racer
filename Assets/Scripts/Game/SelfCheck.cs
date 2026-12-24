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

        /// The first launch, with real key presses from the welcome screen to the end of the lesson.
        IEnumerator First()
        {
            Keyboard k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            Lesson.Taught = false;
            game.CheckFirst();
            Write("first launch opens " + game.CheckMode);
            yield return Shot("0-welcome", 2f);
            yield return Press(k, Key.Enter); // Learn to drive
            yield return new WaitForSecondsRealtime(1f);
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
                    case Lesson.Part.Pad: down = new[] { Key.W, game.CheckPadSide < 0f ? Key.A : Key.D }; if (Mathf.Abs(game.CheckPadSide) < 2f) down = new[] { Key.W }; break;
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
            yield return Press(k, Key.DownArrow); yield return Press(k, Key.DownArrow); yield return Press(k, Key.Enter);
            yield return new WaitForSecondsRealtime(1f);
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
            if (Part("first")) yield return First();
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
            if (Part("courses"))
                for (int i = 1; i < Course.All.Length; i++)
                {
                    game.CheckCourse(i);
                    game.CheckRace(i % 2 == 0);
                    yield return Ready();
                    yield return Shot("9-course-" + i, 11f);
                    Write(game.CheckLine());
                }
            if (only == "sakura" || only == "undersea" || only == "warehouse" || only == "satoyama") // one course, round the whole lap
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
                game.CheckScreen("Cars");
                yield return Shot(only + "-cars", 1.5f);
                Write(Land.Report);
            }
            Write("done");
            Application.Quit();
        }
    }
}
