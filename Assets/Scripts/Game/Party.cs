using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// Playing together: two people on one screen, or several computers on one network.
    public partial class RaceGame
    {
        enum Party { Alone, Split, Host, Guest }

        /// The countdown while others are still loading.
        const float Waiting = 99f;

        Party party;
        Lan lan;
        SecondView second;
        /// The race of the host that this computer has started.
        int raceSeen;
        /// Split screen: whose car is being picked, and the two cars. Body and colour.
        int chooser;
        readonly Vector2Int[] pair = { new Vector2Int(0, 0), new Vector2Int(1, 0) };
        /// The car of every starting place.
        readonly Dictionary<int, Vector2Int> looks = new Dictionary<int, Vector2Int>();
        /// This computer's own choices, while a host's are used.
        Vector3Int mine;

        // ---- Coming and going ----

        void Join(Party p)
        {
            party = p; versus = true;
            mine = new Vector3Int(course, level, pace);
            note = "";
            if (p != Party.Split) Application.runInBackground = true; // the others would lose this car when the window is not in front
        }

        void LeaveParty()
        {
            if (lan != null) { lan.Dispose(); lan = null; }
            if (party == Party.Guest) { course = built; level = mine.y; pace = mine.z; }
            if (party == Party.Host || party == Party.Guest) Application.runInBackground = Application.isEditor || SelfCheck.Wanted;
            party = Party.Alone;
        }

        void OnDestroy() { if (lan != null) lan.Dispose(); }
        void OnApplicationQuit() { if (lan != null) { lan.Dispose(); lan = null; } }

        void ToLobby()
        {
            if (lan == null)
            {
                try { lan = Lan.Open(Nickname.Now, garage.Body, garage.Colour); }
                catch (System.Net.Sockets.SocketException)
                {
                    ShowTitle(); Open(Mode.Multi); note = "Another game on this computer is already the host"; return;
                }
                raceSeen = 0;
            }
            lan.course = course; lan.level = level; lan.pace = pace;
            Open(Mode.Lobby);
        }

        /// Follows the host: into a race, and back to the lobby.
        void Network()
        {
            lan.Tick(Time.realtimeSinceStartupAsDouble);
            if (mode == Mode.Loading) return;
            if (lan.Lost != null)
            {
                string why = lan.Lost;
                ShowTitle(); Open(Mode.Multi); note = why;
                return;
            }
            if (!lan.Together) return;
            if (lan.phase != Lan.Phase.Lobby && lan.race != raceSeen)
            {
                raceSeen = lan.race;
                course = lan.course; level = lan.level; pace = lan.pace; versus = true;
                StartCoroutine(GoTogether());
            }
            else if (lan.phase == Lan.Phase.Lobby && lan.field != null) { ShowTitle(true); Open(Mode.Lobby); }
        }

        System.Collections.IEnumerator GoTogether()
        {
            mode = Mode.Loading;
            yield return null; // the loading screen first, and the news for the guests
            room.SetVisible(false); look.Indoors(false);
            ShowTitle(true);
            if (built != course) yield return Build();
            BeginRace();
            if (lan != null) lan.Ready();
        }

        // ---- Who drives what ----

        string[] PeopleNames()
        {
            if (party == Party.Split) return new[] { "Player 1", "Player 2" };
            if (lan == null) return null;
            var names = new string[lan.people.Count];
            for (int i = 0; i < names.Length; i++) names[i] = lan.people[i].name;
            return names;
        }

        Vector2Int LookOf(Racer r)
        {
            if (party == Party.Split) return pair[r.seat];
            if (r == field.Player) return new Vector2Int(garage.Body, garage.Colour);
            Lan.Person p = lan.people[r.seat];
            return new Vector2Int(p.body, Mathf.Min(p.colour, garage.bodies[p.body].colours.Length - 1));
        }

        /// The host drives the computer drivers. A guest drives only itself.
        void Connect()
        {
            foreach (Racer r in field.cars)
            {
                if (r == field.Player) continue;
                if (!lan.Hosting) r.remote = true;
                else if (r.seat >= 0) { if (lan.people[r.seat].gone) r.Release(); else r.remote = true; }
            }
            lan.field = field;
        }

        void PickForTwo(bool accept, bool back)
        {
            if (!accept && !back) return;
            pair[chooser] = new Vector2Int(garage.Body, garage.Colour);
            if (accept && chooser == 1)
            {
                Wear(pair[0]);
                StartCoroutine(Go());
                return;
            }
            if (back && chooser == 0) { Dress(); Open(Mode.Courses); show.Reset(); return; }
            chooser = accept ? 1 : 0;
            if (chooser == 1 && pair[1] == pair[0]) pair[1] = new Vector2Int((pair[0].x + 1) % garage.bodies.Length, 0); // two different cars to start with
            Wear(pair[chooser]);
        }

        void Wear(Vector2Int look) { garage.PickBody(look.x); garage.PickColour(look.y); }

        // ---- The second half of the screen ----

        void OpenSecond()
        {
            CloseSecond();
            if (party != Party.Split || field == null) return;
            second = new SecondView(cam, field.people[1], track.Length);
            CityBlur.Skip = true;
        }

        void CloseSecond()
        {
            if (second == null) return;
            second.Close(cam);
            second = null;
        }

        /// After each physics step.
        void StepSecond()
        {
            Racer r = second.racer;
            second.chase.shake = Mathf.Max(second.chase.shake, Mathf.Clamp01(r.knock / 14f), Mathf.Clamp01(r.sim.state.wallHit / 30f));
            float last = second.laps.lastTime;
            second.laps.Tick(r.sim.state, PhysicsStep);
            bool done = r.finish > 0f;
            if (done && !second.over) { second.over = true; second.Say(Place(r.place)); }
            else if (!done && second.laps.lastTime != last) second.Say(Dials.Clock(second.laps.lastTime));
        }

        void DrawSecond(float dt)
        {
            float s, x, h, yaw;
            CraftState c = second.racer.sim.state;
            Between(second.racer.before, c, out s, out x, out h, out yaw);
            second.chase.Follow(second.camera, track, c, s, x, yaw, true, dt);
        }

        // ---- The race on top ----

        const float HalfSize = 0.62f;

        void SplitHud(float w, float h)
        {
            float rate = Pace.All[pace].rate;
            Display.Part(0f, 0.5f, HalfSize);
            Half(cam, field.Player, laps, dials, message, messageText, input, rate);
            Display.Part(0.5f, 0.5f, HalfSize);
            Half(second.camera, second.racer, second.laps, second.dials, second.message, second.messageText, second.racer.input, rate);
            Display.Whole();
            Display.Box(0f, h * 0.5f - 2f, w, 4f, Night);
        }

        void Half(Camera camera, Racer me, LapRecorder laps, Dials dials, float message, string text, CraftInput input, float rate)
        {
            Tags(camera, me);
            dials.Draw(me.sim.state, input, laps, MapOf(course), track.Length, field, tuning, rate, me);
            float w = Display.Width, h = Display.Height;
            if (countdown > 0f) Display.Lit(Mathf.CeilToInt(countdown).ToString(), w * 0.5f, h * 0.42f, 190f, Display.White);
            else if (me.finish > 0f) Display.Lit(Place(me.place), w * 0.5f, h * 0.4f, 170f, Display.Cyan);
            else if (message > 0f && countdown <= 0f) Display.Lit(text, w * 0.5f, h * 0.36f, 110f, new Color(1f, 1f, 1f, Mathf.Clamp01(message * 2f)));
        }

        /// Names above the cars of other people.
        void Tags(Camera camera, Racer me)
        {
            if (field == null || field.people.Count < 2 || Event.current.type != EventType.Repaint) return;
            foreach (Racer r in field.people)
            {
                if (r == me) continue;
                CraftState c = r.sim.state;
                TrackFrame f = track.Sample(c.s);
                Vector3 p = Display.At(camera, f.pos + f.right * c.x + f.up * (c.h + 2.6f));
                if (p.z < 3f || p.z > 260f || p.x < 0f || p.x > Display.Width || p.y < 130f || p.y > Display.Height - 20f) continue;
                float a = Mathf.Clamp01((260f - p.z) / 60f), size = Mathf.Lerp(40f, 24f, p.z / 160f);
                Display.Text(r.name, p.x + 2f, p.y + 2f, size, new Color(0f, 0f, 0f, 0.7f * a), 1, true);
                Display.Text(r.name, p.x, p.y, size, new Color(1f, 0.35f, 0.62f, a), 1, true);
            }
        }

        // ---- Menus ----

        /// True when the line belonged to one of the screens here.
        bool PartyMenu(string now)
        {
            switch (now)
            {
                case "Multiplayer": note = ""; Open(Mode.Multi); return true;
                case "Split screen": Join(Party.Split); Seats.Pick(); pair[0] = new Vector2Int(garage.Body, garage.Colour); Open(Mode.Split); return true;
                case "Host on this network": Join(Party.Host); Open(Mode.Courses); return true;
                case "Join on this network":
                    Join(Party.Guest);
                    try { lan = Lan.Search(Nickname.Now, garage.Body, garage.Colour); raceSeen = 0; Open(Mode.Find); }
                    catch (System.Net.Sockets.SocketException) { LeaveParty(); note = "No network"; }
                    return true;
                case "Your name": Nickname.Edit(); return true;
                case "Start the race": lan.Begin(Environment.TickCount); return true;
                case "Change course": Open(Mode.Courses); return true;
                case "Change car": Open(Mode.Cars); return true;
                case "Back to the lobby": lan.Gather(); ShowTitle(true); Open(Mode.Lobby); return true;
                case "Leave": ShowTitle(); Open(Mode.Multi); return true;
                case "Controls": if (mode != Mode.Split) return false; Seats.Step(1); return true;
                case "Choose a course": if (mode != Mode.Split) return false; Open(Mode.Courses); return true;
                case "Back":
                    if (mode == Mode.Multi) { Open(Mode.Main); pick = 2; return true; }
                    if (mode == Mode.Split) { LeaveParty(); Open(Mode.Multi); return true; }
                    return false;
            }
            return false;
        }

        void FindMenu(Vector2Int step, bool accept, bool back)
        {
            if (back) { LeaveParty(); Open(Mode.Multi); return; }
            int n = lan.found.Count;
            pick = n == 0 ? 0 : (pick + step.y + n) % n;
            if (!accept || n == 0 || !lan.found[pick].open) return;
            lan.Join(lan.found[pick]);
            Open(Mode.Lobby);
        }

        void MultiScreen(float w, float h)
        {
            Side(w, h);
            Heading("Multiplayer");
            List(110f, 190f, 64f);
            if (note != "") Display.Text(note, 112f, 720f, 34f, new Color32(0xff, 0x9a, 0x90, 255));
            if (Nickname.Typing) Display.Keys("Enter", "Keep", "Esc", "Stop");
            else Display.Keys("Enter", "Select", "UpDown", "Move", "Esc", "Back");
        }

        void SplitScreen(float w, float h)
        {
            Side(w, h, 1f);
            Heading("Split screen");
            List(110f, 160f, 60f);
            for (int seat = 0; seat < 2; seat++)
            {
                float x = 110f + seat * 640f, y = 500f;
                Display.Text("Player " + (seat + 1), x, y, 54f, seat == 0 ? Display.Cyan : Display.Pink, 0, true);
                List<string> help = Seats.Help(seat);
                for (int i = 0; i + 2 < help.Count; i += 3)
                {
                    y += 76f;
                    Display.Text(help[i], x, y, 34f, Display.Soft, 0, true);
                    Display.Cap(help[i + 1], x + 200f, y, 32f);
                    if (help[i + 2] != "") Display.Cap(help[i + 2], x + 214f + Display.CapWidth(help[i + 1], 32f), y, 32f);
                }
            }
            if (Seats.Choice) Display.Keys("Enter", "Select", "UpDown", "Move", "LeftRight", "Change", "Esc", "Back");
            else Display.Keys("Enter", "Select", "UpDown", "Move", "Esc", "Back");
        }

        static void Row(float x, float y, float wide, bool on, string left, string middle, string right, Color c)
        {
            const float high = 78f;
            Display.Box(x, y - high * 0.5f, wide, high - 6f, on ? new Color(0.06f, 0.24f, 0.30f, 0.88f) : new Color(0.02f, 0.03f, 0.06f, 0.82f));
            if (on) Display.Box(x, y - high * 0.5f, 8f, high - 6f, Display.Cyan);
            Display.Text(left, x + 34f, y - 3f, 44f, on ? Display.Cyan : Display.White, 0, true);
            Display.Text(middle, x + 360f, y - 3f, 32f, Display.Soft);
            Display.Text(right, x + wide - 30f, y - 3f, 34f, c, 2, true);
        }

        void FindScreen(float w, float h)
        {
            Side(w, h, 0.8f);
            Heading("Races on this network");
            for (int i = 0; i < lan.found.Count; i++)
            {
                Lan.Found f = lan.found[i];
                Row(110f, 200f + i * 84f, 1000f, i == pick, f.name, Course.All[f.course].name, f.open ? f.people + " / " + Lan.MostPeople : "Racing", f.open ? Display.White : Display.Dim);
            }
            if (lan.found.Count == 0) Display.Text("Looking for a host" + new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3), 110f, 200f, 60f, Display.White, 0, true);
            Display.Keys("Enter", "Join", "UpDown", "Move", "Esc", "Back");
        }

        void LobbyScreen(float w, float h)
        {
            Side(w, h);
            bool here = lan.Together;
            Heading(!here ? "Joining" : lan.Hosting ? "Your race" : lan.people[0].name + " is the host");
            if (here)
            {
                Course c = Course.All[lan.course];
                Display.Text(c.name, 108f, 190f, 110f, Display.White, 0, true);
                Display.Text(Rivals.All[lan.level].name + " rivals, " + Pace.All[lan.pace].name + " speed, " + RaceField.Laps + " laps", 112f, 280f, 36f, Display.Soft, 0, true);
                float x = w - 1010f;
                for (int i = 0; i < Lan.MostPeople; i++)
                {
                    float y = 150f + i * 84f;
                    if (i >= lan.people.Count) { Row(x, y, 900f, false, "", "", "Free", new Color(1f, 1f, 1f, 0.3f)); continue; }
                    Lan.Person p = lan.people[i];
                    Row(x, y, 900f, i == lan.Seat, p.name, garage.bodies[p.body].name, i == 0 ? "Host" : "Ready", i == 0 ? Display.Pink : Display.Cyan);
                }
            }
            List(110f, 420f, 62f);
            if (here && !lan.Hosting) Display.Text("The host starts the race", 112f, 660f, 34f, Display.Dim, 0, true);
            Display.Keys("Enter", "Select", "UpDown", "Move");
        }

        // ---- Used by SelfCheck ----

        public void CheckSplit() { Join(Party.Split); pair[0] = new Vector2Int(1, 0); pair[1] = new Vector2Int(4, 1); Wear(pair[0]); auto = true; StartCoroutine(Go()); }
        public void CheckHost(int n) { Join(Party.Host); course = n; ToLobby(); }
        public void CheckJoin() { PartyMenu("Join on this network"); }
        public Lan CheckLan { get { return lan; } }
        public RaceField CheckField { get { return field; } }
        public void CheckAuto(bool on) { auto = on; }
        public void CheckPick(string line) { PartyMenu(line); }
        public void CheckEnter() { FindMenu(Vector2Int.zero, true, false); }
        public CraftInput CheckInput(int seat) { return Seats.Read(seat); }
    }
}
