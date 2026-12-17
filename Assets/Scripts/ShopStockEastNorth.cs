using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LastShutter
{
    /// <summary>Imports the offline-sculpted, metre-scale east wing merchandise.</summary>
    public static class ShopStockEastNorth
    {
        const string Folder = "ShopStock/EastNorth/";
        const uint Signature = 0x35314e45; // EN15, little endian
        static readonly float[] Smoothness = { .40f, .63f, .78f, .21f };
        static readonly float[] Metallic = { .04f, .54f, .09f, .015f };

        public static bool Build(Transform parent, string key)
        {
            switch (key)
            {
                case "Daiso": case "HarveyNorman": case "Sephora": case "AlIkhsan": case "SportsDirect": break;
                default: return false;
            }
            var data = Resources.Load<TextAsset>(Folder + key);
            var atlas = Resources.Load<Texture2D>(Folder + "Palette");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!parent || !data || !atlas || !shader)
                throw new InvalidOperationException("Missing shop stock resource for " + key);

            var meshes = new List<Mesh>(8);
            var materials = new Material[4];
            var scene = parent.gameObject.scene;
            void Release(Scene unloaded)
            {
                if (scene != unloaded) return;
                SceneManager.sceneUnloaded -= Release;
                foreach (var mesh in meshes) if (mesh) Object.Destroy(mesh);
                foreach (var finish in materials) if (finish) Object.Destroy(finish);
            }
            using (var stream = new MemoryStream(data.bytes, false))
            using (var reader = new BinaryReader(stream))
            {
                if (reader.ReadUInt32() != Signature) throw new InvalidDataException("Invalid stock file: " + key);
                int groups = reader.ReadUInt16();
                if (groups < 4 || groups > 16) throw new InvalidDataException("Invalid stock group count: " + key);
                var display = new GameObject("East display - " + key) { layer = parent.gameObject.layer };
                display.transform.SetParent(parent, false);
                try
                {
                    for (int i = 0; i < groups; ++i)
                    {
                        string label = Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadByte()));
                        int coating = reader.ReadByte(), nv = reader.ReadUInt16(), count = reader.ReadInt32();
                        if (coating >= materials.Length || nv < 3 || count < 3 || count > 60000 || count % 3 != 0)
                            throw new InvalidDataException("Invalid display mesh: " + label);
                        var vertices = new Vector3[nv];
                        var normals = new Vector3[nv];
                        var tangents = new Vector4[nv];
                        var uv = new Vector2[nv];
                        var triangles = new int[count];
                        for (int v = 0; v < nv; ++v)
                        {
                            vertices[v] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                            var n = normals[v] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                            uv[v] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                            var t = Vector3.Cross(Mathf.Abs(n.y) > .98f ? Vector3.forward : Vector3.up, n).normalized;
                            tangents[v] = new Vector4(t.x,t.y,t.z,1);
                        }
                        for (int t = 0; t < count; ++t)
                        {
                            triangles[t] = reader.ReadUInt16();
                            if (triangles[t] >= nv) throw new InvalidDataException("Out-of-range product vertex: " + label);
                        }

                        var mesh = new Mesh { name = key + " / " + label };
                        meshes.Add(mesh);
                        mesh.vertices = vertices;
                        mesh.normals = normals;
                        mesh.uv = uv;
                        mesh.tangents = tangents;
                        mesh.SetTriangles(triangles, 0, true);
                        mesh.UploadMeshData(true);

                        if (!materials[coating])
                        {
                            var mat = materials[coating] = new Material(shader) { name = key + " / Finish " + coating };
                            mat.SetColor("_BaseColor", Color.white);
                            mat.SetTexture("_BaseMap", atlas);
                            mat.SetFloat("_Metallic", Metallic[coating]);
                            mat.SetFloat("_Smoothness", Smoothness[coating]);
                            mat.EnableKeyword("_EMISSION");
                            mat.SetTexture("_EmissionMap", atlas);
                            mat.SetColor("_EmissionColor", Color.white * .155f);
                            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                        }

                        var item = new GameObject(label) { layer = display.layer };
                        item.transform.SetParent(display.transform, false);
                        item.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var renderer = item.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = materials[coating];
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                        renderer.receiveShadows = true;
                    }
                    if (stream.Position != stream.Length) throw new InvalidDataException("Trailing retail data: " + key);
                    SceneManager.sceneUnloaded += Release;
                }
                catch
                {
                    Object.Destroy(display);
                    Release(scene);
                    throw;
                }
            }
            return true;
        }
    }
}
