// GALERI SERI / loss of mains
// Emergency supply is visual only. It never moves the stairs, the player, the
// Shopper or the camera. Only static, explicitly listed circuits are dimmed.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    internal sealed class BlackoutLighting : IDisposable
    {
        internal const string CircuitName = "Emergency Return Circuit";
        static readonly Color LampRed = new Color32(255, 101, 80, 255);
        static readonly Color LensRed = ((Color)new Color32(247, 55, 39, 255)).linear;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        readonly List<Mains> mains = new List<Mains>(34);
        readonly List<ReflectionPool> reflections = new List<ReflectionPool>(3);
        readonly List<Light> backup = new List<Light>(10);
        readonly List<float> backupPower = new List<float>(10);
        readonly List<Object> resources = new List<Object>(7);
        GameObject root;
        Material fixtures, lens;
        Color fixtureEmission;
        float applied;
        bool disposed;

        readonly struct Mains
        {
            readonly Light lamp;
            readonly bool on;
            readonly float normal, reserve;

            internal Mains(Light lamp, float reserve)
            {
                this.lamp = lamp;
                on = lamp.enabled;
                normal = lamp.intensity;
                this.reserve = reserve;
            }

            internal void Apply(float darkness)
            {
                if (!lamp) return;
                float gain = Mathf.Lerp(1f, reserve, darkness);
                lamp.intensity = normal * gain;
                // Keep unpowered lights out of URP Forward's per-object list
                // at the held level. The last <0.5% never produces a flash.
                lamp.enabled = on && gain > .005f;
            }
        }

        readonly struct ReflectionPool
        {
            readonly ReflectionProbe probe;
            readonly float normal;

            internal ReflectionPool(ReflectionProbe probe)
            {
                this.probe = probe;
                normal = probe.intensity;
            }

            internal void Apply(float darkness)
            {
                // Captures are static; fade the indoor specular approximation,
                // never recapture the cubemap or edit a global sky/ambient value.
                if (probe) probe.intensity = normal * Mathf.Lerp(1f, .48f, darkness);
            }
        }

        BlackoutLighting() {}

        internal static BlackoutLighting Build(Transform mallRoot)
        {
            if (!mallRoot) throw new ArgumentNullException(nameof(mallRoot));
            var circuit = new BlackoutLighting();
            try
            {
                circuit.BindMains(mallRoot);
                circuit.root = new GameObject(CircuitName) { layer = 8 };
                circuit.root.SetActive(false);
                circuit.root.transform.SetParent(mallRoot, false);
                circuit.BuildReturnRoute();
                return circuit;
            }
            catch
            {
                circuit.Dispose();
                throw;
            }
        }

        void BindMains(Transform mall)
        {
            foreach (var lamp in mall.GetComponentsInChildren<Light>(true))
            {
                if (MainsReserve(mall, lamp.transform, out float reserve))
                    mains.Add(new Mains(lamp, reserve));
            }

            foreach (var probe in mall.GetComponentsInChildren<ReflectionProbe>(true))
            {
                var bank = probe.transform.parent;
                if (!bank) continue;
                var floor = bank.parent;
                bool arcade = floor && floor.parent == mall && floor.name == "GALERI SERI  /  G" &&
                    (bank.name == "03 / Cinema Walk" || bank.name == "04 / Style and Tech");
                bool pharmacy = bank.parent == mall && bank.name == "G–04  •  Farmasi";
                bool court=bank==mall && (probe.name=="Closing Time / Concourse" ||
                    probe.name=="Closing Time / Fountain" || probe.name=="Closing Time / Balcony" ||
                    probe.name=="Closing Time / Gallery");
                if (court || (arcade && probe.name == "Storefront reflections") ||
                    (pharmacy && probe.name == "Atrium cubemap • static architecture"))
                    reflections.Add(new ReflectionPool(probe));
            }

            // This authored direct child name includes a literal slash.
            // Transform.Find would treat it as a hierarchy separator.
            Transform fittings = null;
            for (int i = 0; i < mall.childCount; ++i)
            {
                var child = mall.GetChild(i);
                if (child.name == MallFixtures.RootName) { fittings = child; break; }
            }
            if (!fittings) return; // The procedural fallback keeps its sign material intact.
            foreach (var fitted in fittings.GetComponentsInChildren<MeshRenderer>(true))
            {
                // MallFixtures owns one unique runtime atlas for the neutral
                // opal lenses, not a Resources template or a wayfinding material.
                var candidate = fitted.sharedMaterial;
                if (candidate && candidate.name == "Building Services / fixture atlas" &&
                    candidate.HasProperty(Emission))
                {
                    fixtures = candidate;
                    fixtureEmission = candidate.GetColor(Emission);
                    break;
                }
            }
        }

        static bool MainsReserve(Transform mall, Transform light, out float reserve)
        {
            reserve = 0f;
            var bank = light.parent;
            if (!bank) return false;
            var floor = bank.parent;
            if (floor == mall)
            {
                // Keep the detached pharmacy emergency battery lamp.
                reserve = .17f;
                return bank.name == "G–04  •  Farmasi" &&
                    (light.name == "Arcade light" || light.name == "North rim" ||
                     light.name == "Exit spill" || light.name == "Breaker pool");
            }
            if (!floor || floor.parent != mall) return false;
            if (floor.name == "GALERI SERI  /  LEVEL 2")
            {
                switch (bank.name)
                {
                    case "L2.01  /  Clock balcony":
                        // A low reserve under the east balcony so the existing
                        // comb labels and its upper path stay readable.
                        reserve = .22f;
                        return light.name == "Dispatch reading light" || light.name == "Balcony return";
                    case "L2.02  /  Lantern court":
                        reserve = light.name == "Gallery / lantern" ? .16f :
                                  light.name == "Gallery / front" ? .18f : 0f;
                        return light.name == "Gallery / lantern" || light.name == "Gallery / front" ||
                               light.name == "Gallery / night" || light.name == "Gallery / north" ||
                               light.name == "Stores / threshold";
                    case "L2.03  /  Stores":
                        reserve = .12f;
                        return light.name == "Stores / work lamp";
                }
                return false;
            }
            if (floor.name != "GALERI SERI  /  G") return false;
            switch (bank.name)
            {
                case "01 / Concourse":
                    // Low-level reserve under the long ground west turn;
                    // the red floor route remains visible without the torch.
                    float x = light.localPosition.x;
                    reserve = x > -14f && x < 0f ? .22f : Mathf.Abs(x) >= 20f ? .16f : 0f;
                    return light.name == "Concourse downlight";
                case "02 / Fountain court":
                    if (light.name == "Moon pool")
                    {
                        // Not fully dark under the central stairs, and keep the
                        // separately lit clock face and base ambient unchanged.
                        reserve = .11f;
                        return true;
                    }
                    reserve = .18f;
                    return light.name == "Service utility";
                case "03 / Cinema Walk":
                case "04 / Style and Tech":
                    reserve = light.name == "Recovery desk spill" ? .21f :
                              Mathf.Abs(light.localPosition.x) >= 27f ? .16f : 0f;
                    return light.name == "Wing downlight" || light.name == "Recovery desk spill";
            }
            return false;
        }

        T Own<T>(T asset) where T : Object
        {
            resources.Add(asset);
            return asset;
        }

        Material Finish(string keeper, string label)
        {
            var variant = Resources.Load<Material>("PharmacyShaders/" + keeper);
            if (!variant) throw new InvalidOperationException("Missing retained emergency lighting material.");
            return Own(new Material(variant) { name = label });
        }

        void Lamp(string label, Vector3 at, Vector3 aim, float reach, float power)
        {
            var node = new GameObject(label) { layer = 8 };
            node.transform.SetParent(root.transform, false);
            node.transform.localPosition = at;
            node.transform.localRotation = Quaternion.LookRotation(aim - at, Z);
            var lamp = node.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.shadows = LightShadows.None;
            lamp.intensity = 0f;
            lamp.range = reach;
            lamp.spotAngle = 104f;
            lamp.innerSpotAngle = 70f;
            lamp.color = LampRed;
            backup.Add(lamp);
            backupPower.Add(power);
        }

        void Fitting(Geometry housings, Geometry lenses, string label,
                     Vector3 anchor, Vector3 aim, float reach, float power,
                     float width = .42f, float depth = .19f, float height = .13f)
        {
            housings.Box(anchor, V(width, height, depth));
            var face = anchor - Y * (height * .5f);
            lenses.Quad(face - Y * .004f, X * (width * .79f), -Z * (depth * .65f));
            for (int s = -1; s <= 1; s += 2)
                lenses.Quad(anchor + Z * (s * (depth * .5f + .003f)),
                    -X * s * (width * .59f), Y * (height * .18f));
            Lamp(label, face - Y * .025f, aim, reach, power);
        }

        static void Turn(Geometry cases, Geometry lenses, float x, float y, float z, float dx, float dz)
        {
            // Recessed photolum-style arrow modules. They are rendered, not
            // part of the collision/navigation surface; directional in shape.
            var p = V(x, y, z);
            var f = V(dx, 0f, dz).normalized;
            var r = Vector3.Cross(Y, f);
            for (int s = -1; s <= 1; s += 2)
            {
                var v = r * s * .194f - f * .16f;
                var c = p + v * .5f + f * .075f;
                var a = v + v.normalized * .038f;
                var b = Vector3.Cross(a, Y).normalized * .060f;
                cases.Quad(c, a, b);
                lenses.Quad(c + Y * .004f, v, b * .58f);
            }
        }

        void BuildReturnRoute()
        {
            var backing = Finish("PlainLit", "Return circuit / charcoal battery cases");
            backing.SetColor("_BaseColor", new Color32(44, 35, 30, 255));
            backing.SetFloat("_Metallic", .38f);
            backing.SetFloat("_Smoothness", .53f);
            lens = Finish("GlowLit", "Return circuit / warm red sealed lenses");
            lens.SetColor("_BaseColor", new Color32(97, 29, 26, 255));
            lens.SetColor(Emission, Color.black);
            lens.SetTexture("_EmissionMap", null);
            lens.SetFloat("_Metallic", .04f);
            lens.SetFloat("_Smoothness", .38f);

            // Locations are fixed to the original batten, lintel, comb sign or
            // low steel rails; no new colliders or camera-facing graphics.
            var cases = new Geometry();
            var glass = new Geometry();
            Fitting(cases, glass, "01 | Stores exit", V(11.5f,7.265f,51.20f),
                V(11.5f,4f,49.04f), 6.15f, 15f, width:.39f, depth:.16f);
            Fitting(cases, glass, "02 | Gallery east beam", V(10.95f,8.691f,47.43f),
                V(9.30f,4f,44.65f), 7.7f, 17f);
            Fitting(cases, glass, "03 | Gallery west beam", V(-9.2f,8.691f,40.23f),
                V(-9.92f,4f,41.12f), 7.6f, 17f);
            Fitting(cases, glass, "04 | L2 return lintel", V(1.80f,6.443f,38.20f),
                V(1.40f,4f,39.11f), 6f, 11f, depth:.135f, height:.115f);
            Fitting(cases, glass, "05 | East down comb", V(5f,5.952f,29.06f),
                V(5f,3.22f,27.88f), 5.15f, 9.5f, depth:.13f, height:.115f);
            Fitting(cases, glass, "06 | Ground east comb", V(4.95f,2.568f,20.44f),
                V(3.65f,.06f,17.65f), 5.8f, 8.5f, depth:.13f, height:.115f);

            // Repeat the shaft edge whenever its grade changes. The strip is
            // lower than the rubber handrail and doesn't touch the moving steps.
            const int rails = 16;
            for (int j = 0; j < rails; ++j)
            {
                float lo = Mathf.Lerp(21.09f,28.40f,j/(float)rails);
                float hi = Mathf.Lerp(21.09f,28.40f,(j+1f)/rails);
                float a = Escalator.Profile(lo)+.905f, b = Escalator.Profile(hi)+.905f;
                var slope = V(0f,b-a,hi-lo);
                for (int s = -1; s <= 1; s += 2)
                {
                    var c = V(5f+s*1.215f,(a+b)*.5f,(lo+hi)*.5f);
                    cases.Quad(c, slope * -s, Y * .031f);
                    glass.Quad(c-X*s*.004f, slope * (-s*.92f), Y * .015f);
                }
            }
            // The low side fixture lights the actual treads instead of casting
            // downward from the opposite side of the smoked glass.
            float mid = 24.55f, railHeight = Escalator.Profile(mid);
            var midCase = V(6.173f,railHeight+.885f,mid);
            cases.Box(midCase,V(.094f,.072f,.25f));
            glass.Quad(midCase-X*.052f,-Z*.198f,Y*.039f);
            Lamp("07 | East stair midflight", V(6.106f,railHeight+.875f,mid),
                V(4.97f,railHeight-.08f,mid-.22f), 4f, 3.4f);

            Fitting(cases, glass, "08 | W1 cinema gateway", V(-12f,3.596f,20.02f),
                V(-12.95f,0f,21.68f), 6.2f, 12f);
            Fitting(cases, glass, "09 | Cinema south batten", V(-20.05f,4.775f,23.463f),
                V(-18.8f,0f,22.65f), 7.30f, 15f, depth:.16f);
            Fitting(cases, glass, "10 | Switch room board", V(-22f,2.661f,30.294f),
                V(-21.80f,.40f,28.57f), 5.85f, 10.6f, height:.11f, depth:.10f);

            const float u = UpperMall.Elevation + .023f, g = .023f;

            Turn(cases,glass,11.50f,u,52.10f,0,-1);
            Turn(cases,glass,11.50f,u,49.63f,0,-1);
            Turn(cases,glass,11.08f,u,46.66f,-.62f,-1);
            Turn(cases,glass,9.12f,u,44.36f,-.86f,-1);
            Turn(cases,glass,7.04f,u,42.15f,-1,-1);
            Turn(cases,glass,4.63f,u,40.11f,-.60f,-1);

            Turn(cases,glass,-12.21f,u,40.52f,1,0);
            Turn(cases,glass,-8.52f,u,40.45f,1,0);
            Turn(cases,glass,-4.82f,u,40.38f,1,0);
            Turn(cases,glass,-1.22f,u,40.26f,1,-.12f);
            Turn(cases,glass,1.38f,u,39.74f,.8f,-1);
            Turn(cases,glass,3.33f,u,38.01f,.60f,-1);
            Turn(cases,glass,4.91f,u,35.33f,0,-1);
            Turn(cases,glass,5f,u,32.76f,0,-1);
            Turn(cases,glass,5f,u,29.88f,0,-1);

            Turn(cases,glass,4.56f,g,17.95f,-1,.15f);
            Turn(cases,glass,1.25f,g,18.18f,-1,0);
            Turn(cases,glass,-2.38f,g,18.24f,-1,0);
            Turn(cases,glass,-6.10f,g,18.24f,-1,0);
            Turn(cases,glass,-9.49f,g,18.24f,-1,0);
            Turn(cases,glass,-11.98f,g,18.49f,0,1);
            Turn(cases,glass,-12f,g,20.82f,0,1);
            Turn(cases,glass,-12.53f,g,22.43f,-1,.17f);
            Turn(cases,glass,-16.34f,g,22.71f,-1,.09f);
            Turn(cases,glass,-19.62f,g,23.09f,-1,.08f);
            Turn(cases,glass,-21.57f,g,24.51f,0,1);
            Turn(cases,glass,-21.57f,g,27.21f,0,1);

            Bake(cases, backing, "Emergency circuit | enclosures");
            Bake(glass, lens, "Emergency circuit | return chevrons and lenses");
        }

        void Bake(Geometry geometry, Material finish, string name)
        {
            var mesh = Own(new Mesh { name = name });
            mesh.SetVertices(geometry.points);
            mesh.SetNormals(geometry.normals);
            mesh.SetTriangles(geometry.faces, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            var node = new GameObject(name) { layer = 8 };
            node.transform.SetParent(root.transform, false);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        sealed class Geometry
        {
            internal readonly List<Vector3> points = new List<Vector3>();
            internal readonly List<Vector3> normals = new List<Vector3>();
            internal readonly List<int> faces = new List<int>();

            internal void Quad(Vector3 center, Vector3 across, Vector3 up)
            {
                Vector3 v = center - (across + up) * .5f;
                Vector3 n = Vector3.Cross(up, across).normalized;
                int i = points.Count;
                points.Add(v);
                points.Add(v + up);
                points.Add(v + up + across);
                points.Add(v + across);
                for (int j = 0; j < 4; ++j) normals.Add(n);
                faces.Add(i); faces.Add(i+1); faces.Add(i+2);
                faces.Add(i); faces.Add(i+2); faces.Add(i+3);
            }

            internal void Box(Vector3 c, Vector3 size)
            {
                var w = X * size.x; var h = Y * size.y; var d = Z * size.z;
                Quad(c-d*.5f, w, h); Quad(c+d*.5f, -w, h);
                Quad(c-w*.5f, -d, h); Quad(c+w*.5f, d, h);
                Quad(c+h*.5f, w, d); Quad(c-h*.5f, w, -d);
            }
        }

        internal void Apply(float darkness)
        {
            if (disposed || !root || float.IsNaN(darkness)) return;
            darkness = Mathf.Clamp01(darkness);
            if (darkness == applied) return;
            applied = darkness;
            Shader.SetGlobalFloat("_CS_Brownout",darkness); // fade only the authored indirect light
            foreach (var light in mains) light.Apply(darkness);
            foreach (var pool in reflections) pool.Apply(darkness);
            if (fixtures) fixtures.SetColor(Emission, fixtureEmission * Mathf.Lerp(1f, .18f, darkness));
            // The battery circuit settles just before the last of the mains
            // fade finishes. Smooth in both directions, with no pulse or step.
            float battery = BatteryLevel(darkness);
            if (lens) lens.SetColor(Emission, LensRed * (1.15f * battery));
            for (int i = 0; i < backup.Count; ++i)
                if (backup[i]) backup[i].intensity = backupPower[i] * battery;
            if (root.activeSelf != (darkness > 0f)) root.SetActive(darkness > 0f);
        }

        static float BatteryLevel(float darkness)
        {
            float d = Math.Max(0f, Math.Min(1f, darkness / .98f));
            return d * d * (3f - 2f * d);
        }

        internal void Restore() => Apply(0f);

        public void Dispose()
        {
            if (disposed) return;
            Restore();
            disposed = true;
            if (root)
            {
                root.SetActive(false);
                Release(root);
            }
            foreach (var asset in resources) if (asset) Release(asset);
            resources.Clear();
        }

        static void Release(Object asset)
        {
            if (Application.isPlaying) Object.Destroy(asset);
            else Object.DestroyImmediate(asset);
        }
    }
}
