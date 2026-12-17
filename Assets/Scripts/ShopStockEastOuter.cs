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
    /// <summary>
    /// Blender collection at ArtSources/Stock/EastOuter. Each collection is authored
    /// in metres, in floor space, and needs no corrective transform in the window.
    /// EOS2 stores split normals, a swatch index per vertex, and indexed triangles.
    /// </summary>
    public static class ShopStockEastOuter
    {
        public static bool Build(Transform parent, string key)
        {
            if (key == "HM") key = "Hm";
            if (key != "Machines" && key != "Hm" && key != "Xiaomi") return false;

            var source = Resources.Load<TextAsset>("ShopStock/EastOuter/" + key);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!parent || !source || !lit)
                throw new InvalidOperationException("Missing East Outer display assets for " + key);

            var owned = new List<Object>(24);
            var scene = parent.gameObject.scene;
            void Release(Scene unloaded)
            {
                if (unloaded.handle != scene.handle) return;
                SceneManager.sceneUnloaded -= Release;
                foreach (var item in owned)
                    if (item) Object.Destroy(item);
                owned.Clear();
            }

            using (var stream = new MemoryStream(source.bytes, false))
            using (var data = new BinaryReader(stream, Encoding.ASCII))
            {
                if (data.ReadUInt32() != 0x32534f45u)
                    throw new InvalidDataException(key + ": invalid EOS2 stock file");
                int groups = data.ReadByte();
                if (groups < 5 || groups > 12) throw new InvalidDataException(key + ": invalid group count");
                SceneManager.sceneUnloaded += Release;
                try
                {
                    for (int i = 0; i < groups; i++)
                        ReadProduct(parent, data, lit, owned);
                    if (stream.Position != stream.Length) throw new InvalidDataException(key + ": trailing stock data");
                }
                catch
                {
                    Release(scene);
                    throw;
                }
            }
            return true;
        }

        static void ReadProduct(Transform root, BinaryReader data, Shader shader, List<Object> owned)
        {
            string name = Encoding.ASCII.GetString(data.ReadBytes(data.ReadByte()));
            float metal = data.ReadSingle(), gloss = data.ReadSingle(), glow = data.ReadSingle();
            int colors = data.ReadByte();
            if (colors == 0) throw new InvalidDataException(name + ": missing swatches");
            var swatches = new Color32[colors];
            for (int i = 0; i < colors; ++i)
                swatches[i] = new Color32(data.ReadByte(), data.ReadByte(), data.ReadByte(), 255);

            int vertices = data.ReadUInt16(), indices = data.ReadInt32();
            if (vertices < 3 || indices < 3 || indices > 30000 || indices % 3 != 0)
                throw new InvalidDataException(name + ": invalid mesh header");
            var positions = new Vector3[vertices];
            var normals = new Vector3[vertices];
            var tangents = new Vector4[vertices];
            var uv = new Vector2[vertices];
            var triangles = new int[indices];
            for (int i = 0; i < vertices; ++i)
            {
                positions[i] = new Vector3(data.ReadInt16(), data.ReadInt16(), data.ReadInt16()) / 18000f;
                var n = new Vector3(data.ReadSByte(), data.ReadSByte(), data.ReadSByte()).normalized;
                normals[i] = n;
                var t = Vector3.Cross(Mathf.Abs(n.y) < .92f ? Vector3.up : Vector3.right, n).normalized;
                tangents[i] = new Vector4(t.x, t.y, t.z, 1);
                int swatch = data.ReadByte();
                if (swatch >= colors) throw new InvalidDataException(name + ": invalid swatch");
                uv[i] = new Vector2((swatch + .5f) / colors, .5f);
            }
            for (int i = 0; i < indices; ++i)
            {
                triangles[i] = data.ReadUInt16();
                if (triangles[i] >= vertices) throw new InvalidDataException(name + ": invalid vertex index");
            }

            // Point sampling keeps adjacent parts crisp without extra material slots,
            // even on the tiny vents, keycaps, fabric seams and button faces.
            var palette = new Texture2D(colors, 1, TextureFormat.RGBA32, false, false)
            {
                name = name + " / swatches", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            owned.Add(palette);
            palette.SetPixels32(swatches);
            palette.Apply(false, true);

            var finish = new Material(shader) { name = name + " / finish" };
            owned.Add(finish);
            finish.SetTexture("_BaseMap", palette);
            finish.SetColor("_BaseColor", Color.white);
            finish.SetFloat("_Metallic", metal);
            finish.SetFloat("_Smoothness", gloss);
            finish.EnableKeyword("_EMISSION");
            finish.SetTexture("_EmissionMap", palette);
            finish.SetColor("_EmissionColor", Color.white * glow);
            finish.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;

            var mesh = new Mesh { name = name };
            owned.Add(mesh);
            mesh.vertices = positions;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.UploadMeshData(true);

            var item = new GameObject(name) { layer = root.gameObject.layer };
            item.transform.SetParent(root, false);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
