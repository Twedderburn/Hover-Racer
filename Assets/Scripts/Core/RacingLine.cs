using UnityEngine;

namespace HoverRacer
{
    /// The smoothest path round a lap: wide in, close to the inside of the corner, wide out.
    public class RacingLine
    {
        const float Gap = 12f, Edge = 20f;
        readonly float[] x, slope, curve;
        readonly float length;

        public RacingLine(Track track)
        {
            length = track.Length;
            int n = Mathf.RoundToInt(length / Gap);
            var pos = new Vector3[n]; var right = new Vector3[n]; var p = new Vector3[n];
            x = new float[n]; slope = new float[n]; curve = new float[n];
            for (int i = 0; i < n; i++) { TrackFrame f = track.Sample(i * length / n); pos[i] = f.pos; right[i] = f.right; }
            // Straighten the path again and again, first in big steps, then in small ones
            foreach (int step in new[] { 8, 4, 2, 1 })
                for (int round = 0; round < 500; round++)
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 bend = At(pos, right, i - 2 * step) + At(pos, right, i + 2 * step) - 4f * (At(pos, right, i - step) + At(pos, right, i + step)) + 6f * At(pos, right, i);
                        x[i] = Mathf.Clamp(x[i] - Vector3.Dot(bend, right[i]) / 6f, -Edge, Edge);
                    }
            for (int round = 0; round < 6; round++)
            {
                var soft = new float[n];
                for (int i = 0; i < n; i++) soft[i] = (x[W(i - 1)] + 2f * x[i] + x[W(i + 1)]) * 0.25f;
                soft.CopyTo(x, 0);
            }
            for (int i = 0; i < n; i++) p[i] = pos[i] + right[i] * x[i];
            float gap = length / n;
            for (int i = 0; i < n; i++)
            {
                slope[i] = (x[W(i + 1)] - x[W(i - 1)]) / (2f * gap);
                Vector3 a = p[i] - p[W(i - 1)], b = p[W(i + 1)] - p[i];
                curve[i] = Vector3.Dot(b.normalized - a.normalized, right[i]) / ((a.magnitude + b.magnitude) * 0.5f);
            }
        }

        int W(int i) { int n = x.Length; return ((i % n) + n) % n; }
        Vector3 At(Vector3[] pos, Vector3[] right, int i) { i = W(i); return pos[i] + right[i] * x[i]; }

        float Read(float[] v, float s)
        {
            float t = Mathf.Repeat(s, length) / length * v.Length;
            int i = (int)t;
            return Mathf.Lerp(v[W(i)], v[W(i + 1)], t - i);
        }

        public float X(float s) { return Read(x, s); }
        public float Slope(float s) { return Read(slope, s); }
        /// Real bend of the path, 1/m, + = right.
        public float Curve(float s) { return Read(curve, s); }
    }
}
