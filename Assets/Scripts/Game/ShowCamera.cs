using UnityEngine;

namespace HoverRacer
{
    /// Film-style camera for the title screen. It cuts between shots while the car drives itself.
    public class ShowCamera
    {
        readonly Track track;
        int shot = -1;
        float clock, length, postS, postSide;

        public ShowCamera(Track track) { this.track = track; }

        /// Returns true on a frame where the picture jumps to a new shot.
        public bool Drive(Camera cam, float s, float x, float h, float dt)
        {
            clock += dt;
            bool cut = shot < 0 || clock > length || (shot == 1 && Ahead(postS, s) < -45f);
            if (cut)
            {
                shot = (shot + 1) % 5;
                if (shot == 1 && !Straight(s)) shot = 2; // a bend would hide the car from the roadside
                clock = 0f;
                length = shot == 1 ? 9f : 6.5f;
                if (shot == 1)
                {
                    // A camera standing beside the road, just ahead of the car
                    postS = s + 230f;
                    postSide = Random.value < 0.5f ? -1f : 1f;
                }
            }

            TrackFrame f = track.Sample(s);
            Vector3 car = f.pos + f.right * x + f.up * (h - 0.3f);
            Vector3 pos, aim = car;
            float fov;
            Vector3 up = f.up;
            if (shot == 0) // low and close behind
            {
                TrackFrame b = track.Sample(s - 6.2f);
                pos = b.pos + b.right * (x + Mathf.Sin(clock * 0.5f) * 1.6f) + b.up * (h + 0.35f);
                TrackFrame a = track.Sample(s + 14f);
                aim = a.pos + a.right * x + a.up * 1.6f;
                fov = 78f;
            }
            else if (shot == 1)
            {
                TrackFrame p = track.Sample(postS);
                pos = p.pos + p.right * (postSide * 27f) + p.up * 2.8f;
                up = p.up;
                fov = Mathf.Clamp(5200f / Mathf.Max(20f, (car - pos).magnitude) * 0.35f, 16f, 62f);
            }
            else if (shot == 2) // slow circle round the car
            {
                float a = 2.5f + clock * 0.42f;
                pos = car + f.right * (Mathf.Sin(a) * 7.2f) + f.forward * (Mathf.Cos(a) * 7.2f) + f.up * (1.1f + clock * 0.12f);
                fov = 48f;
            }
            else if (shot == 3) // in front, looking back
            {
                TrackFrame a = track.Sample(s + 8.5f);
                pos = a.pos + a.right * (x + 2.6f - clock * 0.7f) + a.up * (h + 0.1f);
                fov = 56f;
            }
            else // high chase
            {
                TrackFrame b = track.Sample(s - 24f);
                pos = b.pos + b.right * x * 0.5f + b.up * 9.5f;
                TrackFrame a = track.Sample(s + 30f);
                aim = a.pos;
                fov = 64f;
            }

            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(aim - pos, up);
            cam.fieldOfView = fov;
            return cut;
        }

        bool Straight(float s)
        {
            for (float d = 0f; d < 330f; d += 15f)
            {
                TrackFrame f = track.Sample(s + d);
                if (Mathf.Abs(f.curve) > 0.0022f || Mathf.Abs(f.lift) > 0.0015f || f.up.y < 0.8f) return false;
            }
            return true;
        }

        public void Reset() { shot = -1; clock = 0f; }

        float Ahead(float a, float b) { return Mathf.Repeat(a - b + track.Length * 0.5f, track.Length) - track.Length * 0.5f; }
    }
}
