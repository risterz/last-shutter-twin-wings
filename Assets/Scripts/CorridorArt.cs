// LAST SHUTTER / Ground floor G–04. The architectural mesh is generated once,
// in metres. Physics is independent of the mouldings, props and shutter ribs.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastShutter
{
    public static class CorridorArt
    {
        const int Architecture = 8;
        static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
        static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);

        public static void Build(Transform parent) => Build(parent, false);

        internal static void Build(Transform parent, bool fixturePack)
        {
            CoopStores.Prepare(parent);
            new Interior(parent, fixturePack).Build();
        }

        // One renderer per finish, not one per slat, tube or panel. Flat
        // shading on the bevels, consistent handedness on every tangent basis.
        sealed class Finish
        {
            readonly Material material;
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<Vector4> tangents = new List<Vector4>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly CoopStores.FacesForMode indices = new CoopStores.FacesForMode();
            readonly float tile;

            static Texture2D Read(string file)
            {
                var map = Resources.Load<Texture2D>("Corridor/" + file);
                if (!map) throw new System.InvalidOperationException("Missing corridor texture: " + file);
                return map;
            }

            public Finish(Shader shader, string label, int rgb, float metal, float gloss,
                          string map, float tile, float glow, bool pbr)
            {
                this.tile = tile;
                var tint = (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                material = new Material(shader) { name = label, enableInstancing = false };
                material.SetColor("_BaseColor", tint);
                material.SetFloat("_Metallic", metal);
                material.SetFloat("_Smoothness", gloss);
                if (map != null) material.SetTexture("_BaseMap", Read(map));
                if (pbr)
                {
                    material.SetTexture("_BumpMap", Read(map+"Relief"));
                    material.SetTexture("_MetallicGlossMap", Read(map+"Finish"));
                    material.SetFloat("_BumpScale", 1f);
                    material.SetFloat("_SmoothnessTextureChannel", 0f);
                    material.EnableKeyword("_NORMALMAP");
                    material.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                if (glow > 0)
                {
                    material.EnableKeyword("_EMISSION");
                    if (map != null) material.SetTexture("_EmissionMap", Read(map));
                    material.SetColor("_EmissionColor", tint.linear * glow);
#if UNITY_6000_7_OR_NEWER
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
#else
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
#endif
                }
            }

            // Right and up span the visible face, as seen from outside.
            public void Panel(Vector3 centre, Vector3 right, Vector3 up, int cell = -1)
            {
                float u = 0, v = 0, w = right.magnitude / tile, h = up.magnitude / tile;
                if (cell >= 0)
                {
                    // Inset 3 pixels to stop neighbouring panels bleeding into this cell.
                    const float margin = 3f/2048;
                    u = (cell%2)*.5f + margin; v = (7-cell/2)*.125f + margin;
                    w = .5f - 2*margin; h = .125f - 2*margin;
                }
                var p = centre - (right+up)*.5f;
                Quad(p,p+up,p+up+right,p+right,u,v,w,h);
            }

            // One self-contained image per shop. The old 4:1 cells were stretched
            // across wider signs and pulled adjacent logos into distant mip levels.
            public void Storefront(string key, Vector3 centre, Vector3 right, Vector3 up)
            {
                var art = Resources.Load<Texture2D>("StorefrontBrands/" + key);
                if (!art) throw new System.InvalidOperationException("Missing storefront art: " + key);
                material.SetTexture("_BaseMap", art);
                material.SetTexture("_EmissionMap", art);

                // Fit the whole face inside its bezel, preserving the original
                // proportions and reading direction on both sides of the corridor.
                float scale = Mathf.Min(right.magnitude / art.width, up.magnitude / art.height);
                var r = right.normalized * (art.width * scale);
                var t = up.normalized * (art.height * scale);
                var p = centre - (r + t) * .5f;
                Quad(p, p+t, p+t+r, p+r, 0f, 0f, 1f, 1f);
            }

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u, float v, float w, float h)
            {
                int i = vertices.Count;
                Vector3 n = Vector3.Cross(b-a,d-a).normalized, t = (d-a).normalized;
                Vector4 tangent = new Vector4(t.x,t.y,t.z,-1);
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                for (int k=0;k<4;k++) { normals.Add(n); tangents.Add(tangent); }
                uv.Add(new Vector2(u,v)); uv.Add(new Vector2(u,v+h));
                uv.Add(new Vector2(u+w,v+h)); uv.Add(new Vector2(u+w,v));
                indices.Quad(i);
            }

            public void Box(float x,float y,float z,float w,float h,float d)
            {
                Vector3 c=V(x,y,z), r=X*w, t=Y*h, f=Z*d;
                Panel(c-f*.5f,r,t); Panel(c+f*.5f,-r,t);
                Panel(c-r*.5f,-f,t); Panel(c+r*.5f,f,t);
                Panel(c+t*.5f,r,f); Panel(c-t*.5f,r,-f);
            }

            // A chamfer around the top rim catches moving flashlight highlights.
            public void Slab(float x,float y,float z,float w,float h,float d,float cut)
            {
                var c=V(x,y,z); float a=w*.5f,b=d*.5f,top=h*.5f;
                Panel(c+Y*top,X*(w-2*cut),Z*(d-2*cut));
                Panel(c-Y*top,X*w,-Z*d);
                for (int side=0;side<4;side++)
                {
                    var front = side==0 ? -Z : side==1 ? X : side==2 ? Z : -X;
                    var right = Vector3.Cross(front,Y);
                    float radius = side%2==0 ? b : a, span = side%2==0 ? a : b;
                    var edge = c + front*radius;
                    Panel(edge-Y*(cut*.5f),right*(2*span),Y*(h-cut));
                    var lo = edge + Y*(top-cut); var hi = edge-front*cut + Y*top;
                    Quad(lo-right*span,hi-right*(span-cut),hi+right*(span-cut),lo+right*span,0,0,2*span/tile,cut*1.414f/tile);
                }
            }

            public void Flush(Transform root)
            {
                if (vertices.Count==0) return;
                var mesh = new Mesh { name = material.name };
                if (vertices.Count > 65535) mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(vertices); mesh.SetNormals(normals);
                mesh.SetTangents(tangents); mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices.Solo,0); mesh.RecalculateBounds();
                var go = Child(root,material.name);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.receiveShadows = true;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Simple;
                indices.Bind(go.GetComponent<MeshFilter>());
                mesh.UploadMeshData(true);
            }
        }

        static GameObject Child(Transform parent,string label)
        {
            var go=new GameObject(label);
            go.transform.SetParent(parent,false);
            go.layer=Architecture;
            return go;
        }

        sealed class Interior
        {
            readonly Transform root;
            readonly List<Finish> finishes = new List<Finish>();
            readonly Shader lit;
            readonly bool fixturePack;
            readonly Finish stone, shutter, plaster, black, steel, brass, porcelain,
                letter, lightbox, aqua, amber, soft;

            Finish Paint(string name,int color,float metallic=0f,float gloss=.4f,
                         string map=null,float repeat=1f,float glow=0f,bool pbr=false)
            {
                var finish = new Finish(lit,name,color,metallic,gloss,map,repeat,glow,pbr);
                finishes.Add(finish);
                return finish;
            }

            public Interior(Transform parent, bool fixturePack)
            {
                this.fixturePack=fixturePack;
                root=Child(parent,"G–04  •  Farmasi").transform;
                lit=Shader.Find("Universal Render Pipeline/Lit");
                if (!lit) throw new System.InvalidOperationException("This corridor requires the URP Lit shader.");
                stone=Paint("Repolished terrazzo",0xffffff,0,1,"Stone",3.2f,0,true);
                shutter=Paint("Rolled steel shutters",0xffffff,0,1,"Louvre",1.6f,0,true);
                plaster=Paint("Mineral panels",0x9caeaf,.02f,.26f,"Mineral",1.35f);
                porcelain=Paint("Ivory shelf laminate",0xede9d9,0,.61f,"Mineral",.86f);
                steel=Paint("Brushed steel",0x97a4a8,.74f,.53f);
                brass=Paint("Service brass",0xceab75,.72f,.57f);
                black=Paint("Powder-coated frames",0x222d33,.26f,.45f);
                letter=Paint("Printed labels",0xffffff,0,.29f,"Signs",1,.022f);
                lightbox=Paint("Backlit sign film",0xffffff,.04f,.42f,"Signs",1,.65f);
                aqua=Paint("Cold fluorescent",0xe7e7db,0,.39f,null,1,.81f);
                amber=Paint("Emergency tungsten",0xf8bc7c,0,.35f,null,1,1.05f);
                soft=Paint("Opal diffuser",0xcfd3ca,0,.40f,null,1,.06f);
            }

            void Block(string name,Vector3 centre,Vector3 size)
            {
                var body=Child(root,name);
                body.transform.localPosition=centre;
                body.AddComponent<BoxCollider>().size=size;
            }

            public void Build()
            {
                Shell();
                Shopfronts();
                DispensaryShelf();
                Canopy();
                foreach (var f in finishes) f.Flush(root);
                Lighting();
            }

            void Shell()
            {
                Block("Floor",V(0,-.1f,0),V(12.4f,.2f,25.4f));
                Block("Ceiling",V(0,4.5f,0),V(12.4f,.2f,25.4f));
                for (int s=-1;s<=1;s+=2)
                {
                    if (s<0)
                    {
                        // Fixed glazing follows the Watsons jambs, leaving an actual
                        // 1.60 m threshold. The other three west bays stay sealed.
                        const float a = ShopAccess.WestMin, b = ShopAccess.WestMax;
                        Block("West wall / south",V(-6.1f,2.2f,(a-12.7f)*.5f),V(.2f,4.4f,a+12.7f));
                        Block("West wall / north",V(-6.1f,2.2f,(b+12.7f)*.5f),V(.2f,4.4f,12.7f-b));
                        Block("Watsons / header",V(-6.1f,3.285f,(b+a)*.5f),V(.2f,2.23f,b-a));
                    }
                    else Block("East wall",V(6.1f,2.2f,0),V(.2f,4.4f,25.4f));
                    // The fixed wall colliders double as the locked glass.
                    // Leave actual openings below the fascias, not black planes.
                    plaster.Panel(V(s*6,3.625f,0),Z*(-25*s),Y*1.55f);
                    // The inboard trim ends are flush with the window plane.
                    // A recessed backing still closes the pier but cannot
                    // fight the brass or enamel side returns at x = +/-6.
                    for (int bay=-2;bay<=2;bay++)
                        plaster.Panel(V(s*6.014f,1.425f,bay*6.25f),Z*(-.28f*s),Y*2.85f);
                    // South terminus remains a solid wall. At the opposite end the
                    // shutters now lead into the atrium along a 6.4 m opening.
                    if (s<0)
                    {
                        Block("Exit wall",V(0,2.2f,-12.6f),V(12.4f,4.4f,.2f));
                        plaster.Panel(V(0,2.2f,-12.5f),-X*12,Y*4.4f);
                        black.Box(0,.13f,-12.44f,12,.26f,.09f);
                        for(int k=-5;k<=5;k++)
                            steel.Box(k*1.05f,2.25f,-12.48f,.014f,4.27f,.025f);
                    }
                    float x = 4.6f*s;
                    Block("North jamb", V(x,2.2f,12.60f),V(2.8f,4.4f,.2f));
                    plaster.Box(x,2.2f,12.60f,2.8f,4.4f,.2f);
                    black.Box(x,.13f,12.44f,2.8f,.26f,.09f);
                    // Wrap the jamb instead of putting stainless and plaster
                    // on the same inside face at x = +/-3.20.
                    steel.Box(s*3.28f,1.85f,12.55f,.176f,3.7f,.37f);
                    brass.Box(s*3.26f,1.92f,12.35f,.045f,3.48f,.036f);
                    steel.Box(s*3.39f,2.15f,12.452f,.028f,1.96f,.057f);
                    for (int k=0;k<3;k++)
                        steel.Box((3.89f+k*.84f)*s,2.25f,12.48f,.014f,4.27f,.025f);
                    // Brass strips cast into the floor. The middle field stays
                    // completely level: no collision lip or navigation seam.
                    brass.Panel(V(s*3.78f,.001f,0),X*.027f,Z*25);
                    black.Panel(V(s*3.855f,.001f,0),X*.105f,Z*25);
                    brass.Panel(V(s*3.926f,.001f,0),X*.012f,Z*25);
                }
                stone.Panel(Vector3.zero,X*12,Z*25);
                plaster.Panel(V(0,4.4f,0),X*12,-Z*25);
                black.Box(0,3.967f,12.60f,6.53f,.866f,.39f);
                brass.Box(0,3.54f,12.60f,6.54f,.038f,.43f);
                soft.Box(0,3.513f,12.63f,5.95f,.024f,.13f);
            }

            void Shopfronts()
            {
                var rooms = new MallWingStores.Row(root,lit,0);
                // West then east, from the exit to the service doors.
                string[] shops = {
                    "Popular", "ZusCoffee", "Watsons", "SecretRecipe",
                    "Tealive", "FamilyMart", "Padini", "MrDiy"
                };
                for(int s=-1;s<=1;s+=2)
                {
                    var inward = X*(-s); var right = Z*(-s);
                    for(int j=0;j<4;j++)
                    {
                        float z=(j-1.5f)*6.25f;
                        string key=shops[(s<0?0:4)+j];
                        // The roller stays partially lowered above the clear display.
                        shutter.Panel(V(s*5.974f,2.585f,z),right*6.11f,Y*.67f);
                        if (key=="Watsons")
                        {
                            // Stop the applied outer sill behind the standing
                            // jamb. The glass and all doorway colliders stay put.
                            float sillStart = ShopAccess.WestMax + .038f;
                            float fixedPane = z+3.05f-sillStart;
                            float mid = sillStart + fixedPane*.5f;
                            black.Box(-5.935f,.066f,mid,.12f,.125f,fixedPane);
                            steel.Box(-5.89f,.132f,mid,.045f,.029f,fixedPane-.01f);
                        }
                        else
                        {
                            CoopStores.Pass = CoopStores.Index(key)>=0 ? 1 : 0;
                            black.Box(s*5.935f,.066f,z,.12f,.125f,6.1f);
                            steel.Box(s*5.89f,.132f,z,.045f,.029f,6.09f);
                            CoopStores.Pass = 0;
                        }
                        for (int k=0;k<4;k++)
                            steel.Box(s*5.966f,2.30f+k*.16f,z,.019f,.009f,6.02f);
                        for(int e=-1;e<=1;e+=2)
                        {
                            float x=s*5.934f, stop=z+e*2.998f;
                            black.Box(x,1.48f,stop,.105f,2.96f,.095f);
                            steel.Box(x-.051f*s,1.48f,stop,.046f,2.96f,.039f);
                        }
                        // Closure card on the side door, never over the products.
                        if (key!="Watsons")
                        {
                            CoopStores.Pass = CoopStores.Index(key)>=0 ? 1 : 0;
                            var closed=V(s*5.901f,1.60f,z)+right*2.36f;
                            black.Box(closed.x,closed.y,closed.z,.042f,.212f,.68f);
                            letter.Panel(closed+inward*.023f,right*.639f,Y*.182f,11);
                            CoopStores.Pass = 0;
                        }
                        black.Box(s*5.878f,3.41f,z,.234f,1.05f,6.13f);
                        brass.Box(s*5.747f,2.925f,z,.036f,.025f,5.98f);
                        steel.Box(s*5.746f,3.394f,z,.043f,.906f,4.087f);
                        var fascia = Paint("Storefront - " + key, 0xffffff, gloss:.35f, glow:.55f);
                        fascia.Storefront(key, V(s*5.719f,3.394f,z), right*4.03f, Y*.86f);
                        // Side reveals are satin trim, not a row of glowing shop bars.
                        (j%2==0?steel:brass).Box(s*5.742f,3.377f,z+2.78f*s,.027f,.65f,.027f);

                        rooms.Central(key,V(s*6,0,z),inward);
                    }
                    for(int j=-2;j<=2;j++)
                    {
                        float z=j*6.19f;
                        plaster.Box(s*5.89f,2.2f,z,.21f,4.4f,.239f);
                        black.Box(s*5.863f,.205f,z,.247f,.41f,.274f);
                        steel.Box(s*5.770f,2.23f,z,.035f,3.42f,.029f);
                    }
                    black.Box(s*5.736f,4.163f,0,.525f,.465f,25);
                    steel.Box(s*5.483f,3.952f,0,.068f,.055f,25);
                }
                rooms.Emit();
            }

            // Watsons south wall, behind the entrance jamb. The shelf and all
            // eight products stay inside the shop and clear of the walking lane.
            void DispensaryShelf()
            {
                const float x=-7.55f;
                porcelain.Slab(x,1.13f,.24f,1.76f,.04f,.316f,.006f);
                for (int s=-1;s<=1;s+=2)
                {
                    steel.Box(x+s*.653f,1.10f,.225f,.038f,.021f,.286f);
                    // The upright seats between the flanges. Equal widths
                    // put their two brushed side faces exactly on top of each other.
                    steel.Box(x+s*.653f,1.021f,.095f,.027f,.18f,.024f);
                }
                var stock=Child(root,"Watsons - Wall stock").transform;
                stock.localPosition=V(x,1.15f,.19f);
                stock.localRotation=Quaternion.Euler(0,180,0);
                stock.localScale=Vector3.one*.42f;
                PharmacyStock.Build(stock);
            }

            void Canopy()
            {
                for(int j=-9;j<=9;j++) black.Box(j*.60f,4.382f,0,.016f,.036f,25);
                // Secondary T-bars sit 7 mm above the primary runners' face.
                // Both used to submit textured underside faces at 4.364 m.
                for(int j=-10;j<=10;j++) black.Box(0,4.3845f,j*1.2f,11,.027f,.016f);
                for(int s=-1;s<=1;s+=2)
                {
                    // The visible mesh pack replaces these fittings only.
                    // Keep the built-in version if the packet cannot load.
                    if(!fixturePack)
                    for(int j=-2;j<=2;j++)
                    {
                        float x=s*2.65f,z=j*4.8f;
                        bool litPair=(s<0?j%2==0:j%2!=0);
                        black.Box(x,4.298f,z,1.68f,.158f,.497f);
                        steel.Box(x,4.226f,z,1.623f,.042f,.461f);
                        for(int i=-1;i<=1;i+=2)
                            (litPair?aqua:soft).Box(x,4.184f,z+i*.099f,1.502f,.053f,.076f);
                        for(int k=-2;k<=2;k++)
                            black.Box(x+k*.295f,4.158f,z,.007f,.018f,.417f);
                    }
                    if(!fixturePack)
                    for(int j=-2;j<=2;j++)
                    {
                        float z=j*4.8f+1.1f;
                        steel.Box(s*4.51f,4.345f,z,.64f,.076f,.92f);
                        for(int k=-4;k<=4;k++)
                            black.Box(s*4.51f,4.303f,z+k*.09f,.548f,.023f,.045f);
                    }
                    steel.Box(s*1.267f,4.057f,.22f,.018f,.685f,.018f);
                    black.Box(s*1.267f,4.364f,.22f,.122f,.07f,.122f);
                    if(!fixturePack)
                    {
                        black.Box(s*4.55f,2.94f,s*12.352f,.735f,.184f,.202f);
                        amber.Box(s*4.55f,2.94f,s*12.243f,.608f,.092f,.032f);
                    }
                }
                black.Box(0,3.313f,.22f,3.65f,.875f,.158f);
                brass.Box(0,2.892f,.22f,3.668f,.046f,.17f);
                lightbox.Panel(V(0,3.315f,.137f),X*3.53f,Y*.738f,8);
                lightbox.Panel(V(0,3.315f,.303f),-X*3.53f,Y*.738f,15);
            }

            void Lamp(string label,Vector3 position,Vector3 target,Color color,
                      float intensity,float reach,float cone,bool shadows)
            {
                var go=Child(root,label);
                go.transform.localPosition=position;
                go.transform.localRotation=Quaternion.LookRotation(target-position,Vector3.forward);
                var lamp=go.AddComponent<Light>();
                lamp.type=cone>0?LightType.Spot:LightType.Point;
                lamp.color=color;
                lamp.range=reach;
                lamp.intensity=intensity;
                if (cone>0) { lamp.spotAngle=cone; lamp.innerSpotAngle=cone*.60f; }
                lamp.shadows=shadows?LightShadows.Soft:LightShadows.None;
                if (shadows)
                {
                    lamp.shadowStrength=.84f;
                    lamp.shadowBias=.045f;
                    lamp.shadowNormalBias=.29f;
                    lamp.shadowNearPlane=.10f;
                }
            }

            void Lighting()
            {
                RenderSettings.ambientMode=AmbientMode.Trilight;
                RenderSettings.ambientSkyColor=new Color32(76,91,94,255);
                RenderSettings.ambientEquatorColor=new Color32(47,63,68,255);
                RenderSettings.ambientGroundColor=new Color32(29,32,35,255);
                RenderSettings.fog=true;
                RenderSettings.fogMode=FogMode.Linear;
                RenderSettings.fogColor=new Color32(16,29,34,255);
                RenderSettings.fogStartDistance=5f;
                RenderSettings.fogEndDistance=44f;
                Lamp("Arcade light",V(-2.5f,4.04f,-.16f),V(.6f,.62f,-.08f),
                    new Color(.73f,1,.94f),21,9,116,true);
                Lamp("North rim",V(2.65f,4.04f,4.8f),V(-.28f,.84f,4.03f),
                    new Color(.71f,.87f,1),18,9,110,true);
                Lamp("Exit spill",V(2.65f,4.01f,-4.8f),V(.45f,0,-6.7f),
                    new Color(.72f,.87f,.93f),15,9.6f,122,false);
                Lamp("Breaker pool",V(-2.65f,4.01f,9.6f),V(-4.8f,.48f,7.9f),
                    new Color(1,.65f,.38f),12,8,112,false);
                Lamp("Emergency light",V(-4.55f,2.88f,-12.1f),V(-4.55f,0,-11),
                    new Color(1,.39f,.15f),3.6f,5.6f,0,false);
                // Static layer only. One startup capture, not six renders every
                // frame, and no frozen ghost, hands or pickup in the reflections.
                var holder=Child(root,"Atrium cubemap • static architecture");
                holder.transform.localPosition=V(0,1.94f,0);
                var probe=holder.AddComponent<ReflectionProbe>();
                probe.mode=ReflectionProbeMode.Realtime;
                probe.refreshMode=ReflectionProbeRefreshMode.OnAwake;
                probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
                probe.resolution=128;
                probe.boxProjection=true;
                probe.size=V(12.2f,5.4f,25.2f);
                probe.cullingMask=1<<Architecture;
                probe.clearFlags=ReflectionProbeClearFlags.SolidColor;
                probe.backgroundColor=RenderSettings.fogColor;
                probe.nearClipPlane=.075f;
                probe.farClipPlane=25;
                probe.intensity=.82f;
            }
        }
    }
}
