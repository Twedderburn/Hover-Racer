using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// Everything about the landmarks that moves: wheels, trains, balloons, smoke and the pictures on the giant screens. Only for the eye; nothing here touches the race.
    public class LandmarkLife : MonoBehaviour
    {
        class Turning { public Transform t; public Quaternion rest; public Vector3 axis; public float speed, start; }
        class Riding { public Transform t; public Vector3 a, b; public float speed, start; }
        class Floating { public Transform t; public Vector3 rest; public float high, wide, speed, start; public bool pulse; public Vector3 size; }
        class Plume { public Transform[] puffs; public Transform from; public Vector3 at, drift; public Vector3[] born; public float[] age; public float life, small, big; }

        readonly List<Turning> turning = new List<Turning>();
        readonly List<Riding> riding = new List<Riding>();
        readonly List<Floating> floating = new List<Floating>();
        readonly List<Plume> plumes = new List<Plume>();
        Material screens;

        /// Turns round one of its own axes, in degrees a second.
        public void Spin(Transform t, Vector3 axis, float speed, float start = 0f) { turning.Add(new Turning { t = t, rest = t.localRotation, axis = axis, speed = speed, start = start }); }

        /// Rides from a to b again and again, in metres a second. behind: how far it hangs behind the first car.
        public void Ride(Transform t, Vector3 a, Vector3 b, float speed, float behind) { riding.Add(new Riding { t = t, a = a, b = b, speed = speed, start = -behind }); }

        public void Float(Transform t, float high, float wide, float speed, float start, bool pulse = false) { floating.Add(new Floating { t = t, rest = t.localPosition, high = high, wide = wide, speed = speed, start = start, pulse = pulse, size = t.localScale }); }

        /// Smoke: the puffs leave one after the other, grow and shrink away. With a transform the smoke comes from something that moves.
        public void Smoke(Transform[] puffs, Transform from, Vector3 at, Vector3 drift, float life, float small, float big)
        {
            var p = new Plume { puffs = puffs, from = from, at = at, drift = drift, life = life, small = small, big = big, born = new Vector3[puffs.Length], age = new float[puffs.Length] };
            for (int i = 0; i < puffs.Length; i++) { p.age[i] = life * i / puffs.Length; p.born[i] = Mouth(p); puffs[i].localRotation = Quaternion.Euler(i * 77f, i * 131f, 0f); }
            plumes.Add(p);
        }

        public void Screens(Material m) { screens = m; }

        static Vector3 Mouth(Plume p) { return p.from != null ? p.from.localPosition + p.from.localRotation * Vector3.Scale(p.at, p.from.localScale) : p.at; }

        void Update()
        {
            float now = Time.time;
            foreach (Turning q in turning) q.t.localRotation = q.rest * Quaternion.AngleAxis(q.start + (now * q.speed) % 360f, q.axis);
            foreach (Riding q in riding)
            {
                float length = (q.b - q.a).magnitude;
                q.t.localPosition = Vector3.Lerp(q.a, q.b, Mathf.Repeat(now * q.speed + q.start, length) / length);
            }
            foreach (Floating q in floating)
            {
                float w = now * q.speed + q.start;
                q.t.localPosition = q.rest + new Vector3(Mathf.Sin(w * 0.37f) * q.wide, Mathf.Sin(w) * q.high, Mathf.Cos(w * 0.29f) * q.wide);
                if (q.pulse) { float s = Mathf.Sin(w * 2f) * 0.07f; q.t.localScale = new Vector3(q.size.x * (1f + s), q.size.y * (1f - s), q.size.z * (1f + s)); }
            }
            foreach (Plume p in plumes)
                for (int i = 0; i < p.puffs.Length; i++)
                {
                    p.age[i] += Time.deltaTime;
                    if (p.age[i] > p.life) { p.age[i] %= p.life; p.born[i] = Mouth(p); }
                    float t = p.age[i] / p.life;
                    p.puffs[i].localPosition = p.born[i] + p.drift * (p.life * (t - 0.25f * t * t)) + new Vector3(Mathf.Sin(i * 2.4f + t * 4f), 0f, Mathf.Cos(i * 1.7f + t * 3f)) * (p.big * 0.35f * t);
                    p.puffs[i].localScale = Vector3.one * (Mathf.Lerp(p.small, p.big, Mathf.Sqrt(t)) * Mathf.Clamp01((1f - t) * 4f));
                }
            if (screens != null)
            {
                // A new picture every four seconds, pushed in from the side
                float step = now / 4f, slide = Mathf.Floor(step) + Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((step % 1f) * 6f));
                var offset = new Vector2(slide * 0.25f % 1f, 0f);
                screens.SetTextureOffset("_BaseColorMap", offset); screens.SetTextureOffset("_EmissiveColorMap", offset);
            }
        }
    }

    /// The parts of Shibuya's landmarks that need the track: the cables of the bridge and the overhead train.
    public static class CityLife
    {
        const float TrainAt = 7900f, Over = 24f, From = -285f, To = 205f;
        static int cars;

        static Vector3 Level(Vector3 v) { v.y = 0f; return v.normalized; }

        static void Bar(string name, Vector3 a, Vector3 b, float thick, Material m, Transform root) { TrackView.Box(name, (a + b) * 0.5f, Quaternion.LookRotation(b - a), new Vector3(thick, thick, (b - a).magnitude + thick * 0.5f), m, root); }

        static Vector3 OnLine(Track track, float x) { TrackFrame f = track.Sample(TrainAt); return f.pos + Level(f.right) * x + Vector3.up * Over; }

        public static void Plan(Track track, Mats mats, Transform root, List<Placement> items)
        {
            cars = 0;
            // The cables hang from the top of both towers and come down to the road at the ends
            Material cable = mats.Named("LmTowerWhite"), hanger = mats.Named("Neon_Cyan"), lamp = mats.Named("Neon_White");
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 last = Vector3.zero;
                for (int i = 0; i <= 40; i++)
                {
                    float s = 4600f + i * 14f, off = s < 4740f ? (s - 4600f) / 140f : s > 5020f ? (5160f - s) / 140f : 0f;
                    float mid = (s - 4880f) / 140f, high = s >= 4740f && s <= 5020f ? 9f + 52f * mid * mid : 2f + 59f * off * off;
                    TrackFrame f = track.Sample(s);
                    Vector3 foot = f.pos + f.right * (side * 42.5f), p = foot + f.up * high;
                    if (i > 0) Bar("Cable", last, p, 0.9f, cable, root);
                    if (i % 2 == 1 && high > 4f) Bar("Hanger", foot, p, 0.28f, hanger, root);
                    TrackView.Box("Cable lamp", p + Vector3.up * 0.8f, Quaternion.identity, Vector3.one * 1.1f, lamp, root);
                    last = p;
                }
            }

            TrackFrame t = track.Sample(TrainAt);
            Vector3 along = Level(t.right);
            Material concrete = mats.Named("Concrete");
            Bar("Train beam", OnLine(track, From) + Vector3.down * 1.6f, OnLine(track, To) + Vector3.down * 1.6f, 2.4f, concrete, root);
            Bar("Train light", OnLine(track, From) + Vector3.down * 3f, OnLine(track, To) + Vector3.down * 3f, 0.5f, mats.Named("Neon_Cyan"), root);
            for (float x = From + 40f; x < To - 20f; x += 42f)
            {
                float at = Mathf.Abs(x) < 46f ? 46f * Mathf.Sign(x) : x;
                Vector3 top = OnLine(track, at) + Vector3.down * 2.8f, foot = top; foot.y = CityPlan.GroundY;
                TrackView.Box("Train post", (top + foot) * 0.5f, Quaternion.LookRotation(along), new Vector3(3f, top.y - foot.y, 3f), concrete, root);
            }
            var one = Vector3.one;
            items.Add(new Placement { piece = "SkyStation", pos = OnLine(track, From), forward = along, up = Vector3.up, scale = one });
            items.Add(new Placement { piece = "SkyStation", pos = OnLine(track, To), forward = along, up = Vector3.up, scale = one });
            for (int i = 0; i < 15; i++) items.Add(new Placement { piece = "SkyCar", pos = OnLine(track, From), forward = along, up = Vector3.up, scale = one * 0.92f });
        }

        public static void Ride(Track track, LandmarkLife life, Transform car) { life.Ride(car, OnLine(track, From), OnLine(track, To), 34f, 18.2f * (cars % 5) + (cars++ / 5) * (To - From) / 3f); } // three trains of five cars
    }
}
