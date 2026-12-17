using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LastShutter
{
    /// <summary>
    /// Product groups authored in metres by ArtSources/Stock/CentralEast.
    /// EAS3 stores split normals, UVs and indexed geometry, not procedural primitives.
    /// One material and renderer per group; the printed atlas is shared by all four shops.
    /// </summary>
    public static class ShopStockCentralEast
    {
        const string Root = "ShopStock/CentralEast/";

        public static bool Build(Transform parent, string key)
        {
            switch (key)
            {
                case "FamilyMart": case "Padini": case "MrDiy": case "Tealive": break;
                default: return false;
            }
            return BuildPack(parent, key, Root);
        }

        // Also used by the pharmacy worktop, which has its own scale and printed artwork.
        internal static bool BuildPack(Transform parent, string key, string folder)
        {
            var blob = Resources.Load<TextAsset>(folder + key);
            var finish = Resources.Load<Texture2D>(folder + "Finish");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!parent || !blob || !finish || !lit)
                throw new InvalidOperationException("Missing shop stock resources: " + key);

            // Only runtime-created native resources belong to this instance. The atlas
            // and the compact, imported TextAssets are managed by the resource loader.
            var generated = new List<Object>(18);
            var handle = parent.gameObject.scene.handle;
            void Release(Scene ending)
            {
                if (ending.handle != handle) return;
                SceneManager.sceneUnloaded -= Release;
                foreach (var item in generated)
                    if (item) Object.Destroy(item);
                generated.Clear();
            }
            SceneManager.sceneUnloaded += Release;
            using (var stream = new MemoryStream(blob.bytes, false))
            using (var unzip = new GZipStream(stream, CompressionMode.Decompress))
            using (var reader = new BinaryReader(unzip, Encoding.UTF8))
            {
                if (reader.ReadUInt32() != 0x33534145) throw new InvalidDataException(key + ": expected EAS3.");
                var groups = reader.ReadInt32();
                if (groups < 7 || groups > 12) throw new InvalidDataException(key + ": bad group count.");
                for (int i = 0; i < groups; ++i)
                {
                    string label = Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadByte()));
                    float gloss = reader.ReadSingle(), metal = reader.ReadSingle(), light = reader.ReadSingle();
                    int vertices = reader.ReadInt32(), triangles = reader.ReadInt32();
                    if (vertices < 3 || vertices > 65535 || triangles < 1 || triangles > 10000)
                        throw new InvalidDataException(key + ": invalid mesh size for " + label);
                    var pos = new Vector3[vertices];
                    var nrm = new Vector3[vertices];
                    var tan = new Vector4[vertices];
                    var uv = new Vector2[vertices];
                    var indices = new int[triangles * 3];
                    for (int v = 0; v < vertices; ++v)
                    {
                        pos[v] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                        nrm[v] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                        var axis = Mathf.Abs(nrm[v].y) < .99f ? Vector3.up : Vector3.forward;
                        var dir = Vector3.Cross(axis, nrm[v]).normalized;
                        tan[v] = new Vector4(dir.x, dir.y, dir.z, 1f);
                        uv[v] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                    }
                    for (int f = 0; f < indices.Length; ++f)
                    {
                        indices[f] = reader.ReadUInt16();
                        if (indices[f] >= vertices) throw new InvalidDataException(label + ": invalid triangle.");
                    }
                    var mesh = new Mesh { name = key + " / " + label };
                    generated.Add(mesh);
                    mesh.vertices = pos;
                    mesh.normals = nrm;
                    mesh.tangents = tan;
                    mesh.uv = uv;
                    mesh.SetTriangles(indices, 0, true);
                    var mat = new Material(lit) { name = mesh.name };
                    generated.Add(mat);
                    mat.SetTexture("_BaseMap", finish);
                    mat.SetColor("_BaseColor", Color.white);
                    mat.SetFloat("_Smoothness", gloss);
                    mat.SetFloat("_Metallic", metal);
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Color.white * light);
                    mat.SetTexture("_EmissionMap", finish);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;

                    var group = new GameObject(label) { layer = parent.gameObject.layer };
                    group.transform.SetParent(parent, false);
                    group.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = group.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = mat;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Simple;
                    mesh.UploadMeshData(true);
                }
                if (unzip.ReadByte() != -1) throw new InvalidDataException(key + ": trailing mesh data.");
            }
            return true;
        }
    }
}
