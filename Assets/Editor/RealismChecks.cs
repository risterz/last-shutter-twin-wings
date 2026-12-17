using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastShutter.EditorTools
{
    // Deliberately in the existing graphics smoke. No substitute render
    // scene, HDR override, title screenshot, custom camera or second test run.
    public static partial class FullMallSmoke
    {
        static readonly HashSet<string> artRegular = new HashSet<string>
        {
            "Shift-Closing", "Shift-Gate-Moving", "Shift-West-Up",
            "Shift-Railing", "Shift-Windows", "Unity-ClearSpawn",
            "Unity-Watsons", "Unity-Machines", "Unity-B1", "Unity-UpApproach",
            "Realism-Spawn-TorchOff", "Realism-WestUp-TorchOff", "Realism-FixtureDetail"
        };
        static readonly HashSet<string> artDone=new HashSet<string>();
        static readonly StringBuilder artLog=new StringBuilder(
            "image,stage,seconds,cine_seconds,cine_shot,eye_x,eye_y,eye_z,rot_x,rot_y,rot_z,rot_w,vertical_fov,aspect,width,height,flash,cine,frustum_slots,frustum_triangles,frustum_shadow_meshes\n");
        static readonly HashSet<string> artFilms=new HashSet<string>();
        static int artMeshes, artLights, artShadows, artShadeMax, artSlotsMax;
        static long artWorldTri, artTriMax;
        static bool artLightsAndMaterials, artCounters;
        static float artBloom,artExposure;
        static int artDrawPeak,artTriPeak;
        const string ArtFixtureRoot="GALERI SERI  /  BUILDING SERVICES";

        static long ArtTriangles(Mesh mesh)
        {
            long sum=0;
            if(mesh)
                for(int s=0;s<mesh.subMeshCount;s++)
                    if(mesh.GetTopology(s)==MeshTopology.Triangles) sum+=mesh.GetIndexCount(s)/3;
            return sum;
        }

        static Mesh ArtMesh(Renderer r)
        {
            if(r is SkinnedMeshRenderer skin) return skin.sharedMesh;
            if(r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var filter))return filter.sharedMesh;
            return null;
        }

        static void ArtSetup()
        {
            Phase("Physical fixture batches, PBR finishes and gameplay exposure");
            var root=Array.Find(director.GetComponentsInChildren<Transform>(true),t=>t.name==ArtFixtureRoot);
            Need(root && root.gameObject.activeInHierarchy &&
                root.GetComponentsInChildren<Light>(true).Length==0 &&
                root.GetComponentsInChildren<Collider>(true).Length==0,
                "Fixture fallback is active or art created extra lights/obstacles.");
            var fits=root.GetComponentsInChildren<MeshRenderer>();
            long tris=0;
            var mats=new HashSet<Material>();
            foreach(var r in fits)
            {
                var mesh=ArtMesh(r);
                Need(mesh && mesh.subMeshCount==1 && r.sharedMaterial && r.sharedMaterial.shader.isSupported,
                    "Unlit or unbatched fixture mesh "+r.name);
                tris+=ArtTriangles(mesh);
                mats.Add(r.sharedMaterial);
            }
            Need(fits.Length==8 && tris>=25000L && tris<=60000L && mats.Count==1,
                "Fixture art missing or exceeded its shared atlas budget: "+fits.Length+" / "+tris);
            var global=Array.Find(director.GetComponentsInChildren<Volume>(),v=>v.isGlobal && v.sharedProfile &&
                v.name=="Night shift | optical grade");
            Need(global && global.sharedProfile.TryGet<Tonemapping>(out var tone) &&
                tone.mode.value==TonemappingMode.ACES && QualitySettings.activeColorSpace==ColorSpace.Linear &&
                camera.GetUniversalAdditionalCameraData().renderPostProcessing &&
                camera.allowHDR && Mathf.Abs(camera.fieldOfView-66)<.05f && Mathf.Abs(camera.farClipPlane-110)<.02f,
                "Comparison changed the tone mapper/exposure path or primary lens.");
            if(global.sharedProfile.TryGet<ColorAdjustments>(out var colorAdjust))
                artExposure=colorAdjust.postExposure.value;
            if(global.sharedProfile.TryGet<Bloom>(out var bloom))
                artBloom=bloom.intensity.value;
            Need(Mathf.Abs(artExposure)<.0001f && artBloom>=0f && artBloom<=.161f,
                "Comparison changed exposure or increased bloom.");
            var surfaces=Field(director,"surfaces") as RealMallSurfaces;
            Need(surfaces!=null && surfaces.BoundRenderers>=20 && surfaces.BoundSlots>=20,
                "Authored PBR pack missing or using legacy fallback textures.");
            var normalMapIds=new HashSet<Texture>();
            var finishMapIds=new HashSet<Texture>();
            var materialIds=new HashSet<Material>();
            foreach(var r in director.GetComponentsInChildren<Renderer>(true))
            {
                var mesh=ArtMesh(r);
                if(!mesh) continue;
                artMeshes++;
                artWorldTri+=ArtTriangles(mesh);
                foreach(var m in r.sharedMaterials)
                    if(m) materialIds.Add(m);
            }
            foreach(var m in materialIds)
            {
                if(!m.HasProperty("_BumpMap") || !m.HasProperty("_MetallicGlossMap") ||
                    !m.IsKeywordEnabled("_NORMALMAP") || !m.IsKeywordEnabled("_METALLICSPECGLOSSMAP")) continue;
                var normal=m.GetTexture("_BumpMap");
                var finish=m.GetTexture("_MetallicGlossMap");
                if(!normal || !finish || normal.width<128 || finish.width<128 || normal==finish ||
                    !normal.name.StartsWith("RealMall / ",StringComparison.Ordinal) ||
                    !finish.name.StartsWith("RealMall / ",StringComparison.Ordinal)) continue;
                normalMapIds.Add(normal);
                finishMapIds.Add(finish);
            }
            var lights=director.GetComponentsInChildren<Light>(true);
            artLights=lights.Length;
            artShadows=lights.Count(l=>l.shadows!=LightShadows.None);
            Need(artWorldTri>65000 && artWorldTri<1800000 && artMeshes<1500 &&
                normalMapIds.Count>=5 && finishMapIds.Count>=5 &&
                artLights<140 && artShadows<=18,
                FormattableString.Invariant($"Missing usable PBR or exceeded scene budgets: {artMeshes} meshes, {artWorldTri} triangles, {normalMapIds.Count}/{finishMapIds.Count} maps, {artLights}/{artShadows} lights."));
            artLightsAndMaterials=true;
            Debug.Log(FormattableString.Invariant(
                $"ART_ASSETS PASS: {fits.Length} atlas batches / {tris} fixture triangles; scene {artMeshes} renderers / {artWorldTri} mesh triangles, {materialIds.Count} materials, {surfaces.BoundRenderers}/{surfaces.BoundSlots} PBR binds, {normalMapIds.Count}/{finishMapIds.Count} real normal/finish maps, {artLights} lights/{artShadows} shadow capable; linear/ACES, exposure={artExposure:F4}, bloom={artBloom:F3}."));
        }

        static int ArtTile(Color32[] pixels,int u0,int v0,int u1,int v1)
        {
            int usable=0;
            for(int y=v0;y<v1;y+=3)
            for(int x=u0;x<u1;x+=3)
            {
                var p=pixels[(809-y)*1440+x];
                if((int)p.r*54+(int)p.g*183+(int)p.b*19>22*256)usable++;
            }
            return usable;
        }

        static IEnumerable<int> ArtQuietProof()
        {
            Phase("Same-eye light-off proof and live render counter sample");
            var lamp=(Light)Field(hero,"flash");
            Need(lamp && lamp.enabled && !director.Filming && Stage=="Pass","Lighting proof not at the normal new-shift state.");
            var here=Here;
            bool prior=lamp.enabled;
            try
            {
                lamp.enabled=false;
                var lobby=Shot("Realism-Spawn-TorchOff",new Vector3(0,1.90f,0));
                Need(ArtTile(lobby,280,185,1160,770)>700,
                    "Flat black route when the flashlight is off.");
                Shot("Realism-FixtureDetail",new Vector3(-2.65f,4.20f,-4.80f));
                Go(XZ(0,10));
                var steps=Shot("Realism-WestUp-TorchOff",new Vector3(-4.35f,1.58f,20.85f));
                Need(ArtTile(steps,290,235,1150,770)>700,
                    "The unlit escalator has no readable ground or stair detail.");
                Go(here);
            }
            finally { lamp.enabled=prior; }
            Need(lamp.enabled && !hero.Paused && !director.Filming &&
                (Here-here).magnitude<.11f && capsule.enabled,"Light-off proof leaked a pose or left the flashlight off.");

            // Unity's last completed frame stats apply to the live view while
            // the test is at rest. They include actual shader passes and may
            // include editor/reflection work. Not a per-camera FPS figure.
            int frames=0,nonzero=0;
            for(int n=0;n<14;n++)
            {
                yield return 0;
                Need(!hero.Paused && !director.Filming && Stage=="Pass" && !camera.targetTexture,
                    "Render sample not from a free, ordinary gameplay camera.");
                if(n<5) continue;
                int draw=UnityStats.drawCalls, triangles=UnityStats.triangles;
                if(draw>0 && triangles>0)
                {
                    nonzero++;
                    artDrawPeak=Mathf.Max(draw,artDrawPeak);
                    artTriPeak=Mathf.Max(triangles,artTriPeak);
                }
                frames++;
            }
            Need(artDrawPeak<2800 && artTriPeak<3500000,"Live draw calls or triangles exceeded the generous hard cap.");
            artCounters=true;
            Debug.Log($"ART_COUNTS PASS: {nonzero}/{frames} valid live stats samples, max draw calls {artDrawPeak}, " +
                $"submitted triangles {artTriPeak}; culling upper bound and actual fixture topology audited separately.");
        }

        static void ArtObserve(string id,int width,int height,bool cinema=false)
        {
            if(cinema)
            {
                if(!artFilms.Add(id))return;
            }
            else if(!artRegular.Contains(id) || !artDone.Add(id))return;
            Need(camera && camera==Camera.main && (width==1440 || cinema) &&
                (height==810 || cinema) && (cinema==director.Filming) &&
                Mathf.Abs(camera.aspect-(float)width/height)<.005f,
                "Capture does not use the same native view and stage: "+id);
            bool flash=((Light)Field(hero,"flash")).enabled;
            bool off=cinema || id.StartsWith("Realism-",StringComparison.Ordinal);
            Need(flash!=off,"Mismatched flashlight state: "+id);
            var planes=GeometryUtility.CalculateFrustumPlanes(camera);
            int slots=0,shade=0;long triangle=0;
            foreach(var r in director.GetComponentsInChildren<Renderer>())
            {
                if(!r.enabled || r.forceRenderingOff || ((1<<r.gameObject.layer)&camera.cullingMask)==0 ||
                    !GeometryUtility.TestPlanesAABB(planes,r.bounds))continue;
                var m=ArtMesh(r);
                if(!m) continue;
                slots+=m.subMeshCount;
                triangle+=ArtTriangles(m);
                if(r.shadowCastingMode!=ShadowCastingMode.Off) shade++;
            }
            Need(slots>(cinema?4:14) && slots<=1000 && triangle>(cinema?350L:1300L) && triangle<=1400000L,
                $"Empty or expensive camera envelope in {id}: {slots} submeshes, {triangle} triangles.");
            artSlotsMax=Mathf.Max(artSlotsMax,slots); artShadeMax=Mathf.Max(artShadeMax,shade);
            artTriMax=Math.Max(artTriMax,triangle);
            Vector3 p=camera.transform.position;
            Quaternion q=camera.transform.rotation;
            float cine=cinema?Film.Seconds:0f;
            int shot=cinema?Film.Shot:0;
            artLog.AppendLine(FormattableString.Invariant(
                $"{id},{Stage},{RunTime:F5},{cine:F5},{shot},{p.x:F5},{p.y:F5},{p.z:F5},{q.x:F6},{q.y:F6},{q.z:F6},{q.w:F6},{camera.fieldOfView:F4},{camera.aspect:F6},{width},{height},{(flash?1:0)},{(cinema?1:0)},{slots},{triangle},{shade}"));
        }

        static void RequireArtCoverage()
        {
            Need(artLightsAndMaterials && artCounters && artDone.SetEquals(artRegular) &&
                artFilms.Contains("Reveal-Still-2") && artFilms.Contains("Chase-Still-2"),
                "Missing graphics, lighting, viewport or cinematic proof: "+string.Join(";",artRegular.Except(artDone)));
            File.WriteAllText(Path.Combine(Dir,"Realism-Frames.csv"),artLog.ToString());
            Debug.Log($"ART_REALISM PASS: {artDone.Count} controlled camera captures + {artFilms.Count} film frames; " +
                $"max conservative frustum {artSlotsMax} mesh slots, {artTriMax} triangles, {artShadeMax} shadow mesh candidates.");
        }
    }
}

