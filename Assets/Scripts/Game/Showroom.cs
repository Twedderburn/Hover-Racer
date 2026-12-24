using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Rendering;

namespace HoverRacer
{
    /// The dark studio behind the car selection screen. It sits deep below the course, out of sight.
    public class Showroom
    {
        static readonly Vector3 Place = new Vector3(0f, -400f, 0f);

        readonly Transform root;
        readonly Track track;
        readonly Mats mats;
        CraftView car;
        CarBody shown;
        float clock;

        public Showroom(Track track, Mats mats, Transform parent)
        {
            this.track = track; this.mats = mats;
            root = new GameObject("Showroom").transform;
            root.SetParent(parent, false);
            TrackView.Box("Floor", Place + Vector3.down * 1.45f, Quaternion.identity, new Vector3(400f, 1f, 400f), mats.studio, root);
            // Long soft lamps: they shape the reflections in the paint
            Lamp(new Vector3(0f, 6.5f, 0f), new Vector3(2.2f, 0.1f, 7f));
            Lamp(new Vector3(7f, 3.6f, 1f), new Vector3(0.1f, 1.6f, 7f));
            Lamp(new Vector3(-8f, 3.6f, -3f), new Vector3(0.1f, 1.6f, 7f));
            Light(new Vector3(-3.5f, 4.5f, 5f), 900f); Light(new Vector3(4.5f, 4f, 3f), 700f); Light(new Vector3(0f, 4.5f, -4.5f), 700f);
            // A true mirror image of the car in the polished floor
            var mirror = new GameObject("Floor mirror").AddComponent<PlanarReflectionProbe>();
            mirror.transform.SetParent(root, false);
            mirror.transform.position = Place + Vector3.down * 0.95f;
            mirror.mode = ProbeSettings.Mode.Realtime;
            mirror.realtimeMode = ProbeSettings.RealtimeMode.EveryFrame;
            mirror.influenceVolume.shape = InfluenceShape.Box;
            mirror.influenceVolume.boxSize = new Vector3(60f, 4f, 60f);
            SetVisible(false);
        }

        void Lamp(Vector3 at, Vector3 size) { TrackView.Box("Lamp", Place + at, Quaternion.identity, size, mats.softbox, root); }

        void Light(Vector3 at, float power)
        {
            Light l = NightLook.MakeLight(LightType.Point, new Color(0.95f, 0.97f, 1f), power, 22f, root);
            l.transform.position = Place + at;
        }

        public void SetVisible(bool on) { root.gameObject.SetActive(on); }

        public void Drive(Camera cam, CarBody body, float dt)
        {
            if (shown != body)
            {
                if (car != null) Object.Destroy(car.Root.gameObject);
                car = new CraftView("Show car", track, mats, body, false, root);
                NightLook.KeepSharp(root);
                shown = body;
            }
            clock += dt;
            car.Place(Place + Vector3.up * (0.04f * Mathf.Sin(clock * 1.3f)), Quaternion.Euler(0f, 9f * Mathf.Sin(clock * 0.35f), 0f), 0f, new CraftInput(), 0f, false, dt);
            cam.transform.position = Place + new Vector3(-4.9f, 1.25f, 6.6f);
            cam.transform.rotation = Quaternion.LookRotation(Place + new Vector3(0f, -0.55f, 0f) - cam.transform.position) * Quaternion.Euler(0f, -5.2f, 0f);
            cam.fieldOfView = 24f;
        }
    }
}
