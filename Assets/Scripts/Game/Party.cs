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
            yield return SwitchOff(); // also time for the news to reach the guests
            Stage(false);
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
            Strike(r.sim.state, r.knock, r);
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
            int seat = Array.IndexOf(field.cars, second.racer);
            CityBlur.Own[second.camera] = rivals[seat > Array.IndexOf(field.cars, field.Player) ? seat - 1 : seat];
            second.chase.Follow(second.camera, track, c, s, x, yaw, true, dt);
        }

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
