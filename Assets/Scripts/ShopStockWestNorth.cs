using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LastShutter
{
    /// <summary>Compact offline counter collections, authored in ArtSources/Stock/WestNorth.</summary>
    public static class ShopStockWestNorth
    {
        const string Path = "ShopStock/WestNorth/";
        const uint Magic = 0x32534E57; // WNS2 (little endian)

        public static bool Build(Transform parent, string key)
        {
            switch (key)
            {
                case "Chagee":
                case "InsideScoop":
                case "GigiCoffee":
                case "JayaGrocer":
                case "ChickenRiceShop":
                    break;
                default: return false;
            }
            if (!parent) return false;
            TextAsset source = Resources.Load<TextAsset>(Path + key);
            Texture2D atlas = Resources.Load<Texture2D>(Path + "CounterAtlas");
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!source || !atlas || !lit)
            {
                Debug.LogError("Missing stock mesh, atlas or URP Lit for " + key, parent);
                return false;
            }

            var ownership = new List<UnityEngine.Object>(16);
            var items = new List<GameObject>(8);
            var sceneId = parent.gameObject.scene.handle;
            try
            {
                using (var input = new BinaryReader(new MemoryStream(source.bytes, false)))
                {
                    if (input.ReadUInt32() != Magic) throw new InvalidDataException("Wrong WNS version");
                    int count = input.ReadUInt16();
                    if (count < 5 || count > 16) throw new InvalidDataException("Unexpected product count");
                    for (int i = 0; i < count; i++)
                    {
                        string name = Encoding.ASCII.GetString(input.ReadBytes(input.ReadByte()));
                        float gloss = input.ReadSingle(), metal = input.ReadSingle();
                        Mesh mesh = Decode(input, name);
                        ownership.Add(mesh);
                        var material = new Material(lit) { name = key + " / " + name };
                        ownership.Add(material);
                        material.SetTexture("_BaseMap", atlas);
                        material.SetColor("_BaseColor", Color.white);
                        material.SetFloat("_Smoothness", gloss);
                        material.SetFloat("_Metallic", metal);
                        material.EnableKeyword("_EMISSION");
                        material.SetTexture("_EmissionMap", atlas);
                        material.SetColor("_EmissionColor", Color.white * .145f);
                        var item = new GameObject(name) { layer = parent.gameObject.layer };
                        items.Add(item);
                        item.transform.SetParent(parent, false);
                        item.AddComponent<MeshFilter>().sharedMesh = mesh;
                        var renderer = item.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = material;
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                        renderer.reflectionProbeUsage = ReflectionProbeUsage.Simple;
                    }
                    if (input.BaseStream.Position != input.BaseStream.Length)
                        throw new InvalidDataException("Trailing shop data");
                }
            }
            catch (Exception error)
            {
                foreach (var obj in items) DestroyGenerated(obj);
                foreach (var obj in ownership) DestroyGenerated(obj);
                Debug.LogException(error, parent);
                return false;
            }

            // Only these native objects are ours. Unity owns the imported source and atlas.
            void Release(Scene unloaded)
            {
                if (unloaded.handle != sceneId) return;
                SceneManager.sceneUnloaded -= Release;
                foreach (var obj in ownership) DestroyGenerated(obj);
                ownership.Clear();
            }
            SceneManager.sceneUnloaded += Release;
            return true;
        }

        static Mesh Decode(BinaryReader input, string name)
        {
            int vertexCount = input.ReadUInt16();
            int indexCount = input.ReadInt32();
            if (vertexCount < 3 || indexCount < 3 || indexCount % 3 != 0 || indexCount > 37500)
                throw new InvalidDataException("Invalid stock mesh size");
            // Interleaved 16-byte vertex: metric position, smooth normal, atlas coordinate.
            var vertices = new Vector3[vertexCount];
            var normals = new Vector3[vertexCount];
            var uv = new Vector2[vertexCount];
            for (int i = 0; i < vertexCount; i++)
            {
                vertices[i] = new Vector3(input.ReadInt16(), input.ReadInt16(), input.ReadInt16()) / 12000f;
                normals[i] = new Vector3(input.ReadInt16(), input.ReadInt16(), input.ReadInt16()) / 32766f;
                uv[i] = new Vector2(input.ReadUInt16(), input.ReadUInt16()) / 65535f;
            }
            var indices = new int[indexCount];
            for (int i = 0; i < indexCount; i++)
            {
                int idx = input.ReadUInt16();
                if (idx >= vertexCount) throw new InvalidDataException("Invalid stock index");
                indices[i] = idx;
            }
            var mesh = new Mesh {name = name, vertices = vertices, normals = normals, uv = uv, triangles = indices};
            mesh.UploadMeshData(true);
            return mesh;
        }

        static void DestroyGenerated(UnityEngine.Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
