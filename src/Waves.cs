using System;
using UnityEngine;

namespace SprocketWaterPhysics
{
    /// <summary>
    /// Water height as a sum of three travelling sine waves. Physics and the drawn surface both use this,
    /// so vehicles bob in time with what you see.
    /// </summary>
    public static class Waves
    {
        struct Component { public float Amp, K, Omega, Dx, Dz, Phase; }
        static readonly Component[] comps = new Component[3];
        static float cachedH = float.NaN, cachedL, cachedDir, cachedSpeed;
        public static float Time;   // advanced in FixedUpdate so physics and visuals agree

        static void Rebuild()
        {
            var P = Plugin.Instance;
            float h = Mathf.Max(0f, P.WaveHeight.Value), L = Mathf.Max(2f, P.WaveLength.Value);
            float dir = P.WaveDirection.Value, spd = Mathf.Max(0f, P.WaveSpeed.Value);
            if (h == cachedH && L == cachedL && dir == cachedDir && spd == cachedSpeed) return;
            cachedH = h; cachedL = L; cachedDir = dir; cachedSpeed = spd;

            float[] ampShare = { 0.55f, 0.30f, 0.15f };
            float[] lenShare = { 1f, 0.61f, 0.37f };
            float[] dirOffset = { 0f, 35f, -52f };
            float[] phase = { 0f, 1.7f, 4.1f };
            for (int i = 0; i < 3; i++)
            {
                float len = L * lenShare[i];
                float k = 2f * Mathf.PI / len;
                float a = (dir + dirOffset[i]) * Mathf.Deg2Rad;
                comps[i] = new Component
                {
                    // WaveHeight is crest-to-trough of the main wave; smaller waves ride on top of it
                    Amp = h * 0.5f * (i == 0 ? 1f : ampShare[i] / ampShare[0] * 0.8f),
                    K = k,
                    Omega = Mathf.Sqrt(9.81f * k) * spd,           // deep-water dispersion
                    Dx = Mathf.Sin(a),
                    Dz = Mathf.Cos(a),
                    Phase = phase[i],
                };
            }
        }

        public static float Offset(float x, float z)
        {
            Rebuild();
            if (cachedH <= 0f) return 0f;
            float y = 0f;
            for (int i = 0; i < 3; i++)
            {
                ref var c = ref comps[i];
                y += c.Amp * (float)Math.Sin(c.K * (c.Dx * x + c.Dz * z) - c.Omega * Time + c.Phase);
            }
            return y;
        }

        public static float Height(float x, float z) => Plugin.Instance.WaterLevel.Value + Offset(x, z);
    }

    /// <summary>Draws the water: a detailed animated grid around the camera plus a flat ring out to the horizon.</summary>
    public class WaterSurface
    {
        const int N = 120; // grid segments per side
        GameObject nearGo, farGo;
        Mesh nearMesh, farMesh;
        Vector3[] verts;
        Material mat;
        bool matTransparent, matLit;
        float builtFarSize = -1, builtNearSize = -1;

        public void Update(bool show)
        {
            if (!show)
            {
                if (nearGo != null) { nearGo.SetActive(false); farGo.SetActive(false); }
                return;
            }
            var P = Plugin.Instance;
            try
            {
                if (nearGo == null) Create();
                if (!nearGo.activeSelf) { nearGo.SetActive(true); farGo.SetActive(true); }
                if (matTransparent != P.TransparentWater.Value || matLit != P.LitWater.Value) ApplyMaterial();

                float nearSize = Mathf.Clamp(P.WaveMeshSize.Value, 40f, 600f);
                float farSize = Mathf.Max(P.WaterPlaneSize.Value, nearSize * 2f);
                if (nearSize != builtNearSize) BuildNearTriangles(nearSize);
                if (farSize != builtFarSize || nearSize != builtNearSize) BuildFar(nearSize, farSize);
                builtNearSize = nearSize; builtFarSize = farSize;

                var cam = Camera.main;
                Vector3 c = cam != null ? cam.transform.position : Vector3.zero;
                float step = nearSize / N;
                float cx = Mathf.Round(c.x / step) * step, cz = Mathf.Round(c.z / step) * step; // snap so the grid doesn't swim
                float level = P.WaterLevel.Value;

                nearGo.transform.position = new Vector3(cx, level, cz);
                farGo.transform.position = new Vector3(cx, level, cz);

                // animate the grid, fading waves out towards its edge so it meets the flat far ring
                float half = nearSize * 0.5f;
                int idx = 0;
                for (int j = 0; j <= N; j++)
                {
                    float lz = -half + j * step;
                    for (int i = 0; i <= N; i++)
                    {
                        float lx = -half + i * step;
                        float r = Mathf.Max(Mathf.Abs(lx), Mathf.Abs(lz)) / half;
                        float fade = r < 0.75f ? 1f : Mathf.Clamp01((1f - r) / 0.25f);
                        verts[idx++] = new Vector3(lx, Waves.Offset(cx + lx, cz + lz) * fade, lz);
                    }
                }
                nearMesh.vertices = verts;
                if (matLit) nearMesh.RecalculateNormals();
            }
            catch (Exception ex)
            {
                Plugin.L.LogWarning("Water surface failed, hiding it: " + ex.Message);
                P.ShowWaterPlane.Value = false;
            }
        }

