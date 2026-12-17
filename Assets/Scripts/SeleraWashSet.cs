// Two visual-only Selera wash sets. Baked Blender meshes use metre scale;
// positive Z faces the aisle, positive Y is up. Collisions and signs stay
// with FoodCourtWing so station LOD never changes navigation.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    public static class SeleraWashSet
    {
        const string Vanity = "SeleraWashVanity";
        const string Hardware = "SeleraWashHardware";
        const string SlotTag = "WS_";
        const int MaxMeshes = 23;
        const int HighBudget = 35000;
        const int LowBudget = 25000;
        static readonly string[] BasinSlots = { "stone", "glaze", "brushed", "polished", "rubber" };
        static readonly string[] CabinetSlots = { "laminate", "plinth", "mirror", "frame", "tile", "grout", "dispenser" };

        static GameObject Import(string key, Transform destination)
        {
            var asset = Resources.Load<GameObject>(key);
            if (!asset) throw new InvalidOperationException("Missing wash model " + key);
            // Do not reset the FBX root rotation/scale: this also preserves
            // the ModelImporter's native handedness conversion.
            return Object.Instantiate(asset, destination, false);
        }

        static string Slot(string name)
        {
            if (!name.StartsWith(SlotTag, StringComparison.Ordinal))
                throw new InvalidOperationException("Unlabelled wash mesh " + name);
            int suffix = name.IndexOf("__", SlotTag.Length, StringComparison.Ordinal);
            return suffix < 0 ? name.Substring(SlotTag.Length) :
                name.Substring(SlotTag.Length, suffix-SlotTag.Length);
        }

        static Bounds Shape(Transform station, MeshRenderer renderer, Mesh mesh)
        {
            if (!mesh || mesh.subMeshCount != 1 || mesh.vertexCount < 3 ||
                mesh.vertexCount > 65534 || mesh.GetTopology(0) != MeshTopology.Triangles)
                throw new InvalidOperationException("Unsupported wash mesh " + renderer.name);
            var toStation = station.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
            var b = mesh.bounds;
            var s = b.extents;
            var result = new Bounds(toStation.MultiplyPoint3x4(b.center), Vector3.zero);
            for (int i = 0; i < 8; ++i)
            {
                var c = b.center + new Vector3((i & 1) == 0 ? s.x : -s.x,
                    (i & 2) == 0 ? s.y : -s.y, (i & 4) == 0 ? s.z : -s.z);
                var p = toStation.MultiplyPoint3x4(c);
                // Entire mesh remains inside the pre-existing 2.30 m stall
                // collision strip. Preserve clearance at the bevelled lip.
                if (!(Mathf.Abs(p.x) <= 1.48f && p.y >= -.006f && p.y <= 3.38f &&
                      p.z >= -2.345f && p.z <= -.067f))
                    throw new InvalidOperationException("Out-of-bounds wash mesh " + renderer.name + " at " + p);
                result.Encapsulate(p);
            }
            return result;
        }

        static int Bind(GameObject source, Transform station, WashStationFinish finish,
                        bool hardware, bool graphics, List<MeshRenderer> added)
        {
            if (source.GetComponentInChildren<Collider>(true) ||
                source.GetComponentInChildren<Light>(true) ||
                source.GetComponentInChildren<Camera>(true) ||
                source.GetComponentInChildren<SkinnedMeshRenderer>(true))
                throw new InvalidOperationException("Wash models must be static and render-only");
            var all = source.GetComponentsInChildren<MeshRenderer>(true);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int tris = 0;
            Bounds glaze = default;
            bool hasGlaze = false;
            foreach (var renderer in all)
            {
                var mf = renderer.GetComponent<MeshFilter>();
                if (!mf) throw new InvalidOperationException("Missing wash mesh " + renderer.name);
                var mesh = mf.sharedMesh;
                var b = Shape(station, renderer, mesh);
                string slot = Slot(renderer.name);
                if (!finish.TryGet(slot, out var m) || !m || !m.shader || (graphics && !m.shader.isSupported))
                    throw new InvalidOperationException("Missing wash finish " + slot);
                if (String.Equals(slot, "glaze", StringComparison.OrdinalIgnoreCase))
                {
                    if (!hasGlaze) { glaze = b; hasGlaze = true; }
                    else glaze.Encapsulate(b);
                }
                renderer.gameObject.layer = 8;
                renderer.sharedMaterials = new[]{m};
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                renderer.probeAnchor = station;
                // Static, common material passes; no per-renderer material
                // instances or new cameras when both quality tiers are seen.
                tris = checked(tris + (int)(mesh.GetIndexCount(0) / 3));
                seen.Add(slot);
                added.Add(renderer);
            }
            foreach (string slot in hardware ? BasinSlots : CabinetSlots)
                if (!seen.Contains(slot)) throw new InvalidOperationException("Missing wash slot " + slot);
            if (hardware && (!hasGlaze || !(glaze.size.x > 1.70f && glaze.size.x < 2.46f &&
                glaze.size.y >= .095f && glaze.size.y <= .36f && glaze.size.z >= .25f && glaze.size.z <= .66f)))
                throw new InvalidOperationException("Wash basin orientation or recess failed: " + glaze);
            return tris;
        }

        static int Assemble(Transform station, WashStationFinish finish, bool low, bool graphics, out int meshes)
        {
            var added = new List<MeshRenderer>(MaxMeshes);
            int a = Bind(Import(Vanity, station), station, finish, false, graphics, added);
            int b = Bind(Import(Hardware + (low ? "Low" : ""), station), station, finish, true, graphics, added);
            meshes = added.Count;
            if (meshes > MaxMeshes || a+b > (low ? LowBudget : HighBudget))
                throw new InvalidOperationException("Wash detail exceeds WebGL budget: " + meshes + " / " + (a+b));
            return a+b;
        }

        internal static bool TryPlace(Transform parent, Vector3 origin, Vector3 face,
                                      int side, Func<Material,Material> own)
        {
            var station = new GameObject("Selera / basin set " + (side < 0 ? "West" : "East")) { layer = 8 };
            station.SetActive(false);
            station.transform.SetParent(parent, false);
            station.transform.SetLocalPositionAndRotation(origin, Quaternion.LookRotation(face, Vector3.up));
            bool low = TwinWebQuality.Low;
            try
            {
                int tris = Assemble(station.transform, WashStationFinish.Create(side, own), low, true, out int meshes);
                station.SetActive(true);
                Debug.Log("GS_WASH side=" + side + " preset=" + (low ? "low" : "high") +
                          " meshes=" + meshes + " triangles=" + tris + " collision=original");
                return true;
            }
            catch (Exception err)
            {
                Object.Destroy(station);
                Debug.LogWarning("GS_WASH_FALLBACK " + side + " / " + err.Message);
                return false;
            }
        }

#if UNITY_EDITOR
        // Runs before the Unity player export (including Null Device builds).
        // Pass the normal shader identity, not Shader.isSupported, on Null Device.
        public static void VerifyForBuild()
        {
            var owned = new List<Material>();
            var stage = new GameObject("Selera wash import validation") { hideFlags = HideFlags.HideAndDontSave };
            stage.SetActive(false);
            try
            {
                foreach (bool low in new[]{false,true})
                {
                    var seat = new GameObject("Selera import facet") { hideFlags = HideFlags.HideAndDontSave };
                    seat.transform.SetParent(stage.transform, false);
                    var finish = WashStationFinish.Create(low ? 1 : -1, m => { owned.Add(m); return m; });
                    int tris = Assemble(seat.transform, finish, low, false, out int count);
                    Debug.Log("GS_WASH_IMPORT_OK preset=" + (low?"low":"high") + " meshes=" + count + " triangles=" + tris);
                }
            }
            finally
            {
                Object.DestroyImmediate(stage);
                foreach (var m in owned) if (m) Object.DestroyImmediate(m);
            }
        }
#endif
    }
}

