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
    // Real product geometry: 22 grouped stock meshes in four distinct display sets.
    // The quantized, pre-authored meshes are bundled locally; see ArtSources/Stock.
    public static class ShopStockCentralWest
    {
        const string Folder = "ShopStock/CentralWest/";

        public static bool Build(Transform parent, string key)
        {
            if (key != "Watsons" && key != "ZusCoffee" && key != "Popular" && key != "SecretRecipe")
                return false;
            var data = Resources.Load<TextAsset>(Folder + key);
            var atlas = Resources.Load<Texture2D>(Folder + "Prints");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!parent || !data || !atlas || !shader)
                throw new InvalidOperationException("Incomplete central west display: " + key);

            // Assets are grouped by product to keep distant stock inexpensive. Shared
            // imported files are not disposed; only this shop's generated objects are.
            var owned = new List<Object>(16);
            var owningScene = parent.gameObject.scene.handle;
            void Free(Scene scene)
            {
                if (scene.handle != owningScene) return;
                SceneManager.sceneUnloaded -= Free;
                foreach (var asset in owned) if (asset) Object.Destroy(asset);
                owned.Clear();
            }
            SceneManager.sceneUnloaded += Free;
            using (var rd = new BinaryReader(new MemoryStream(data.bytes, false)))
            {
                if (rd.ReadUInt32() != 0x38325743U) throw new InvalidDataException(key + " bad mesh pack");
                int groupCount = rd.ReadInt32();
                if (groupCount < 5 || groupCount > 12) throw new InvalidDataException(key + " incomplete range");
                for (int i = 0; i < groupCount; ++i)
                {
                    string label = Encoding.ASCII.GetString(rd.ReadBytes(rd.ReadByte()));
                    float gloss = rd.ReadSingle(), metal = rd.ReadSingle();
                    int nv = rd.ReadInt32(), nt = rd.ReadInt32();
                    if (nv < 3 || nv > 65535 || nt <= 0 || nt > 16000)
                        throw new InvalidDataException("Unexpected merchandise geometry " + label);
                    var p = new Vector3[nv]; var n = new Vector3[nv];
                    var uv = new Vector2[nv]; var t = new Vector4[nv];
                    var index = new int[nt * 3];
                    for (int j = 0; j < nv; ++j)
                    {
                        p[j] = new Vector3(rd.ReadInt16(), rd.ReadInt16(), rd.ReadInt16()) * .0001f;
                        n[j] = new Vector3(rd.ReadInt16(), rd.ReadInt16(), rd.ReadInt16()) / 32767f;
                        uv[j] = new Vector2(rd.ReadUInt16(), rd.ReadUInt16()) / 65535f;
                        var tangent = Vector3.Cross(Mathf.Abs(n[j].y) > .99f ? Vector3.forward : Vector3.up,n[j]).normalized;
                        t[j] = new Vector4(tangent.x,tangent.y,tangent.z,1f);
                    }
                    for (int k = 0; k < index.Length; ++k) index[k] = rd.ReadUInt16();
                    var mesh = new Mesh { name = key + " | " + label };
                    owned.Add(mesh);
                    mesh.vertices = p; mesh.normals = n; mesh.tangents = t; mesh.uv = uv;
                    mesh.SetTriangles(index, 0, true);
                    var mat = new Material(shader) { name = mesh.name };
                    owned.Add(mat);
                    mat.SetTexture("_BaseMap", atlas);
                    mat.SetColor("_BaseColor", Color.white);
                    mat.SetFloat("_Metallic", metal);
                    mat.SetFloat("_Smoothness", gloss);
                    mat.EnableKeyword("_EMISSION");
                    mat.SetTexture("_EmissionMap", atlas);
                    mat.SetColor("_EmissionColor", Color.white * (i == 0 ? .115f : .205f));
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                    var go = new GameObject(label) { layer = parent.gameObject.layer };
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = mat;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Simple;
                    mesh.UploadMeshData(true);
                }
                if (rd.BaseStream.Position != rd.BaseStream.Length)
                    throw new InvalidDataException("Trailing bytes in " + key);
            }
            return true;
        }
    }
}
