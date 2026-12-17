using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    // Real Blender meshes; only the water UV field advances after construction.
    // The square basin and thin mast use the original MallExpansion colliders.
    public sealed class AtriumFountain : IDisposable
    {
        public const string RootName = "GALERI SERI  /  ATRIUM FOUNTAIN";
        public const string PacketName = "AtriumFountain.bytes";
        public double WaterSeconds { get; private set; }

        static readonly string[] Groups = { "Foundation", "Pool surface", "Falling water", "Impact ripples" };
        static readonly int FlowTime = Shader.PropertyToID("_FlowTime");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        readonly List<Object> owned = new List<Object>(14);
        GameObject fountain;
        Material pool, falls, impact;
        bool disposed;

        public static AtriumFountain Build(Transform parent)
        {
            if (!parent) throw new ArgumentNullException(nameof(parent));
            var set = new AtriumFountain();
            try
            {
                var lit = Resources.Load<Material>("PharmacyShaders/StoneLit");
                var flow = Resources.Load<Shader>("AtriumFountainFlow");
                if (!lit || !lit.shader || !lit.shader.isSupported || !flow || !flow.isSupported)
                    throw new InvalidDataException("The fountain water shader is not available.");

                using (var file = PacketIO.OpenPacket(PacketName))
                {
                    if (file.Length < 256 || file.Length > 3_000_000)
                        throw new InvalidDataException("Fountain archive length.");
                    using (var plain = new GZipStream(file, CompressionMode.Decompress))
                    using (var rd = new BinaryReader(plain))
                    {
                        if (rd.ReadUInt32() != 0x31544641u || rd.ReadByte() != Groups.Length)
                            throw new InvalidDataException("Expected an AFT1 fountain.");
                        var shell = set.MakeMaterials(rd, lit, flow);
                        set.fountain = new GameObject(RootName) { layer = 8 };
                        set.fountain.SetActive(false);
                        set.fountain.transform.SetParent(parent, false);
                        set.fountain.transform.localPosition = new Vector3(0f, 0f, 23f);
                        int triBudget = 25_000;
                        for (int i = 0; i < Groups.Length; ++i) set.ReadPart(rd, shell[i], i, ref triBudget);
                        if (plain.ReadByte() != -1) throw new InvalidDataException("Unexpected fountain trailing data.");
                        set.fountain.SetActive(true);
                    }
                }
                return set;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException ||
                                      e is ArgumentException || e is UnauthorizedAccessException ||
                                      e is UnityException || e is InvalidOperationException)
            {
                set.Dispose();
                Debug.LogWarning("Original atrium fountain retained: " + e.Message, parent);
                return null;
            }
        }

        T Keep<T>(T obj) where T : Object
        {
            owned.Add(obj);
            return obj;
        }

        static uint BigEndian(byte[] b, int i) => ((uint)b[i] << 24) | ((uint)b[i+1] << 16) |
                                                  ((uint)b[i+2] << 8) | b[i+3];

        Texture2D ReadMap(BinaryReader rd, string name, int w, int h, bool linear, bool repeat)
        {
            int n = rd.ReadInt32();
            if (n < 128 || n > 900000) throw new InvalidDataException("Invalid fountain bitmap length.");
            var png = rd.ReadBytes(n);
            if (png.Length != n || BigEndian(png, 0) != 0x89504e47u || BigEndian(png, 4) != 0x0d0a1a0au ||
                BigEndian(png, 12) != 0x49484452u || BigEndian(png, 16) != (uint)w || BigEndian(png, 20) != (uint)h)
                throw new InvalidDataException("Fountain bitmap dimensions or signature.");
            var map = Keep(new Texture2D(w, h, TextureFormat.RGBA32, true, linear) { name = name });
            if (!ImageConversion.LoadImage(map, png, true)) throw new InvalidDataException("Could not read fountain bitmap.");
            map.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            map.filterMode = FilterMode.Trilinear;
            map.anisoLevel = repeat ? 8 : 4;
            return map;
        }

        Material[] MakeMaterials(BinaryReader rd, Material lit, Shader flow)
        {
            var stone = ReadMap(rd, "Fountain / limestone, bronze and mosaic", 768, 768, false, false);
            var metal = ReadMap(rd, "Fountain / metallic and polish", 768, 768, true, false);
            var liquid = ReadMap(rd, "Fountain / basin water", 256, 256, false, true);
            var normals = ReadMap(rd, "Fountain / low-angle ripples AG", 256, 256, true, true);
            var streak = ReadMap(rd, "Fountain / aeration field", 128, 512, true, true);
            var solid = Keep(new Material(lit) { name = "Fountain | carved limestone and bronze" });
            solid.SetTexture(BaseMap, stone);
            solid.SetColor("_BaseColor", Color.white);
            // Clone the already-retained StoneLit variant: single-keyword
            // variants may be stripped even though they run in the Editor.
            solid.SetTexture("_MetallicGlossMap", metal);
            solid.SetTexture("_BumpMap", normals);
            solid.SetFloat("_BumpScale", 0f);
            solid.SetFloat("_Metallic", 1f);
            solid.SetFloat("_Smoothness", .94f);
            solid.EnableKeyword("_METALLICSPECGLOSSMAP");
            solid.EnableKeyword("_NORMALMAP");

            pool = Keep(new Material(lit) { name = "Fountain | visible reservoir" });
            pool.SetTexture(BaseMap, liquid);
            pool.SetTexture("_BumpMap", normals);
            pool.SetColor("_BaseColor", Color.white);
            var poolFinish = Keep(new Texture2D(1, 1, TextureFormat.RGBA32, false, true)
                { name = "Fountain / uniform reservoir polish" });
            poolFinish.SetPixel(0, 0, new Color32(43, 0, 0, 219));
            poolFinish.Apply(false, true);
            pool.SetTexture("_MetallicGlossMap", poolFinish);
            pool.SetFloat("_Metallic", 1f);
            pool.SetFloat("_Smoothness", 1f);
            pool.EnableKeyword("_METALLICSPECGLOSSMAP");
            pool.SetFloat("_BumpScale", .63f);
            pool.EnableKeyword("_NORMALMAP");

            falls = Keep(new Material(flow) { name = "Fountain | gravity-driven sheets", renderQueue = 3010 });
            falls.SetTexture("_FlowMap", streak);
            falls.SetColor("_Veil", new Color(.70f, .76f, .755f, 1f));
            impact = Keep(new Material(flow) { name = "Fountain | surface foam", renderQueue = 3020 });
            impact.SetTexture("_FlowMap", streak);
            impact.SetColor("_Veil", new Color(.78f, .81f, .79f, 1f));
            impact.SetFloat("_Impact", 1f);
            return new[] { solid, pool, falls, impact };
        }

        void ReadPart(BinaryReader rd, Material finish, int part, ref int triangleBudget)
        {
            int which = rd.ReadByte(), size = rd.ReadUInt16(), count = rd.ReadInt32();
            if (which != part || size < 3 || size > 27000 || count < 3 || count % 3 != 0 ||
                count / 3 > triangleBudget)
                throw new InvalidDataException("Fountain mesh dimensions.");
            triangleBudget -= count / 3;
            var vertices = new Vector3[size];
            var normals = new Vector3[size];
            var uv = new Vector2[size];
            var mask = new Vector2[size];
            const float positionUnit = 1f / 16384f;
            const float normalUnit = 1f / 32767f;
            const float uvUnit = 1f / 4096f;
            const float maskUnit = 1f / 65535f;
            for (int i = 0; i < size; ++i)
            {
                var at = new Vector3(rd.ReadInt16() * positionUnit, rd.ReadInt16() * positionUnit,
                                     rd.ReadInt16() * positionUnit);
                if (Mathf.Abs(at.x) > 2f || Mathf.Abs(at.z) > 2f || at.y < 0f || at.y > 1.59f)
                    throw new InvalidDataException("Fountain mesh left its existing collision envelope.");
                var n = new Vector3(rd.ReadInt16() * normalUnit, rd.ReadInt16() * normalUnit,
                                    rd.ReadInt16() * normalUnit);
                if (Mathf.Abs(n.sqrMagnitude - 1f) > .002f) throw new InvalidDataException("Fountain normal.");
                vertices[i] = at;
                normals[i] = n.normalized;
                uv[i] = new Vector2(rd.ReadInt16() * uvUnit, rd.ReadInt16() * uvUnit);
                mask[i] = new Vector2(rd.ReadUInt16() * maskUnit, rd.ReadUInt16() * maskUnit);
            }
            var indices = new int[count];
            for (int i = 0; i < count; i += 3)
            {
                int a = rd.ReadUInt16(), b = rd.ReadUInt16(), c = rd.ReadUInt16();
                if (a >= size || b >= size || c >= size || a == b || a == c || c == b ||
                    Vector3.Dot(Vector3.Cross(vertices[b]-vertices[a], vertices[c]-vertices[a]), normals[a]) <= 0f)
                    throw new InvalidDataException("Fountain triangle.");
                indices[i] = a;
                indices[i+1] = b;
                indices[i+2] = c;
            }

            string label = Groups[part];
            var mesh = Keep(new Mesh { name = label, indexFormat = IndexFormat.UInt16 });
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            if (part >= 2) mesh.uv2 = mask;
            mesh.SetTriangles(indices, 0, false);
            mesh.RecalculateBounds();
            if (part < 2) mesh.RecalculateTangents();
            var node = new GameObject(label) { layer = 8 };
            node.transform.SetParent(fountain.transform, false);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = part == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = part < 2;
            renderer.reflectionProbeUsage = part < 2 ? ReflectionProbeUsage.Simple : ReflectionProbeUsage.Off;
            mesh.UploadMeshData(true);
        }

        // The director governs pause, map, title and both cinematic policies.
        // No unscaled global shader clock, duplicate MonoBehaviour or physics.
        public void Tick(float dt)
        {
            if (disposed || !(dt > 0f) || float.IsInfinity(dt)) return;
            WaterSeconds += Mathf.Min(dt, .0667f);
            float t = (float)(WaterSeconds % 400d);
            falls.SetFloat(FlowTime, t);
            impact.SetFloat(FlowTime, t);
            pool.SetTextureOffset(BaseMap, new Vector2(Mathf.Repeat(t*.0325f, 1f), Mathf.Repeat(-t*.0475f, 1f)));
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (fountain)
            {
                fountain.SetActive(false);
                Object.Destroy(fountain);
            }
            for (int i = owned.Count - 1; i >= 0; --i) if (owned[i]) Object.Destroy(owned[i]);
            owned.Clear();
        }
    }
}

