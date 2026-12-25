using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// One entry on the course selection screen.
    public class Course
    {
        public readonly string id, name, kanji, about;
        public readonly Func<Track> build;
        Course(string id, string name, string kanji, string about, Func<Track> build) { this.id = id; this.name = name; this.kanji = kanji; this.about = about; this.build = build; }

        /// The id without its number: names the music and the picture.
        public string Key { get { return id.Substring(0, id.IndexOf('-')); } }

        /// The id is part of the ghost file name. Change the number when a layout changes.
        public static readonly Course[] All =
        {
            new Course("shibuya-5", "Shibuya Crossing", "渋谷", "A hairpin, a loop, a wall ride, a long drop and a run round the city blocks.", Track.Shibuya),
            new Course("sakura-5", "Sakura Forest", "桜の森", "Climbing S-bends, a hairpin, a slow garden climb and a bridge over your own road.", Track.Sakura),
            new Course("undersea-5", "Sunken Shrine", "海底神社", "Dives 66 m to the sea floor, a loop, one huge left and a trench hairpin.", Track.Undersea),
            new Course("warehouse-5", "Warehouse Nine", "九番倉庫", "A lap of the whole site: two halls, the container port and the loading bays.", Track.Warehouse),
            new Course("satoyama-5", "Satoyama Road", "里山", "A steep climb, a long ridge straight, five quick bends and a run round the village.", Track.Satoyama)
        };
    }

    /// The five layouts, built from straights and corners like a real circuit.
    /// Shapes follow what the best-loved F1 circuits share: linked corners, a slow corner before each long
    /// straight, heavy braking after it, big height changes, and one corner people remember.
    /// The road is 64 m wide and sized for twelve cars: corners have room for two or three lines, and every
    /// long straight ends in a braking zone where places change.
    public partial class Track
    {
        /// A street circuit. After Baku (square blocks, then a flat-out blast) and Monaco (one slow hairpin), with the loop and wall ride it always had.
        public static Track Shibuya()
        {
            var t = new Track();
            t.Straight(1333.8f, 0f);  // Over the scramble crossing
            t.Turn(110f, 72f, 2f, 6f);  // Square city corners
            t.Straight(350f, 10f);
            t.Turn(125f, -72f, 12f);
            t.Turn(125f, 72f, 16f);
            t.Straight(420f, 30f);  // Up to the skyway
            t.Turn(80f, 157f, 36f, 12f);  // Hairpin between the towers
            t.Straight(260f, 46f);
            t.Turn(195f, -74f, 54f, -10f);  // Double left, faster and faster
            t.Turn(300f, -70f, 60f, -8f);
            t.Straight(530f, 60f);
            t.Loop(85f, 78f);  // The loop
            t.Straight(938.6f, 60f);
            t.Turn(240f, 161f, 92f, 88f);  // Wall ride
            t.Straight(860f, 56f);  // The long drop
            t.Turn(130f, 90f, 50f, 8f);  // Round the block: four square corners between the towers
            t.Straight(400f, 44f);
            t.Turn(120f, -90f, 38f, -8f);
            t.Straight(280f, 34f);
            t.Turn(120f, -90f, 32f, -8f);
            t.Straight(400f, 28f);
            t.Turn(130f, 90f, 27f, 8f);
            t.Straight(560f, 26f);  // Down to the last chicane
            t.Turn(115f, 72f, 24f, 6f);  // Heavy braking into the last chicane
            t.Turn(145f, -72f, 14f, -6f);
            t.Straight(220f, 6f);
            t.Turn(135f, 114f, 0f, 10f);  // Last corner
            return t.Finish(300f).Pads(
                320f, -20f,  320f, -8f,  780f, -20f,  780f, -8f,  1340f, -3f,  2520f, 0f,  2520f, 12f,
                3360f, -3f,  3360f, 9f,  3820f, -16f,  3820f, -4f,  4480f, 20f,  4480f, 8f,  6040f, -8f,
                6040f, 4f,  7100f, 2f,  7100f, -10f,  8220f, 0f,  8220f, 12f,  8760f, -10f,  8760f, 2f,
                10100f, -7f,  10100f, 5f);
        }

        /// Flowing. After Suzuka: linked S-bends uphill, one hairpin, a bridge where the lap crosses itself.
        public static Track Sakura()
        {
            var t = new Track();
            t.Straight(974.7f, 0f);  // Start straight
            t.Turn(370f, 59f, 2f, 8f);  // One long right that keeps tightening
            t.Turn(155f, 131f, 4f, 12f);
            t.Straight(80f, 6f);
            t.Turn(195f, -42f, 10f, -8f);  // The climbing S-bends: five linked corners, each one sets up the next
            t.Turn(210f, 69f, 15f, 8f);
            t.Turn(210f, -72f, 20f, -8f);
            t.Turn(205f, 37f, 24f, 8f);
            t.Turn(345f, -88f, 28f, -8f);  // Long left over the crest, then across the bridge
            t.Straight(220f, 28f);
            t.Turn(195f, 30f, 26f, 8f);  // Two rights, the second much slower
            t.Straight(110f, 22f);
            t.Turn(115f, 72f, 18f, 10f);
            t.Straight(300f, 8f);  // Down to the hairpin
            t.Turn(80f, -173f, 8f, -10f);
            t.Straight(180f, 10f);
            t.Turn(435f, 68f, 16f, 8f);
            t.Straight(850f, 24f);
            t.Turn(210f, -95f, 28f, -10f);  // Double left: a patient exit wins the long straight
            t.Straight(90f, 28f);
            t.Turn(155f, -69f, 28f, -12f);
            t.Straight(480f, 31f);  // Back straight
            t.Turn(180f, 75f, 32f, 10f);  // The upper garden: a slow climb away from the lap and back
            t.Straight(200f, 34f);
            t.Turn(170f, -85f, 35f, -10f);
            t.Turn(230f, -75f, 34f, -10f);
            t.Straight(239.2f, 32f);
            t.Turn(190f, 85f, 30f, 10f);
            t.Straight(179.9f, 30f);
            t.Turn(380f, -80f, 20f, -12f);  // Flat-out left, diving under the bridge
            t.Straight(260f, 8f);
            t.Turn(110f, 72f, 5f);  // Last chicane
            t.Turn(110f, -72f, 3f);
            t.Straight(80f, 2f);
            t.Turn(220f, 153f, 0f, 10f);  // Long right onto the start straight
            return t.Finish(300f).Pads(
                320f, -20f,  320f, -8f,  1500f, -17f,  2200f, 9f,  2760f, -16f,  2760f, -4f,  3960f, 3f,
                3960f, -9f,  4480f, 16f,  4480f, 4f,  4920f, 4f,  4920f, -8f,  6120f, -1f,  6120f, 11f,
                7560f, -7f,  7560f, 5f,  8080f, 1f,  8080f, -11f,  8680f, -16f,  8680f, -4f,  9960f, -2f,
                9960f, 10f);
        }

        /// Dives 66 metres to the sea floor. After Interlagos (the plunging first corners), Zandvoort (the banked hairpin) and Istanbul (the four-apex left).
        public static Track Undersea()
        {
            var t = new Track();
            t.Straight(746.8f, 0f);  // Start straight
            t.Turn(140f, -120f, -10f, -8f);  // Left, right, left: the plunge through the surface
            t.Turn(195f, 38f, -20f, 8f);
            t.Turn(345f, -80f, -28f, -10f);
            t.Straight(2305.6f, -60f);  // The long dive
            t.Turn(100f, -113f, -64f, -20f);  // Steep banked hairpin on the sea floor
            t.Straight(361.5f, -66f);
            t.Turn(230f, 88f, -66f, 10f);
            t.Straight(170f, -66f);
            t.Loop(75f, 78f);  // The loop
            t.Straight(200f, -66f);
            t.Turn(320f, -42f, -66f, -10f);  // One huge left with four apexes, about 170 degrees in all
            t.Turn(220f, -50f, -66f, -14f);
            t.Turn(345f, -30f, -66f, -10f);
            t.Turn(220f, -49f, -66f, -14f);
            t.Straight(230f, -63f);
            t.Turn(170f, 90f, -62f, 10f);  // The trench: out along one wall and back along the other
            t.Straight(380f, -60f);
            t.Turn(130f, -180f, -58f, -14f);
            t.Straight(380f, -56f);
            t.Turn(170f, 90f, -54f, 10f);
            t.Straight(230f, -52f);
            t.Turn(240f, -28f, -58f, -6f);
            t.Turn(220f, 56f, -34f, 8f);
            t.Turn(300f, -30f, -14f, -6f);
            t.Straight(440f, -4f);  // Chicane, then the line
            t.Turn(110f, 72f, -3f);
            t.Turn(110f, -72f, -2f);
            t.Straight(100f, 0f);
            return t.Finish(200f).Pads(
                860f, 7f,  1380f, -9f,  1380f, 3f,  1900f, 19f,  1900f, 7f,  2400f, 9f,  2400f, -3f,
                2840f, 10f,  2840f, -2f,  4020f, 6f,  4020f, -6f,  4680f, -11f,  4680f, 1f,  5300f, 20f,
                5300f, 8f,  6280f, -8f,  6280f, 4f,  7580f, 0f,  7580f, 12f,  8280f, -13f,  9100f, -16f,
                9100f, -4f);
        }

        /// Stop and go. After Montreal: hard braking, a hairpin that feeds the longest straight, a last chicane against the wall.
        public static Track Warehouse()
        {
            var t = new Track();
            t.Straight(1599.6f, 0f);  // Start straight
            t.Turn(110f, -58f, 0f);  // First chicane
            t.Turn(110f, 78f, 0f);
            t.Straight(120f, 2f);
            t.Turn(145f, 108f, 6f, 8f);  // Square corners between the racks
            t.Straight(560f, 10f);
            t.Turn(110f, -89f, 12f, -6f);
            t.Straight(170f, 14f);
            t.Turn(115f, 91f, 16f, 8f);
            t.Straight(420f, 18f);
            t.Turn(130f, -90f, 18f, -6f);  // The loading bays: out round the hall and back
            t.Straight(200f, 17f);
            t.Turn(120f, 90f, 16f, 6f);
            t.Straight(300f, 15f);
            t.Turn(120f, 90f, 15f, 6f);
            t.Straight(200f, 16f);
            t.Turn(130f, -90f, 17f, -6f);
            t.Straight(420f, 18f);
            t.Turn(130f, 72f, 18f, 6f);  // Right, left, then the hairpin
            t.Turn(145f, -72f, 14f, -6f);
            t.Straight(190f, 10f);
            t.Turn(80f, 126f, 8f, 14f);
            t.Straight(760f, 3f);  // The long aisle
            t.Turn(115f, 90f, 3f, 8f);  // The stacks: down one aisle, round a hairpin and back up the next
            t.Straight(480f, 3f);
            t.Turn(100f, -180f, 4f, -10f);
            t.Straight(480f, 5f);
            t.Turn(115f, 90f, 2f, 8f);
            t.Straight(862.7f, 1f);
            t.Turn(110f, 86f, 0f);  // Last chicane, tight to the wall
            t.Turn(110f, -72f, 0f);
            t.Straight(100f, 0f);
            t.Turn(155f, 90f, 0f, 10f);  // Last corner
            return t.Finish(250f).Pads(
                640f, 10f,  640f, -2f,  1080f, 18f,  1080f, 6f,  2060f, -2f,  2060f, 10f,  3140f, 0f,
                3140f, 12f,  3740f, -4f,  5040f, 3f,  5040f, -9f,  6260f, -19f,  6260f, -7f,  7080f, 1f,
                7080f, -11f,  7860f, 2f,  7860f, -10f,  8520f, -8f,  8520f, 4f,  9020f, -20f,  9020f, -8f,
                10000f, -7f,  10000f, 5f);
        }

        /// Long and very fast. After Spa (hairpin, steep climb, long straight) and Silverstone (five quick bends in a row).
        public static Track Satoyama()
        {
            var t = new Track { pen = new Vector3(0f, 20f, 0f) };
            t.Straight(960.2f, 20f);  // Start straight
            t.Turn(85f, 120f, 18f, 6f);  // Hairpin
            t.Straight(470f, 2f);  // Downhill
            t.Turn(240f, -35f, 4f, -6f);  // Left, right, left straight up the hill
            t.Turn(205f, 52f, 22f, 10f);
            t.Turn(275f, -47f, 44f, -6f);
            t.Straight(1970f, 58f);  // Ridge straight
            t.Turn(150f, 77f, 58f, 8f);  // Right, left, right at the top
            t.Turn(135f, -72f, 56f, -8f);
            t.Turn(180f, 65f, 54f, 8f);
            t.Straight(240f, 48f);
            t.Turn(140f, 163f, 38f, 12f);  // Long downhill right
            t.Straight(380f, 28f);
            t.Turn(275f, -69f, 22f, -12f);  // Double left, very fast
            t.Straight(80f, 20f);
            t.Turn(240f, -63f, 16f, -12f);
            t.Straight(290f, 12f);
            t.Turn(265f, 51f, 12f, 8f);  // Five quick bends across the rice fields, opening up at the end
            t.Turn(210f, -56f, 12f, -8f);
            t.Turn(195f, 78f, 12f, 8f);
            t.Turn(195f, -58f, 12f, -8f);
            t.Turn(300f, 42f, 12f, 6f);
            t.Straight(180f, 10f);
            t.Turn(170f, -70f, 11f, -8f);  // Round the village: left, right, right, left
            t.Straight(110f, 13f);
            t.Turn(150f, 75f, 14f, 8f);
            t.Turn(150f, 70f, 14f, 8f);
            t.Straight(327.7f, 12f);
            t.Turn(170f, -75f, 10f, -8f);
            t.Straight(103f, 10f);
            t.Turn(380f, 111f, 12f, 12f);  // Flat-out right
            t.Straight(550f, 16f);
            t.Turn(110f, -71f, 18f);  // Last chicane
            t.Turn(110f, 72f, 20f);
            return t.Finish(300f).Pads(
                880f, -6f,  880f, 6f,  2420f, 19f,  2420f, 7f,  2880f, 1f,  2880f, -11f,  3500f, -20f,
                3500f, -8f,  5100f, -6f,  5100f, 6f,  6100f, -5f,  6100f, 7f,  6660f, -17f,  7140f, -17f,
                8400f, 3f,  8400f, -9f,  8940f, 2f,  8940f, -10f,  9880f, 4f,  9880f, -8f,  10700f, -14f,
                10700f, -2f);
        }

        // The pen that draws a layout: where it is and where it points (radians, 0 = north).
        Vector3 pen;
        float heading;
        const float NodeGap = 20f;

        /// Heights are the height at the end of the piece.
        void Straight(float length, float toHeight)
        {
            Vector3 a = pen, dir = new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));
            int n = Mathf.Max(1, Mathf.RoundToInt(length / NodeGap));
            for (int i = 1; i <= n; i++)
            {
                float u = (float)i / n;
                pen = a + dir * (length * u);
                pen.y = Mathf.SmoothStep(a.y, toHeight, u);
                Add(pen.x, pen.y, pen.z);
            }
        }

        /// degrees: + = right. bank leans into a right turn, as in Add.
        void Turn(float radius, float degrees, float toHeight, float bank = 0f)
        {
            float d = degrees * Mathf.Deg2Rad, side = Mathf.Sign(degrees), y = pen.y, h = heading;
            int n = Mathf.Max(2, Mathf.RoundToInt(radius * Mathf.Abs(d) / NodeGap));
            Vector3 centre = pen + new Vector3(Mathf.Cos(h), 0f, -Mathf.Sin(h)) * (radius * side);
            for (int i = 1; i <= n; i++)
            {
                float u = (float)i / n, a = h + d * u;
                pen = centre - new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)) * (radius * side);
                pen.y = Mathf.SmoothStep(y, toHeight, u);
                Add(pen.x, pen.y, pen.z, bank);
            }
            heading = h + d;
        }

        void Loop(float radius, float shift)
        {
            nodes.RemoveAt(nodes.Count - 1); // the loop starts with a node in the same place
            Vector3 side = new Vector3(Mathf.Cos(heading), 0f, -Mathf.Sin(heading)) * shift;
            AddLoop(pen, new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading)), side, radius);
            pen += side;
        }

        /// Builds the ribbon with the start line some metres into the first straight.
        Track Finish(float startLine)
        {
            int skip = Mathf.RoundToInt(startLine / NodeGap);
            nodes.AddRange(nodes.GetRange(0, skip));
            nodes.RemoveRange(0, skip);
            Build();
            return this;
        }

        /// Boost pads: metres from the start line, then metres right of the middle, pad after pad.
        /// The places come from Editor/PadLab.cs, which drives a lap for every possible place. The rules:
        /// where the car leaves a corner or runs on a straight, never just before braking or in a bend;
        /// one pad on the racing line and one beside it for a car that wants to pass; quiet road between them.
        Track Pads(params float[] at)
        {
            for (int i = 0; i < at.Length; i += 2) pads.Add(new BoostPad(at[i], at[i + 1]));
            return this;
        }
    }
}
