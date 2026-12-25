using UnityEngine;
using UnityEngine.Rendering;

namespace HoverRacer
{
    /// The hover car (Resources/Car/Car.fbx) with jets and airbrake flaps added in code.
    public class CraftView
    {
        readonly CarBody kind;
        readonly Renderer[] jetSkins = new Renderer[2];
        readonly Material calm, burn;
        readonly Transform root, body, flapLeft, flapRight;
        readonly Transform[] jets = new Transform[2];
        readonly Track track;
        float roll, pitch, flame;

        public Transform Root { get { return root; } }

        /// For the motion blur: all parts of the car, and the way back to where it was one frame ago.
        public Renderer[] Skins { get; private set; }
        public Matrix4x4 Back { get { return placed == Time.frameCount ? was * now.inverse : Matrix4x4.identity; } }
        Matrix4x4 now, was;
        int placed = -1;

        public CraftView(string name, Track track, Mats mats, CarBody kind, bool ghost, Transform parent, Material paint = null)
        {
            this.kind = kind;
            if (paint == null) paint = mats.car;
            calm = ghost ? mats.ghost : mats.engine;
            burn = ghost ? mats.ghost : mats.nitro;
            this.track = track;
            root = new GameObject(name).transform;
            root.SetParent(parent, false);
            body = new GameObject("Body").transform;
            body.SetParent(root, false);
            body.localPosition = new Vector3(0f, -0.35f, 0f); // sit lower over the road

            var model = Resources.Load<GameObject>("Car/" + kind.id);
            if (model == null) Placeholder(ghost ? mats.ghost : paint);
            else
                foreach (MeshFilter f in model.GetComponentsInChildren<MeshFilter>(true))
                {
                    var g = new GameObject(f.name);
                    g.transform.SetParent(body, false);
                    g.transform.localPosition = f.transform.localPosition;
                    g.transform.localRotation = f.transform.localRotation;
                    g.transform.localScale = f.transform.localScale;
                    g.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
                    var r = g.AddComponent<MeshRenderer>();
                    r.sharedMaterial = ghost ? mats.ghost : paint;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }

            Material carbon = ghost ? mats.ghost : mats.flap;
            flapLeft = Flap("Left airbrake", -kind.flapX, carbon);
            flapRight = Flap("Right airbrake", kind.flapX, carbon);
            for (int i = 0; i < 2; i++)
            {
                GameObject j = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(j.GetComponent<Collider>());
                j.name = "Jet";
                j.transform.SetParent(body, false);
                var r = j.GetComponent<Renderer>();
                r.sharedMaterial = calm;
                jetSkins[i] = r;
                r.shadowCastingMode = ShadowCastingMode.Off;
                jets[i] = j.transform;
            }
            Skins = root.GetComponentsInChildren<Renderer>(true);
            CityBlur.Cars.Add(this);
        }

        /// Plain boxes, only used while the model is missing.
        void Placeholder(Material m)
        {
            TrackView.Box("Hull", new Vector3(0f, 0f, 0f), Quaternion.identity, new Vector3(1.8f, 0.5f, 4.6f), m, body);
            TrackView.Box("Cabin", new Vector3(0f, 0.4f, -0.3f), Quaternion.identity, new Vector3(1.3f, 0.45f, 1.9f), m, body);
        }

        Transform Flap(string name, float x, Material m)
        {
            // The hinge is at the front edge, so the flap swings up at the back
            Transform hinge = new GameObject(name).transform;
            hinge.SetParent(body, false);
            hinge.localPosition = new Vector3(x, kind.flapY, kind.flapZ);
            TrackView.Box("Flap", new Vector3(0f, 0f, -0.27f), Quaternion.identity, new Vector3(0.34f, 0.03f, 0.55f), m, hinge);
            return hinge;
        }

        public void SetVisible(bool on) { root.gameObject.SetActive(on); }

        public void Pose(float s, float x, float h, float yaw, float steer, CraftInput input, float boost, bool burning, float dt)
        {
            TrackFrame f = track.Sample(s);
            Place(f.pos + f.right * x + f.up * h, Quaternion.LookRotation(f.forward * Mathf.Cos(yaw) + f.right * Mathf.Sin(yaw), f.up), steer, input, boost, burning, dt);
        }

        /// Puts the craft anywhere, also off the track (the car screen).
        public void Place(Vector3 position, Quaternion rotation, float steer, CraftInput input, float boost, bool burning, float dt)
        {
            root.position = position;
            root.rotation = rotation;
            if (placed != Time.frameCount)
            {
                was = placed == Time.frameCount - 1 ? now : root.localToWorldMatrix;
                placed = Time.frameCount;
            }
            now = root.localToWorldMatrix;
            float ease = 1f - Mathf.Exp(-9f * dt);
            roll = Mathf.Lerp(roll, steer * 13f + (input.brakeRight - input.brakeLeft) * 10f, ease);
            // Nose up on boost, down under braking
            pitch = Mathf.Lerp(pitch, (input.brakeLeft + input.brakeRight) * 1.6f - boost * 4f, ease * 0.6f);
            body.localRotation = Quaternion.Euler(pitch, 0f, -roll);

            Swing(flapLeft, input.brakeLeft, ease);
            Swing(flapRight, input.brakeRight, ease);

            flame = Mathf.MoveTowards(flame, burning ? 1f : 0f, dt * 6f);
            float len = 0.15f + input.thrust * 0.75f + boost * 2.6f + flame * 3.2f;
            len *= 1f + 0.12f * Mathf.Sin(Time.time * 71f); // flicker
            float wide = kind.jetSize * (1f + flame * 0.35f);
            for (int i = 0; i < 2; i++)
            {
                jets[i].localScale = new Vector3(0.24f * wide, 0.15f * wide, len);
                jets[i].localPosition = new Vector3(i == 0 ? -kind.jetX : kind.jetX, kind.jetY, kind.jetZ - len * 0.35f);
                jetSkins[i].sharedMaterial = flame > 0.05f ? burn : calm;
            }
        }

        static void Swing(Transform hinge, float amount, float ease)
        {
            hinge.localRotation = Quaternion.Slerp(hinge.localRotation, Quaternion.Euler(amount * 60f - 7f, 0f, 0f), ease);
        }
    }
}
