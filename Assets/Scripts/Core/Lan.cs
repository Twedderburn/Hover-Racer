using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace HoverRacer
{
    /// A race over the local network. One computer hosts. Every computer drives its own car, the host also drives
    /// the computer drivers and passes everybody's place on to the others.
    /// Every packet holds the whole picture (who is here, or where everyone is), so a lost one does no harm.
    public class Lan : IDisposable
    {
        public enum Phase { Lobby, Loading, Racing }
        public enum Role { Searching, Joining, Host, Guest }

        /// Somebody in the lobby. Their place in the list is their seat.
        public class Person { public int id; public string name; public int body, colour; public bool ready, gone; internal EndPoint at; internal double heard; }
        /// A game that was found on the network.
        public class Found { public int id; public string name; public int people, course; public bool open; internal EndPoint at; internal double heard; }

        public const int Port = 47810, MostPeople = 8;
        const byte Version = 2; // 2: the boost pads moved, so copies of 1.0 cannot join
        const int MostBytes = 1300;
        const double Quiet = 8, QuietLoading = 60, Grid = 3.5, LoadLimit = 60;
        enum Kind : byte { Find = 1, Here, Join, Lobby, Car, World, Leave }

        public Role role { get; private set; }
        public Phase phase { get; private set; }
        public readonly List<Person> people = new List<Person>();
        public readonly List<Found> found = new List<Found>();
        /// The host's choices.
        public int course, level, pace, seed;
        /// Goes up by one with each race.
        public int race { get; private set; }
        /// Why it ended, or null.
        public string Lost { get; private set; }
        /// The race that is running here, or null.
        public RaceField field;
        /// For tests: the share of packets that gets lost.
        public double drop;
        public int received, bad;

        readonly Socket socket;
        readonly int id;
        readonly byte[] inBox = new byte[2048], outBox = new byte[MostBytes];
        readonly BinaryWriter pen;
        readonly MemoryStream paper;
        readonly Random random = new Random();
        string name; int body, colour;
        EndPoint host;
        double now, heardHost, nextNews, nextCar, loadingSince, zero, ahead = double.NegativeInfinity;
        int readyFor = -1;

        Lan(Role role, string name, int body, int colour, int port)
        {
            this.role = role; this.name = Clean(name); this.body = body; this.colour = colour;
            id = random.Next(1, int.MaxValue);
            paper = new MemoryStream(outBox); pen = new BinaryWriter(paper);
            socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, EnableBroadcast = true };
            try { socket.IOControl(-1744830452, new byte[4], null); } catch (Exception) { } // Windows: one missing listener must not break the socket
            try { socket.Bind(new IPEndPoint(IPAddress.Any, port)); }
            catch (Exception) { socket.Close(); throw; }
        }

        /// Throws a SocketException when another game on this computer is already the host.
        public static Lan Open(string name, int body, int colour)
        {
            var l = new Lan(Role.Host, name, body, colour, Port);
            l.people.Add(new Person { id = l.id, name = l.name, body = body, colour = colour });
            return l;
        }

        public static Lan Search(string name, int body, int colour) { return new Lan(Role.Searching, name, body, colour, 0); }

        /// Asks to come in. The role turns to Guest when the host says yes.
        public void Join(Found f) { host = f.at; heardHost = now; role = Role.Joining; Lost = null; }

        public int Seat { get { return people.FindIndex(p => p.id == id); } }
        public bool Hosting { get { return role == Role.Host; } }
        public bool Together { get { return role == Role.Host || role == Role.Guest; } }

        public void Look(int body, int colour)
        {
            this.body = body; this.colour = colour;
            if (!Hosting) return;
            people[0].body = body; people[0].colour = colour;
            nextNews = 0;
        }

        /// Seconds since GO. Negative before it. Far below zero while somebody is still loading.
        public float RaceTime
        {
            get
            {
                if (phase != Phase.Racing) return -99f;
                if (Hosting) return (float)(now - zero);
                return double.IsNegativeInfinity(ahead) ? -99f : (float)(now + ahead);
            }
        }

        /// Host: everybody starts to load the course.
        public void Begin(int seed)
        {
            people.RemoveAll(p => p.gone);
            this.seed = seed; race++;
            foreach (Person p in people) p.ready = false;
            phase = Phase.Loading; loadingSince = now; nextNews = 0;
        }

        /// This computer has built the course.
        public void Ready() { readyFor = race; if (Hosting) people[0].ready = true; }

        /// Host: back to the lobby after a race.
        public void Gather() { phase = Phase.Lobby; field = null; people.RemoveAll(p => p.gone); nextNews = 0; }

        // ---- Once a frame ----

        public void Tick(double time)
        {
            now = time;
            Receive();
            if (Hosting) TickHost(); else TickGuest();
        }

        void TickHost()
        {
            for (int i = people.Count - 1; i > 0; i--)
                if (!people[i].gone && now - people[i].heard > (phase == Phase.Loading ? QuietLoading : Quiet)) Drop(people[i]);
            if (phase == Phase.Loading && (people.TrueForAll(p => p.ready || p.gone) || now - loadingSince > LoadLimit && people[0].ready))
            {
                foreach (Person p in people.ToArray()) if (!p.ready && !p.gone) Drop(p); // still loading after a minute: the others go
                phase = Phase.Racing; zero = now + Grid; nextNews = 0;
            }
            if (now >= nextNews)
            {
                nextNews = now + 0.2;
                foreach (Person p in people) if (p.at != null && !p.gone) { WriteLobby(); Send(p.at); }
            }
            if (phase == Phase.Racing && field != null && now >= nextCar)
            {
                nextCar = now + 1.0 / 30;
                Start(Kind.World);
                pen.Write(race); pen.Write((float)(now - zero)); pen.Write(field.clock); pen.Write((byte)field.cars.Length);
                foreach (Racer r in field.cars) Write(r);
                foreach (Person p in people) if (p.at != null && !p.gone) Send(p.at);
            }
        }

        void Drop(Person p)
        {
            if (phase == Phase.Lobby) { people.Remove(p); return; }
            p.gone = true; // the seats of the others must not move during a race
            if (field != null && people.IndexOf(p) < field.people.Count) field.people[people.IndexOf(p)].Release();
        }

        void TickGuest()
        {
            if (role == Role.Searching)
            {
                found.RemoveAll(f => now - f.heard > 4);
                if (now < nextNews) return;
                nextNews = now + 1;
                Start(Kind.Find);
                foreach (IPAddress a in Everywhere()) Send(new IPEndPoint(a, Port));
                return;
            }
            if (Lost != null) return;
            if (now - heardHost > (phase == Phase.Loading ? QuietLoading : role == Role.Joining ? 4 : Quiet))
            {
                Lost = role == Role.Joining ? "No answer. The race may be full or already running." : "The host has gone";
                return;
            }
            if (now >= nextNews) // says hello again and again: this is also the sign of life
            {
                nextNews = now + 0.25;
                Start(Kind.Join);
                pen.Write(id); Write(name); pen.Write((byte)body); pen.Write((byte)colour); pen.Write(readyFor);
                Send(host);
            }
            if (phase == Phase.Racing && field != null && field.clock > 0f && now >= nextCar)
            {
                nextCar = now + 1.0 / 30;
                Start(Kind.Car);
                pen.Write(id); pen.Write(race); pen.Write(field.clock); Write(field.Player);
                Send(host);
            }
        }

        // ---- Packets ----

        void Start(Kind kind)
        {
            paper.Position = 0;
            pen.Write((byte)'H'); pen.Write((byte)'V'); pen.Write(Version); pen.Write((byte)kind);
        }

        void Send(EndPoint to)
        {
            if (drop > 0 && random.NextDouble() < drop) return;
            try { socket.SendTo(outBox, 0, (int)paper.Position, SocketFlags.None, to); }
            catch (SocketException) { } // a network that is just coming up; the next packet says the same
        }

        void WriteLobby()
        {
            Start(Kind.Lobby);
            pen.Write((byte)phase); pen.Write(race); pen.Write(seed);
            pen.Write((byte)course); pen.Write((byte)level); pen.Write((byte)pace); pen.Write((byte)people.Count);
            foreach (Person p in people) { pen.Write(p.id); Write(p.name); pen.Write((byte)p.body); pen.Write((byte)p.colour); pen.Write((byte)((p.ready ? 1 : 0) | (p.gone ? 2 : 0))); }
        }

        void Write(string s) { byte[] b = Encoding.ASCII.GetBytes(s); pen.Write((byte)b.Length); pen.Write(b); }

        void Write(Racer r)
        {
            CraftState c = r.sim.state;
            pen.Write((sbyte)Math.Min(100, c.lap)); pen.Write(c.s); pen.Write(c.x); pen.Write(c.h); pen.Write(c.yaw);
            pen.Write(c.vForward); pen.Write(c.vSide); pen.Write(c.steer); pen.Write(c.boost); pen.Write(c.nitro); pen.Write(c.burning);
            pen.Write(r.finish); pen.Write(r.bestLap);
        }

        struct CarNews { public CraftState state; public float finish, best; }

        /// Numbers from outside are never trusted: a wrong one throws, and the packet is dropped.
        static CarNews ReadCar(BinaryReader r)
        {
            var n = new CarNews();
            n.state.lap = r.ReadSByte();
            if (n.state.lap < -1) throw new FormatException();
            n.state.s = Number(r, 0f, 100000f); n.state.x = Number(r, -Track.HalfWidth, Track.HalfWidth); n.state.h = Number(r, -50f, 50f); n.state.yaw = Number(r, -4f, 4f);
            n.state.vForward = Number(r, -50f, 1000f); n.state.vSide = Number(r, -1000f, 1000f); n.state.steer = Number(r, -1f, 1f);
            n.state.boost = Number(r, 0f, 10f); n.state.nitro = Number(r, 0f, 1f); n.state.burning = r.ReadBoolean();
            n.finish = Number(r, 0f, 100000f); n.best = Number(r, 0f, 100000f);
            return n;
        }

        static float Number(BinaryReader r, float low, float high)
        {
            float v = r.ReadSingle();
            if (!(v >= low - 0.01f && v <= high + 0.01f)) throw new FormatException(); // also catches "not a number"
            return Math.Min(high, Math.Max(low, v));
        }

        static int Below(int v, int limit) { if (v < 0 || v >= limit) throw new FormatException(); return v; }

        static string ReadName(BinaryReader r) { return Clean(Encoding.ASCII.GetString(r.ReadBytes(Below(r.ReadByte(), 64)))); }

        /// Letters, numbers, space and dash, 12 at most.
        public static string Clean(string s)
        {
            var b = new StringBuilder();
            foreach (char c in s ?? "") if (b.Length < 12 && (c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '-' || c == ' ' && b.Length > 0)) b.Append(c);
            string t = b.ToString().TrimEnd();
            return t == "" ? "Driver" : t;
        }

        void Receive()
        {
            for (int n = 0; n < 400; n++) // never stuck here, whatever arrives
            {
                EndPoint from = new IPEndPoint(IPAddress.Any, 0);
                int size;
                try { if (socket.Available == 0) return; size = socket.ReceiveFrom(inBox, ref from); }
                catch (SocketException) { continue; }
                if (size < 4 || inBox[0] != 'H' || inBox[1] != 'V' || inBox[2] != Version) { bad++; continue; }
                try { using (var r = new BinaryReader(new MemoryStream(inBox, 4, size - 4))) Read((Kind)inBox[3], r, from); received++; }
                catch (Exception e) when (e is FormatException || e is IOException || e is ArgumentException) { bad++; }
            }
        }

        void Read(Kind kind, BinaryReader r, EndPoint from)
        {
            switch (kind)
            {
                case Kind.Find:
                    if (!Hosting) return;
                    Start(Kind.Here);
                    pen.Write(id); Write(name); pen.Write((byte)people.Count); pen.Write((byte)course); pen.Write(phase == Phase.Lobby && people.Count < MostPeople);
                    Send(from);
                    return;
                case Kind.Here:
                    if (role != Role.Searching) return;
                    int who = r.ReadInt32();
                    Found f = found.Find(x => x.id == who);
                    if (f == null) { if (found.Count >= 8) return; found.Add(f = new Found { id = who, at = from }); } // the first road that answers is kept
                    f.name = ReadName(r); f.people = r.ReadByte(); f.course = Below(r.ReadByte(), Course.All.Length); f.open = r.ReadBoolean(); f.heard = now;
                    return;
                case Kind.Join: if (Hosting) HearJoin(r, from); return;
                case Kind.Lobby: if (host != null && host.Equals(from)) HearLobby(r); return;
                case Kind.Car: if (Hosting) HearCar(r, from); return;
                case Kind.World: if (role == Role.Guest && host.Equals(from)) HearWorld(r); return;
                case Kind.Leave:
                    if (Hosting) { Person p = people.Find(x => from.Equals(x.at) && !x.gone); if (p != null) Drop(p); }
                    else if (host != null && host.Equals(from) && Lost == null) Lost = "The host has closed the race";
                    return;
            }
        }

        void HearJoin(BinaryReader r, EndPoint from)
        {
            int who = r.ReadInt32(); string called = ReadName(r);
            int b = Below(r.ReadByte(), 5), c = Below(r.ReadByte(), 13), loaded = r.ReadInt32();
            Person p = people.Find(x => x.id == who);
            if (p == null)
            {
                if (phase != Phase.Lobby || people.Count >= MostPeople) return;
                p = new Person { id = who, at = from, name = Unused(called) };
                people.Add(p); nextNews = 0;
            }
            if (p.gone || !from.Equals(p.at)) return;
            p.heard = now; p.ready = loaded == race;
            if (phase == Phase.Lobby) { p.body = b; p.colour = c; }
        }

        /// Two people with one name would be hard to tell apart.
        string Unused(string called)
        {
            string s = called;
            for (int n = 2; people.Exists(p => p.name == s); n++) s = Clean(called.Substring(0, Math.Min(10, called.Length))) + " " + n;
            return s;
        }

        void HearLobby(BinaryReader r)
        {
            var p = (Phase)Below(r.ReadByte(), 3);
            int run = r.ReadInt32(), s = r.ReadInt32();
            int c = Below(r.ReadByte(), Course.All.Length), l = Below(r.ReadByte(), Rivals.All.Length), q = Below(r.ReadByte(), Pace.All.Length), n = Below(r.ReadByte(), MostPeople + 1);
            var list = new List<Person>();
            for (int i = 0; i < n; i++)
            {
                var one = new Person { id = r.ReadInt32(), name = ReadName(r), body = Below(r.ReadByte(), 5), colour = Below(r.ReadByte(), 13) };
                int flags = r.ReadByte();
                one.ready = (flags & 1) != 0; one.gone = (flags & 2) != 0;
                list.Add(one);
            }
            Person me = list.Find(x => x.id == id);
            if (me == null || me.gone) { if (role == Role.Guest) Lost = "The host did not hear from this computer"; return; }
            if (run < race || run == race && p < phase && p != Phase.Lobby) return; // an old packet
            heardHost = now; role = Role.Guest;
            if (run != race) ahead = double.NegativeInfinity;
            race = run; seed = s; course = c; level = l; pace = q; phase = p;
            people.Clear(); people.AddRange(list);
        }

        void HearCar(BinaryReader r, EndPoint from)
        {
            int who = r.ReadInt32(), run = r.ReadInt32();
            float sent = Number(r, 0f, 100000f);
            CarNews n = ReadCar(r);
            int seat = people.FindIndex(p => p.id == who);
            if (seat < 1 || run != race || field == null || seat >= field.people.Count || !from.Equals(people[seat].at)) return;
            people[seat].heard = now;
            Hear(field.people[seat], n, sent);
        }

        void HearWorld(BinaryReader r)
        {
            int run = r.ReadInt32();
            float time = Number(r, -100f, 100000f), sent = Number(r, 0f, 100000f);
            int n = Below(r.ReadByte(), 33);
            if (run != race) return;
            heardHost = now;
            ahead = Math.Max(ahead, time - now); // the quickest packet tells the time best
            if (field == null || n != field.cars.Length) return;
            for (int i = 0; i < n; i++) Hear(field.cars[i], ReadCar(r), sent);
        }

        void Hear(Racer racer, CarNews n, float sent)
        {
            if (sent <= 0f || n.state.s >= field.Length + 1f) return;
            racer.Hear(n.state, sent, n.finish, n.best);
        }

        /// Every road out of this computer: the broadcast address of each network, and this computer itself.
        static List<IPAddress> Everywhere()
        {
            var all = new List<IPAddress> { IPAddress.Loopback, IPAddress.Broadcast };
            try
            {
                foreach (NetworkInterface card in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (card.OperationalStatus != OperationalStatus.Up) continue;
                    foreach (UnicastIPAddressInformation a in card.GetIPProperties().UnicastAddresses)
                    {
                        if (a.Address.AddressFamily != AddressFamily.InterNetwork || a.IPv4Mask == null) continue;
                        byte[] ip = a.Address.GetAddressBytes(), mask = a.IPv4Mask.GetAddressBytes();
                        if (mask[0] == 0 || mask[3] == 255) continue;
                        for (int i = 0; i < 4; i++) ip[i] |= (byte)~mask[i];
                        var to = new IPAddress(ip);
                        if (!all.Contains(to)) all.Add(to);
                    }
                }
            }
            catch (Exception) { } // some systems do not tell; the general address is still there
            return all;
        }

        public void Dispose()
        {
            Start(Kind.Leave);
            if (Hosting) { foreach (Person p in people) if (p.at != null && !p.gone) Send(p.at); }
            else if (host != null) Send(host);
            socket.Close();
        }
    }
}
