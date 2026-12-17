using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    // Artwork only. The duplicate Shopper has no pursuit, collision, listener,
    // camera, lights or gameplay flags. The switcher activates it solely for
    // its existing synchronous single-camera capture.
    internal sealed class CctvPremonitionScare : IDisposable
    {
        const int Solids = 1 << 8;
        const float FeetHeight = .23f, HeadHeight = 1.66f;
        const string Shoe = "LastShutterAudio/Steps/Ghost02";
        const float Minimum = .085f, Maximum = .915f;
        GameObject silhouette, emitter;
        GhostRig rig;
        AudioSource scrape;
        AudioClip clip;
        bool attempted;

        internal static bool TryStage(Vector3 from, Vector3 target, float angle, float aspect, float limit,
            Vector3 feet, float yaw, out Vector3 at)
        {
            at = default;
            Vector3 forward = (target - from).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 up = Vector3.Cross(forward, right);
            float tangent = Mathf.Tan(angle * .5f * Mathf.Deg2Rad);

            bool Visible(Vector3 p)
            {
                Vector3 v = p-from;
                float depth = Vector3.Dot(v,forward);
                if (depth < .78f || depth > limit-.35f) return false;
                float h = .5f + Vector3.Dot(v,right) / (2f*depth*tangent*aspect);
                float k = .5f + Vector3.Dot(v,up) / (2f*depth*tangent);
                return h >= Minimum && h <= Maximum && k >= Minimum && k <= Maximum &&
                    !Physics.Linecast(from,p,Solids,QueryTriggerInteraction.Ignore);
            }

            Vector3 y = Vector3.up;
            if (float.IsNaN(yaw) || float.IsInfinity(yaw)) return false;
            if (!Visible(feet+y*FeetHeight) || !Visible(feet+y*HeadHeight)) return false;
            Quaternion facing = Quaternion.Euler(0f,yaw,0f);
            Vector3 back = facing * Vector3.back, lateral = facing * Vector3.right;
            // Maintain a truly rearward origin even when one shoulder is
            // occluded. No free-space placement across solid shop partitions.
            foreach (var offset in Behind)
            {
                Vector3 p = feet + back*offset.y + lateral*offset.x;
                if (Physics.Linecast(feet + y*.86f,p + y*.86f,Solids,QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Raycast(p+y*.28f,Vector3.down,out RaycastHit ground,.59f,Solids,QueryTriggerInteraction.Ignore) ||
                    ground.normal.y < .93f || Mathf.Abs(ground.point.y-feet.y) > .24f) continue;
                p.y = ground.point.y + .015f;
                if (Physics.CheckCapsule(p+y*.26f,p+y*1.55f,.23f,Solids,QueryTriggerInteraction.Ignore)) continue;
                if (!Visible(p+y*FeetHeight) || !Visible(p+y*HeadHeight)) continue;
                // Don't hide the apparition directly behind the guard in the
                // camera's perspective. Require at least a small angular gap.
                Vector3 a = p+y*1.35f-from, b = feet+y*1.35f-from;
                if (Vector3.Angle(a,b) < 2f) continue;
                at=p; return true;
            }
            return false;
        }

        static readonly Vector2[] Behind = {
            new Vector2(.48f,1.18f), new Vector2(-.48f,1.18f),
            new Vector2(.40f,.91f), new Vector2(-.40f,.91f)
        };

        internal bool BeginSample(Transform parent, Camera lens, Vector3 at, float age, bool reduced)
        {
            if (!parent || !lens) return false;
            if (!attempted)
            {
                attempted = true;
                silhouette = new GameObject("CCTV only / No. 04 premonition");
                silhouette.transform.SetParent(parent,false);
                rig = GhostRig.Attach(silhouette);
                if (rig && rig.Ready)
                {
                    foreach (var shell in silhouette.GetComponentsInChildren<Renderer>(true))
                    {
                        shell.shadowCastingMode = ShadowCastingMode.Off;
                        shell.receiveShadows = false;
                    }
                }
                silhouette.SetActive(false);
            }
            if (!rig || !rig.Ready || !silhouette) return false;
            Vector3 look = lens.transform.position - at;
            look.y=0f;
            if (look.sqrMagnitude < .1f) look=Vector3.forward;
            var orientation = Quaternion.LookRotation(look);
            // A measured turn toward the camera, not a flash or a cut.
            float turn = reduced ? -9f : Mathf.Lerp(-15f,-2f,Mathf.SmoothStep(0f,1f,Mathf.Clamp01(age / .78f)));
            silhouette.transform.SetPositionAndRotation(at,orientation*Quaternion.Euler(0f,turn,0f));
            rig.Pose(reduced ? 0f : .125f,0f,false,false,false);
            silhouette.SetActive(true);
            return true;
        }

        internal void EndSample()
        {
            if (silhouette && silhouette.activeSelf) silhouette.SetActive(false);
        }

        internal void Cue(Transform parent, Vector3 at, bool muted)
        {
            if (muted || !parent) return;
            if (!clip) clip=Resources.Load<AudioClip>(Shoe);
            if (!clip || clip.loadState==AudioDataLoadState.Failed) return;
            if (!scrape)
            {
                emitter = new GameObject("CCTV premonition / shoe scrape");
                emitter.transform.SetParent(parent,false);
                scrape=emitter.AddComponent<AudioSource>();
                scrape.playOnAwake=false;
                scrape.spatialBlend=1f;
                scrape.rolloffMode=AudioRolloffMode.Linear;
                scrape.dopplerLevel=0f;
                scrape.minDistance=.9f;
                scrape.maxDistance=6.5f;
                scrape.pitch=.82f;
            }
            emitter.transform.position=at+Vector3.up*.065f;
            scrape.PlayOneShot(clip,.38f);
        }

        internal void Silence()
        {
            if (scrape) scrape.Stop();
        }

        public void Dispose()
        {
            EndSample();
            Silence();
            if (silhouette) Object.Destroy(silhouette);
            if (emitter) Object.Destroy(emitter);
        }
    }
}
