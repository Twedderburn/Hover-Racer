using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Rendering;

namespace HoverRacer
{
    /// The studio for the car in the menus. It sits deep below the course, out of sight.
    public class Showroom
    {
        public static readonly Vector3 Place = new Vector3(0f, -400f, 0f);

        readonly Transform root;
        readonly Track track;
        readonly Mats mats;
        CraftView car;
        CarBody shown;
        CarColour colour;
        float clock;
        /// For the self-check: turns the car, in degrees.
        public static float Turn;

        public Showroom(Track track, Mats mats, Transform parent)
        {
            this.track = track; this.mats = mats;
            root = new GameObject("Showroom").transform;
            root.SetParent(parent, false);
            // Long soft lamps: they shape the reflections in the paint. There is no floor: the menus cut the car out, see Cutout.
            Lamp(new Vector3(0f, 6.5f, 0f), new Vector3(4.4f, 0.1f, 10f));
            Lamp(new Vector3(-7f, 3.6f, 1f), new Vector3(0.1f, 3.6f, 10f));
            Lamp(new Vector3(8f, 5.6f, 0f), new Vector3(0.1f, 3.6f, 12f));
            Light(new Vector3(3.5f, 4.5f, 5f), 3200f); Light(new Vector3(-4.5f, 4f, 3f), 2200f); Light(new Vector3(0f, 4.5f, -4.5f), 2600f);
            Light(new Vector3(7.5f, 1.4f, 3f), 2400f); // from beside the camera, into the shadows of the side
            SetVisible(false);
        }

        void Lamp(Vector3 at, Vector3 size) { TrackView.Box("Lamp", Place + at, Quaternion.identity, size, mats.softbox, root); }

        void Light(Vector3 at, float power)
        {
            Light l = NightLook.MakeLight(LightType.Point, new Color(0.95f, 0.97f, 1f), power, 22f, root);
            l.transform.position = Place + at;
        }

        public void SetVisible(bool on) { root.gameObject.SetActive(on); }

        public void Drive(Camera cam, Garage garage, float dt)
        {
            CarBody body = garage.Fine;
            bool other = shown != body;
            Material paint = other || colour != garage.Paint ? garage.FinePaint() : null;
            colour = garage.Paint;
            if (other)
            {
                if (car != null) Object.Destroy(car.Root.gameObject);
                car = new CraftView("Show car", track, mats, body, false, root, paint);
                shown = body;
            }
            clock += dt;
            car.Place(Place + Vector3.up * (0.04f * Mathf.Sin(clock * 1.3f)), Quaternion.Euler(0f, Turn + 9f * Mathf.Sin(clock * 0.35f), 0f), 0f, new CraftInput(), 0f, false, dt);
            cam.transform.position = Place + new Vector3(12.7f, 1.0f, 2.2f); // the nose points to the right
            cam.transform.rotation = Quaternion.LookRotation(Place + new Vector3(0f, -0.42f, 0f) - cam.transform.position);
            cam.fieldOfView = 15.5f;
        }
    }
}
