using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastShutter
{
    // Pure visual proxy. The host reads the latest network sample for proximity
    // and AI, while cameras see a separate playback cursor 80 ms in the past.
    [DisallowMultipleComponent]
    public sealed class RemoteGuardAvatar : MonoBehaviour
    {
        const int OwnBodyLayer = 30;
        const int Sprint = 1, Torch = 2, Hidden = 4, Monitor = 8, Trapped = 16;
        const double Buffer = .080;
        struct Sample
        {
            internal double at;
            internal Vector3 pos;
            internal float yaw, pitch;
        }

        public Vector3 Position { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public int Flags { get; private set; }
        public bool Ready { get; private set; }
        public float Age => Ready ? (float)(Time.realtimeSinceStartupAsDouble - accepted) : float.PositiveInfinity;
        public float Speed => Age > .27f ? 0f : speed;
        public bool Sprinting => (Flags & Sprint) != 0;
        public bool TorchOn => (Flags & Torch) != 0;
        public bool IsHidden => (Flags & Hidden) != 0;
        public bool Downed => (Flags & Trapped) != 0;

        readonly Sample[] samples = new Sample[8];
        readonly List<Mesh> owned = new List<Mesh>(12);
        readonly AudioClip[] steps = new AudioClip[12];
        GuardBody body;
        int count, layer, restoredMask, stepIndex;
        double accepted;
        bool local, running;
        float speed, stride, footDistance, motion;
        Vector3 previous;
        Camera mainCamera;
        GameObject model;
        Transform shaft, lens;
        Light beam;
        AudioSource shoes;
        Material fabric, dust, shade;
        Transform leftPrint, rightPrint;

        internal static RemoteGuardAvatar Create(bool host, bool localBody)
        {
            var actor = new GameObject((host ? "Guard 01 | Yellow" : "Guard 02 | Cyan") +
                (localBody ? " | CCTV only" : " | Partner")).AddComponent<RemoteGuardAvatar>();
            actor.Build(host, localBody);
            return actor;
        }

        internal void Accept(Vector3 pos, float yaw, float pitch, int flags)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            double dt = now - accepted;
            float distance = Vector3.Distance(pos, Position);
            bool snap = !Ready || distance > 2.75f || dt > .45 || ((Flags ^ flags) & (Hidden | Trapped)) != 0;
            if (snap)
            {
                count = 0;
                speed = footDistance = stride = motion = 0;
                previous = pos;
            }
            else if (dt > .002)
            {
                float instant = Mathf.Min(6.5f, distance / (float)dt);
                speed = Mathf.Lerp(speed, instant, 1f - Mathf.Exp(-14f * (float)dt));
            }
            Position = pos;
            Yaw = yaw;
            Pitch = pitch;
            Flags = flags;
            accepted = now;
            Ready = true;
            if (local || snap) transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            if (local) return;
            if (count == samples.Length)
            {
                Array.Copy(samples, 1, samples, 0, count - 1);
                --count;
            }
            samples[count++] = new Sample { at = now, pos = pos, yaw = yaw, pitch = pitch };
        }

        internal void SetCrankGrip(bool active,Vector3 center,Vector3 axis,Vector3 tangent)
        {
            body.SetCrankGrip(active && Ready && !IsHidden && !Downed &&
                (local || Age<.29f),center,axis,tangent);
        }

        internal bool CrankPresentation(out float blend,out Vector3 wrist,
                                         out Vector3 heldCenter,out Vector3 heldAxis) =>
            body.CrankPresentation(out blend,out wrist,out heldCenter,out heldAxis);

        void LateUpdate()
        {
            bool show = Ready && !IsHidden && (local || Age < 3.5f);
            if (model.activeSelf != show) model.SetActive(show);
            if (!show) { body.ClearCrank(); return; }
            float displayPitch = Pitch;
            if (!local && count > 0)
            {
                double cursor = Time.realtimeSinceStartupAsDouble - Buffer;
                int n = 1;
                while (n < count && samples[n].at <= cursor) ++n;
                Sample a = samples[n - 1], b = samples[Math.Min(n, count - 1)];
                float t = b.at > a.at ? Mathf.Clamp01((float)((cursor - a.at) / (b.at - a.at))) : 0f;
                transform.SetPositionAndRotation(Vector3.Lerp(a.pos, b.pos, t),
                    Quaternion.Euler(0f, Mathf.LerpAngle(a.yaw, b.yaw, t), 0f));
                displayPitch = Mathf.Lerp(a.pitch, b.pitch, t);
            }

            float dt = Mathf.Min(.08f, Time.unscaledDeltaTime);
            Vector3 delta = transform.position - previous;
            previous = transform.position;
            float travel = Mathf.Min(.52f, new Vector2(delta.x, delta.z).magnitude);
            running = Sprinting && !Downed;
            float gait = GuardBody.StepSpan(running);
            bool stepping = !Downed && (Flags & Monitor) == 0 && Speed > .2f;
            motion = Mathf.MoveTowards(motion, stepping ? 1f : 0f, dt * 9f);
            if (stepping)
            {
                stride = Mathf.Repeat(stride + travel * Mathf.PI / gait, Mathf.PI * 2f);
                footDistance += travel;
                if (footDistance >= gait)
                {
                    footDistance %= gait;
                    if (!local && PlayerPrefs.GetInt("LastShutter.AudioMuted", 0) == 0)
                    {
                        var clip = steps[(running ? 6 : 0) + (stepIndex++ % 6)];
                        if (clip) shoes.PlayOneShot(clip, running ? .62f : .45f);
                    }
                }
            }
            else footDistance = Mathf.Min(footDistance, gait * .5f);

            bool torch = TorchOn && !Downed;
            body.Pose(stride,motion,running,Downed,torch,displayPitch,delta,dt);
            Project(leftPrint,body.LeftFoot);
            Project(rightPrint,body.RightFoot);
            if (beam) beam.enabled = torch;
            if (lens.gameObject.activeSelf != torch) lens.gameObject.SetActive(torch);
            if (torch)
            {
                float limit = 5.9f;
                if (Physics.Raycast(lens.position, lens.forward, out var hit, limit, 1 << 8, QueryTriggerInteraction.Ignore))
                    limit = Mathf.Max(.05f, hit.distance - .035f);
                float width = Mathf.Min(1f, limit / 5.9f);
                shaft.localScale = new Vector3(width, width, limit);
            }
        }

        Transform Node(Transform parent, string label, Vector3 pos)
        {
            var g = new GameObject(label) { layer = layer };
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            return g.transform;
        }

        Transform Attach(Transform parent, string label, Vector3 pos, Mesh mesh, Material material)
        {
            var node = Node(parent, label, pos);
            owned.Add(mesh);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return node;
        }

        static Material MaterialFor(string key)
        {
            var shader = Resources.Load<Shader>(key);
            if (!shader || !shader.isSupported) throw new InvalidOperationException("Missing guard shader: " + key);
            return new Material(shader) { name = key };
        }

        void Build(bool isHost, bool localBody)
        {
            local = localBody;
            layer = local ? OwnBodyLayer : 0;
            if (local)
            {
                mainCamera = Camera.main;
                if (!mainCamera) throw new InvalidOperationException("No player view for CCTV-only guard.");
                restoredMask = mainCamera.cullingMask;
                mainCamera.cullingMask &= ~(1 << OwnBodyLayer);
            }

            fabric = MaterialFor("TwinGuard");
            dust = MaterialFor("TwinGuardBeam");
            model = Node(transform, "Security uniform", Vector3.zero).gameObject;
            var root = model.transform;
            string character = localBody ? CoopNetClient.LocalCharacter : CoopNetClient.RemoteCharacter;
            body = new GuardBody(root,layer,character,isHost,fabric);
            shade=MaterialFor("TwinGuardContact");
            leftPrint=Attach(root,"Left contact",Vector3.zero,Disc(),shade);
            rightPrint=Attach(root,"Right contact",Vector3.zero,Disc(),shade);
            lens = Node(body.Hand,"Lens",body.LensOffset);
            lens.localRotation=body.BeamAxis;
            shaft = Attach(lens, "Torch volume", Vector3.forward*.009f, Cone(), dust);
            if (!local)
            {
                beam = lens.gameObject.AddComponent<Light>();
                beam.type = LightType.Spot;
                beam.color = new Color(1f,.943f,.812f);
                beam.range = 13.5f;
                beam.spotAngle = 36f;
                beam.innerSpotAngle = 16f;
                beam.intensity = 8.4f;
                beam.shadows = LightShadows.None;
                shoes = Node(root, "Partner footsteps", Vector3.up*.15f).gameObject.AddComponent<AudioSource>();
                shoes.playOnAwake = false;
                shoes.spatialBlend = 1f;
                shoes.dopplerLevel = 0;
                shoes.minDistance = 1.6f;
                shoes.maxDistance = 15f;
                shoes.rolloffMode = AudioRolloffMode.Linear;
                for (int i = 0; i < steps.Length; ++i)
                    steps[i] = Resources.Load<AudioClip>("LastShutterAudio/Steps/" +
                        (i < 6 ? "Walk" : "Run") + (1 + i % 6).ToString("00"));
            }
            model.SetActive(false);
        }

        // Subtle, floor-projected contact in the WebGL no-shadow preset too.
        // World layer 8 is the original mall. The visual avatar is never solid.
        static void Project(Transform mark, Transform foot)
        {
            Vector3 from=foot.position+Vector3.up*.125f+foot.forward*.05f;
            bool hit=Physics.Raycast(from,Vector3.down,out var surface,.52f,1<<8,QueryTriggerInteraction.Ignore)
                && surface.normal.y>.75f;
            if (mark.gameObject.activeSelf!=hit) mark.gameObject.SetActive(hit);
            if (!hit) return;
            Vector3 horizontal=Vector3.ProjectOnPlane(foot.forward,surface.normal);
            mark.SetPositionAndRotation(surface.point+surface.normal*.002f,
                                       Quaternion.LookRotation(horizontal,surface.normal));
            float strength=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.23f,.52f,surface.distance));
            mark.localScale = new Vector3(.25f*strength,1f,.37f*strength);
        }

        static Mesh Disc()
        {
            var mesh=new Mesh { name="Boot contact" };
            mesh.vertices=new[] {
                new Vector3(-1,0,-1),new Vector3(-1,0,1),
                new Vector3(1,0,1),new Vector3(1,0,-1)
            };
            mesh.uv=new[] {
                new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,1),new Vector2(1,-1)
            };
            mesh.triangles=new[]{0,1,2,0,2,3};
            mesh.UploadMeshData(true);
            return mesh;
        }

        // Four soft-edged nested shells make the beam visible from the side.
        static Mesh Cone()
        {
            const int rings = 4, sides = 20;
            var verts = new Vector3[rings * sides * 2];
            var uv = new Vector2[verts.Length];
            var indices = new int[rings * sides * 6];
            int next = 0;
            for (int k = 0; k < rings; ++k)
            for (int s = 0; s < sides; ++s)
            {
                float angle = s * Mathf.PI * 2 / sides;
                Vector3 outwards = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                float alpha = 1f - k * .25f;
                int i = (k*sides+s)*2, j = (k*sides + (s+1)%sides)*2;
                verts[i] = outwards*.029f;
                verts[i+1] = outwards*(.41f+k*.287f) + Vector3.forward;
                uv[i] = new Vector2(0,alpha);
                uv[i+1] = new Vector2(1,alpha);
                indices[next++] = i; indices[next++] = j; indices[next++] = i+1;
                indices[next++] = j; indices[next++] = j+1; indices[next++] = i+1;
            }
            var result = new Mesh { name = "Haze", vertices = verts, uv = uv, triangles = indices };
            result.RecalculateBounds();
            result.UploadMeshData(true);
            return result;
        }

        void OnDestroy()
        {
            if (mainCamera && local)
                mainCamera.cullingMask |= restoredMask & (1 << OwnBodyLayer);
            foreach (var mesh in owned) if (mesh) Destroy(mesh);
            if (fabric) Destroy(fabric);
            if (dust) Destroy(dust);
            if (shade) Destroy(shade);
        }
    }
}
