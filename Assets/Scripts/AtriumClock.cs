// Galeri Seri analogue concourse clock. Modelled case, dial, clockwork hands.
// Uses only live gameplay time; no local system time, input, lights or physics.
using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    public sealed class AtriumClock : IDisposable
    {
        public const string RootName = "GALERI SERI  /  ATRIUM CLOCK";
        public const double OpeningTime = 2d * 3600d + 17d * 60d;
        const double HalfDay = 12d * 3600d;
        const int Atlas = 576;
        static readonly Vector3 Mount = new Vector3(0f, 4.044f, 27.242f);
        static readonly string[] Sections = { "Clock case", "Hour hand", "Minute hand", "Seconds hand" };
        static readonly float[] Depth = { 0f, -.156f, -.176f, -.191f };
        readonly List<Object> assets = new List<Object>(7);
        readonly Transform[] arms = new Transform[3];
        GameObject root;
        bool disposed;
        int sample = -1, second = -1;

        /// <summary>Seconds on the twelve-hour face, not a wall-clock timestamp.</summary>
        public double FaceSeconds { get; private set; } = OpeningTime;

        AtriumClock() {}

        public static AtriumClock Build(Transform parent)
        {
            if (!parent) throw new ArgumentNullException(nameof(parent));
            var clock = new AtriumClock();
            try
            {
                using var file = PacketIO.OpenPacket("AtriumClock.bytes");
                if (file.Length < 256 || file.Length > 2300000) throw new InvalidDataException("Unexpected clock packet length.");
                using var plain = new GZipStream(file, CompressionMode.Decompress);
                using var rd = new BinaryReader(plain);
                if (rd.ReadUInt32() != 0x3143414c || rd.ReadInt32() != Sections.Length || rd.ReadInt32() != Atlas)
                    throw new InvalidDataException("Unknown clock mesh format.");
                var finish = clock.Finish(rd);
                clock.root = new GameObject(RootName) { layer = 8 };
                clock.root.SetActive(false);
                clock.root.transform.SetParent(parent, false);
                clock.root.transform.localPosition = Mount;
                int left = 11500;
                for (int i = 0; i < Sections.Length; i++)
                    clock.AddSection(rd, finish, i, ref left);
                if (plain.ReadByte() != -1) throw new InvalidDataException("Trailing clock packet data.");
                clock.PointHands();
                clock.root.SetActive(true);
                return clock;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException ||
                                      e is ArgumentException || e is UnauthorizedAccessException ||
                                      e is UnityException)
            {
                clock.Dispose();
                Debug.LogWarning("Original atrium clock retained: " + e.Message);
                return null;
            }
        }

        T Own<T>(T o) where T : Object { assets.Add(o); return o; }

        static int Be(byte[] a, int offset) =>
            (a[offset] << 24) | (a[offset + 1] << 16) | (a[offset + 2] << 8) | a[offset + 3];

        Texture2D Texture(BinaryReader rd, bool linear, string title)
        {
            int n = rd.ReadInt32();
            if (n < 100 || n > 800000) throw new InvalidDataException("Clock atlas length invalid.");
            var png = rd.ReadBytes(n);
            if (png.Length != n || Be(png, 0) != unchecked((int)0x89504e47) || Be(png, 4) != 0x0d0a1a0a ||
                Be(png, 12) != 0x49484452 || Be(png, 16) != Atlas || Be(png, 20) != Atlas)
                throw new InvalidDataException("Invalid clock atlas image.");
            var texture = Own(new Texture2D(Atlas, Atlas, TextureFormat.RGBA32, true, linear) { name = title });
            if (!ImageConversion.LoadImage(texture, png, true)) throw new InvalidDataException("Unreadable clock atlas.");
            texture.filterMode = FilterMode.Trilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.anisoLevel = 4;
            return texture;
        }

        Material Finish(BinaryReader rd)
        {
            // Clone the already-retained URP Lit metallic/normal shader variant.
            // No alpha sort, shadow lights, emissive dial or screen-space effects.
            var keeper = Resources.Load<Material>("PharmacyShaders/StoneLit");
            if (!keeper) throw new InvalidDataException("Missing packaged clock material variant.");
            var baseMap = Texture(rd, false, "Atrium clock / enamel and brushed metal");
            var packed = Texture(rd, true, "Atrium clock / metallic and smoothness");
            var mat = Own(new Material(keeper) { name = "Atrium Clock / enamel, steel, brass" });
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_MetallicGlossMap", packed);
            mat.SetTexture("_BumpMap", null);
            mat.SetFloat("_BumpScale", 0f);
            mat.SetFloat("_Metallic", 1f);
            mat.SetFloat("_Smoothness", 1f);
            return mat;
        }

        static float Read(BinaryReader rd, float lo, float hi)
        {
            float x = rd.ReadSingle();
            if (float.IsNaN(x) || x < lo || x > hi) throw new InvalidDataException("Clock outside its housing.");
            return x;
        }

        void AddSection(BinaryReader rd, Material mat, int i, ref int budget)
        {
            int count = rd.ReadInt32(), indexCount = rd.ReadInt32();
            if (count < 3 || count > 28000 || indexCount < 3 || indexCount % 3 != 0 || indexCount / 3 > budget)
                throw new InvalidDataException("Clock section length invalid.");
            budget -= indexCount / 3;
            var v = new Vector3[count];
            var n = new Vector3[count];
            var uv = new Vector2[count];
            int[] indices = new int[indexCount];
            float xy = i == 0 ? 1.168f : .948f;
            for (int k = 0; k < count; k++)
            {
                v[k] = new Vector3(Read(rd, -xy, xy), Read(rd, -xy, xy),
                    i == 0 ? Read(rd, -.227f, .350f) : Read(rd, -.013f, .010f));
                n[k] = new Vector3(rd.ReadInt16() / 32767f, rd.ReadInt16() / 32767f, rd.ReadInt16() / 32767f);
                if (Mathf.Abs(n[k].sqrMagnitude - 1f) > .002f) throw new InvalidDataException("Unusable clock normal.");
                n[k] = n[k].normalized;
                uv[k] = new Vector2(rd.ReadUInt16() / 65535f, rd.ReadUInt16() / 65535f);
            }
            for (int j = 0; j < indices.Length; j += 3)
            {
                int a = rd.ReadUInt16(), b = rd.ReadUInt16(), c = rd.ReadUInt16();
                if (a >= count || b >= count || c >= count || a == b || a == c || b == c ||
                    Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), n[a]) <= 0f)
                    throw new InvalidDataException("Invalid clock mesh triangle.");
                indices[j] = a;
                indices[j + 1] = b;
                indices[j + 2] = c;
            }
            var mesh = Own(new Mesh { name = Sections[i], indexFormat = IndexFormat.UInt16 });
            mesh.vertices = v;
            mesh.normals = n;
            mesh.uv = uv;
            mesh.SetTriangles(indices, 0, false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            var piece = new GameObject(Sections[i]) { layer = 8 };
            piece.transform.SetParent(root.transform, false);
            piece.transform.localPosition = new Vector3(0f, 0f, Depth[i]);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = piece.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Simple;
            mesh.UploadMeshData(true);
            if (i != 0) arms[i - 1] = piece.transform;
        }

        // Reference angle is twelve o'clock. Viewed from the concourse,
        // clockwise movement turns the vertical tip toward positive X.
        static Quaternion Angle(double cycles)
            => Quaternion.AngleAxis((float)(-360d * (cycles - Math.Floor(cycles))), Vector3.forward);

        void PointHands()
        {
            int bucket = (int)Math.Floor(FaceSeconds * 20d);
            if (bucket != sample)
            {
                sample = bucket;
                arms[0].localRotation = Angle(FaceSeconds / HalfDay);
                arms[1].localRotation = Angle(FaceSeconds / 3600d);
            }
            int tick = (int)Math.Floor(FaceSeconds);
            if (second != tick)
            {
                second = tick;
                arms[2].localRotation = Angle(tick / 60d);
            }
        }

        public void Tick(float dt)
        {
            if (disposed || !(dt > 0f) || float.IsInfinity(dt)) return;
            FaceSeconds = (FaceSeconds + dt) % HalfDay;
            PointHands();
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
            foreach (var o in assets)
                if (o) Object.Destroy(o);
            assets.Clear();
        }
    }
}

