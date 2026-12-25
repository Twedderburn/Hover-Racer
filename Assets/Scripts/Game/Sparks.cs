using UnityEngine;
using UnityEngine.Rendering;

namespace HoverRacer
{
    /// Sparks and a short flash where a car hits a wall or another car.
    public class Sparks : MonoBehaviour
    {
        const int Count = 360;
        public Material material;
        Mesh streak;
        Light flash;
        float power;
        int next, alive;
        readonly Vector3[] place = new Vector3[Count], speed = new Vector3[Count], up = new Vector3[Count];
        readonly float[] left = new float[Count];
        readonly Matrix4x4[] all = new Matrix4x4[Count];

        void Awake()
        {
            // Two crossed blades, 1 m long, seen from every side
            streak = new Mesh { name = "Spark" };
            streak.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f),
                new Vector3(0f, -0.5f, -0.5f), new Vector3(0f, -0.5f, 0.5f), new Vector3(0f, 0.5f, 0.5f), new Vector3(0f, 0.5f, -0.5f)
            };
            streak.uv = new Vector2[8];
            streak.triangles = new[] { 0, 1, 2, 0, 2, 3, 2, 1, 0, 3, 2, 0, 4, 5, 6, 4, 6, 7, 6, 5, 4, 7, 6, 4 };
            streak.RecalculateNormals(); streak.RecalculateTangents(); streak.RecalculateBounds();
            flash = NightLook.MakeLight(LightType.Point, new Color(1f, 0.62f, 0.28f), 1f, 16f, transform);
            flash.enabled = false;
        }

        /// at: the point of contact. away: from the wall towards the car. strength: 0 to 1.
        public void Burst(TrackFrame f, Vector3 at, Vector3 away, float carSpeed, float strength, bool light)
        {
            int n = Mathf.RoundToInt(Mathf.Lerp(3f, 70f, strength));
            for (int i = 0; i < n; i++)
            {
                next = (next + 1) % Count;
                place[next] = at + Random.insideUnitSphere * 0.25f;
                speed[next] = f.forward * (carSpeed * Random.Range(0.35f, 0.95f)) + away * Random.Range(1f, 5f + 11f * strength)
                    + f.up * Random.Range(0f, 4f + 8f * strength) + Random.insideUnitSphere * 3f;
                up[next] = f.up;
                left[next] = Random.Range(0.18f, 0.45f + 0.35f * strength);
            }
            if (!light) return;
            flash.gameObject.SetActive(true); // a new course switches all older lights off
            power = Mathf.Max(power, strength);
            flash.transform.position = at + away * 1.2f + f.up * 0.5f;
        }

        public void Clear() { for (int i = 0; i < Count; i++) left[i] = 0f; power = 0f; flash.enabled = false; }

        /// Runs only while the race runs, so a pause freezes the sparks.
        public void Step(float dt)
        {
            for (int i = 0; i < Count; i++)
            {
                if (left[i] <= 0f) continue;
                left[i] -= dt;
                speed[i] -= up[i] * (20f * dt);
                place[i] += speed[i] * dt;
            }
            power = Mathf.MoveTowards(power, 0f, dt * 7f);
            flash.enabled = power > 0.01f;
            flash.intensity = 26000f * power * power;
        }

        void LateUpdate()
        {
            alive = 0;
            for (int i = 0; i < Count; i++)
            {
                if (left[i] <= 0f || speed[i].sqrMagnitude < 0.01f) continue;
                float wide = 0.07f * Mathf.Clamp01(left[i] * 5f);
                all[alive++] = Matrix4x4.TRS(place[i], Quaternion.LookRotation(speed[i], up[i]), new Vector3(wide, wide, Mathf.Clamp(speed[i].magnitude * 0.016f, 0.15f, 1.6f)));
            }
            if (alive == 0 || material == null) return;
            var rp = new RenderParams(material) { worldBounds = new Bounds(place[next], Vector3.one * 400f), shadowCastingMode = ShadowCastingMode.Off };
            Graphics.RenderMeshInstanced(rp, streak, 0, all, alive);
        }
    }
}
