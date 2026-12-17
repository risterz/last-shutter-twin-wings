// GALERI SERI / outside the glazing. Static game geometry, not a background
// picture. The city and lamp coordinates are local to the Level 2 art root.
using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastShutter
{
    internal static class KualaLumpurDistrict
    {
        const int Signature = 0x31444c4b; // KLD1: groups of outward-wound quads
        static readonly string[] Sectors = {
            "Boulevards and guideway", "North precinct", "West precinct", "Bukit Nanas and outer blocks"
        };

        // UpperMall owns the meshes, atlas and single shared material and
        // releases them on scene restart. No colliders, dynamic lights or ticks.
        internal static void Build(Transform parent)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!lit) throw new InvalidOperationException("City district requires URP Lit.");
            var atlas = NightCityData.Keep(NightCityData.Texture("District.png"));
            var surface = NightCityData.Keep(new Material(lit) { name = "KL / Glass, concrete and night offices" });
            surface.SetTexture("_BaseMap", atlas);
            surface.SetColor("_BaseColor", new Color(.23f, .23f, .23f, 1f));
            surface.SetFloat("_Smoothness", .04f);
            surface.SetFloat("_Metallic", 0f);
            surface.EnableKeyword("_EMISSION");
            surface.SetColor("_EmissionColor", Color.white * .94f);
            surface.SetTexture("_EmissionMap", atlas);

            using (var packed = NightCityData.Open("District.bytes"))
            using (var gzip = new GZipStream(packed, CompressionMode.Decompress))
            using (var data = new BinaryReader(gzip))
            {
                if (data.ReadInt32() != Signature || data.ReadInt32() != Sectors.Length)
                    throw new InvalidDataException("Mismatched city mesh version.");
                foreach (string label in Sectors)
                {
                    var mesh = ReadGroup(data, label);
                    var go = new GameObject(label) { layer = parent.gameObject.layer };
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = surface;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                }
                if (gzip.ReadByte() >= 0) throw new InvalidDataException("Unexpected city geometry.");
            }
        }

        static float[] Numbers(BinaryReader data, int count)
        {
            int size = count * sizeof(float);
            byte[] source = data.ReadBytes(size);
            if (source.Length != size) throw new EndOfStreamException("Incomplete district mesh.");
            if (!BitConverter.IsLittleEndian)
                for (int n = 0; n < size; n += 4) Array.Reverse(source, n, 4);
            var values = new float[count];
            Buffer.BlockCopy(source, 0, values, 0, size);
            return values;
        }

        static Mesh ReadGroup(BinaryReader data, string label)
        {
            int quads = data.ReadInt32();
            if (quads < 1 || quads > 16380) throw new InvalidDataException("Invalid district sector: " + label);
            int count = quads * 4;
            var xyz = Numbers(data, count * 3);
            var st = Numbers(data, count * 2);
            var positions = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            var indices = new int[quads * 6];
            for (int k = 0; k < count; ++k)
            {
                var p = new Vector3(xyz[k*3], xyz[k*3+1], xyz[k*3+2]);
                float u = st[k*2], v = st[k*2+1];
                if (!(p.sqrMagnitude < 16000f && u >= 0 && u <= 1 && v >= 0 && v <= 1))
                    throw new InvalidDataException("Invalid city vertex in " + label);
                positions[k] = p;
                uv[k] = new Vector2(u,v);
            }
            for (int q = 0; q < quads; q++)
            {
                int a = q*4, t = q*6;
                Vector3 n = Vector3.Cross(positions[a+1]-positions[a], positions[a+2]-positions[a]);
                if (!(n.sqrMagnitude > 1e-14f)) throw new InvalidDataException("Zero-area face in " + label);
                n /= Mathf.Sqrt(n.sqrMagnitude);
                normals[a] = normals[a+1] = normals[a+2] = normals[a+3] = n;
                indices[t] = a; indices[t+1] = a+1; indices[t+2] = a+2;
                indices[t+3] = a; indices[t+4] = a+2; indices[t+5] = a+3;
            }
            var mesh = NightCityData.Keep(new Mesh { name = "KL / " + label });
            mesh.vertices = positions; mesh.normals = normals; mesh.uv = uv;
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}

