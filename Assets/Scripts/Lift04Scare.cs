// Galeri Seri / Lift 04: one short optical echo, never a gameplay ghost.
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace LastShutter
{
    internal sealed class Lift04Scare : IDisposable
    {
        internal const float Duration = 5.80f;
        // The original reaches G at .284 s and starts moving at .420 s.
        // Give the fake-out a longer, still-closed G beat without retiming the
        // original reveal. Limit each prelude step to keep all three digits
        // present across distinct rendered frames after delayed guest packets.
        const float FirstMovement = .420f, PreludeEnd = .560f, PreludeStep = .075f;
        const float FirstImage = 1.91f, LastImage = 2.62f;
        const float PaneX = 11.00f, PaneY = 1.66f, PaneZ = 10.188f;
        const float HalfW = .36f, HalfH = .42f;
        const int OpticalLayer = 26;
        static readonly Vector3 StageOffset = new Vector3(0f, -512f, 0f);
        static readonly Vector3 Pane = new Vector3(PaneX, PaneY, PaneZ);
        readonly Camera view;
        readonly ShopperAlcove alcove;
        readonly Transform parent;
        GameObject plate, stage;
        Camera capture;
        GhostRig standIn;
        Mesh paneMesh;
        Material sheen;
        RenderTexture target;
        UniversalRenderPipeline.SingleCameraRequest renderRequest;
        int renderedFrame = -1, clockFrame = -1;
        float clock;
        internal float PresentationAge => DoorAge(clock);
        internal static float AdvanceClock(float current, float authoritativeAge, float frameSeconds)
        {
            float step = current < PreludeEnd
                ? Mathf.Min(PreludeStep, frameSeconds)
                : Mathf.Min(.33f, 2.10f * frameSeconds);
            return Mathf.Min(Mathf.Max(current, authoritativeAge), current + Mathf.Max(0f, step));
        }

        internal static float DoorAge(float clockAge) => clockAge <= PreludeEnd
            ? Mathf.Min(clockAge, FirstMovement)
            : FirstMovement + (clockAge - PreludeEnd);
        bool ownsLift, failed, disposed;
#if TWINS_QA
        bool previousCapture, previousSafe;
        bool loggedFirstG;
#endif

        internal Lift04Scare(Transform parent, Camera view, ShopperAlcove alcove)
        {
            this.parent = parent;
            this.view = view;
            this.alcove = alcove;
        }

        internal static bool IsApproachVisible(Camera lens)
        {
            if (!lens || !lens.isActiveAndEnabled) return false;
            Vector3 p = lens.transform.position;
            if (p.y < .7f || p.y > 2.55f || p.z < 13.10f || p.z > 19.2f ||
                Mathf.Abs(p.x - PaneX) > 2.35f) return false;
            Vector3 uv = lens.WorldToViewportPoint(new Vector3(PaneX, 1.63f, 12.88f));
            return uv.z > .12f && Mathf.Abs(uv.x - .5f) < .40f && Mathf.Abs(uv.y - .5f) < .42f;
        }

        // Absolute local presentation age. Caller retains arbitration with the
        // actual reveal and with the other scares. No collision or AI touched.
        internal void Tick(float age, bool reducedMotion)
        {
            if (disposed || alcove == null) return;
            if (age < 0f || float.IsNaN(age) || float.IsInfinity(age) || age >= Duration)
            {
                End(true);
                return;
            }
            if (!ownsLift)
            {
                // A fresh cue may first arrive at .68 s. Its first actual
                // rendered frame must still be 2, not already opening at G.
                ownsLift = true;
                clock = .001f;
                clockFrame = Time.frameCount;
            }
            else if (clockFrame != Time.frameCount)
            {
                clockFrame = Time.frameCount;
                clock = AdvanceClock(clock, age, Time.unscaledDeltaTime);
            }
            float doorAge = PresentationAge;
            alcove.Pose(doorAge);
#if TWINS_QA
            if (!loggedFirstG && doorAge >= .284f)
            {
                loggedFirstG = true;
                Debug.Log("GS_L04_ECHO_G first=true shared=" + age.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) +
                    " doorAge=" + doorAge.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) +
                    " fraction=" + alcove.OpenFraction.ToString("F6", System.Globalization.CultureInfo.InvariantCulture));
            }
#endif
            bool visible = false;
            if (!reducedMotion && age >= 1.42f && age < LastImage && doorAge >= 1.38f && IsApproachVisible(view) && Prepare())
            {
                Vector3 p = view.transform.position;
                // Prewarm while the cab is still visibly empty. The camera
                // can only see layer 26, ~512 m below the playable scene.
                RenderEcho(p, age);
                float swell = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FirstImage, FirstImage + .12f, age));
                float decay = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.31f, LastImage, age));
                float angle = Mathf.Clamp01((p.z - PaneZ) / Mathf.Max(.1f, (p - Pane).magnitude));
                float strength = .90f * swell * (1f - decay) * Mathf.Lerp(.55f,.98f,angle);
                if (renderedFrame == Time.frameCount && alcove.OpenFraction >= .985f && strength > .001f)
                {
                    sheen.SetFloat("_Strength", strength);
                    plate.SetActive(true);
                    visible = true;
                }
            }
            if (!visible && plate) plate.SetActive(false);
