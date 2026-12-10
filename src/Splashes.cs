using System;
using System.Collections.Generic;
using UnityEngine;

namespace SprocketWaterPhysics
{
    /// <summary>
    /// Simple pooled splash effects: spray droplets thrown up and falling back, plus expanding ripple rings.
    /// Built from plain meshes so it doesn't depend on the game's particle assets.
    /// </summary>
    public class Splashes
    {
        const int MaxDrops = 220;
        const int MaxRings = 16;

        class Drop { public GameObject Go; public Vector3 Pos, Vel; public float Age, Life, Size; public bool Active; }
        class Ring { public GameObject Go; public Vector3 Pos; public float Age, Life, MaxRadius; public bool Active; }

        readonly List<Drop> drops = new();
        readonly List<Ring> rings = new();
        Mesh dropMesh, ringMesh;
        Material dropMat, ringMat;
        GameObject root;
        int nextDrop, nextRing;
        readonly System.Random rng = new();
        bool failed;

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        void Ensure()
        {
            if (root != null || failed) return;
            try
            {
                root = new GameObject("WaterPhysics_Splashes");
                UnityEngine.Object.DontDestroyOnLoad(root);

                var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dropMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                var fallback = tmp.GetComponent<Renderer>().sharedMaterial;
                UnityEngine.Object.Destroy(tmp);
                ringMesh = BuildRing(48);

                dropMat = MakeMat(new Color(0.88f, 0.94f, 0.97f, 1f), fallback);
                ringMat = MakeMat(new Color(0.75f, 0.86f, 0.9f, 1f), fallback);

                for (int i = 0; i < MaxDrops; i++)
                {
                    var go = MakeObj("drop", dropMesh, dropMat);
                    drops.Add(new Drop { Go = go });
                }
                for (int i = 0; i < MaxRings; i++)
                {
                    var go = MakeObj("ring", ringMesh, ringMat);
                    rings.Add(new Ring { Go = go });
                }
            }
            catch (Exception ex)
            {
                failed = true;
                Plugin.L.LogWarning("Splash effects unavailable: " + ex.Message);
            }
        }

        GameObject MakeObj(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(false);
            return go;
        }

        static Material MakeMat(Color c, Material fallback)
        {
            var sh = Shader.Find("HDRP/Unlit");
            var m = sh != null ? new Material(sh) : new Material(fallback);
            foreach (var p in new[] { "_UnlitColor", "_BaseColor", "_Color" })
                if (m.HasProperty(p)) m.SetColor(p, c);
            if (m.HasProperty("_CullMode")) m.SetFloat("_CullMode", 0f);
            return m;
        }

        static Mesh BuildRing(int seg)
        {
            // unit ring between radius 0.85 and 1.0, flat in XZ
            var v = new Vector3[seg * 2];
            var t = new int[seg * 6];
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                float s = Mathf.Sin(a), c = Mathf.Cos(a);
                v[i * 2] = new Vector3(s * 0.85f, 0, c * 0.85f);
                v[i * 2 + 1] = new Vector3(s, 0, c);
                int n = (i + 1) % seg;
                int k = i * 6;
                t[k] = i * 2; t[k + 1] = n * 2; t[k + 2] = i * 2 + 1;
                t[k + 3] = i * 2 + 1; t[k + 4] = n * 2; t[k + 5] = n * 2 + 1;
            }
            var m = new Mesh { name = "SplashRing" };
            m.vertices = v;
            m.triangles = t;
            m.RecalculateNormals();
            m.bounds = new Bounds(Vector3.zero, new Vector3(2, 0.1f, 2));
            return m;
        }

