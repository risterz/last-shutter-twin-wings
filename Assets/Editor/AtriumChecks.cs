using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace LastShutter.EditorTools
{
    // Art checks in the ordinary graphics/campaign smoke. No second camera,
    // route shortcuts, speed changes, game-state overrides or editor-time bake.
    public static partial class FullMallSmoke
    {
        const string AtriumFountainRoot = "GALERI SERI  /  ATRIUM FOUNTAIN";
        const string AtriumClockRoot = "GALERI SERI  /  ATRIUM CLOCK";
        static readonly Vector3 AtriumClockCenter = new Vector3(0,4.044f,27.242f);
        static readonly StringBuilder atriumLog = new StringBuilder(
            "image,eye_x,eye_y,eye_z,target_x,target_y,target_z,fov,clock_s,water_s,flash\n");
        static readonly HashSet<string> atriumPoses = new HashSet<string>();
        static object atriumWater, atriumDial;
        static MeshRenderer[] atriumWet, atriumClockArt;
        static MeshRenderer atriumFall, atriumLetters;
        static Transform atriumHour, atriumMinute, atriumSecond;
        static bool atriumFit, atriumMotion;
        static double AtriumTime(object node, string key)
        {
            PropertyInfo value=node.GetType().GetProperty(key,Members);
            Need(value!=null && value.CanRead,"Atrium timer missing "+key+" on "+node);
            double seconds=Convert.ToDouble(value.GetValue(node),CultureInfo.InvariantCulture);
            Need(!double.IsInfinity(seconds) && !double.IsNaN(seconds) && seconds>=0d,"Bad atrium time "+key);
            return seconds;
        }
        static double AtriumWaterTime => AtriumTime(atriumWater,"WaterSeconds");
        static double AtriumFaceTime => AtriumTime(atriumDial,"FaceSeconds");
        static Transform AtriumNode(Transform parent,string exact)
        {
            Transform found=null;
            foreach(var t in parent.GetComponentsInChildren<Transform>(true))
            {
                if(t.name!=exact) continue;
                Need(!found,"Duplicate atrium node "+exact);
                found=t;
            }
            Need(found && found.gameObject.activeInHierarchy,"Missing atrium node "+exact);
            return found;
        }
        static MeshRenderer AtriumMesh(Transform root,string name)
        {
            var mesh=AtriumNode(root,name).GetComponent<MeshRenderer>();
            Need(mesh,"Expected a rendered atrium node: "+name);
            return mesh;
        }
        static int AtriumAuditArt(Transform root,Vector3 low,Vector3 high,int maxRenderers,long minTriangles,long maxTriangles)
        {
            var all=root.GetComponentsInChildren<MeshRenderer>(true);
            Need(all.Length>=4 && all.Length<=maxRenderers &&
                 root.GetComponentsInChildren<Collider>(true).Length==0 &&
                 root.GetComponentsInChildren<Light>(true).Length==0,
                 "Atrium added an obstacle, light, or too many renderers: "+root.name);
            long triangles=0;
            foreach(var r in all)
            {
                var mesh=ArtMesh(r);
                var b=r.bounds;
                Need(r && r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff && mesh &&
                    (camera.cullingMask&(1<<r.gameObject.layer))!=0 &&
                    b.min.x>=low.x && b.min.y>=low.y && b.min.z>=low.z &&
                    b.max.x<=high.x && b.max.y<=high.y && b.max.z<=high.z,
                    "Atrium renderer is missing, culled, or outside its footprint: "+r.name+" "+b);
                foreach(var m in r.sharedMaterials)
                    Need(m && m.shader && m.shader.isSupported &&
                         m.shader.name!="Hidden/InternalErrorShader","Atrium has missing or unsupported art material: "+r.name);
                triangles+=ArtTriangles(mesh);
            }
            Need(triangles>=minTriangles && triangles<=maxTriangles,"Atrium art budget "+root.name+" "+triangles);
            return (int)triangles;
        }
        static void AtriumBody(Transform court,string label,Vector3 center,Vector3 size)
        {
            var body=AtriumNode(court,label).GetComponent<BoxCollider>();
            Need(body && body.enabled && !body.isTrigger && ((1<<body.gameObject.layer)&World)!=0 &&
                 Vector3.Distance(body.bounds.center,center)<.003f &&
                 Vector3.Distance(body.bounds.size,size)<.003f,
                 "Original fountain route collider differs: "+label);
        }
        static void AtriumAuditWorld()
        {
            Phase("Atrium fit, legacy world blockers and both lane entries");
            var mall=director.transform;
            var root=AtriumNode(mall,AtriumFountainRoot);
            var dial=AtriumNode(mall,AtriumClockRoot);
            atriumWater=Field(director,"fountain");
            atriumDial=Field(director,"atriumClock");
            Need(atriumWater!=null && atriumDial!=null &&
                 Vector3.Distance(root.position,new Vector3(0,0,23))<.03f &&
                 Vector3.Distance(dial.position,AtriumClockCenter)<.03f &&
                 Quaternion.Angle(dial.rotation,Quaternion.identity)<.1f,
                 "The live director did not retain the exact new fountain and south-facing clock.");
            var court=AtriumNode(mall,"02 / Fountain court");
            AtriumBody(court,"Dry fountain",new Vector3(0,.34f,23),new Vector3(4,.68f,4));
            AtriumBody(court,"Fountain mast",new Vector3(0,.795f,23),new Vector3(.44f,1.59f,.44f));
            Need(!Clear(XZ(-2.72f,23),XZ(2.72f,23)) && !Free(XZ(0,23)) &&
                 !Physics.Linecast(new Vector3(-2.75f,1.64f,23),new Vector3(2.75f,1.64f,23),
                     World,QueryTriggerInteraction.Ignore),
                 "The basin no longer physically blocks walking, or gained an eye-height occluder.");
            foreach(float side in new[]{-1f,1f})
            {
                var a=XZ(side*2.72f,20.05f);var b=XZ(side*2.72f,25.77f);
                var mouth=XZ(side*5,20.16f);
                Need(Free(a) && Free(b) && Clear(a,b) && Free(mouth) && Clear(XZ(side*5,18.2f),mouth) &&
                    Free(Upper(side*5,30.2f)) && Clear(Upper(side*5,29.8f),Upper(side*5,31.4f)),
                    "Atrium introduced a side path or escalator lane obstruction at x="+mouth.x);
            }
            atriumFall=AtriumMesh(root,"Falling water");
            atriumWet=new[]{AtriumMesh(root,"Pool surface"),atriumFall,AtriumMesh(root,"Impact ripples")};
            atriumClockArt=dial.GetComponentsInChildren<MeshRenderer>();
            atriumHour=AtriumMesh(dial,"Hour hand").transform;
            atriumMinute=AtriumMesh(dial,"Minute hand").transform;
            atriumSecond=AtriumMesh(dial,"Seconds hand").transform;
            foreach(var t in new[]{atriumHour,atriumMinute,atriumSecond})
                Need(Mathf.Abs(t.localPosition.x)<.002f && Mathf.Abs(t.localPosition.y)<.002f &&
                    t.localPosition.z<-.01f && t.localPosition.z>-.4f,
                    "The clock hands are not turning around the original dial center.");
            foreach(var r in atriumWet) Need(r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off,
                "Runtime water is casting a solid or flashing shadow: "+r.name);
            atriumLetters=AtriumMesh(court,"Porcelain lettering");
            int fountainTri=AtriumAuditArt(root,new Vector3(-2.03f,-.02f,20.97f),
                new Vector3(2.03f,1.61f,25.03f),14,250,30000);
            int clockTri=AtriumAuditArt(dial,new Vector3(-1.30f,2.70f,26.84f),
                new Vector3(1.30f,5.38f,27.62f),14,250,36000);
            Need(Math.Abs(AtriumFaceTime-8220d)<.00001d && Math.Abs(AtriumWaterTime)<.00001d,
                "Title advanced the initial 02:17 clock or running water.");
            atriumFit=true;
            Debug.Log($"ATRIUM_FIT PASS: {fountainTri} fountain / {clockTri} clock triangles; original 4m basin and 1.59m mast blockers, both side paths and four lane mouths clear.");
        }

        static Color32[] AtriumFrame(string id,Vector3 aim)
        {
            var eye=camera.transform.position;
            bool flash=((Light)Field(hero,"flash")).enabled;
            Need(!director.Filming && camera==Camera.main && !camera.targetTexture &&
                Mathf.Abs(camera.fieldOfView-66)<.06f && (!hero.Paused || string.IsNullOrEmpty(id)),
                "Atrium proof was not taken from the actual free first-person lens.");
            var result=Shot(id,aim);
            if(!string.IsNullOrEmpty(id))
            {
                Need(atriumPoses.Add(id),"Duplicate atrium view "+id);
                atriumLog.AppendLine(FormattableString.Invariant(
                    $"{id},{eye.x:F4},{eye.y:F4},{eye.z:F4},{aim.x:F4},{aim.y:F4},{aim.z:F4},66,{AtriumFaceTime:F5},{AtriumWaterTime:F5},{(flash?1:0)}"));
            }
            return result;
        }

        static Color32[] AtriumMask(Vector3 aim,params MeshRenderer[] hidden)
        {
            foreach(var r in hidden)
            {
                Need(r && !r.forceRenderingOff,"Cannot mask a missing atrium renderer.");
                r.forceRenderingOff=true;
            }
            try { return AtriumFrame(null,aim); }
            finally { foreach(var r in hidden) r.forceRenderingOff=false; }
        }

        static RectInt AtriumRect(Vector3 aim,Vector3 lo,Vector3 hi)
        {
            Vector3 eye=camera.transform.position;
            var inverse=Quaternion.Inverse(Quaternion.LookRotation(aim-eye,Up));
            float pixels=405f/Mathf.Tan(33f*Mathf.Deg2Rad);
            Vector2 low=new Vector2(1440,810), high=Vector2.zero;
            for(int k=0;k<8;k++)
            {
                Vector3 p=inverse*(new Vector3((k&1)==0?lo.x:hi.x,(k&2)==0?lo.y:hi.y,
                    (k&4)==0?lo.z:hi.z)-eye);
                Need(p.z>.1f,"Projection cube behind the gameplay eye.");
                var uv=new Vector2(720+p.x/p.z*pixels,405+p.y/p.z*pixels);
                low=Vector2.Min(low,uv);
                high=Vector2.Max(high,uv);
            }
            int x=Mathf.Clamp(Mathf.FloorToInt(low.x),0,1439),y=Mathf.Clamp(Mathf.FloorToInt(low.y),0,809);
            return new RectInt(x,y,Mathf.Clamp(Mathf.CeilToInt(high.x),1,1440)-x,Mathf.Clamp(Mathf.CeilToInt(high.y),1,810)-y);
        }
        static int AtriumDelta(Color32 a,Color32 b)=>Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b);
        static int AtriumPixels(Color32[] normal,Color32[] hidden,RectInt roi,Color32[] later=null,Color32[] laterHidden=null)
        {
            int n=0;
            for(int v=roi.yMin;v<roi.yMax;v++)
            for(int u=roi.xMin;u<roi.xMax;u++)
            {
                int i=v*1440+u;
                if(later==null) { if(AtriumDelta(normal[i],hidden[i])>18) n++; }
                else if(AtriumDelta(normal[i],later[i])>14 &&
                        (AtriumDelta(normal[i],hidden[i])>16 || AtriumDelta(later[i],laterHidden[i])>16)) n++;
            }
            return n;
        }
        static void AtriumClockPhase()
        {
            // A hand's upward axis must follow its independent clock ratio.
            double t=AtriumFaceTime;
            foreach(var part in new[]{(atriumHour,43200d,false),(atriumMinute,3600d,false),(atriumSecond,60d,true)})
            {
                float a=(float)((part.Item3?Math.Floor(t):t)%part.Item2/part.Item2*Math.PI*2);
                var expect=new Vector3(Mathf.Sin(a),Mathf.Cos(a),0f);
                Vector3 actual=part.Item1.localRotation*Up;
                Need(Vector3.Dot(expect,actual)>.9998f,
                    "Clock hand does not represent elapsed time: "+part.Item1.name+" t="+t+" angle="+Vector3.Angle(expect,actual));
            }
        }
        static string AtriumTickState(double water0,double clock0,double wall0,int frames)
        {
            object currentHud=Field(director,"hud");
            bool comfort=(bool)currentHud.GetType().GetProperty("ReducedMotion",Members).GetValue(currentHud);
            return FormattableString.Invariant(
                $"wall={UnityEditor.EditorApplication.timeSinceStartup-wall0:F3}s frames={frames} water={AtriumWaterTime-water0:F5}s clock={AtriumFaceTime-clock0:F5}s RunTime={RunTime:F4} stage={Stage} playerPaused={hero.Paused} directorPaused={Field(director,"paused")} map={Field(director,"mapOpen")} film={director.Filming} focus={Application.isFocused} comfort={comfort} dt={Time.deltaTime:F6} unscaledDt={Time.unscaledDeltaTime:F6} scale={Time.timeScale:F3}");
        }
        static IEnumerable<int> AtriumProof()
        {
            Phase("Native fountain lighting and clock face at a normal player viewpoint");
            Need(atriumFit && Stage=="Pass","Atrium view outside the ordinary quiet opening.");
            Quiet();
            Vector3 prior=Here;
            var lamp=(Light)Field(hero,"flash");
            var hud=Field(director,"hud");
            bool flash=lamp.enabled, comfort=(bool)hud.GetType().GetProperty("ReducedMotion",Members).GetValue(hud);
            // Runtime setter only: don't change a real user's PlayerPrefs.
            Invoke(director,"SetComfort",false);
            lamp.enabled=false;
            try
            {
                Go(XZ(0,19.2f));
                var focus=new Vector3(0,2.02f,25.8f);
                var center=AtriumFrame("Atrium-Center",focus);
                var poolBox=AtriumRect(focus,new Vector3(-1.88f,.48f,21.10f),new Vector3(1.88f,1.57f,24.90f));
                var fallBox=AtriumRect(focus,new Vector3(-1.05f,.55f,22),new Vector3(1.05f,1.57f,24));
                var clockBox=AtriumRect(focus,new Vector3(-1.21f,2.83f,27.1f),new Vector3(1.21f,5.25f,27.27f));
                var signBox=AtriumRect(focus,new Vector3(-2.5f,1.33f,28.66f),new Vector3(2.5f,1.9f,28.71f));
                var dry=AtriumMask(focus,atriumWet);
                var noFall=AtriumMask(focus,atriumFall);
                var noClock=AtriumMask(focus,atriumClockArt);
                var noLetters=AtriumMask(focus,atriumLetters);
                int pond=AtriumPixels(center,dry,poolBox), spill=AtriumPixels(center,noFall,fallBox),
                    dial=AtriumPixels(center,noClock,clockBox), text=AtriumPixels(center,noLetters,signBox);
                Need(pond>=300 && spill>=35 && dial>=1200 && text>=90,
                    $"Atrium visibly missing or obstructing water, dial, falling spill or lettering: {pond}/{spill}/{dial}/{text} pixels.");
                Debug.Log($"ATRIUM_VISUAL PASS: {pond} wet, {spill} falling, {dial} physical clock and {text} original GALERI SERI ink pixels; unchanged 66 degree lens.");

                double start=AtriumWaterTime, clock=AtriumFaceTime;
                Quaternion second=atriumSecond.localRotation;
                int frames=0;
                double wall0=UnityEditor.EditorApplication.timeSinceStartup;
                Debug.Log("ATRIUM_TICK begin "+AtriumTickState(start,clock,wall0,frames));
                while(AtriumWaterTime-start<1.18d)
                {
                    yield return 0;
                    ++frames;
                    if(frames<=4) Debug.Log("ATRIUM_TICK frame "+AtriumTickState(start,clock,wall0,frames));
                    Need(Stage=="Pass" && !hero.Paused && UnityEditor.EditorApplication.timeSinceStartup-wall0<8d,
                        "Atrium failed to advance during free play: "+AtriumTickState(start,clock,wall0,frames));
                }
                Debug.Log("ATRIUM_TICK reached "+AtriumTickState(start,clock,wall0,frames));
                double waterDelta=AtriumWaterTime-start, clockDelta=AtriumFaceTime-clock;
                var later=AtriumFrame(null,focus);
                var laterDry=AtriumMask(focus,atriumWet);
                int moving=AtriumPixels(center,dry,fallBox,later,laterDry);
                Need(moving>=25 && clockDelta>=1.10d && Math.Abs(waterDelta-clockDelta)<.12d &&
                    Quaternion.Angle(second,atriumSecond.localRotation)>=5.9f,
                    "Water or quartz animation invisible or out of sync: "+moving+"/"+waterDelta+"/"+clockDelta);
                AtriumClockPhase();

                Invoke(director,"Pause",true);
                double waterStill=AtriumWaterTime, clockStill=AtriumFaceTime;
                var clockStillQ=atriumSecond.localRotation;
                var pausedShot=AtriumFrame(null,focus);
                for(int i=0;i<6;i++) yield return 0;
                var pausedLater=AtriumFrame(null,focus);
                Need(hero.Paused && Math.Abs(AtriumWaterTime-waterStill)<.0000001d &&
                    Math.Abs(AtriumFaceTime-clockStill)<.0000001d && Quaternion.Angle(clockStillQ,atriumSecond.localRotation)<.001f &&
                    AtriumPixels(pausedShot,pausedLater,fallBox)<=8,"Pause leaked water, hands, or physics motion.");
                Invoke(director,"Pause",false);

                Invoke(director,"SetMap",true);
                for(int i=0;i<4;i++) yield return 0;
                Need(hero.Paused && Math.Abs(AtriumWaterTime-waterStill)<.0000001d &&
                    Math.Abs(AtriumFaceTime-clockStill)<.0000001d,"Map leaked fixture simulation.");
                Invoke(director,"SetMap",false);

                Invoke(director,"SetComfort",true);
                // A settled reduced-motion surface may switch its shader to a
                // quiet state once. It must then hold even while clock/play run.
                yield return 0;
                waterStill=AtriumWaterTime; clockStill=AtriumFaceTime;
                var reduced=AtriumFrame(null,focus);
                int comfortFrames=0;
                double comfortWall=UnityEditor.EditorApplication.timeSinceStartup;
                while(AtriumFaceTime-clockStill<.32d)
                {
                    yield return 0;
                    ++comfortFrames;
                    Need(!hero.Paused && Stage=="Pass" && UnityEditor.EditorApplication.timeSinceStartup-comfortWall<6d,
                        "Reduced-motion clock stopped regular gameplay: "+AtriumTickState(waterStill,clockStill,comfortWall,comfortFrames));
                }
                var reducedLater=AtriumFrame(null,focus);
                Need(Math.Abs(AtriumWaterTime-waterStill)<.0000001d &&
                    AtriumPixels(reduced,reducedLater,fallBox)<=8 && !hero.Paused,
                    "Reduced motion did not settle (or incorrectly paused the player).");
                Invoke(director,"SetComfort",false);
                yield return 0;
                Need(AtriumWaterTime>waterStill && !hero.Paused,"Water did not resume on the first restored live frame.");
                Go(XZ(-2.65f,20.28f));
                AtriumFrame("Atrium-Oblique",new Vector3(0,1.74f,24.05f));
                AtriumLogMotion(moving,waterDelta,clockDelta);
            }
            finally
            {
                if(hero.Paused) { Invoke(director,"SetMap",false); Invoke(director,"Pause",false); }
                Invoke(director,"SetComfort",comfort);
                lamp.enabled=flash;
            }
            Go(prior);
            Quiet();
            atriumMotion=true;
        }
        static void AtriumLogMotion(int moving,double waterDelta,double clockDelta)
        {
            Debug.Log(FormattableString.Invariant(
                $"ATRIUM_MOTION PASS: {moving} water pixels changed over {waterDelta:F3}s; {clockDelta:F3}s real-running ratchet; pause/map hold both, H settles the water while the analog clock continues."));
        }
        static void AtriumUpperProof()
        {
            var prior=Here;
            var lamp=(Light)Field(hero,"flash");
            bool lit=lamp.enabled;
            try
            {
                // The flight's inboard rail obscures the bowl from its
                // centerline. Move to the real guard lip, still with the full
                // controller radius and without leaning the camera out.
                Go(Upper(-2.8f,29.47f));
                lamp.enabled=false;
                var aim=new Vector3(0,.72f,23.6f);
                var upper=AtriumFrame("Atrium-FromLevel2",aim);
                var withoutWater=AtriumMask(aim,atriumWet);
                var poolBox=AtriumRect(aim,new Vector3(-1.86f,.48f,21.12f),new Vector3(1.86f,1.57f,24.88f));
                int pixels=AtriumPixels(upper,withoutWater,poolBox);
                Need(pixels>=90,"Level 2 player view lost the fountain's water behind the west lane/landing: "+pixels);
                Debug.Log($"ATRIUM_UPPER PASS: {pixels} actual water pixels from the real west landing.");
            }
            finally { lamp.enabled=lit; }
            Go(prior);
        }
        static void RequireAtriumCoverage()
        {
            Need(atriumFit && atriumMotion &&
                atriumPoses.SetEquals(new[]{"Atrium-Center","Atrium-Oblique","Atrium-FromLevel2"}),
                "A live atrium proof or view did not run.");
            File.WriteAllText(Path.Combine(Dir,"Atrium-Frames.csv"),atriumLog.ToString());
            Debug.Log("ATRIUM_SMOKE PASS: exact footprint, clear lanes, actual moving water, readable dial/sign and three native views.");
        }
    }
}
