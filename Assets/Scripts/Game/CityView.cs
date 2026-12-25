using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoverRacer
{
    /// Places the Blender kit (Resources/City/Kit.fbx) where CityPlan says.
    public static class CityView
    {
        class Piece { public Mesh mesh; public Material[] mats; public Quaternion rot; public Vector3 scale; }

        public static void Build(Track track, CityPlan plan, Mats mats, Transform root)
        {
            var kit = Resources.Load<GameObject>("City/Kit");
            if (kit == null) { Debug.LogError("Assets/Resources/City/Kit.fbx is missing, so there is no city."); return; }

            var pieces = new Dictionary<string, Piece>();
            var filters = new List<MeshFilter>(kit.GetComponentsInChildren<MeshFilter>(true));
            var extra = Resources.Load<GameObject>("Scenery/LandmarksB");
            if (extra != null) filters.AddRange(extra.GetComponentsInChildren<MeshFilter>(true));
            foreach (MeshFilter f in filters)
            {
                Material[] m = f.GetComponent<MeshRenderer>().sharedMaterials;
                for (int i = 0; i < m.Length; i++) m[i] = mats.Named(m[i] != null ? m[i].name : "");
                pieces[f.name] = new Piece { mesh = f.sharedMesh, mats = m, rot = f.transform.localRotation, scale = f.transform.localScale };
            }

            Transform city = new GameObject("City").transform;
            city.SetParent(root, false);
            var items = new List<Placement>(plan.items);
            var life = city.gameObject.AddComponent<LandmarkLife>();
            CityLife.Plan(track, mats, city, items);
            foreach (Placement p in items)
            {
                Piece k;
                if (!pieces.TryGetValue(p.piece, out k)) { Debug.LogWarning("Kit has no piece called " + p.piece); continue; }
                Transform holder = new GameObject(p.piece).transform;
                holder.SetParent(city, false);
                holder.localPosition = p.pos;
                holder.localRotation = Quaternion.LookRotation(p.forward, p.up);
                holder.localScale = p.scale;
                var g = new GameObject("Mesh");
                g.transform.SetParent(holder, false);
                g.transform.localRotation = k.rot;
                g.transform.localScale = k.scale;
                g.AddComponent<MeshFilter>().sharedMesh = k.mesh;
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterials = k.mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                if (p.piece == "Wheel") life.Spin(holder, Vector3.forward, 5f);
                if (p.piece == "SkyCar") CityLife.Ride(track, life, holder);
            }
            life.Screens(mats.Named("LmScreen"));
        }
    }
}
