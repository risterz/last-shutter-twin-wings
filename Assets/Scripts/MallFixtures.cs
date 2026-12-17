// Galeri Seri / building-services fittings. Optional, static scene artwork.
// Authored mesh and original finish maps. No physics, lamps, per-frame work
// or unexpected state when a source/asset file is missing.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    public sealed class MallFixtures : IDisposable
    {
        const string Asset = "MallFixtures.bytes";
        public const string RootName = "GALERI SERI  /  BUILDING SERVICES";
        const int Atlas = 768;
        const int Limit = 35000;
        const int Layer = 8;
        static readonly string[] Sections = {
            "G04 South", "G04 North", "G Concourse West", "G Concourse East",
            "G Cross Passage", "L2 Dispatch", "L2 Escalator Return", "L2 Stores"
        };
        readonly List<Object> assets = new List<Object>(12);
        GameObject root;
        bool disposed;

        MallFixtures() {}

        public static MallFixtures Build(Transform parent)
        {
            if (!parent) throw new ArgumentNullException(nameof(parent));
            var set = new MallFixtures();
            try
            {
                using var file = PacketIO.OpenPacket(Asset);
                if (file.Length < 256 || file.Length > 3800000) throw new InvalidDataException("Invalid archive length.");
                using var plain = new GZipStream(file, CompressionMode.Decompress);
                using var rd = new BinaryReader(plain);
                if (rd.ReadUInt32() != 0x3146534c || rd.ReadInt32() != Sections.Length || rd.ReadInt32() != Atlas)
                    throw new InvalidDataException("Unknown lighting-fixture format.");

                var mat = set.Finish(rd);
                // All construction is off-screen until the complete pack passes.
                // The legacy builders preserve their original renderers on null.
                set.root = new GameObject(RootName) { layer = Layer };
                set.root.SetActive(false);
                set.root.transform.SetParent(parent, false);
                int remaining = Limit;
                for (int i = 0; i < Sections.Length; i++)
                    set.Section(rd, mat, i, ref remaining);
                if (plain.ReadByte() != -1) throw new InvalidDataException("Trailing fixture data.");
                set.root.SetActive(true);
                return set;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException ||
                                      e is ArgumentException || e is UnauthorizedAccessException ||
                                      e is UnityException)
            {
                set.Dispose();
                Debug.LogWarning("Original mall fixtures retained: " + e.Message);
                return null;
            }
        }

        T Own<T>(T obj) where T : Object
        {
            assets.Add(obj);
            return obj;
        }

        static int BigEndian(byte[] a, int i) =>
            (a[i] << 24) | (a[i + 1] << 16) | (a[i + 2] << 8) | a[i + 3];

        Texture2D ReadMap(BinaryReader rd, string name, bool linear)
        {
            int size = rd.ReadInt32();
            if (size < 100 || size > 1200000) throw new InvalidDataException("Invalid fixture atlas size.");
            var png = rd.ReadBytes(size);
            if (png.Length != size || BigEndian(png,0) != unchecked((int)0x89504e47) ||
                BigEndian(png,4) != 0x0d0a1a0a || BigEndian(png,12) != 0x49484452 ||
                BigEndian(png,16) != Atlas || BigEndian(png,20) != Atlas)
                throw new InvalidDataException("Invalid fixture atlas dimensions.");
            var map = Own(new Texture2D(Atlas, Atlas, TextureFormat.RGBA32, true, linear) { name = name });
            if (!ImageConversion.LoadImage(map, png, true)) throw new InvalidDataException("Unreadable fixture atlas.");
            map.wrapMode = TextureWrapMode.Clamp;
            map.filterMode = FilterMode.Trilinear;
            map.anisoLevel = 4;
            return map;
        }

        Material Finish(BinaryReader rd)
        {
            // Clone the exact Lit combination that the Windows builder keeps.
            // Patina is in the base map; adding an occlusion keyword would
            // introduce a shader variant that player builds can strip.
            var keeper = Resources.Load<Material>("PharmacyShaders/GlowStoneLit");
            if (!keeper) throw new InvalidDataException("Missing retained fixture material variant.");
            var baseMap = ReadMap(rd, "Fittings / enamel, steel and glass", false);
            var metalMap = ReadMap(rd, "Fittings / oxidation, occlusion and polish", true);
            var lampMap = ReadMap(rd, "Fittings / neutral opal and glass", false);
            var mat = Own(new Material(keeper) { name = "Building Services / fixture atlas" });
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_MetallicGlossMap", metalMap);
            mat.SetTexture("_BumpMap", null);
            mat.SetFloat("_BumpScale", 0f);
            mat.SetFloat("_Smoothness", 1f);
            mat.SetFloat("_Metallic", 1f);
            mat.SetTexture("_EmissionMap", lampMap);
            mat.SetColor("_EmissionColor", new Color(1.70f, 1.638f, 1.478f, 1f));
            return mat;
        }

        static float Read(BinaryReader rd, float min, float max)
        {
            float f = rd.ReadSingle();
            if (float.IsNaN(f) || f < min || f > max) throw new InvalidDataException("Fixture vertex outside mall.");
            return f;
        }

        void Section(BinaryReader rd, Material mat, int section, ref int remaining)
        {
            int count = rd.ReadInt32(), indices = rd.ReadInt32();
            if (count < 3 || count > 38000 || indices < 3 || indices % 3 != 0 || indices / 3 > remaining)
                throw new InvalidDataException("Invalid fixture section length.");
            remaining -= indices / 3;
            var positions = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                positions[i] = new Vector3(Read(rd, -33f, 33f), Read(rd, 2.78f, 7.56f), Read(rd, -12.6f, 56f));
                const float inv = 1f / short.MaxValue;
                var n = new Vector3(rd.ReadInt16() * inv, rd.ReadInt16() * inv, rd.ReadInt16() * inv);
                if (Mathf.Abs(n.sqrMagnitude - 1f) > .002f) throw new InvalidDataException("Invalid fixture normal.");
                normals[i] = n.normalized;
                uv[i] = new Vector2(rd.ReadUInt16() / 65535f, rd.ReadUInt16() / 65535f);
            }
            var triangles = new int[indices];
            for (int i = 0; i < indices; i += 3)
            {
                int a = rd.ReadUInt16(), b = rd.ReadUInt16(), c = rd.ReadUInt16();
                if (a >= count || b >= count || c >= count || a == b || a == c || b == c ||
                    Vector3.Dot(Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]), normals[a]) <= 0f)
                    throw new InvalidDataException("Invalid fixture triangle.");
                triangles[i] = a;
                triangles[i + 1] = b;
                triangles[i + 2] = c;
            }
            string label = Sections[section];
            var mesh = Own(new Mesh { name = label, indexFormat = IndexFormat.UInt16 });
            mesh.vertices = positions;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.SetTriangles(triangles, 0, false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            var piece = new GameObject(label) { layer = Layer };
            piece.transform.SetParent(root.transform, false);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Simple;
            mesh.UploadMeshData(true);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (root)
            {
                root.SetActive(false);
                Object.Destroy(root);
            }
            foreach (var asset in assets)
                if (asset) Object.Destroy(asset);
            assets.Clear();
        }
    }
}

