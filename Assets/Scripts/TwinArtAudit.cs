#if TWINS_QA && UNITY_WEBGL && !UNITY_EDITOR
// Private test player only. Take one bounded snapshot per loaded scene; never
// mutate a renderer, an actor, its materials, a camera, or a network packet.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        bool sampledTwinArt;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ObserveArtOnce()
        {
            if (TwinAllowed) CoopNetClient.Started += InspectVisuals;
        }

        static void InspectVisuals()
        {
            var scene = Object.FindAnyObjectByType<SliceDemo>();
            if (scene && !scene.sampledTwinArt)
            {
                scene.sampledTwinArt = true;
                scene.StartCoroutine(scene.InitialWorldCost());
            }
        }

        IEnumerator InitialWorldCost()
        {
            var end = new WaitForEndOfFrame();
            for (int i = 0; i < 30 && !CoopNetClient.Peer; ++i) yield return end;
            yield return end;
            if (!view || !CoopNetClient.Active || reloading) yield break;
            var planes = GeometryUtility.CalculateFrustumPlanes(view);
            var mats = new HashSet<Material>();
            var piece = new List<Material>(16);
            var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
            long tris = 0L, viewTris = 0L;
            int n = 0, seen = 0, draws = 0, bad = 0, hq = 0, mapped = 0;
            foreach (var r in all)
            {
                var mesh = r is SkinnedMeshRenderer s ? s.sharedMesh :
                    r.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
                if (!mesh) continue;
                n++;
                long faces = 0L;
                for (int k = 0; k < mesh.subMeshCount; k++)
                    if (mesh.GetTopology(k) == MeshTopology.Triangles) faces += mesh.GetIndexCount(k) / 3u;
                tris += faces;
                bool inside = r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff &&
                    ((1 << r.gameObject.layer) & view.cullingMask) != 0 &&
                    GeometryUtility.TestPlanesAABB(planes, r.bounds);
                piece.Clear();
                r.GetSharedMaterials(piece);
                if (inside)
                {
                    seen++;
                    viewTris += faces;
                    draws += piece.Count;
                }
                foreach (var mat in piece)
                {
                    if (!mat || !mats.Add(mat)) continue;
                    if (!mat.shader || !mat.shader.isSupported || mat.shader.name == "Hidden/InternalErrorShader")
                    {
                        if (++bad <= 5) Debug.LogError("TWIN_VISUAL_BAD " + mat.name);
                        continue;
                    }
                    if (mat.shader.name.StartsWith("LastShutter/")) hq++;
                    if (mat.IsKeywordEnabled("_NORMALMAP") && mat.IsKeywordEnabled("_METALLICSPECGLOSSMAP"))
                        mapped++;
                }
            }
            var cam = view.GetUniversalAdditionalCameraData();
            // Visible is a main-frustum estimate; no occlusion or pass multipliers.
            Debug.Log($"TWIN_ART low={TwinWebQuality.Low} size={Screen.width}x{Screen.height} fxaa={cam.antialiasing} post={cam.renderPostProcessing} shadow={cam.renderShadows} meshes={n} tris={tris} frustumMeshes={seen} frustumTris={viewTris} slots={draws} materials={mats.Count} custom={hq} pbr={mapped} unsupported={bad}");
        }
    }
}
#endif