#if TWINS_QA
            if (visible != previousCapture || reducedMotion != previousSafe)
                Debug.Log("GS_L04_ECHO optical=" + (visible ? 1 : 0) +
                    " age=" + age.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) +
                    " door=" + alcove.OpenFraction.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) +
                    " safe=" + (reducedMotion ? 1 : 0) + " rt=256x256");
            previousCapture = visible; previousSafe = reducedMotion;
#endif
        }

        // A front plane, a rear virtual actor, and an off-axis perspective
        // frustum. Camera-space right faces world -X. Each pane edge is
        // projected to the exact edge of the texture; motion gives parallax,
        // not a sprite stuck to the panel. No GPU camera recursion.
        internal static Matrix4x4 PaneProjection(Vector3 eye, float near, float far)
        {
            float scale = near / Mathf.Max(.12f, eye.z - PaneZ);
            return Matrix4x4.Frustum(
                (eye.x - PaneX - HalfW) * scale, (eye.x - PaneX + HalfW) * scale,
                (PaneY - HalfH - eye.y) * scale, (PaneY + HalfH - eye.y) * scale, near, far);
        }

        void RenderEcho(Vector3 eye, float age)
        {
            if (renderedFrame == Time.frameCount) return;
            try
            {
                FrameFrom(eye, age);
                RenderPipeline.SubmitRenderRequest(capture, renderRequest);
                renderedFrame = Time.frameCount;
            }
            catch (Exception e)
            {
                failed = true;
                if (plate) plate.SetActive(false);
                Debug.LogWarning("GS_L04_ECHO_DISABLED " + e.Message);
            }
        }

        void FrameFrom(Vector3 eye, float age)
        {
            capture.transform.SetPositionAndRotation(StageOffset + eye,
                Quaternion.LookRotation(Vector3.back, Vector3.up));
            capture.projectionMatrix = PaneProjection(eye, capture.nearClipPlane, capture.farClipPlane);
            // Fixed behind-the-player mark, only a tiny neck/body adjustment
            // during the echo. Keep independent of real Shopper transforms.
            Vector3 actor = new Vector3(11.12f, .03f, 9.54f);
            standIn.transform.SetPositionAndRotation(StageOffset + actor,
                Quaternion.Euler(0f, -9f + 7f * Mathf.InverseLerp(1.91f, 2.31f, age), 0f));
            standIn.Pose(Mathf.Min(Time.deltaTime, .033f), 0f, false, false, false);
        }

        bool Prepare()
        {
            if (failed || !parent) return false;
            if (capture) return true;
            try
            {
                Shader shader = Resources.Load<Shader>("Lift04Scare/LiftSteelReflection");
                if (!shader || !shader.isSupported)
                    throw new InvalidOperationException("The lift optical shader is unavailable.");
                target = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32) {
                    name = "GS / L04 reflection only", antiAliasing = 1, useMipMap = false,
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
                };
                if (!target.Create()) throw new InvalidOperationException("Reflection target could not be allocated.");
                sheen = new Material(shader) { name = "GS / L04 directional steel echo" };
                sheen.SetTexture("_Optics", target);
                plate = new GameObject("GS / L04 rear steel reflection");
                plate.SetActive(false);
                plate.transform.SetParent(parent, false);
                plate.transform.position = Pane;
                paneMesh = new Mesh { name = "GS / L04 bounded optical pane" };
                paneMesh.vertices = new[] {
                    new Vector3(HalfW,-HalfH,0), new Vector3(-HalfW,-HalfH,0),
                    new Vector3(HalfW,HalfH,0), new Vector3(-HalfW,HalfH,0)
                };
                paneMesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
                paneMesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
                paneMesh.RecalculateBounds();
                plate.AddComponent<MeshFilter>().sharedMesh = paneMesh;
                var surface = plate.AddComponent<MeshRenderer>();
                surface.sharedMaterial = sheen;
                surface.shadowCastingMode = ShadowCastingMode.Off;
                surface.receiveShadows = false;

                stage = new GameObject("GS / L04 isolated optical stage") {layer=OpticalLayer};
                stage.transform.SetParent(parent, false);
                stage.transform.position = StageOffset;
                GameObject copy = Child(stage.transform, "No. 04 / optical echo");
                standIn = GhostRig.Attach(copy);
                if (!standIn || !standIn.Ready) throw new InvalidOperationException("Optical Shopper mesh did not bind.");
                foreach (var shell in copy.GetComponentsInChildren<MeshRenderer>(true))
                {
                    shell.shadowCastingMode = ShadowCastingMode.Off;
                    shell.receiveShadows = false;
                    shell.lightProbeUsage = LightProbeUsage.Off;
                    shell.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
                LightAt(new Vector3(10.48f, 2.16f, 10.91f), new Color(.84f,.92f,1f), 3.1f);
                LightAt(new Vector3(11.78f, 1.85f, 10.54f), new Color(1f,.66f,.48f), .96f);
                capture = Child(stage.transform, "GS / L04 bounded capture").AddComponent<Camera>();
                capture.enabled = false;
                capture.cullingMask = 1 << OpticalLayer;
                capture.clearFlags = CameraClearFlags.SolidColor;
                capture.backgroundColor = Color.clear;
                capture.allowHDR = false; capture.allowMSAA = false;
                capture.useOcclusionCulling = false;
                capture.nearClipPlane = .08f; capture.farClipPlane = 22f;
                capture.aspect = 1f;
                var settings = capture.GetUniversalAdditionalCameraData();
                settings.renderShadows = false;
                settings.renderPostProcessing = false;
                settings.requiresColorTexture = false;
                settings.requiresDepthTexture = false;
                renderRequest = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(capture, renderRequest))
                    throw new InvalidOperationException("The current graphics backend rejected the optical request.");
                return true;
            }
            catch (Exception e)
            {
                failed = true;
                Cleanup();
                Debug.LogWarning("GS_L04_ECHO_DISABLED " + e.Message);
                return false;
            }
        }

        void LightAt(Vector3 point, Color color, float intensity)
        {
            var lamp = Child(stage.transform, "GS / L04 optical studio lamp").AddComponent<Light>();
            lamp.transform.position = StageOffset + point;
            lamp.type = LightType.Point;
            lamp.color = color;
            lamp.range = 3.9f;
            lamp.intensity = intensity;
            lamp.shadows = LightShadows.None;
            lamp.cullingMask = 1 << OpticalLayer;
        }

        static GameObject Child(Transform p, string name)
        {
            var obj = new GameObject(name) { layer = OpticalLayer };
            obj.transform.SetParent(p, false);
            return obj;
        }

        // Pass false when the original story/film takes ownership; never
        // close the real lift over the start or skip of its reveal.
        internal void End(bool restoreClosed)
        {
            if (capture) capture.enabled = false;
            if (plate) plate.SetActive(false);
            if (ownsLift && restoreClosed && alcove != null) alcove.Pose(0f);
            ownsLift = false;
            clockFrame = -1;
            clock = 0f;
#if TWINS_QA
            loggedFirstG = false;
#endif
        }

        void Cleanup()
        {
            End(false);
            if (stage) stage.SetActive(false);
            if (renderRequest != null) renderRequest.destination = null;
            renderRequest = null;
            if (target) target.Release();
            Release(stage); Release(plate); Release(target); Release(sheen); Release(paneMesh);
            stage = plate = null; capture = null; target = null; sheen = null; paneMesh = null; standIn = null;
        }

        static void Release(Object item)
        {
            if (!item) return;
            if (Application.isPlaying) Object.Destroy(item); else Object.DestroyImmediate(item);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            End(true);
            Cleanup();
        }
    }
}
