using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    // The two moving flights at Fountain Court share one continuous support
    // profile. The visible stair train is NOT a stack of moving colliders:
    // a capsule rides smoothly over the combs, even at a low simulation rate.
    [DisallowMultipleComponent]
    public sealed class Escalator : MonoBehaviour
    {
        public const float BottomZ = 20.5f, TopZ = 29f, Rise = 4f, LaneX = 5f;
        public const float BeltSpeed = 1.16f; // horizontal metres per second
        public const int StepCount = 24;
        const float Length = TopZ - BottomZ, Pitch = Length / StepCount;
        const float Flat = .52f, Ease = .52f, Grade = Rise / (Length - 2f * Flat - Ease);
        const float Release = .36f, Inside = 1.10f, RailX = 1.25f;
        const int Flights = 2, Slots = StepCount + 1, QuadsPerStep = 4;
        static readonly Vector3 R = Vector3.right, U = Vector3.up, F = Vector3.forward;
        public static readonly Vector3 UpBottom = new Vector3(-LaneX, 0f, BottomZ);
        public static readonly Vector3 UpTop = new Vector3(-LaneX, Rise, TopZ);
        public static readonly Vector3 DownTop = new Vector3(LaneX, Rise, TopZ);
        public static readonly Vector3 DownBottom = new Vector3(LaneX, 0f, BottomZ);
        public static Vector3 Uphill => F;
        public static Escalator Current { get; private set; }
        public float Phase { get; private set; }
        public Mesh TreadMesh { get; private set; }
        public bool Powered
        {
            get => powered;
            set
            {
                if (powered == value) return;
                powered = value;
                if (pilot) pilot.SetColor("_EmissionColor", powered ? new Color(.16f, .93f, .47f) : Color.black);
            }
        }

        bool powered = true;
        SlicePlayer rider;
        Material pilot;
        readonly List<Object> owned = new List<Object>();
        readonly Vector3[] moving = new Vector3[Flights * Slots * QuadsPerStep * 4];

        public static Escalator Build(Transform parent)
        {
            var owner = Node(parent, "Fountain Court | linked escalators G / L2").AddComponent<Escalator>();
            new Fabricator(owner).BuildPair();
            Current = owner;
            return owner;
        }

        void Start() => rider = transform.parent.GetComponentInChildren<SlicePlayer>(true);

        void LateUpdate()
        {
            if (!Powered) return;
            // A menu, the CCTV desk or map can stop this guard, not the belts.
            // Derive the tread phase from the shared clock instead of accumulating
            // two unrelated frame times or stepping on receipt of each packet.
            if (CoopNetClient.Active)
            {
                float next = Mathf.Repeat(SliceDemo.CoopClock * (BeltSpeed / Pitch), 1f);
                if (next == Phase) return;
                Phase = next;
                PlaceTreads();
                return;
            }
            if (rider && rider.Paused) return;
            float dt = Mathf.Min(Time.deltaTime, .0667f);
            if (dt <= 0f) return;
            Phase = Mathf.Repeat(Phase + dt * BeltSpeed / Pitch, 1f);
            PlaceTreads();
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            foreach (Object asset in owned)
                if (asset)
                {
                    if (Application.isPlaying) Destroy(asset);
                    else DestroyImmediate(asset);
                }
            owned.Clear();
        }

        // A flat comb at either end, quadratic transitions to a constant grade,
        // and no kink in the height derivative as the rider reaches a landing.
        public static float Profile(float z)
        {
            float edge = Mathf.Min(z - BottomZ, TopZ - z) - Flat;
            float h = edge <= 0f ? 0f : edge < Ease
                ? Grade * edge * edge / (2f * Ease)
                : Grade * (edge - Ease * .5f);
            return z < (BottomZ + TopZ) * .5f ? h : Rise - h;
        }

        static bool OverTrack(Vector3 p) =>
            Mathf.Abs(Mathf.Abs(p.x) - LaneX) < Inside &&
            Mathf.Abs(p.y - Profile(p.z)) < .34f;

        public static bool InLane(Vector3 p) =>
            p.z >= BottomZ && p.z <= TopZ && OverTrack(p);

        // Keep pushing until the capsule clears the far comb. The opposite
        // mouth never captures an approaching pedestrian from the wrong side.
        public static bool IsRiding(Vector3 p) =>
            Current && Current.isActiveAndEnabled && Current.Powered &&
            (p.x < 0f ? p.z >= BottomZ && p.z < TopZ + Release - .002f
                      : p.z <= TopZ && p.z > BottomZ - Release + .002f) && OverTrack(p);

        // All movement remains a real CharacterController sweep. No parenting,
        // forced camera rotation, trigger teleport or disabling collisions.
        // Walking against a belt is possible and an unpowered flight is stairs.
        public static float Move(CharacterController body, Vector3 planar, float dt)
        {
            if (!body || !body.enabled || dt <= 0f) return 0f;
            dt = Mathf.Min(dt, .0667f);
            planar.y = 0f;
            Vector3 start = body.transform.position;
            bool near = Current && start.z > BottomZ - .96f && start.z < TopZ + .96f &&
                        Mathf.Abs(Mathf.Abs(start.x) - LaneX) < 1.65f;
            if (!near)
            {
                body.Move((planar - U * 2f) * dt);
                Vector3 flat = body.transform.position - start;
                flat.y = 0f;
                return flat.magnitude;
            }

            // A stationary passenger stays on the same tread during a power cut.
            if (InLane(start) && !IsRiding(start) && planar.sqrMagnitude < .000001f) return 0f;

            // Subdivide only in the two narrow entrance boxes. Even at the
            // clamped slowest tick, the next support is within the step offset.
            int n = Mathf.Max(1, Mathf.CeilToInt((Mathf.Abs(planar.z) + BeltSpeed) * dt / .12f));
            float sub = dt / n, carried = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = body.transform.position;
                float belt = 0f;
                if (IsRiding(p))
                    belt = p.x < 0f ? Mathf.Min(BeltSpeed * sub, TopZ + Release - p.z)
                                    : Mathf.Max(-BeltSpeed * sub, BottomZ - Release - p.z);
                Vector3 delta = planar * sub + F * belt;
                // Descending at a sprint needs more than the old 2 m/s floor
                // bias. On ascent the continuous collider supplies the normal.
                delta.y = InLane(p) ? Profile(p.z + delta.z) - p.y - .012f : -2f * sub;
                body.Move(delta);
                carried += belt;
            }
            if (planar.sqrMagnitude < .000001f) return 0f;
            Vector3 step = body.transform.position - start;
            step.y = 0f;
            step.z -= carried;
            return Mathf.Min(step.magnitude, planar.magnitude * dt);
        }

        static GameObject Node(Transform parent, string name)
        {
            var go = new GameObject(name) { layer = 8 };
            go.transform.SetParent(parent, false);
            return go;
        }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        T Keep<T>(T asset) where T : Object
        {
            owned.Add(asset);
            return asset;
        }

        // Moving tread, rising front, and two rubber-belt witness marks per
        // slot. Only these positions change; layout, normals and UVs are static.
        void PlaceTreads()
        {
            int k = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * LaneX, progress = side < 0 ? Phase : 1f - Phase;
                for (int i = -1; i < StepCount; ++i)
                {
                    float from = BottomZ + (i + progress) * Pitch;
                    float a = Mathf.Clamp(from, BottomZ, TopZ);
                    float b = Mathf.Clamp(from + Pitch, BottomZ, TopZ);
                    float y = Profile(from + Pitch * .5f) + .014f;
                    float last = Profile(from - Pitch * .5f) + .014f;
                    moving[k++] = V(x - Inside, y, a);
                    moving[k++] = V(x - Inside, y, b);
                    moving[k++] = V(x + Inside, y, b);
                    moving[k++] = V(x + Inside, y, a);
                    moving[k++] = V(x - Inside, last, a);
                    moving[k++] = V(x - Inside, y, a);
                    moving[k++] = V(x + Inside, y, a);
                    moving[k++] = V(x + Inside, last, a);
                    float joint = Mathf.Clamp(from + .012f, BottomZ, TopZ);
                    float y0 = Profile(a) + 1.039f, y1 = Profile(joint) + 1.039f;
                    for (int edge = -1; edge <= 1; edge += 2)
                    {
                        float cx = x + edge * RailX;
                        moving[k++] = V(cx - .046f, y0, a);
                        moving[k++] = V(cx - .046f, y1, joint);
                        moving[k++] = V(cx + .046f, y1, joint);
                        moving[k++] = V(cx + .046f, y0, a);
                    }
                }
            }
            TreadMesh.SetVertices(moving, 0, moving.Length, MeshUpdateFlags.DontRecalculateBounds);
        }

        void Train(Material alloy)
        {
            TreadMesh = Keep(new Mesh { name = "Counter-rotating ribbed treads" });
            TreadMesh.MarkDynamic();
            var normals = new Vector3[moving.Length];
            var uv = new Vector2[moving.Length];
            var triangles = new int[moving.Length / 4 * 6];
            for (int v = 0, j = 0; v < moving.Length; v += 4)
            {
                int face = v / 4 % QuadsPerStep;
                for (int d = 0; d < 4; ++d) normals[v + d] = face == 1 ? -F : U;
                float lo = face == 0 ? .402f : face == 1 ? .008f : .407f;
                float hi = face == 0 ? .993f : face == 1 ? .393f : .429f;
                uv[v]     = new Vector2(0f, lo); uv[v + 1] = new Vector2(0f, hi);
                uv[v + 2] = new Vector2(1f, hi); uv[v + 3] = new Vector2(1f, lo);
                triangles[j++] = v; triangles[j++] = v + 1; triangles[j++] = v + 2;
                triangles[j++] = v; triangles[j++] = v + 2; triangles[j++] = v + 3;
            }
            PlaceTreads();
            TreadMesh.normals = normals;
            TreadMesh.uv = uv;
            TreadMesh.triangles = triangles;
            TreadMesh.bounds = new Bounds(V(0f, 2.55f, (BottomZ + TopZ) * .5f), V(13f, 5.4f, Length + .12f));
            var node = Node(transform, "G–L2 | moving steps and handrails");
            node.AddComponent<MeshFilter>().sharedMesh = TreadMesh;
            node.AddComponent<MeshRenderer>().sharedMaterial = alloy;
        }

        // One small repeating, mipmapped albedo: machined tread ribbing,
        // worn safety nosing, polished fasteners and the darker vertical riser.
        Texture2D CastAlloy()
        {
            const int w = 512, h = 128;
            var map = Keep(new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = "Die-cast plate and riser", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear, anisoLevel = 4
            });
            var px = new Color32[w * h];
            uint noise = 9247;
            for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                noise = unchecked(noise * 1664525u + 1013904223u);
                int d = Mathf.Min(i, w - 1 - i);
                int grain = (int)(noise >> 28) - 8;
                bool top = j >= 51;
                int tooth = i % 5;
                int tone = (top ? 128 : 78) + grain + (tooth == 1 ? 41 : tooth == 4 ? -49 : 0);
                if (j == 50 || j > 124 || d < 3 || j < 3) tone = 37;
                // Wrap the safety nose over the vertical lip: treads
                // above the player's eye line must still read as steps.
                bool warning = (j >= 45 && j <= 57) || (top && d >= 5 && d < 12);
                if (!top && (d - 24) * (d - 24) + (j - 24) * (j - 24) < 12) tone = 181;
                px[j * w + i] = warning
                    ? new Color32((byte)(226 + grain), (byte)(171 + grain), (byte)(50 + grain), 255)
                    : new Color32((byte)(tone - 6), (byte)tone, (byte)(tone + 4), 255);
            }
            map.SetPixels32(px);
            map.Apply(true, true);
            return map;
        }

        // The static casing, fine lettering and lighting strips are batched by
        // finish; there are no per-step GameObjects, rigidbodies or Update calls.
        sealed class Geometry
        {
            readonly List<Vector3> verts = new List<Vector3>();
            readonly List<int> tris = new List<int>();
            public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
                tris.Add(n); tris.Add(n + 2); tris.Add(n + 3);
            }

            public void Span(float x, float width, float a, float b,
                             float baseA, float topA, float baseB, float topB,
                             bool capA = true, bool capB = true)
            {
                float l = x - width * .5f, r = x + width * .5f;
                Vector3 v0 = V(l, baseA, a), v1 = V(l, topA, a), v2 = V(r, topA, a), v3 = V(r, baseA, a);
                Vector3 v4 = V(l, baseB, b), v5 = V(l, topB, b), v6 = V(r, topB, b), v7 = V(r, baseB, b);
                if (capA) Face(v0, v1, v2, v3);
                if (capB) Face(v7, v6, v5, v4);
                Face(v4, v5, v1, v0); Face(v3, v2, v6, v7);
                Face(v1, v5, v6, v2); Face(v0, v3, v7, v4);
            }

            public void Box(float x, float y, float z, float width, float height, float depth)
            {
                float low = y - height * .5f, high = y + height * .5f;
                Span(x, width, z - depth * .5f, z + depth * .5f, low, high, low, high);
            }

            public void Bake(Escalator owner, string label, Material finish = null)
            {
                var go = Node(owner.transform, label);
                var mesh = owner.Keep(new Mesh { name = label });
                mesh.SetVertices(verts);
                mesh.SetTriangles(tris, 0);
                if (!finish)
                {
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                    return;
                }
                mesh.RecalculateNormals();
                // Static millwork only. The moving tread atlas and the
                // independent collision mesh use the original construction.
                if (finish.name=="Satin steel" || finish.name=="Aged brass")
                {
                    var uv=new Vector2[verts.Count];
                    for (int i=0;i<verts.Count;i+=4)
                    {
                        var du=(verts[i+3]-verts[i]).normalized;
                        var n=Vector3.Cross(verts[i+1]-verts[i],verts[i+3]-verts[i]).normalized;
                        var dv=Vector3.Cross(du,n);
                        for(int j=i;j<i+4;++j)
                            uv[j]=new Vector2(Vector3.Dot(verts[j],du),Vector3.Dot(verts[j],dv));
                    }
                    mesh.uv=uv;
                    mesh.RecalculateTangents();
                }
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = finish;
                if (finish.IsKeywordEnabled("_EMISSION")) renderer.shadowCastingMode = ShadowCastingMode.Off;
                mesh.UploadMeshData(true);
            }
        }

        sealed class Fabricator
        {
            readonly Escalator owner;
            readonly Shader lit;
            readonly Geometry frame = new Geometry(), glass = new Geometry(), steel = new Geometry();
            readonly Geometry brass = new Geometry(), amber = new Geometry(), turquoise = new Geometry();
            readonly Geometry white = new Geometry(), lamps = new Geometry();

            public Fabricator(Escalator owner)
            {
                this.owner = owner;
                lit = Shader.Find("Universal Render Pipeline/Lit");
                if (!lit) throw new InvalidOperationException("Escalators require URP Lit.");
            }

            Material Paint(string name, int rgb, float metal, float smoothness, float emission = 0f)
            {
                var mat = owner.Keep(new Material(lit) { name = name });
                Color tint = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                mat.SetColor("_BaseColor", tint);
                mat.SetFloat("_Metallic", metal);
                mat.SetFloat("_Smoothness", smoothness);
                if (emission > 0f)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", tint.linear * emission);
                }
                return mat;
            }
            public void BuildPair()
            {
                Flight(-LaneX, turquoise);
                Flight(LaneX, amber);
                frame.Bake(owner, "Graphite belts", Paint("Rubber", 0x131b21, .13f, .48f));
                glass.Bake(owner, "Smoked glass panels", Paint("Tinted glass", 0x33484a, .29f, .72f));
                steel.Bake(owner, "Satin edge trim", Paint("Satin steel", 0x93a0a3, .58f, .6f));
                brass.Bake(owner, "Service panels", Paint("Aged brass", 0xb88649, .49f, .54f));
                amber.Bake(owner, "Turun / G", Paint("Down guide", 0xe8ba77, .04f, .39f, .81f));
                turquoise.Bake(owner, "Naik / L2", Paint("Up guide", 0xa5d9ba, .03f, .39f, .91f));
                white.Bake(owner, "Enamel type", Paint("Porcelain", 0xf4f0e6, .02f, .42f, 1.0f));
                owner.pilot = Paint("Motor light", 0x49776a, .02f, .3f, 1f);
                owner.pilot.SetColor("_EmissionColor", new Color(.16f, .93f, .47f));
                lamps.Bake(owner, "Running lamps", owner.pilot);
                var alloy = Paint("Treads", 0xffffff, .37f, .6f);
                alloy.SetTexture("_BaseMap", owner.CastAlloy());
                owner.Train(alloy);
            }

            void Flight(float x, Geometry guide)
            {
                // Extra samples only where curvature changes. The support sheet
                // shares vertices after PhysX cooking and meets both decks flush.
                float q = BottomZ + Flat, t = TopZ - Flat;
                float[] knots = { BottomZ, q, q + Ease * .25f, q + Ease * .5f, q + Ease * .75f,
                    q + Ease, t - Ease, t - Ease * .75f, t - Ease * .5f, t - Ease * .25f, t, TopZ };
                var physics = new Geometry();
                for (int j = 1; j < knots.Length; ++j)
                {
                    float a = knots[j - 1], b = knots[j], h0 = Profile(a), h1 = Profile(b);
                    if (j > 1) // the ground-floor slab already covers the lower comb
                        physics.Face(V(x - Inside, h0, a), V(x - Inside, h1, b),
                                     V(x + Inside, h1, b), V(x + Inside, h0, a));
                    bool first = j == 1, last = j == knots.Length - 1;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float c = x + RailX * s;
                        physics.Span(c, .30f, a, b, -.015f, h0 + 1.036f, -.015f, h1 + 1.036f, first, last);
                        frame.Span(c, .296f, a, b, .002f, h0 + .255f, .002f, h1 + .255f, first, last);
                        Band(steel, c, .302f, a, b, h0, h1, .034f, .138f, first, last, .0038f);
                        Band(steel, c, .305f, a, b, h0, h1, .181f, .201f, first, last, .0076f);
                        Band(steel, c, .262f, a, b, h0, h1, .254f, .285f, first, last, .0114f);
                        Band(glass, c, .063f, a, b, h0, h1, .284f, .925f, first, last, .0152f);
                        Band(brass, c, .075f, a, b, h0, h1, .814f, .830f, first, last, .0190f);
                        Band(brass, c, .078f, a, b, h0, h1, .872f, .886f, first, last, .0228f);
                        Band(steel, c, .111f, a, b, h0, h1, .922f, .966f, first, last, .0266f);
                        Band(frame, c, .144f, a, b, h0, h1, .965f, 1.035f, first, last, .0304f);
                    }
                }
                physics.Bake(owner, x < 0f ? "West | continuous up ramp" : "East | continuous down ramp");

                // The low internal plinth keeps ground-level path cells out of
                // the solid truss. It is wholly below the walkable support.
                var plinth = Node(owner.transform, "Escalator truss").AddComponent<BoxCollider>();
                plinth.center = V(x, .13f, (22f + TopZ) * .5f);
                plinth.size = V(2.79f, .26f, TopZ - 22f);

                for (int s = -1; s <= 1; s += 2)
                {
                    float c = x + s * RailX;
                    for (int i = 1; i <= 8; i++)
                    {
                        float z = BottomZ + (Length / 9f) * i, h = Profile(z);
                        steel.Box(c, h + .596f, z, .087f, .671f, .021f);
                        frame.Box(c, h + .601f, z, .090f, .658f, .009f);
                        brass.Box(c, h + .342f, z, .113f, .046f, .046f);
                        if (h > .25f)
                        {
                            float outer = c + s * .149f;
                            steel.Box(outer, h * .5f, z, .012f, h, .013f);
                            brass.Box(outer, .077f, z, .016f, .037f, .62f);
                            for (int k = 0; k < 3; k++)
                                brass.Box(outer, h - .095f - k * .046f, z, .016f, .012f, .28f);
                        }
                    }
                }
                Landing(x, false, guide);
                Landing(x, true, guide);
            }

            static void Band(Geometry g, float x, float w, float a, float b,
                             float ya, float yb, float low, float high, bool first, bool last, float capLip) =>
                // Nested folded caps have separate front/back edges. This
                // affects the flat cosmetic ends only, never ramp support.
                g.Span(x, w, a - (first ? capLip : 0f), b + (last ? capLip : 0f),
                    ya + low, ya + high, yb + low, yb + high, first, last);

            void Landing(float x, bool top, Geometry guide)
            {
                float z = top ? TopZ : BottomZ, h = top ? Rise : 0f;
                int outwards = top ? 1 : -1;
                float plate = z + outwards * .162f;
                steel.Box(x, h + .005f, plate, 2.206f, .012f, .322f);
                for (int i = -30; i <= 30; ++i)
                    frame.Box(x + i * .035f, h + .012f, z + outwards * .1635f, .008f, .003f, .219f);
                brass.Box(x, h + .014f, z + outwards * .0275f, 2.20f, .007f, .044f);
                guide.Box(x, h + .015f, z + outwards * .287f, 2.20f, .005f, .022f);
                foreach (int s in new[] { -1, 1 })
                {
                    float c = x + RailX * s;
                    steel.Box(c, h + .456f, z, .282f, .91f, .192f);
                    frame.Box(c, h + .65f, z + outwards * .10f, .213f, .343f, .019f);
                    guide.Box(c, h + .78f, z + outwards * .112f, .169f, .023f, .014f);
                    lamps.Box(c, h + .64f, z + outwards * .112f, .081f, .081f, .014f);
                    frame.Box(c, h + .938f, z + outwards * .038f, .146f, .13f, .153f);
                    frame.Box(c, h + .992f, z, .131f, .07f, .142f);
                    var cap = Node(owner.transform, "Newel return").AddComponent<BoxCollider>();
                    cap.center = V(c, h + .50f, z);
                    cap.size = V(.285f, 1f, .197f);
                }

                // Both direction and floor are readable without relying on colour.
                float signY = top ? 6.211f : 2.885f, signZ = z + outwards * .06f;
                float tall = top ? .409f : .52f, faceZ = signZ + outwards * .078f;
                frame.Box(x, signY, signZ, 2.49f, tall, .142f);
                guide.Box(x, signY - tall * .44f, faceZ, 2.41f, .014f, .007f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float hang = (6.5f - (signY + tall * .5f));
                    steel.Box(x + .92f * s, 6.5f - hang * .5f, signZ, .026f, hang, .037f);
                    brass.Box(x + 1.21f * s, signY, faceZ, .023f, tall - .05f, .010f);
                }
                string label = x < 0f ? "^ NAIK / L2" : "v TURUN / G";
                Label(label, x, signY, faceZ, -outwards, guide);
                float reverseZ = signZ - outwards * .078f;
                guide.Box(x, signY - tall * .44f, reverseZ, 2.41f, .014f, .007f);
                Label(top ? "^ ARAS 2" : "v ARAS G", x, signY, reverseZ, outwards, guide);
            }

            // Compact seven-row dot-matrix letters cut into the enamel face.
            static readonly Dictionary<char, byte[]> Glyph = new Dictionary<char, byte[]>
            {
                ['^'] = new byte[] {4,14,21,4,4,4,4}, ['v'] = new byte[] {4,4,4,4,21,14,4},
                ['A'] = new byte[] {14,17,17,31,17,17,17}, ['G'] = new byte[] {15,16,16,23,17,17,14},
                ['I'] = new byte[] {31,4,4,4,4,4,31}, ['K'] = new byte[] {17,18,20,24,20,18,17},
                ['L'] = new byte[] {16,16,16,16,16,16,31}, ['N'] = new byte[] {17,25,21,21,19,17,17},
                ['R'] = new byte[] {30,17,17,30,20,18,17}, ['T'] = new byte[] {31,4,4,4,4,4,4},
                ['U'] = new byte[] {17,17,17,17,17,17,14}, ['/'] = new byte[] {1,1,2,4,8,16,16},
                ['S'] = new byte[] {15,16,16,14,1,1,30},
                ['2'] = new byte[] {14,17,1,2,4,8,31}
            };

            void Label(string text, float x, float y, float z, int right, Geometry guide)
            {
                const float pitch = .034f;
                float start = -.5f * (text.Length * 6 - 2);
                for (int i = 0; i < text.Length; ++i)
                {
                    if (text[i] == ' ') continue;
                    byte[] rows = Glyph[text[i]];
                    for (int row = 0; row < 7; ++row)
                    for (int col = 0; col < 5; ++col)
                    {
                        if ((rows[row] & (16 >> col)) == 0) continue;
                        var c = V(x + right * (start + i * 6 + col) * pitch,
                                  y + (3 - row) * pitch, z);
                        Vector3 r = R * (right * pitch * .457f), u = U * (pitch * .457f);
                        (i == 0 || i >= text.Length - 2 ? guide : white).Face(c - r - u, c - r + u, c + r + u, c + r - u);
                    }
                }
            }
        }
    }
}

