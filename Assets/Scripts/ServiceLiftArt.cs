// GALERI SERI / LIF SERVIS 04
// Visual fabrication only. Existing ShopperAlcove and film own all timing,
// light, pathing, collision, actions, network and transform displacement.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    public sealed class ServiceLiftArt : IDisposable
    {
        const string Resource = "ServiceLift04/ServiceLift04";
        const int Atlas = 1024, RawLimit = 4100000;
        static readonly string[] Names = {
            "Landing","WestLead","WestReturn","EastLead","EastReturn","DigitG","Digit2","Digit1","Halo"
        };
        readonly List<Object> owned = new List<Object>(15);
        readonly GameObject[] parts = new GameObject[9];
        Transform root;
        int digit = -1;
        float arrivalAge;
        bool haloOn, disposed;
#if TWINS_QA
        bool sawOpen;
        internal int ActualDigit => digit;
#endif
        T Own<T>(T obj) where T : Object { owned.Add(obj); return obj; }

        internal Transform Leaf(int index)
        {
            if (index < 0 || index > 3) throw new ArgumentOutOfRangeException(nameof(index));
            return parts[index + 1].transform;
        }

        static ServiceLiftArt Create(Transform parent, bool low, bool graphics)
        {
            var art = new ServiceLiftArt();
            try
            {
                art.Build(parent, low, graphics);
                return art;
            }
            catch
            {
                art.Dispose();
                throw;
            }
        }

        internal static ServiceLiftArt TryCreate(Transform parent)
        {
            try { return Create(parent, TwinWebQuality.Low, true); }
            catch (Exception ex)
            {
                Debug.LogWarning("GS_SERVICE_LIFT_FALLBACK " + ex.Message);
                return null;
            }
        }

        static GameObject Child(Transform parent, string name, bool active = true)
        {
            var go = new GameObject(name) { layer = 8 };
            go.transform.SetParent(parent, false);
            if (!active) go.SetActive(false);
            return go;
        }

        Texture2D Map(BinaryReader rdr, string label, bool linear, bool graphics)
        {
            int length = rdr.ReadInt32();
            if (length < 32 || length > 1500000) throw new InvalidDataException("Lift map length " + label);
            byte[] bytes = rdr.ReadBytes(length);
            if (bytes.Length != length || bytes[0] != 137 || bytes[1] != 80 || bytes[2] != 78 || bytes[3] != 71 ||
                (bytes[16]<<24 | bytes[17]<<16 | bytes[18]<<8 | bytes[19]) != Atlas ||
                (bytes[20]<<24 | bytes[21]<<16 | bytes[22]<<8 | bytes[23]) != Atlas)
                throw new InvalidDataException("Lift map header " + label);
            if (!graphics) return null;
            var map = Own(new Texture2D(Atlas, Atlas, TextureFormat.RGBA32, true, linear) {
                name = "GS_L04_" + label, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            });
            if (!ImageConversion.LoadImage(map, bytes, true))
                throw new InvalidDataException("Unreadable lift finish " + label);
            return map;
        }

        Material Finish(string key, string label, bool graphics)
        {
            var exemplar = Resources.Load<Material>("PharmacyShaders/" + key);
            if (!exemplar || !exemplar.shader || graphics && !exemplar.shader.isSupported)
                throw new InvalidOperationException("Missing lift material family " + key);
            return Own(new Material(exemplar) { name = label });
        }

        static bool Finite(float f) => !float.IsInfinity(f) && !float.IsNaN(f);

        static bool LocalEnvelope(string name, Vector3 p)
        {
            if (!Finite(p.x) || !Finite(p.y) || !Finite(p.z) ||
                p.x < 9.80f || p.x > 12.205f || p.y < -.0001f || p.y > 3.003f ||
                p.z < 12.531f || p.z > 12.971f) return false;
            switch (name)
            {
                case "WestLead": return p.x >= 10.33f - .0002f && p.x <= 10.85f + .0002f &&
                    p.y >= .0134f && p.y < 2.433f && p.z < 12.7062f; // Original West lead + its removable 04 plaque, measured z 12.706 m.
                case "EastLead": return p.x >= 10.85f - .0002f && p.x <= 11.52f + .0002f &&
                    p.y >= .0134f && p.y < 2.433f && p.z < 12.801f;
                case "WestReturn": return p.x >= 9.81f - .0002f && p.x <= 10.33f + .0002f &&
                    p.y >= .0134f && p.y < 2.433f && p.z < 12.621f;
                case "EastReturn": return p.x >= 11.52f - .0002f && p.x <= 12.19f + .0002f &&
                    p.y >= .0134f && p.y < 2.433f && p.z < 12.621f;
                case "Landing": return p.y <= .014f || p.y > 2.440f;
                case "Halo": return p.y > 1.244f && p.y < 1.312f && p.z < 12.791f;
                default: return p.y > 2.474f && p.y < 2.603f && p.z >= 12.9644f;
            }
        }

        void Build(Transform parent, bool low, bool graphics)
        {
            if (!parent) throw new ArgumentNullException(nameof(parent));
            var asset = Resources.Load<TextAsset>(Resource);
            if (!asset || asset.bytes.Length < 2000 || asset.bytes.Length > 2650000)
                throw new InvalidDataException("Missing lift mesh packet");
            using var buffer = new MemoryStream(asset.bytes, false);
            using var gz = new GZipStream(buffer, CompressionMode.Decompress);
            using var plain = new MemoryStream(3000000);
            var tile = new byte[16384];
            int bytes;
            while ((bytes = gz.Read(tile, 0, tile.Length)) != 0)
            {
                if (plain.Length + bytes > RawLimit) throw new InvalidDataException("Oversized lift packet");
                plain.Write(tile, 0, bytes);
            }
            plain.Position = 0;
            using var rd = new BinaryReader(plain, Encoding.UTF8, true);
            if (rd.ReadUInt32() != 0x31344c53) throw new InvalidDataException("Unrecognised lift packet");
            root = Child(parent, "L04 / Brushed landing fixtures", false).transform;
            var metal = Finish("StoneLit", "L04 / Hairline steel and dark glass", graphics);
            metal.SetColor("_BaseColor", Color.white);
            metal.SetFloat("_Metallic", 1f); metal.SetFloat("_Smoothness", 1f);
            metal.SetFloat("_BumpScale", .72f); metal.SetFloat("_SmoothnessTextureChannel", 0);
            metal.SetTexture("_BaseMap", Map(rd, "Paint", false, graphics));
            metal.SetTexture("_MetallicGlossMap", Map(rd, "Satin", true, graphics));
            metal.SetTexture("_BumpMap", Map(rd, "Relief", true, graphics));
            metal.SetTextureScale("_BaseMap", Vector2.one);
            metal.SetTextureOffset("_BaseMap", Vector2.zero);
            metal.EnableKeyword("_NORMALMAP"); metal.EnableKeyword("_METALLICSPECGLOSSMAP");
            metal.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            metal.DisableKeyword("_EMISSION");
            var led = Finish("GlowLit", "L04 / Red dot-matrix diodes", graphics);
            led.SetColor("_BaseColor", new Color32(162,35,19,255));
            led.SetColor("_EmissionColor", new Color(1.11f,.099f,.037f,1f));
            led.SetTexture("_EmissionMap", Texture2D.whiteTexture);
            led.SetFloat("_Metallic", 0f); led.SetFloat("_Smoothness", .22f);
            led.EnableKeyword("_EMISSION");
            int total = 0;
            for (int i = 0; i < 2; ++i)
            {
                bool tier = i == 0;
                if (rd.ReadByte() != Names.Length) throw new InvalidDataException("Unrecognised lift mesh count");
                for (int j = 0; j < Names.Length; ++j)
                {
                    string name = Encoding.ASCII.GetString(rd.ReadBytes(rd.ReadByte()));
                    int count = checked((int)rd.ReadUInt32());
                    if (name != Names[j] || count < 3 || count > 13200 || count % 3 != 0)
                        throw new InvalidDataException("Unrecognised lift mesh " + name);
                    if (tier != low)
                    {
                        plain.Seek(count * 20L, SeekOrigin.Current);
                        continue;
                    }
                    var vertices = new Vector3[count];
                    var uv = new Vector2[count];
                    var indexed = new int[count];
                    for (int k = 0; k < count; ++k)
                    {
                        var p = new Vector3(rd.ReadSingle(), rd.ReadSingle(), rd.ReadSingle());
                        var tex = new Vector2(rd.ReadSingle(), rd.ReadSingle());
                        if (!LocalEnvelope(name, p) ||
                            !Finite(tex.x) || !Finite(tex.y) || tex.x <= 0 || tex.x >= 1 || tex.y <= 0 || tex.y >= 1)
                            throw new InvalidDataException("Lift spatial contract failed: " + name + "/" + p.ToString("F4"));
                        vertices[k] = p; uv[k] = tex; indexed[k] = k;
                        if (k % 3 == 2)
                        {
                            Vector3 a = p - vertices[k-2], b = vertices[k-1] - vertices[k-2];
                            if (Vector3.Cross(a, b).sqrMagnitude < 1e-19f)
                                throw new InvalidDataException("Degenerate lift face " + name);
                        }
                    }
                    var mesh = Own(new Mesh { name = "GS_L04_" + name });
                    mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = indexed;
                    mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                    mesh.UploadMeshData(true);
                    parts[j] = Child(root, name, j < 5);
                    parts[j].AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = parts[j].AddComponent<MeshRenderer>();
                    r.sharedMaterial = j < 5 ? metal : led;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Simple;
                    total += count / 3;
                }
            }
            if (total < 650 || total > 14000 || plain.Position != plain.Length)
                throw new InvalidDataException("Lift packet tail or count is invalid");
            parts[8].transform.SetParent(parts[3].transform, false);
            if (graphics) root.gameObject.SetActive(true);
            Pose(0f,0f);
            Debug.Log("GS_SERVICE_LIFT preset=" + (low ? "low" : "high") + " meshes=9 triangles=" + total +
                      " collar=original sequence=2,1,G");
        }

        // The guest can receive an older snapshot after extrapolating a frame.
        // Only the indicator and halo latch during the initial door approach.
        // Pose(0) starts a fresh reveal; full opening also ends this latch.
        // The camera, doors, sound and shared clock still use the original age.
        static int Glyph(float seconds) => seconds <= .0001f ? 0 : seconds < .142f ? 1 : seconds < .284f ? 2 : 0;
        internal void Pose(float seconds, float opening)
        {
            arrivalAge = seconds <= .0001f || seconds >= 1.60f
                ? 0f : Mathf.Max(arrivalAge, seconds);
            int state = Glyph(arrivalAge);
            bool call = state != 0;
            if (state != digit)
            {
                for (int i = 0; i < 3; ++i) parts[5 + i].SetActive(i == state);
                digit = state;
#if TWINS_QA
                Debug.Log("GS_SERVICE_LIFT_POSE floor=" + (state == 0 ? "G" : state == 1 ? "2" : "1") +
                          " t=" + seconds.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) +
                          " p=" + opening.ToString("F5", System.Globalization.CultureInfo.InvariantCulture));
#endif
            }
            if (call != haloOn)
            {
                parts[8].SetActive(call);
                haloOn = call;
            }
#if TWINS_QA
            bool visible = opening > .0001f;
            if (visible != sawOpen)
            {
                sawOpen = visible;
                Debug.Log("GS_SERVICE_LIFT_DOOR open=" + (visible ? 1 : 0) +
                          " t=" + seconds.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) +
                          " p=" + opening.ToString("F5", System.Globalization.CultureInfo.InvariantCulture) +
                          " floor=" + (digit == 0 ? "G" : digit == 1 ? "2" : "1"));
            }
