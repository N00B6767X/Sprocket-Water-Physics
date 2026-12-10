using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using BepInEx;

namespace SprocketWaterPhysics
{
    /// <summary>Water roles for one part of a design. Geometry is in the part's local space.</summary>
    public class PartEntry
    {
        public int Vuid { get; set; }
        public string Label { get; set; } = "";
        public float Volume { get; set; }
        public bool FromMesh { get; set; }
        public float[] Center { get; set; } = new float[3];
        public float[] Size { get; set; } = new float[3];

        public bool Floatable { get; set; } = true;

        public bool Propeller { get; set; }
        public float PropThrustKN { get; set; } = 15f;
        public bool PropReverse { get; set; }
        public bool PropAlongPart { get; set; }

        public bool HasAnyRole => Floatable || Propeller;
    }

    public class DesignData
    {
        public List<PartEntry> Parts { get; set; } = new();
        public bool PaddleTracks { get; set; }
        public float PaddleStrengthKN { get; set; } = 3f; // kN per m/s of track/water speed difference, per track

        [System.Text.Json.Serialization.JsonIgnore]
        public Dictionary<int, PartEntry> ByVuid = new();

        public void Reindex()
        {
            ByVuid.Clear();
            foreach (var p in Parts) ByVuid[p.Vuid] = p;
        }
    }

    /// <summary>
    /// Sprocket's blueprint format has no room for extra per-part data, so roles are kept in a sidecar file,
    /// keyed by design name and the part's VUID (saved in the blueprint, so stable between sessions).
    /// </summary>
    public static class DesignStore
    {
        static readonly string FilePath = Path.Combine(Paths.ConfigPath, "WaterPhysics.designs.json");
        static readonly string LegacyPath = Path.Combine(Paths.ConfigPath, "WaterPhysics.floatable.json");
        static Dictionary<string, DesignData> data = new();
        static bool dirty;

        public static void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    data = JsonSerializer.Deserialize<Dictionary<string, DesignData>>(File.ReadAllText(FilePath)) ?? new();
                }
                else if (File.Exists(LegacyPath))
                {
                    // 0.1.x format: design name -> list of floatable parts
                    var old = JsonSerializer.Deserialize<Dictionary<string, List<PartEntry>>>(File.ReadAllText(LegacyPath));
                    data = new();
                    if (old != null)
                        foreach (var kv in old)
                        {
                            foreach (var p in kv.Value) p.Floatable = true;
                            data[kv.Key] = new DesignData { Parts = kv.Value };
                        }
                    dirty = true;
                    Plugin.L.LogInfo($"Migrated {data.Count} design(s) from {Path.GetFileName(LegacyPath)}.");
                }
                foreach (var d in data.Values) { d.Parts ??= new(); d.Reindex(); }
            }
            catch (Exception ex) { Plugin.L.LogError("Could not read water design data: " + ex.Message); }
            SaveIfDirty();
        }

        public static void SaveIfDirty()
        {
            if (!dirty) return;
            dirty = false;
            try
            {
                var outData = new Dictionary<string, DesignData>();
                foreach (var kv in data)
                {
                    kv.Value.Parts = new List<PartEntry>(kv.Value.ByVuid.Values);
                    if (kv.Value.Parts.Count > 0 || kv.Value.PaddleTracks) outData[kv.Key] = kv.Value;
                }
                File.WriteAllText(FilePath, JsonSerializer.Serialize(outData, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception ex) { Plugin.L.LogError("Could not write " + FilePath + ": " + ex.Message); }
        }

        public static void MarkDirty() => dirty = true;

        public static DesignData Get(string name, bool create)
        {
            if (data.TryGetValue(name, out var d)) return d;
            if (!create) return null;
            d = new DesignData();
            data[name] = d;
            return d;
        }

        public static PartEntry Part(string name, int vuid)
            => data.TryGetValue(name, out var d) && d.ByVuid.TryGetValue(vuid, out var p) ? p : null;

        public static void SetPart(string name, PartEntry e)
        {
            var d = Get(name, true);
            if (e.HasAnyRole) d.ByVuid[e.Vuid] = e;
            else d.ByVuid.Remove(e.Vuid);
            dirty = true;
        }

        public static void ClearParts(string name)
        {
            if (data.TryGetValue(name, out var d) && d.ByVuid.Count > 0) { d.ByVuid.Clear(); dirty = true; }
        }
    }
}
