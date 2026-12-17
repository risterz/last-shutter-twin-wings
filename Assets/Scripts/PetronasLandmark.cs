using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    // Original KLCC model. Its local origin is the midpoint between the towers
    // at grade; source dimensions in metres. No colliders, active lights or Update.
    public sealed class PetronasLandmark
    {
        readonly GameObject root;
        PetronasLandmark(GameObject site) { root = site; }

        Mesh detailed, distant;
        Texture2D atlas;
        Material steel;

        public static Transform Build(Transform parent)
        {
            var root = new GameObject("KLCC | Petronas Twin Towers");
            root.transform.SetParent(parent, false);
            var model = new PetronasLandmark(root);
            try
            {
                model.LoadModel();
                return root.transform;
            }
            catch
            {
                root.SetActive(false);
                Release(root);
                throw;
            }
        }

        void LoadModel()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!lit) throw new InvalidOperationException("KLCC requires URP/Lit.");
            using (var raw = NightCityData.Open("Petronas.bytes"))
            using (var stream = new GZipStream(raw, CompressionMode.Decompress))
            using (var reader = new BinaryReader(stream))
            {
                if (reader.ReadUInt32() != 0x31434c4b) throw new InvalidDataException("Invalid KLCC model.");
                int side = reader.ReadUInt16();
                if (side != 512) throw new InvalidDataException("Invalid KLCC light atlas.");
                atlas = NightCityData.Keep(new Texture2D(side, side, TextureFormat.RGBA32, true, false)
                {
                    name = "KLCC | architectural lighting",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Trilinear,
                    anisoLevel = 4
                });
                // The packet contains level zero only. Generate its complete mip
                // pyramid locally after populating the base colour array.
                byte[] pixels = reader.ReadBytes(side * side * 3);
                if (pixels.Length != side * side * 3)
                    throw new EndOfStreamException("Truncated KLCC lighting atlas.");
                var colours = new Color32[side * side];
                for (int i = 0, j = 0; i < colours.Length; ++i, j += 3)
                    colours[i] = new Color32(pixels[j], pixels[j + 1], pixels[j + 2], 255);
                atlas.SetPixels32(colours, 0);
                atlas.Apply(true, true);
                steel = NightCityData.Keep(new Material(lit) { name = "KLCC | blue glass and silver fins" });
                steel.SetColor("_BaseColor", Color.white);
                steel.SetFloat("_Metallic", .32f);
                steel.SetFloat("_Smoothness", .48f);
                steel.SetTexture("_BaseMap", atlas);
                steel.EnableKeyword("_EMISSION");
                steel.SetTexture("_EmissionMap", atlas);
                steel.SetColor("_EmissionColor", Color.white * 2.65f);
                var near = ReadMesh(reader, "88 storeys | skybridge", ref detailed);
                var far = ReadMesh(reader, "Setbacks | distant", ref distant);
                var lod = root.AddComponent<LODGroup>();
                lod.SetLODs(new[] {
                    new LOD(.165f, new Renderer[] { near }),
                    new LOD(0f, new Renderer[] { far })
                });
                lod.RecalculateBounds();
            }
        }

        // KLC1: each face has 3 or 4 unique corners in Unity order. Signed X/Z
        // and unsigned Y are centimetres. UVs address a shared, mipmapped atlas.
        MeshRenderer ReadMesh(BinaryReader reader, string label, ref Mesh mesh)
        {
            int quads = reader.ReadInt32(), tris = reader.ReadInt32();
            if (quads < 1 || quads > 100000 || tris < 0 || tris > 50000)
                throw new InvalidDataException("Damaged KLCC face counts.");
            int n = quads * 4 + tris * 3;
            var v = new Vector3[n];
            var uv = new Vector2[n];
            var ix = new int[quads * 6 + tris * 3];
            for (int i = 0; i < n; i++)
            {
                v[i] = new Vector3(reader.ReadInt16(), reader.ReadUInt16(), reader.ReadInt16()) * .01f;
                uv[i] = new Vector2(reader.ReadUInt16(), reader.ReadUInt16()) / 65535f;
            }
            int cursor = 0;
            for (int i = 0; i < quads * 4; i += 4)
            {
                ix[cursor++] = i; ix[cursor++] = i + 1; ix[cursor++] = i + 2;
                ix[cursor++] = i; ix[cursor++] = i + 2; ix[cursor++] = i + 3;
            }
            for (int i = 4 * quads; i < n; ++i) ix[cursor++] = i;
            mesh = NightCityData.Keep(new Mesh { name = "KLCC | " + label });
            if (n > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.SetTriangles(ix, 0, true);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            var t = new GameObject(mesh.name);
            t.transform.SetParent(root.transform, false);
            t.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = t.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = steel;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return renderer;
        }

        static void Release(Object item)
        {
            if (!item) return;
            if (Application.isPlaying) Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }
    }
}
