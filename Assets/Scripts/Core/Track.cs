using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    public struct TrackFrame
    {
        public Vector3 pos, forward, right, up;
        /// Turn that the driver has to steer, in rad/m. Positive = right.
        /// Banked turns and loops carry the craft round, so they read close to zero.
        public float curve;
        /// Bend towards the craft's roof, in rad/m (loops, dips, wall rides).
        public float lift;
    }

    public struct BoostPad
    {
        public float s, x;
        public const float Length = 14f, HalfWidth = 3f;
        public BoostPad(float s, float x) { this.s = s; this.x = x; }
    }

    /// The circuit: a closed ribbon with a position and an "up" at every point.
    public partial class Track
    {
        public const float HalfWidth = 32f;
        const float Step = 2f;

        public float Length { get; private set; }
        public int Count { get { return frames.Length; } }
        public TrackFrame Raw(int i) { return frames[Wrap(i, frames.Length)]; }
        public readonly List<BoostPad> pads = new List<BoostPad>();

        TrackFrame[] frames;
        float spacing;

        struct Node
        {
            public Vector3 pos, up; public float bank; public bool fixedUp;
        }

        readonly List<Node> nodes = new List<Node>();

        void Add(float x, float y, float z, float bank = 0f)
        {
            nodes.Add(new Node { pos = new Vector3(x, y, z), bank = bank });
        }

        /// A full vertical loop. It moves sideways as it climbs so the exit clears the entry.
        void AddLoop(Vector3 entry, Vector3 heading, Vector3 shift, float radius)
        {
            const int n = 16;
            for (int i = 0; i <= n; i++)
            {
                float a = 2f * Mathf.PI * i / n;
                Vector3 p = entry + heading * (radius * Mathf.Sin(a))
                          + Vector3.up * (radius * (1f - Mathf.Cos(a)))
                          + shift * ((float)i / n);
                Vector3 up = heading * -Mathf.Sin(a) + Vector3.up * Mathf.Cos(a);
                nodes.Add(new Node { pos = p, up = up, fixedUp = true });
            }
        }

        void Build()
        {
            int n = nodes.Count;
            // Turn bank angles into up directions.
            for (int i = 0; i < n; i++)
            {
                Node a = nodes[i];
                if (a.fixedUp) continue;
                Vector3 f = (nodes[Wrap(i + 1, n)].pos - nodes[Wrap(i - 1, n)].pos).normalized;
                Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
                Vector3 u = Vector3.Cross(f, r);
                float b = a.bank * Mathf.Deg2Rad;
                a.up = u * Mathf.Cos(b) + r * Mathf.Sin(b);
                nodes[i] = a;
            }

            // Dense curve through the nodes.
            var pts = new List<Vector3>();
            var ups = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = nodes[Wrap(i - 1, n)].pos, p1 = nodes[i].pos;
                Vector3 p2 = nodes[Wrap(i + 1, n)].pos, p3 = nodes[Wrap(i + 2, n)].pos;
                int steps = Mathf.Max(8, Mathf.CeilToInt((p2 - p1).magnitude));
                for (int k = 0; k < steps; k++)
                {
                    float u = (float)k / steps;
                    pts.Add(Centripetal(p0, p1, p2, p3, u));
                    float e = u * u * (3f - 2f * u);
                    ups.Add(nodes[i].up * (1f - e) + nodes[Wrap(i + 1, n)].up * e);
                }
            }

            Resample(ref pts, ref ups);
            pts = Smooth(pts, 14);
            ups = Smooth(ups, 10);
            Resample(ref pts, ref ups);

            int m = pts.Count;
            frames = new TrackFrame[m];
            Length = 0f;
            for (int i = 0; i < m; i++) Length += (pts[Wrap(i + 1, m)] - pts[i]).magnitude;
            spacing = Length / m;
            for (int i = 0; i < m; i++)
            {
                TrackFrame f;
                f.pos = pts[i];
                f.forward = (pts[Wrap(i + 1, m)] - pts[Wrap(i - 1, m)]).normalized;
                f.right = Vector3.Cross(ups[i], f.forward).normalized;
                f.up = Vector3.Cross(f.forward, f.right);
                f.curve = 0f; f.lift = 0f;
                frames[i] = f;
            }
            for (int i = 0; i < m; i++)
            {
                Vector3 d = (frames[Wrap(i + 1, m)].forward - frames[Wrap(i - 1, m)].forward) / (2f * spacing);
                frames[i].curve = Vector3.Dot(d, frames[i].right);
                frames[i].lift = Vector3.Dot(d, frames[i].up);
            }
        }

        RacingLine line;
        /// The fast way round, worked out the first time it is needed.
        public RacingLine Line { get { return line ?? (line = new RacingLine(this)); } }

        public TrackFrame Sample(float s)
        {
            float t = Mathf.Repeat(s, Length) / spacing;
            int i = Mathf.FloorToInt(t);
            float u = t - i;
            TrackFrame a = frames[Wrap(i, frames.Length)], b = frames[Wrap(i + 1, frames.Length)], f;
            f.pos = a.pos * (1f - u) + b.pos * u;
            f.forward = (a.forward * (1f - u) + b.forward * u).normalized;
            f.right = Vector3.Cross(a.up * (1f - u) + b.up * u, f.forward).normalized;
            f.up = Vector3.Cross(f.forward, f.right);
            f.curve = a.curve * (1f - u) + b.curve * u;
            f.lift = a.lift * (1f - u) + b.lift * u;
            return f;
        }

        public bool OnPad(float s, float x)
        {
            float w = Mathf.Repeat(s, Length);
            for (int i = 0; i < pads.Count; i++)
            {
                if (Mathf.Abs(w - pads[i].s) < BoostPad.Length * 0.5f + 1f &&
                    Mathf.Abs(x - pads[i].x) < BoostPad.HalfWidth + 1.2f) return true;
            }
            return false;
        }

        static int Wrap(int i, int n) { return ((i % n) + n) % n; }

        static Vector3 Centripetal(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u)
        {
            float t0 = 0f;
            float t1 = t0 + Mathf.Sqrt((p1 - p0).magnitude);
            float t2 = t1 + Mathf.Sqrt((p2 - p1).magnitude);
            float t3 = t2 + Mathf.Sqrt((p3 - p2).magnitude);
            float t = t1 + (t2 - t1) * u;
            Vector3 a1 = p0 * ((t1 - t) / (t1 - t0)) + p1 * ((t - t0) / (t1 - t0));
            Vector3 a2 = p1 * ((t2 - t) / (t2 - t1)) + p2 * ((t - t1) / (t2 - t1));
            Vector3 a3 = p2 * ((t3 - t) / (t3 - t2)) + p3 * ((t - t2) / (t3 - t2));
            Vector3 b1 = a1 * ((t2 - t) / (t2 - t0)) + a2 * ((t - t0) / (t2 - t0));
            Vector3 b2 = a2 * ((t3 - t) / (t3 - t1)) + a3 * ((t - t1) / (t3 - t1));
            return b1 * ((t2 - t) / (t2 - t1)) + b2 * ((t - t1) / (t2 - t1));
        }

        static void Resample(ref List<Vector3> pts, ref List<Vector3> ups)
        {
            int n = pts.Count;
            float total = 0f;
            for (int i = 0; i < n; i++) total += (pts[Wrap(i + 1, n)] - pts[i]).magnitude;
            int m = Mathf.RoundToInt(total / Step);
            float gap = total / m, walked = 0f;
            var p2 = new List<Vector3>(m);
            var u2 = new List<Vector3>(m);
            int k = 0;
            for (int i = 0; i < n && k < m; i++)
            {
                Vector3 a = pts[i], b = pts[Wrap(i + 1, n)];
                float len = (b - a).magnitude;
                while (k < m && k * gap <= walked + len)
                {
                    float u = len > 0f ? (k * gap - walked) / len : 0f;
                    p2.Add(a * (1f - u) + b * u);
                    u2.Add((ups[i] * (1f - u) + ups[Wrap(i + 1, n)] * u).normalized);
                    k++;
                }
                walked += len;
            }
            pts = p2; ups = u2;
        }

        /// Gaussian blur along the ribbon, so corners ease in instead of snapping.
        static List<Vector3> Smooth(List<Vector3> v, int sigma)
        {
            int n = v.Count, r = sigma * 3;
            var o = new List<Vector3>(n);
            for (int i = 0; i < n; i++)
            {
                Vector3 sum = Vector3.zero; float w = 0f;
                for (int k = -r; k <= r; k++)
                {
                    float g = Mathf.Exp(-0.5f * k * k / (float)(sigma * sigma));
                    sum += v[Wrap(i + k, n)] * g; w += g;
                }
                o.Add(sum / w);
            }
            return o;
        }
    }
}
