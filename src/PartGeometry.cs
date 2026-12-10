using System;
using Sprocket.Vehicles;
using UnityEngine;

namespace SprocketWaterPhysics
{
    /// <summary>Measures the displacement volume and local-space bounds of a vehicle part.</summary>
    public static class PartGeometry
    {
        public static PartEntry Measure(VehicleObject obj)
        {
            var tr = obj.transform;
            Matrix4x4 worldToObj = tr.worldToLocalMatrix;

            bool haveBounds = false;
            Bounds b = default;
            double meshVolume = 0;
            bool anyReadable = false;

            var filters = obj.GetComponentsInChildren<MeshFilter>(true);
            foreach (var mf in filters)
            {
                if (mf == null) continue;
                // only meshes that belong to this part, not to parts attached to it
                var owner = mf.GetComponentInParent<VehicleObject>();
                if (owner == null || owner.Pointer != obj.Pointer) continue;
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;

                Matrix4x4 m = worldToObj * mf.transform.localToWorldMatrix;
                if (mesh.isReadable)
                {
                    var verts = mesh.vertices;
                    var tris = mesh.triangles;
                    int vc = verts.Length;
                    if (vc == 0) continue;
                    var p = new Vector3[vc];
                    for (int i = 0; i < vc; i++)
                    {
                        p[i] = m.MultiplyPoint3x4(verts[i]);
                        if (!haveBounds) { b = new Bounds(p[i], Vector3.zero); haveBounds = true; }
                        else b.Encapsulate(p[i]);
                    }
                    double vol = 0;
                    for (int i = 0; i + 2 < tris.Length; i += 3)
                    {
                        Vector3 a = p[tris[i]], c1 = p[tris[i + 1]], c2 = p[tris[i + 2]];
                        vol += Vector3.Dot(a, Vector3.Cross(c1, c2)) / 6.0;
                    }
                    meshVolume += Math.Abs(vol);
                    anyReadable = true;
                }
                else
                {
                    var mb = mesh.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        var corner = mb.center + Vector3.Scale(mb.extents,
                            new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                        var q = m.MultiplyPoint3x4(corner);
                        if (!haveBounds) { b = new Bounds(q, Vector3.zero); haveBounds = true; }
                        else b.Encapsulate(q);
                    }
                }
            }

            if (!haveBounds)
            {
                // Sprocket may render parts through instanced renderers; fall back to the part's own bounds
                try { b = obj.LocalBounds; haveBounds = b.size.sqrMagnitude > 0f; } catch { }
            }
            if (!haveBounds) b = new Bounds(Vector3.zero, Vector3.one * 0.5f);

            Vector3 s = b.size;
            s = new Vector3(Mathf.Max(s.x, 0.02f), Mathf.Max(s.y, 0.02f), Mathf.Max(s.z, 0.02f));
            float boxVol = s.x * s.y * s.z;

            float volume;
            bool fromMesh = false;
            // reject obviously broken results (open meshes, duplicated LOD meshes, ...)
            if (anyReadable && meshVolume > boxVol * 0.05 && meshVolume < boxVol * 1.05)
            {
                volume = (float)meshVolume;
                fromMesh = true;
            }
            else volume = boxVol * Plugin.Instance.BoundsFillFactor.Value;

            return new PartEntry
            {
                Volume = volume,
                FromMesh = fromMesh,
                Center = new[] { b.center.x, b.center.y, b.center.z },
                Size = new[] { s.x, s.y, s.z },
            };
        }
    }
}