        /// <summary>A splash where something hits the water. Strength ~ impact speed (m/s) scaled by size.</summary>
        public void Splash(Vector3 at, float strength)
        {
            var P = Plugin.Instance;
            if (!P.Splashes.Value) return;
            Ensure();
            if (failed) return;
            strength *= P.SplashScale.Value;
            if (strength < 0.2f) return;

            int count = Mathf.Clamp((int)(6 + strength * 5f), 6, 45);
            for (int i = 0; i < count; i++)
            {
                var d = drops[nextDrop];
                nextDrop = (nextDrop + 1) % MaxDrops;
                float ang = R(0f, Mathf.PI * 2f);
                float radial = R(0.6f, 1.4f + strength * 0.55f);
                d.Pos = at + new Vector3(Mathf.Sin(ang) * R(0f, 0.6f), 0.05f, Mathf.Cos(ang) * R(0f, 0.6f));
                d.Vel = new Vector3(Mathf.Sin(ang) * radial, R(1.5f, 2.5f + strength * 1.1f), Mathf.Cos(ang) * radial);
                d.Life = R(0.7f, 1.3f + strength * 0.08f);
                d.Size = R(0.12f, 0.2f + Mathf.Min(strength, 8f) * 0.045f);
                d.Age = 0f;
                d.Active = true;
                d.Go.SetActive(true);
            }
            Ripple(at, 1.5f + strength * 0.9f);
        }

        /// <summary>Light spray used for bow waves, paddles and propeller wash.</summary>
        public void Spray(Vector3 at, Vector3 baseVel, int count, float size)
        {
            var P = Plugin.Instance;
            if (!P.Splashes.Value) return;
            Ensure();
            if (failed) return;
            for (int i = 0; i < count; i++)
            {
                var d = drops[nextDrop];
                nextDrop = (nextDrop + 1) % MaxDrops;
                d.Pos = at + new Vector3(R(-0.3f, 0.3f), 0.05f, R(-0.3f, 0.3f));
                d.Vel = baseVel + new Vector3(R(-0.8f, 0.8f), R(0.8f, 2f), R(-0.8f, 0.8f));
                d.Life = R(0.4f, 0.8f);
                d.Size = size * R(0.6f, 1.2f) * P.SplashScale.Value;
                d.Age = 0f;
                d.Active = true;
                d.Go.SetActive(true);
            }
        }

        public void Ripple(Vector3 at, float maxRadius)
        {
            Ensure();
            if (failed) return;
            var r = rings[nextRing];
            nextRing = (nextRing + 1) % MaxRings;
            r.Pos = at;
            r.MaxRadius = maxRadius;
            r.Age = 0f;
            r.Life = 1.6f + maxRadius * 0.15f;
            r.Active = true;
            r.Go.SetActive(true);
        }

        public void Update(float dt)
        {
            if (root == null) return;
            float g = Physics.gravity.y;
            foreach (var d in drops)
            {
                if (!d.Active) continue;
                d.Age += dt;
                d.Vel.y += g * dt;
                d.Vel *= 1f - 0.6f * dt;
                d.Pos += d.Vel * dt;
                bool fellIn = d.Vel.y < 0f && d.Pos.y < Waves.Height(d.Pos.x, d.Pos.z);
                if (d.Age >= d.Life || fellIn)
                {
                    d.Active = false;
                    d.Go.SetActive(false);
                    continue;
                }
                float s = d.Size * (1f - 0.6f * d.Age / d.Life);
                d.Go.transform.position = d.Pos;
                d.Go.transform.localScale = new Vector3(s, s * 1.3f, s);
            }
            foreach (var r in rings)
            {
                if (!r.Active) continue;
                r.Age += dt;
                if (r.Age >= r.Life)
                {
                    r.Active = false;
                    r.Go.SetActive(false);
                    continue;
                }
                float k = r.Age / r.Life;
                float radius = Mathf.Lerp(0.4f, r.MaxRadius, 1f - (1f - k) * (1f - k));
                float thin = 1f - k; // the ring gets thinner as it fades (can't fade alpha on an opaque material)
                var p = r.Pos;
                p.y = Waves.Height(p.x, p.z) + 0.03f;
                r.Go.transform.position = p;
                r.Go.transform.localScale = new Vector3(radius, 1f, radius) * Mathf.Max(0.05f, 0.6f + 0.4f * thin);
            }
        }

        public void HideAll()
        {
            foreach (var d in drops) if (d.Active) { d.Active = false; d.Go.SetActive(false); }
            foreach (var r in rings) if (r.Active) { r.Active = false; r.Go.SetActive(false); }
        }
    }
}
