// LAST SHUTTER | Live stock audit. Run with GPU, -batchmode, no -quit:
// -executeMethod LastShutter.EditorTools.StockSmoke.Run
// Captures in-game geometry from the public side of the glass. The control frames hide one product at
// a time, not its cabinet, to prove that it actually contributes pixels.
using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace LastShutter.EditorTools
{
    public static class StockSmoke
    {
        const string Session = "LastShutter.StockSmoke.Deadline";
        const string Display = "Stock Display - ", Product = "Product - ";
        const int W=960, H=456;
        static readonly string[] Keys = {
            "Popular","ZusCoffee","Watsons","SecretRecipe",
            "Chagee","InsideScoop","GigiCoffee","JayaGrocer","ChickenRiceShop","SushiKing","Gsc","Nandos",
            "Tealive","FamilyMart","Padini","MrDiy",
            "Daiso","HarveyNorman","Sephora","AlIkhsan","SportsDirect","Machines","Hm","Xiaomi"
        };
        static readonly string[] DetailKeys={"Watsons","FamilyMart","InsideScoop","Gsc","HarveyNorman","Machines"};
        static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath,"../QA"));
        static string fault;
        static Camera cam;
        static int total, triangles, groups, seen, verifiedBays;
        static float nearest = float.PositiveInfinity;
        const int World = 1 << 8;
        const float Setback = .94f;
        static readonly StringBuilder bays = new StringBuilder(
            "Zone\tShop\tRootX\tRootY\tRootZ\tClosestToGlass_m\tFixtureAndProductGroups\tProductGroups\tEyeX\tEyeY\tEyeZ\tHallProductPixels\n");
        static readonly StringBuilder manifest = new StringBuilder("Sheet\tRow\tColumn\tShop\tGroup\tVertices\tTriangles\tVisiblePixels\n");
        static void Require(bool ok,string msg) { if (!ok) throw new InvalidOperationException(msg); }

        public static void Run()
        {
            Require(Application.isBatchMode && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,
                    "StockSmoke requires a real Graphics device and batch mode.");
            EditorSceneManager.OpenScene("Assets/Scenes/Pharmacy.unity", OpenSceneMode.Single);
            SessionState.SetFloat(Session,(float)EditorApplication.timeSinceStartup+240);
            Resume();
            EditorApplication.EnterPlaymode();
        }
        [InitializeOnLoadMethod]
        static void Resume()
        {
            if (!Application.isBatchMode || SessionState.GetFloat(Session,0)<=0) return;
            Application.logMessageReceived -= Record; Application.logMessageReceived += Record;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }
        static void Record(string msg, string stack, LogType type)
        {
            // Same narrow exception as FullMallSmoke: never suppress a game error.
            if (type==LogType.Exception && Application.unityVersion=="6000.7.0f1" &&
                msg.StartsWith("ArgumentOutOfRangeException:",StringComparison.Ordinal) &&
                stack.Contains("UnityEditor.Search.SearchDatabase") &&
                stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup") &&
                !stack.Contains("LastShutter.")) return;
            if(fault==null && (type==LogType.Exception || type==LogType.Error || type==LogType.Assert))
                fault = msg+"\n"+stack;
        }
        static void Tick()
        {
            try
            {
                Require(fault==null,fault);
                Require(EditorApplication.timeSinceStartup<SessionState.GetFloat(Session,0),"Timed out loading live scene.");
                if (!Application.isPlaying || Time.frameCount<16 || Time.unscaledTime<.4f) return;
                EditorApplication.update -= Tick;
                var demo=Object.FindAnyObjectByType<SliceDemo>();
                cam=Camera.main;
                Require(demo && cam && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset,
                        "Missing game camera, scene or live URP.");
                var begin=typeof(SliceDemo).GetMethod("BeginRun",BindingFlags.Instance|BindingFlags.NonPublic);
                Require(begin!=null,"Missing live game entry.");
                begin.Invoke(demo,null);
                AuditCurrent(demo,cam);
                Finish(0);
            }
            catch(Exception e)
            {
                Debug.LogError("STOCK_SMOKE FAIL: "+e);
                Finish(1);
            }
        }
        // StockSmoke.Run is still a standalone audit. FullMallSmoke invokes the
        // same checks against its live opening view, with no second scene load.
        internal static void AuditCurrent(SliceDemo demo,Camera active)
        {
            cam=active;
            Require(demo && cam && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset,
                    "Missing game camera, scene or live URP.");
            var player=demo.GetComponentInChildren<SlicePlayer>();
            Require(player && !player.Paused && Mathf.Abs(cam.fieldOfView-66)<.1f,"No active player or unexpected camera.");
            Physics.SyncTransforms();
            Directory.CreateDirectory(Folder);
            Debug.Log($"STOCK_DEVICE {SystemInfo.graphicsDeviceType}: {SystemInfo.graphicsDeviceName}");
            var roots=new Dictionary<string,Transform>(StringComparer.Ordinal);
            Transform shelf=null, fuse=null;
            var nodes=demo.GetComponentsInChildren<Transform>(true);
            foreach(var t in nodes)
            {
                if (t.name.StartsWith(Display,StringComparison.Ordinal)) roots.Add(t.name.Substring(Display.Length),t);
                if (t.name=="Watsons - Wall stock") { Require(!shelf,"Duplicate pharmacy stock."); shelf=t; }
                if (string.Equals(t.name, "fuse", StringComparison.OrdinalIgnoreCase) &&
                    t.gameObject.activeInHierarchy && t.position.z<12.5f)
                    throw new InvalidOperationException("An active spare fuse still exists in the pharmacy.");
                if (t.name=="Night Works | Cabinet") {
                    Require(!fuse,"Multiple spare cabinets.");
                    fuse=t.Find("Fuse");
                }
            }
            Require(roots.Count==Keys.Length,"Expected exactly 24 display mounts; got "+roots.Count);
            foreach(string key in Keys) Require(roots.ContainsKey(key),"Missing display: "+key);
            Require(shelf && fuse && fuse.position.y>4 && fuse.position.z>50 &&
                (shelf.position-new Vector3(-7.55f,1.15f,.19f)).magnitude<.015f &&
                Vector3.Dot(shelf.forward,Vector3.back)>.999f,
                "Pharmacy stock mount or upstairs cabinet fuse not found.");
            var at=cam.transform.position; var facing=cam.transform.rotation;
            float fov=cam.fieldOfView, aspect=cam.aspect; var dest=cam.targetTexture;
            var flash=cam.transform.Find("Hand torch").GetComponent<Light>();
            bool lit=flash.enabled;
            try
            {
                // Real 66-degree first-person views before switching off the torch for close photography.
                Require(lit,"Expected the default start-of-run flashlight.");
                Hall(roots,"Central",new[]{0,1,2,3,12,13,14,15},"Watsons");
                Hall(roots,"CinemaWalk",new[]{4,5,6,7,8,9,10,11},"Gsc");
                Hall(roots,"StyleAndTech",new[]{16,17,18,19,20,21,22,23},"Machines");
                Require(verifiedBays==24,"Incomplete hall coverage.");
                File.WriteAllText(Path.Combine(Folder,"Stock-Interiors.tsv"),bays.ToString());
                Debug.Log($"STOCK_INTERIOR PASS: {verifiedBays}/24 through storefronts; nearest fixture or product {nearest:F3} m behind its physical threshold.");
                flash.enabled=false;
                Side(roots,0,"West"); Side(roots,12,"East");
                Closeups(roots);
                Debug.Log($"STOCK_RETAIL 24 bays, {total} products, {groups} meshes, {triangles} triangles. {seen} visible.");
                Require(total==135 && seen==135,"Expected 135 visible retail product groups before pharmacy.");
                Pharmacy(shelf,fuse);
                Require(total==143 && seen==143 && groups==181 && triangles==192623,
                    $"Stock collection changed: {seen}/{total} visible, {groups} renderers, {triangles} triangles.");
                File.WriteAllText(Path.Combine(Folder,"Stock-Inventory.tsv"),manifest.ToString());
            }
            finally
            {
                flash.enabled=lit;
                cam.transform.SetPositionAndRotation(at,facing);
                cam.fieldOfView=fov; cam.targetTexture=dest; cam.aspect=aspect;
            }
            Require(fault==null,fault);
            Debug.Log($"STOCK_SMOKE PASS: 24/24 shops + pharmacy; {seen}/{total} individually visible product meshes; {groups} renderers; {triangles} triangles.");
        }
        static void Finish(int code)
        {
            Application.logMessageReceived -= Record;
            EditorApplication.update -= Tick;
            SessionState.SetFloat(Session,0f);
            EditorApplication.Exit(code);
        }

        // Use independent building dimensions and hit the original layer-8 walls.
        // A shelf moved back into the hall cannot pass by moving its parent too.
        static float Placement(Transform m,int i,MeshRenderer[] pieces)
        {
            int side=i<12?-1:1, row=i%12;
            bool compact=Keys[i]=="FamilyMart", central=row<4, north=row>=4 && row<9;
            var plane=central ? new Vector3(side*6,0,compact?-1.24f:(row-1.5f)*6.25f) :
                      north ? new Vector3(side*(10+5*(row-4)),0,38) :
                              new Vector3(side*33,0,23.3f+(row-9)*5.7f);
            var front=north?Vector3.back:Vector3.left*side;
            var position=plane-front*Setback+Vector3.up*(compact?.20f:0);
            // The two real doorways displace stock laterally, not into the hall.
            // Window depth, original sign anchors and the solid fixed panes stay unchanged.
            if (Keys[i]=="Watsons") position.z+=1f;
            if (Keys[i]=="Machines") position.z+=.90f;
            Require((m.position-position).magnitude<.005f && Vector3.Dot(front,m.forward)>.9999f &&
                (m.lossyScale-Vector3.one*(compact?.72f:1f)).magnitude<.005f,
                m.name+": wrong interior bay/scale/facing at "+m.position);
            string label=Keys[i]=="Gsc"?"GSC":Keys[i]=="Hm"?"HM":Keys[i];
            var sign=m.parent.Find((central?"Storefront - ":"Wing sign - ")+label);
            var board=plane+front*(central?.281f:.24f)+Vector3.up*(central?3.394f:3.38f);
            if(compact) board.z=-3.125f; // offset shelf alongside the locker bank, fascia centered as before
            Require(sign && sign.GetComponent<MeshRenderer>() &&
                (sign.GetComponent<MeshRenderer>().bounds.center-board).magnitude<.06f,
                m.name+": wrong sign above the bay.");
            var glazing=m.parent.Find("Clear shopfront glazing");
            var glass=glazing?glazing.GetComponent<MeshRenderer>():null;
            Require(glass && glass.enabled && !glass.forceRenderingOff && glass.gameObject.activeInHierarchy &&
                    glass.sharedMaterial && glass.sharedMaterial.renderQueue>=(int)RenderQueue.Transparent &&
                    glass.sharedMaterial.GetInt("_ZWrite")==0 &&
                    glass.GetComponent<MeshFilter>().sharedMesh.vertexCount==8*4,
                    m.name+": glazing batch is missing, opaque or incomplete.");
            Vector3 pane=plane+Vector3.up*1.43f;
            Require(Physics.Raycast(pane+front*.45f,-front,out RaycastHit hit,.65f,World,QueryTriggerInteraction.Ignore) &&
                (hit.point-pane).magnitude<.01f && Vector3.Dot(hit.normal,front)>.99f,
                m.name+": missing or moved threshold collider at "+pane);
            float closest=float.PositiveInfinity;
            foreach(var r in pieces)
            {
                Bounds b=r.bounds;
                float depth=Vector3.Dot(hit.point-b.center,front);
                float radius=Mathf.Abs(Vector3.Dot(b.extents,front));
                float edge=depth-radius;
                Require(edge>.525f && depth+radius<3.44f && Vector3.Dot(hit.point-r.transform.position,front)>.525f,
                    m.name+" / "+r.name+": geometry crosses the storefront or back wall; setback "+edge);
                closest=Mathf.Min(closest,edge);
            }
            nearest=Mathf.Min(nearest,closest);
            return closest;
        }

        static void Aisle(Transform m,Vector3 at)
        {
            var foot=at; foot.y=0;
            Require(Vector3.Dot(at-m.position,m.forward)>Setback+.33f &&
                    Physics.Raycast(foot+Vector3.up*.22f,Vector3.down,.34f,World,QueryTriggerInteraction.Ignore) &&
                    !Physics.CheckCapsule(foot+Vector3.up*.38f,foot+Vector3.up*1.48f,.32f,World,QueryTriggerInteraction.Ignore),
                    m.name+": camera outside the walkable hall at "+at);
        }

        static void Hall(Dictionary<string,Transform> roots,string zone,int[] ids,string feature)
        {
            const int w=960,h=540;
            var sheet=new Texture2D(2*w,4*h,TextureFormat.RGB24,false);
            try
            {
                for(int tile=0;tile<ids.Length;tile++)
                {
                    int i=ids[tile];
                    string key=Keys[i];
                    var m=roots[key];
                    var parts=m.GetComponentsInChildren<MeshRenderer>(true);
                    var products=Array.FindAll(parts,r=>r.name.StartsWith(Product,StringComparison.Ordinal));
                    Require(products.Length>=4 && parts.Length>products.Length,key+": missing products or cabinet.");
                    float gap=Placement(m,i,parts);
                    var pane=m.position+m.forward*Setback;
                    pane.y=0;
                    var eye=pane+m.forward*3.54f+Vector3.up*SlicePlayer.EyeHeight;
                    var aim=pane+Vector3.up*1.83f;
                    // Off-axis angles reveal the returns. Look past the column and locker bank, never through them.
                    eye+=m.right*(tile%2==0?.52f:-.52f);
                    if(i%12==6) eye.x=(i<12?-1:1)*19.31f;
                    if(key=="FamilyMart") { eye.z=-.50f; aim.z=-2.15f; }
                    Aisle(m,eye);
                    var image=Shot(eye,aim,66,w,h);
                    Valid(image,key);
                    sheet.SetPixels32((tile%2)*w,(3-tile/2)*h,w,h,image);
                    int changed=Count(image,Shot(eye,aim,66,w,h,products));
                    Require(changed>w*h/1600,key+": products hidden from the hall: "+changed+" changed pixels.");
                    bays.AppendLine(FormattableString.Invariant($"{zone}\t{key}\t{m.position.x:F3}\t{m.position.y:F3}\t{m.position.z:F3}\t{gap:F4}\t{parts.Length}\t{products.Length}\t{eye.x:F3}\t{eye.y:F3}\t{eye.z:F3}\t{changed}"));
                    Debug.Log($"STOCK_HALL {key}: min setback {gap:F3} m, {products.Length} product groups, {changed} product pixels from {eye}.");
                    verifiedBays++;
                    if(key==feature)
                    {
                        var proof=new Texture2D(1600,900,TextureFormat.RGB24,false);
                        try
                        {
                            // A second angle shows the depth between pane, shelf and back wall.
                            var across=pane+m.forward*3.61f+m.right*1.97f+Vector3.up*SlicePlayer.EyeHeight;
                            var inward=pane+Vector3.up*2.02f;
                            Aisle(m,across);
                            var pixels=Shot(across,inward,66,1600,900);
                            Valid(pixels,key);
                            int visible=Count(pixels,Shot(across,inward,66,1600,900,products));
                            Require(visible>750,key+": oblique view lost product visibility.");
                            Debug.Log($"STOCK_ANGLE {key}: {visible} product pixels from {across}.");
                            proof.SetPixels32(pixels);
                            Save(proof,"Hall-"+key);
                        }
                        finally { Object.DestroyImmediate(proof); }
                    }
                }
                Save(sheet,"Hall-"+zone);
            }
            finally { Object.DestroyImmediate(sheet); }
        }

        static List<MeshRenderer> Inspect(Transform m, bool shelf=false)
        {
            Require(m.GetComponentsInChildren<Collider>(true).Length==0 &&
                    m.GetComponentsInChildren<Rigidbody>(true).Length==0 &&
                    m.GetComponentsInChildren<Light>(true).Length==0, m.name+": unexpected gameplay or light component.");
            foreach(var t in m.GetComponentsInChildren<Transform>(true))
            {
                var s=t.localScale;
                Require(t.gameObject.activeInHierarchy && s.x>0 && s.y>0 && s.z>0 &&
                        t.localToWorldMatrix.determinant>0,t.name+": hidden or non-positive transform.");
            }
            var products=new List<MeshRenderer>();
            var names=new HashSet<string>(); var shapes=new HashSet<string>(); var sources=new HashSet<Mesh>();
            int tris=0;
            foreach (var r in m.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter=r.GetComponent<MeshFilter>();
                var mesh=filter?filter.sharedMesh:null;
                var mat=r.sharedMaterial;
                Require(r.enabled && !r.forceRenderingOff && r.gameObject.layer==8 && mesh && sources.Add(mesh) &&
                    r.shadowCastingMode==ShadowCastingMode.Off && !mesh.isReadable && mesh.vertexCount>=3 && mesh.subMeshCount==1 &&
                    mesh.GetTopology(0)==MeshTopology.Triangles && mesh.GetIndexCount(0)>=3 && mesh.GetIndexCount(0)%3==0 &&
                    mesh.HasVertexAttribute(VertexAttribute.Normal) && mesh.HasVertexAttribute(VertexAttribute.TexCoord0),
                    m.name+": missing, repeated, unpacked or invalid mesh: "+r.name);
                Require(mat && mat.shader && mat.shader.isSupported && mat.shader.name=="Universal Render Pipeline/Lit" &&
                        mat.GetTexture("_BaseMap") && mat.GetTexture("_BaseMap")==mat.GetTexture("_EmissionMap") &&
                        mat.IsKeywordEnabled("_EMISSION"),m.name+": invalid URP stock material: "+r.name);
                int faces=(int)mesh.GetIndexCount(0)/3;
                groups++; tris+=faces;
                var center=m.InverseTransformPoint(r.bounds.center);
                var size=mesh.bounds.size;
                Require(size.x>0 && size.y>0 && size.z>0 && float.IsFinite(size.magnitude),
                        r.name+": empty or planar geometry.");
                if(!shelf)
                    Require(Mathf.Abs(center.x)+size.x/2<=1.61f && Mathf.Abs(center.z)+size.z/2<=.41f &&
                        center.y-size.y/2>=.059f && center.y+size.y/2<=1.70f,
                        r.name+": geometry outside stock envelope "+center+" / "+size);
                if(!r.name.StartsWith(Product,StringComparison.Ordinal)) continue;
                Require(names.Add(r.name) && r.name.Length>Product.Length && faces>12,r.name+": duplicate or primitive product.");
                // Independent of position, label, tint, material and uniform transform.
                // A recoloured duplicate does not count as a new type of model.
                shapes.Add(mesh.vertexCount+":"+faces+":"+Mathf.RoundToInt(size.x/size.y*100)+":"+Mathf.RoundToInt(size.z/size.y*100));
                products.Add(r);
            }
            Require(products.Count>=4 && shapes.Count>=4,m.name+": only "+shapes.Count+" different shapes.");
            Require(tris>300 && tris<=22000,m.name+": unexpected geometry budget: "+tris);
            total+=products.Count; triangles+=tris;
            Debug.Log($"STOCK_MESH {m.name}: {products.Count} products, {shapes.Count} distinct geometries, {tris} tris");
            return products;
        }

        static Color32[] Shot(Vector3 at,Vector3 to,float fov,int w,int h,params MeshRenderer[] hidden)
        {
            var old=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var frame=new Texture2D(w,h,TextureFormat.RGB24,false);
            try
            {
                foreach(var r in hidden) r.forceRenderingOff=true;
                cam.transform.SetPositionAndRotation(at,Quaternion.LookRotation(to-at,Vector3.up));
                cam.fieldOfView=fov; cam.aspect=(float)w/h;
                var request=new RenderPipeline.StandardRequest{ destination=rt };
                Require(RenderPipeline.SupportsRenderRequest(cam,request),"Unable to render game camera.");
                RenderPipeline.SubmitRenderRequest(cam,request);
                RenderTexture.active=rt;
                frame.ReadPixels(new Rect(0,0,w,h),0,0,false);
                frame.Apply(false,false);
                Require(fault==null,fault);
                return frame.GetPixels32();
            }
            finally
            {
                foreach(var r in hidden) r.forceRenderingOff=false;
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(frame);
            }
        }
        static bool Diff(Color32 a, Color32 b) =>
            Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)>28;
        static int Count(Color32[] frame,Color32[] other)
        {
            int changed=0;
            for(int i=0;i<frame.Length;i++) if(Diff(frame[i],other[i])) changed++;
            return changed;
        }
        static void Valid(Color32[] frame,string key)
        {
            int low=765, high=0, pink=0;
            for(int i=0;i<frame.Length;i+=7)
            {
                var c=frame[i];
                int tone=c.r+c.g+c.b;
                low=Math.Min(low,tone); high=Math.Max(high,tone);
                if(c.r>220 && c.b>220 && c.g<25) pink++;
            }
            Require(high-low>55 && pink<frame.Length/1400,key+": blank or shader-error shot.");
        }
        static void Save(Texture2D sheet,string tag)
        {
            sheet.Apply(false,false);
            File.WriteAllBytes(Path.Combine(Folder,"Unity-Stock-"+tag+".png"),sheet.EncodeToPNG());
        }
        static void AuditFrame(string tag,int tile,string key,List<MeshRenderer> items,
                               Vector3 from,Vector3 to,float fov,int w,int h,Color32[] frame)
        {
            Valid(frame,key);
            int pixels=0;
            foreach (var r in items)
            {
                var control=Shot(from,to,fov,w,h,r);
                int n=Count(frame,control);
                var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                manifest.AppendLine($"{tag}\t{tile/2+1}\t{tile%2+1}\t{key}\t{r.name}\t{mesh.vertexCount}\t{mesh.GetIndexCount(0)/3}\t{n}");
                Require(n>=24,key+": occluded or invisible "+r.name+" changed only "+n+" pixels.");
                seen++; pixels+=n;
            }
            Require(pixels>w*h/250,key+": stock contributes too few visible pixels.");
            Debug.Log($"STOCK_VISIBLE {key}: {items.Count} individual removal masks, {pixels} changed pixels.");
        }

        static void Side(Dictionary<string,Transform> roots,int start,string tag)
        {
            var sheet=new Texture2D(W*2,H*6,TextureFormat.RGB24,false);
            try
            {
                for(int i=0;i<12;i++)
                {
                    string key=Keys[start+i];
                    var m=roots[key];
                    var items=Inspect(m);
                    var from=m.TransformPoint(new Vector3(0,1.77f,2.68f));
                    if(i==6) from.x+=start==0?.37f:-.37f; // Look past the structural column.
                    Aisle(m,from);
                    var to=m.TransformPoint(new Vector3(0,.96f,0));
                    var frame=Shot(from,to,39.5f,W,H);
                    sheet.SetPixels32(i%2*W,(5-i/2)*H,W,H,frame);
                    AuditFrame(tag,i,key,items,from,to,39.5f,W,H,frame);
                }
                Save(sheet,tag);
            }
            finally { Object.DestroyImmediate(sheet); }
        }
        static void Closeups(Dictionary<string,Transform> roots)
        {
            const int w=1056,h=560;
            var sheet=new Texture2D(2*w,3*h,TextureFormat.RGB24,false);
            try
            {
                for(int i=0;i<DetailKeys.Length;i++)
                {
                    var key=DetailKeys[i]; var m=roots[key];
                    var r=Array.Find(m.GetComponentsInChildren<MeshRenderer>(),s=>s.name.StartsWith(Product,StringComparison.Ordinal));
                    var b=r.bounds; var to=b.center;
                    float x=Mathf.Abs(Vector3.Dot(b.size,m.right));
                    float z=Mathf.Abs(Vector3.Dot(b.size,m.forward));
                    float d=Mathf.Max(.62f,Mathf.Max(x*.93f,b.size.y*1.70f)+z*.42f);
                    // A longer lens instead of putting the camera inside the shop.
                    var direction=m.forward+Vector3.up*.43f+m.right*(i%2==0?.31f:-.31f);
                    float standOff=Mathf.Max(d,Setback+.56f-Vector3.Dot(to-m.position,m.forward));
                    var from=to+direction*standOff;
                    if(key=="FamilyMart") from.z=Mathf.Clamp(from.z,-1.86f,-.45f);
                    from.y=Mathf.Min(from.y,1.95f);
                    Aisle(m,from);
                    float angle=2*Mathf.Atan(Mathf.Tan(20*Mathf.Deg2Rad)*direction.magnitude*d/(from-to).magnitude)*Mathf.Rad2Deg;
                    var frame=Shot(from,to,angle,w,h);
                    Valid(frame,key);
                    int changed=Count(frame,Shot(from,to,angle,w,h,r));
                    Require(changed>w*h/220,key+": occluded close-up of "+r.name+" ("+changed+" pixels).");
                    sheet.SetPixels32((i%2)*w,(2-i/2)*h,w,h,frame);
                    Debug.Log($"STOCK_DETAIL {key}: {r.name} {changed} pixels");
                }
                Save(sheet,"Details");
            }
            finally { Object.DestroyImmediate(sheet); }
        }
        static void Pharmacy(Transform m,Transform fuse)
        {
            var items=Inspect(m,true);
            Require(items.Count==8,"Incomplete pharmacy products.");
            const int w=1600,h=760;
            foreach(var r in items)
            {
                var b=r.bounds;
                Require(b.min.x>=-8.43f && b.max.x<=-6.67f && b.min.z>=.085f && b.max.z<=.398f &&
                        Mathf.Abs(b.min.y-1.15f)<.003f && b.max.y<=1.27f,
                        r.name+": product is not supported by the Watsons shelf "+b);
            }
            var at=m.TransformPoint(new Vector3(0,.77f,-2.77f));
            var target=m.TransformPoint(new Vector3(0,.085f,0));
            var frame=Shot(at,target,42,w,h);
            AuditFrame("Pharmacy",0,"Pharmacy",items,at,target,42,w,h,frame);
            var sheet=new Texture2D(w,h,TextureFormat.RGB24,false);
            try
            {
                sheet.SetPixels32(frame);
                Save(sheet,"Pharmacy");
            }
            finally { Object.DestroyImmediate(sheet); }

            // The spare now belongs to the locked upper-floor cabinet, not
            // the ground floor. FullMallSmoke opens it via gameplay and proves
            // the pickup is visible when reachable. Here the mask must be empty.
            var cartridge=fuse.GetComponentsInChildren<MeshRenderer>(true);
            Require(cartridge.Length>0,"No geometry on relocated spare.");
            foreach(float z in new[]{-7f,-1.5f})
            {
                var eye=new Vector3(0,SlicePlayer.EyeHeight,z);
                var forward=eye+Vector3.forward;
                var full=Shot(eye,forward,66,w,h);
                int changed=Count(full,Shot(eye,forward,66,w,h,cartridge));
                Require(changed==0,$"Remote fuse leaks through pharmacy at z={z}: {changed} pixels.");
            }
            Debug.Log("STOCK_FUSE PASS: no active pharmacy spare; zero visible cabinet fuse pixels along the open starting aisle.");
        }
    }
}
