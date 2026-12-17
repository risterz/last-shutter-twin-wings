#if TWINS_QA && UNITY_WEBGL && !UNITY_EDITOR
// Loopback-only readout. Never edits transforms, room state, scripts or rendering.
using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        [Serializable] sealed class GuardSkinObservation
        {
            public string rig, mesh, renderer, shader, textures, rootBone, shadow, bones;
            public int verts, tris, submeshes, materials, boneCount, lights, lit, layer, mainMask, cctvMask, uvPrimary, uvSecondary, atlasW, atlasH, contacts, strongContacts, patrolNumber;
            public bool found, visible, skinActive, supported, receives, lightFromCctv, localBody, modelInCctv;
            public float torchReach, pitch, heading, age, speed, groundClearance, lensLit, contactMin, contactMax;
            public Vector3 position, sampledPosition, bounds, lo, hi, lens, direction;
            public Quaternion[] pose;
            public Color roleTint;
        }

        [Serializable] sealed class GuardAppearanceObservation
        {
            public string role, localName, remoteName, localCharacter, remoteCharacter, stage, channel;
            public int seed, frame, width, height, cctvFrames, cctvW, cctvH, quality;
            public float t, seconds, dt;
            public bool cctvLive, connected, pointerWanted, torch, hidden;
            public GuardSkinObservation own, buddy;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void RegisterAppearanceObserver()
        {
            if (!TwinAllowed) return;
            CoopNetClient.Started += StartAppearanceObserver;
        }
        static void StartAppearanceObserver()
        {
            var slice = UnityEngine.Object.FindAnyObjectByType<SliceDemo>();
            if (slice) slice.StartCoroutine(slice.GuardAppearanceLoop());
        }

        GuardSkinObservation SkinObservation(RemoteGuardAvatar actor, bool own, Camera view)
        {
            var x = new GuardSkinObservation { found = actor != null, localBody = own };
            if (!actor) return x;
            x.rig = actor.name;
            x.position = actor.transform.position;
            x.sampledPosition = actor.Position;
            x.age = actor.Ready ? actor.Age : -1;
            x.heading = actor.Yaw;
            x.pitch = actor.Pitch;
            x.speed = actor.Speed;
            var footprints = actor.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="Left contact"||r.name=="Right contact");
            var contactHeights = footprints.Where(r=>r.enabled&&r.gameObject.activeInHierarchy).Select(r=>r.transform.position.y - x.position.y).ToArray();
            x.contacts = contactHeights.Length;
            x.strongContacts = footprints.Count(r=>r.enabled&&r.gameObject.activeInHierarchy&&r.transform.localScale.x>.04f);
            x.contactMin = contactHeights.Length>0 ? contactHeights.Min():-99f;
            x.contactMax = contactHeights.Length>0 ? contactHeights.Max():-99f;
            var lights = actor.GetComponentsInChildren<Light>(true);
            x.lights = lights.Length;
            x.lit = lights.Count(l => l.isActiveAndEnabled && l.intensity > 0f && l.range > 0f);
            foreach (var light in lights)
                if (light.isActiveAndEnabled) {
                    x.torchReach = Mathf.Max(x.torchReach, light.range);
                    x.lens = light.transform.position;
                    x.direction = light.transform.forward;
                }
            var skinned = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skinned.Length != 1) { x.mesh = "SKIN_COUNT_" + skinned.Length; return x; }
            var renderer = skinned[0];
            var mesh = renderer.sharedMesh;
            x.renderer = renderer.name;
            x.visible = renderer.isVisible;
            x.skinActive = renderer.enabled && renderer.gameObject.activeInHierarchy;
            x.layer = renderer.gameObject.layer;
            x.mainMask = view ? ((view.cullingMask & (1 << x.layer)) != 0 ? 1 : 0) : -1;
            var lens = cctv?.Lens;
            x.cctvMask = lens ? ((lens.cullingMask & (1 << x.layer)) != 0 ? 1 : 0) : -1;
            x.receives = renderer.receiveShadows;
            x.shadow = renderer.shadowCastingMode.ToString();
            var aabb = renderer.bounds;
            x.bounds = aabb.size;
            x.lo = aabb.min;
            x.hi = aabb.max;
            x.groundClearance = aabb.min.y - x.position.y;
            var bones = renderer.bones;
            x.boneCount = bones.Length;
            x.bones = string.Join("|", bones.Select(b => b ? b.name : "(missing)"));
            x.pose = bones.Select(b => b ? b.localRotation : Quaternion.identity).ToArray();
            x.rootBone = renderer.rootBone ? renderer.rootBone.name : "";
            var materials = renderer.sharedMaterials;
            x.materials = materials.Length;
            var mat = renderer.sharedMaterial;
            if (mat)
            {
                var shader = mat.shader;
                x.shader = shader ? shader.name : "";
                x.supported = shader && shader.isSupported;
                if (mat.HasProperty("_MainTex")) {
                    var atlas = mat.GetTexture("_MainTex");
                    if (atlas) { x.atlasW = atlas.width; x.atlasH = atlas.height; }
                }
                if (mat.HasProperty("_GuardNumber")) x.patrolNumber = Mathf.RoundToInt(mat.GetFloat("_GuardNumber"));
                if (mat.HasProperty("_LensOn")) x.lensLit = mat.GetFloat("_LensOn");
                if (mat.HasProperty("_RoleColor")) {
                    var block = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(block);
                    int slot = Shader.PropertyToID("_RoleColor");
                    x.roleTint = block.HasColor(slot) ? block.GetColor(slot) : mat.GetColor(slot);
                }
                x.textures = string.Join("|", mat.GetTexturePropertyNames().Select(n =>
                {
                    var t = mat.GetTexture(n);
                    return n + (t ? ":" + t.name + ":" + t.width + "x" + t.height : ":none");
                }).ToArray());
            }
            if (mesh)
            {
                x.mesh = mesh.name;
                x.verts = mesh.vertexCount;
                x.submeshes = mesh.subMeshCount;
                x.uvPrimary = mesh.GetVertexAttributeDimension(UnityEngine.Rendering.VertexAttribute.TexCoord0);
                x.uvSecondary = mesh.GetVertexAttributeDimension(UnityEngine.Rendering.VertexAttribute.TexCoord1);
                for (int k = 0; k < x.submeshes; k++) x.tris += (int)mesh.GetIndexCount(k) / 3;
            }
            if (lens && cctv.Viewing && x.cctvMask == 1 && x.lit > 0)
            {
                var p = x.position + Vector3.up * 1.28f;
                var uv = lens.WorldToViewportPoint(p);
                x.modelInCctv = uv.z > .1f && uv.z < lens.farClipPlane &&
                    uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1 &&
                    !Physics.Linecast(lens.transform.position, p, 1 << 8, QueryTriggerInteraction.Ignore);
                x.lightFromCctv = x.modelInCctv && x.torchReach > 0;
            }
            return x;
        }

        IEnumerator GuardAppearanceLoop()
        {
            float next = 0;
            RemoteGuardAvatar roleBody = null;
            Camera view = Camera.main;
            while (CoopNetClient.Active)
            {
                yield return new WaitForEndOfFrame();
                if (!CoopNetClient.Active || duo == null || Time.realtimeSinceStartup < next) continue;
                var buddy = CoopNetClient.Peer;
                if (!buddy) continue;
                if (!roleBody)
                    roleBody = UnityEngine.Object.FindObjectsByType<RemoteGuardAvatar>(FindObjectsInactive.Include)
                        .FirstOrDefault(a => a != buddy);
                if (!roleBody) continue;
                next = Time.realtimeSinceStartup + .38f;
                var surface = cctv?.Surface;
                var row = new GuardAppearanceObservation
                {
                    role = CoopNetClient.Host ? "host" : "guest", seed = CoopNetClient.Seed,
                    localName = CoopNetClient.LocalName, remoteName = CoopNetClient.RemoteName,
                    localCharacter = CoopNetClient.LocalCharacter, remoteCharacter = CoopNetClient.RemoteCharacter,
                    stage = stage.ToString(), frame = Time.frameCount,
                    width = Screen.width, height = Screen.height, t = Time.realtimeSinceStartup,
                    dt = Time.unscaledDeltaTime, seconds = duo.clock, quality = QualitySettings.GetQualityLevel(),
                    cctvFrames = cctv != null ? cctv.Samples : 0, channel = cctv != null ? cctv.Channel : "",
                    cctvW = surface ? surface.width : 0, cctvH = surface ? surface.height : 0,
                    cctvLive = cctv != null && cctv.Viewing, connected = CoopNetClient.IsConnected,
                    pointerWanted = Cursor.lockState == CursorLockMode.Locked, torch = flash && flash.enabled,
                    hidden = player.Hidden, own = SkinObservation(roleBody, true, view),
                    buddy = SkinObservation(buddy, false, view)
                };
                Debug.Log("TWIN_APPEARANCE " + JsonUtility.ToJson(row));
            }
        }
    }
}
#endif