#endif
        }

        static void Release(Object item)
        {
            if (Application.isPlaying) Object.Destroy(item); else Object.DestroyImmediate(item);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (root) { root.gameObject.SetActive(false); Release(root.gameObject); }
            foreach (var x in owned) if (x) Release(x);
            owned.Clear();
        }

#if UNITY_EDITOR
        public static void VerifyForBuild()
        {
            var parent = new GameObject("Temporary Service Lift 04 import check") { hideFlags = HideFlags.HideAndDontSave };
            parent.SetActive(false);
            try
            {
                foreach (bool low in new[] { true, false })
                {
                    using var rig = Create(parent.transform, low, false);
                    if (rig.parts[5].activeSelf == false) throw new InvalidOperationException("Lift idle display");
                    foreach (var t in new[] { .090f, .193f, .315f, .421f, 3.90f, .090f, 0f })
                    {
                        int ought = t == .090f ? 1 : t == .193f ? 2 : 0;
                        rig.Pose(t, 0f);
                        if (rig.digit != ought || !rig.parts[5 + ought].activeSelf ||
                            rig.parts[8].activeSelf != (ought > 0))
                            throw new InvalidOperationException("Lift local-time display regression");
                    }
                    // Replay the observed out-of-order guest ages, including
                    // a late frame from before G, then begin a second reveal.
                    var ages = new[] { .006f, .185f, .100f, .192f, .337f, .208f, 0f, .085f, 0f };
                    var codes = new[] { 1, 2, 2, 2, 0, 0, 0, 1, 0 };
                    for (int i=0; i<ages.Length; i++)
                    {
                        rig.Pose(ages[i], 0f);
                        if (rig.digit != codes[i] || !rig.parts[5+codes[i]].activeSelf ||
                            rig.parts[8].activeSelf != (codes[i] > 0))
                            throw new InvalidOperationException("Lift guest display rewound");
                    }
                    if (rig.parts[8].transform.parent != rig.Leaf(2))
                        throw new InvalidOperationException("Lift call display isn't attached to moving leaf");
                    foreach (var g in rig.parts)
                        if (g.GetComponent<Collider>() || g.GetComponent<Light>() || g.GetComponent<Camera>())
                            throw new InvalidOperationException("Lift art added a gameplay surface");
                    Debug.Log("GS_SERVICE_LIFT_IMPORT_OK preset=" + (low ? "low" : "high") + " timed-display");
                }
            }
            finally { Object.DestroyImmediate(parent); }
        }
#endif
    }
}

