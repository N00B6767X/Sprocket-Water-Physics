using System;
using System.Collections.Generic;
using Sprocket.Vehicles;
using UnityEngine;

namespace SprocketWaterPhysics
{
    internal static class VehicleUtil
    {
        /// <summary>Set when ticks change so the controller rebuilds its part lists.</summary>
        public static bool RescanRequested;

        public static string NameOf(IVehicleGateway v)
        {
            try
            {
                var n = v?.DesignInfo?.Name;
                return string.IsNullOrWhiteSpace(n) ? "(unnamed)" : n;
            }
            catch { return "(unnamed)"; }
        }

        public static string NameOf(Vehicle v)
        {
            try
            {
                var n = v?.DesignInfo?.Name;
                return string.IsNullOrWhiteSpace(n) ? "(unnamed)" : n;
            }
            catch { return "(unnamed)"; }
        }

        public static int VuidOf(VehicleObject o) => (int)o.VUID;

        public static IEnumerable<VehicleObject> AllObjects(Vehicle v)
        {
            var list = v?.objects?.register;
            if (list == null) yield break;
            int count = list.Count;
            for (int i = 0; i < count; i++) yield return list[i];
        }

        public static Vehicle VehicleOf(VehicleObject o)
        {
            try
            {
                var gw = o.Vehicle;
                if (gw != null)
                {
                    var veh = gw.gameObject.GetComponent<Vehicle>();
                    if (veh != null) return veh;
                }
            }
            catch { }
            try { return o.GetComponentInParent<Vehicle>(); } catch { return null; }
        }

        public static string LabelOf(Vehicle v, VehicleObject o)
        {
            string n = null;
            try { n = v?.PartInfoSource?.GetIdentifier(o.GUID); } catch { }
            if (string.IsNullOrWhiteSpace(n)) n = o.gameObject.name;
            return n.Replace("(Clone)", "").Trim();
        }

        /// <summary>Gets the part's entry (creating and measuring it if needed), lets the caller change roles, then stores it.</summary>
        public static void EditPart(string vehicleName, Vehicle v, VehicleObject o, Action<PartEntry> change)
        {
            int id = VuidOf(o);
            var existing = DesignStore.Part(vehicleName, id);
            PartEntry e;
            if (existing != null) e = existing;
            else
            {
                e = PartGeometry.Measure(o);
                e.Vuid = id;
                e.Label = LabelOf(v, o);
                e.Floatable = false;
            }
            change(e);
            DesignStore.SetPart(vehicleName, e);
            DesignStore.SaveIfDirty();
            RescanRequested = true;
        }

        public static void SetFloatable(string vehicleName, Vehicle v, VehicleObject o, bool on)
        {
            EditPart(vehicleName, v, o, e => e.Floatable = on);
            Plugin.L.LogInfo($"Part {VuidOf(o)} on '{vehicleName}': floatable={on}.");
        }

        public static void SetPropeller(string vehicleName, Vehicle v, VehicleObject o, bool on)
        {
            EditPart(vehicleName, v, o, e => e.Propeller = on);
            Plugin.L.LogInfo($"Part {VuidOf(o)} on '{vehicleName}': propeller={on}.");
        }

        public static bool IsFloatable(string vehicleName, VehicleObject o)
            => DesignStore.Part(vehicleName, VuidOf(o))?.Floatable == true;

        public static int SetFloatableForType(string vehicleName, Vehicle v, VehicleObject proto, bool on)
        {
            int changed = 0;
            string guid = proto.GUID;
            foreach (var o in AllObjects(v))
                if (o != null && o.GUID == guid && IsFloatable(vehicleName, o) != on)
                {
                    SetFloatable(vehicleName, v, o, on);
                    changed++;
                }
            return changed;
        }
    }
}