        void Create()
        {
            nearMesh = new Mesh { name = "WaterNear" };
            nearMesh.MarkDynamic();
            farMesh = new Mesh { name = "WaterFar" };
            nearGo = MakeObject("WaterPhysics_SurfaceNear", nearMesh);
            farGo = MakeObject("WaterPhysics_SurfaceFar", farMesh);
            ApplyMaterial();
        }

        static GameObject MakeObject(string name, Mesh mesh)
        {
            var go = new GameObject(name);
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
            return go;
        }

        void BuildNearTriangles(float size)
        {
            verts = new Vector3[(N + 1) * (N + 1)];
            var uv = new Vector2[verts.Length];
            float half = size * 0.5f, step = size / N;
            int idx = 0;
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    verts[idx] = new Vector3(-half + i * step, 0f, -half + j * step);
                    uv[idx++] = new Vector2((float)i / N, (float)j / N);
                }
            var tris = new int[N * N * 6];
            int t = 0;
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int a = j * (N + 1) + i, b = a + 1, c = a + N + 1, d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            nearMesh.Clear();
            nearMesh.vertices = verts;
            nearMesh.uv = uv;
            nearMesh.triangles = tris;
            nearMesh.RecalculateNormals();
            nearMesh.bounds = new Bounds(Vector3.zero, new Vector3(size, 50f, size));
        }

        void BuildFar(float nearSize, float farSize)
        {
            float a = nearSize * 0.5f - 0.05f, b = farSize * 0.5f;
            var v = new[]
            {
                new Vector3(-b, 0, -b), new Vector3(b, 0, -b), new Vector3(b, 0, b), new Vector3(-b, 0, b),
                new Vector3(-a, 0, -a), new Vector3(a, 0, -a), new Vector3(a, 0, a), new Vector3(-a, 0, a),
            };
            // four trapezoids between the outer and inner squares, facing up
            var tris = new[] { 0, 4, 1, 1, 4, 5, 1, 5, 2, 2, 5, 6, 2, 6, 3, 3, 6, 7, 3, 7, 0, 0, 7, 4 };
            var n = new Vector3[8];
            for (int i = 0; i < 8; i++) n[i] = Vector3.up;
            farMesh.Clear();
            farMesh.vertices = v;
            farMesh.triangles = tris;
            farMesh.normals = n;
            farMesh.bounds = new Bounds(Vector3.zero, new Vector3(farSize, 1f, farSize));
        }

        void ApplyMaterial()
        {
            var P = Plugin.Instance;
            matTransparent = P.TransparentWater.Value;
            matLit = P.LitWater.Value;
            var colour = new Color(0.09f, 0.28f, 0.36f, matTransparent ? 0.62f : 1f);
            try
            {
                Shader sh = Shader.Find(matLit ? "HDRP/Lit" : "HDRP/Unlit") ?? Shader.Find("HDRP/Unlit") ?? Shader.Find("HDRP/Lit");
                if (sh == null)
                {
                    // last resort: borrow the default material of a primitive
                    var tmp = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    mat = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
                    UnityEngine.Object.Destroy(tmp);
                }
                else mat = new Material(sh);

                foreach (var prop in new[] { "_UnlitColor", "_BaseColor", "_Color" })
                    if (mat.HasProperty(prop)) mat.SetColor(prop, colour);
                SetF("_Smoothness", 0.92f);
                SetF("_Metallic", 0f);
                SetF("_DoubleSidedEnable", 1f);
                SetF("_CullMode", 0f);
                SetF("_CullModeForward", 0f);
                if (matTransparent)
                {
                    SetF("_SurfaceType", 1f); SetF("_BlendMode", 0f);
                    SetF("_SrcBlend", 1f); SetF("_DstBlend", 10f);
                    SetF("_AlphaSrcBlend", 1f); SetF("_AlphaDstBlend", 10f);
                    SetF("_ZWrite", 0f); SetF("_TransparentZWrite", 0f); SetF("_ZTestTransparent", 4f);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.EnableKeyword("_BLENDMODE_ALPHA");
                    mat.EnableKeyword("_ENABLE_FOG_ON_TRANSPARENT");
                    mat.EnableKeyword("_DOUBLESIDED_ON");
                    mat.SetShaderPassEnabled("TransparentDepthPrepass", false);
                    mat.SetShaderPassEnabled("TransparentDepthPostpass", false);
                    mat.SetShaderPassEnabled("TransparentBackface", false);
                    mat.renderQueue = 3000;
                }
                else
                {
                    SetF("_SurfaceType", 0f);
                    mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.DisableKeyword("_BLENDMODE_ALPHA");
                    mat.EnableKeyword("_DOUBLESIDED_ON");
                    SetF("_ZWrite", 1f);
                    mat.renderQueue = 2000;
                }
                if (nearGo != null) nearGo.GetComponent<MeshRenderer>().sharedMaterial = mat;
                if (farGo != null) farGo.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            catch (Exception ex) { Plugin.L.LogWarning("Water material setup failed: " + ex.Message); }
        }

        void SetF(string name, float v) { if (mat.HasProperty(name)) mat.SetFloat(name, v); }
    }
}
