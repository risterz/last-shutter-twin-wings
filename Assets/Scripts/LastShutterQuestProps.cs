// BM world art: selected locally before scene load. Asset IDs stay stable.
// Original rigid meshes exported from NightWorks.blend. Interactions and the
// few blocking volumes are owned by the mission, not decorative geometry.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastShutter
{
    [DisallowMultipleComponent]
    public sealed class LastShutterQuestProps : MonoBehaviour
    {
        const string Directory = "NightWorks/";
        // One material per physical finish, shared across rigid pieces of a station.
        enum Finish : byte { Enamel, Metal, Rubber, Ink, Signal, Backlit }
        readonly Dictionary<Finish, Material> finishes = new Dictionary<Finish, Material>();
        readonly List<Object> owned = new List<Object>();
        Shader lit;
        Texture2D atlas;
        bool ready;

        // Local +Z faces the operator. Origins are at the centre of each footprint.
        public static GameObject Console(Transform parent, Vector3 localPos, float yaw = 0f)
            => Spawn("Console", parent, localPos, yaw);
        public static GameObject Cabinet(Transform parent, Vector3 localPos, float yaw = 0f)
            => Spawn("Cabinet", parent, localPos, yaw);
        public static GameObject Diagram(Transform parent, Vector3 localPos, float yaw = 0f)
            => Spawn("Diagram", parent, localPos, yaw);
        public static GameObject Component(Transform parent, Vector3 localPos, float yaw = 0f)
            => Spawn("Component", parent, localPos, yaw);

        // The operator lamp is separate from the printed text and moving levers.
        public static void Power(GameObject root, bool on)
        {
            if (!root) return;
            var kit = root.GetComponent<LastShutterQuestProps>();
            if (!kit || (kit.ready == on)) return;
            kit.ready = on;
            if (kit.finishes.TryGetValue(Finish.Signal, out var lens)) Lamp(lens, on);
        }

        static void Lamp(Material lens, bool on)
        {
            lens.SetColor("_BaseColor", on ? new Color(.18f, .88f, .59f) : new Color(.96f, .44f, .06f));
            lens.SetColor("_EmissionColor", on ? new Color(.055f, 2f, .61f) : new Color(1.9f, .36f, .016f));
        }

        static GameObject Spawn(string station, Transform parent, Vector3 position, float yaw)
        {
            var go = new GameObject("Night Works | " + station);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var kit = go.AddComponent<LastShutterQuestProps>();
            try
            {
                kit.Read(station);
                return go;
            }
            catch
            {
                go.SetActive(false);
                Release(go);
                throw;
            }
        }

        Material Surface(Finish type)
        {
            if (finishes.TryGetValue(type, out var existing)) return existing;
            var m = new Material(lit) { name = "Night Works | " + type };
            owned.Add(m);
            finishes.Add(type, m);
            m.SetTexture("_BaseMap", atlas);
            m.SetColor("_BaseColor", Color.white);
            bool metal = type == Finish.Metal;
            m.SetFloat("_Metallic", metal ? .67f : type == Finish.Enamel ? .15f : .015f);
            m.SetFloat("_Smoothness", metal ? .54f : type == Finish.Rubber ? .17f : type == Finish.Enamel ? .38f : .26f);
            if (type == Finish.Ink || type == Finish.Backlit || type == Finish.Signal)
            {
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", atlas);
                if (type == Finish.Signal) Lamp(m, ready);
                else m.SetColor("_EmissionColor", Color.white * (type == Finish.Ink ? .38f : .94f));
            }
            return m;
        }

        // NWP1: gzip, part count, then each named pivot with 16-bit UVs, signed
        // unit normals and independent submesh index runs. Unity handedness is
        // baked by the exporter; pivots stay unscaled to avoid mirrored motion.
        void Read(string station)
        {
            lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!lit) throw new InvalidOperationException("Night Works needs URP/Lit.");
            atlas = Resources.Load<Texture2D>(Directory + L10n.T("Surfaces", "SurfacesBM"));
            if (!atlas) throw new InvalidDataException("Missing NightWorks/Surfaces.png");
            var file = Resources.Load<TextAsset>(Directory + station);
            if (!file) throw new InvalidDataException("Missing NightWorks/" + station + ".bytes");
            try
            {
                using (var input = new MemoryStream(file.bytes, false))
                using (var gzip = new GZipStream(input, CompressionMode.Decompress))
                using (var b = new BinaryReader(gzip))
                {
                    if (Encoding.ASCII.GetString(b.ReadBytes(4)) != "NWP1")
                        throw new InvalidDataException("Invalid Night Works station: " + station);
                    int parts = b.ReadByte();
                    for (int i = 0; i < parts; i++) ReadPart(b, station);
                }
            }
            finally { Resources.UnloadAsset(file); }
        }

        void ReadPart(BinaryReader b, string station)
        {
            string part = Encoding.ASCII.GetString(b.ReadBytes(b.ReadByte()));
            var node = new GameObject(part);
            node.transform.SetParent(transform, false);
            node.transform.localPosition = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
            int n = b.ReadUInt16();
            var points = new Vector3[n];
            var normals = new Vector3[n];
            var uv = new Vector2[n];
            for (int i = 0; i < n; ++i)
            {
                points[i] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
                normals[i] = new Vector3(b.ReadInt16(), b.ReadInt16(), b.ReadInt16()).normalized;
                uv[i] = new Vector2(b.ReadUInt16() / 65535f, b.ReadUInt16() / 65535f);
            }
            var mesh = new Mesh { name = "Night Works | " + station + " | " + part };
            owned.Add(mesh);
            mesh.vertices = points;
            mesh.normals = normals;
            mesh.uv = uv;
            int groups = b.ReadByte();
            mesh.subMeshCount = groups;
            var materials = new Material[groups];
            for (int i = 0; i < groups; ++i)
            {
                materials[i] = Surface((Finish)b.ReadByte());
                int count = b.ReadInt32();
                if (count < 3 || count > 600000 || count % 3 != 0)
                    throw new InvalidDataException("Damaged Night Works triangle run: " + part);
                var indices = new int[count];
                for (int j = 0; j < count; ++j) indices[j] = b.ReadUInt16();
                mesh.SetTriangles(indices, i, false);
            }
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            node.AddComponent<MeshRenderer>().sharedMaterials = materials;
        }

        static void Release(Object item)
        {
            if (!item) return;
            if (Application.isPlaying) Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }

        void OnDestroy()
        {
            foreach (var item in owned) Release(item);
            owned.Clear();
            finishes.Clear();
        }
    }
}
