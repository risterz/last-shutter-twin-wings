// BM world art: selected locally before scene load. Asset IDs stay stable.
// GALERI SERI / Concourse G, Cinema Walk and Style & Tech.
// Batched by finish AND by section so a light in the cinema cannot evict
// a light assigned to the far side of the east floor in the Forward renderer.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    public sealed class MallExpansion : MonoBehaviour
    {
        // Only generated meshes and materials are owned here. Shared source
        // textures remain with Resources and are never destroyed by this scene.
        readonly List<Object> generated=new List<Object>();
        public static void Build(Transform parent) => Build(parent, false);

        internal static void Build(Transform parent, bool fixturePack) =>
            Build(parent, fixturePack, false, false);

        internal static void Build(Transform parent, bool fixturePack, bool realFountain, bool realClock)
        {
            var owner=Node(parent,"GALERI SERI  /  G").AddComponent<MallExpansion>();
            new Arcade(owner, fixturePack, realFountain, realClock).Build();
        }
        void OnDestroy()
        {
            foreach (var asset in generated) if (asset) Destroy(asset);
            generated.Clear();
        }

        static readonly Vector3 R = Vector3.right, U = Vector3.up, F = Vector3.forward;
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static GameObject Node(Transform parent,string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = 8;
            return go;
        }

        sealed class Surface
        {
            public readonly Material mat;
            public readonly float scale;
            public readonly bool shadow;
            public Surface(Shader shader,string name,int rgb,float metal,float smooth,float glow=0,string tile=null,float metres=1)
            {
                scale=metres;
                shadow=glow==0;
                Color c = new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                mat = new Material(shader){ name = name };
                mat.SetColor("_BaseColor",c);
                mat.SetFloat("_Metallic",metal);
                mat.SetFloat("_Smoothness",smooth);
                if (tile!=null)
                {
                    Texture2D Load(string suffix)
                    {
                        var tex=Resources.Load<Texture2D>("Corridor/"+tile+suffix);
                        if (!tex) throw new InvalidOperationException("Missing mall surface: "+tile+suffix);
                        return tex;
                    }
                    mat.SetTexture("_BaseMap", Load(""));
                    if(tile!="Mineral")
                    {
                        mat.SetTexture("_BumpMap",Load("Relief"));
                        mat.SetTexture("_MetallicGlossMap",Load("Finish"));
                        mat.SetFloat("_BumpScale",.88f);
                        mat.EnableKeyword("_NORMALMAP");
                        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    }
                }
                if (glow>0)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor",c.linear*glow);
                }
            }
        }

        sealed class Batch
        {
            readonly List<Vector3> vertices=new List<Vector3>(),normals=new List<Vector3>();
            readonly List<Vector4> tangents=new List<Vector4>();
            readonly List<Vector2> coords=new List<Vector2>();
            readonly List<int> indices=new List<int>();
            readonly Surface paint;
            public Batch(Surface p) => paint=p;
            public void Plane(Vector3 c,Vector3 right,Vector3 up)
            {
                int i=vertices.Count;
                var corner=c-(right+up)*.5f;
                vertices.Add(corner); vertices.Add(corner+up);
                vertices.Add(corner+up+right); vertices.Add(corner+right);
                Vector3 normal=Vector3.Cross(up,right).normalized, t=right.normalized;
                var tangent=new Vector4(t.x,t.y,t.z,-1f);
                for(int j=0;j<4;j++){normals.Add(normal);tangents.Add(tangent);}
                // Start tiled textures in the same world-space phase at every sector seam.
                var v=up.normalized;
                var uv=new Vector2(Vector3.Dot(corner,t),Vector3.Dot(corner,v))/paint.scale;
                float w=right.magnitude/paint.scale,h=up.magnitude/paint.scale;
                coords.Add(uv);coords.Add(uv+new Vector2(0,h));coords.Add(uv+new Vector2(w,h));coords.Add(uv+new Vector2(w,0));
                indices.Add(i);indices.Add(i+1);indices.Add(i+2);
                indices.Add(i);indices.Add(i+2);indices.Add(i+3);
            }
            public Mesh Bake(Transform parent)
            {
                var mesh=new Mesh{name=paint.mat.name};
                if(vertices.Count>65535) mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetTangents(tangents);
                mesh.SetUVs(0,coords); mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
                var go=Node(parent,mesh.name); go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=paint.mat;
                renderer.shadowCastingMode=paint.shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Simple;
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        sealed class Arcade
        {
            readonly Transform root;
            readonly MallExpansion owner;
            readonly bool fixturePack, realFountain, realClock;
            Transform part;
            readonly Dictionary<Surface,Batch> batches=new Dictionary<Surface,Batch>();
            readonly Surface stone,wall,ink,rail,brass,teal,wine,seat,pale,green,bronze,amber,ice,paper,sky,glass,slats;
            const float H=6.5f;
            public Arcade(MallExpansion owner, bool fixturePack, bool realFountain, bool realClock)
            {
                this.owner=owner;
                this.fixturePack=fixturePack;
                this.realFountain=realFountain;
                this.realClock=realClock;
                root=owner.transform;
                var lit=Shader.Find("Universal Render Pipeline/Lit");
                if(!lit) throw new InvalidOperationException("Mall expansion requires the URP Lit shader.");
                stone=new Surface(lit,"Brushed terrazzo",0xeaf1ed,0,.91f,0,"Stone",3.2f);
                wall=new Surface(lit,"Mineral cladding",0x90a1a0,.05f,.35f,0,"Mineral",1.6f);
                ink=new Surface(lit,"Manganese frame",0x1a232b,.39f,.43f);
                rail=new Surface(lit,"Brushed aluminium",0x74858d,.63f,.54f);
                brass=new Surface(lit,"Satin brass",0xd09c61,.55f,.61f);
                teal=new Surface(lit,"Deep lagoon",0x365858,.12f,.40f);
                wine=new Surface(lit,"Cinema oxblood",0x7c2b35,.09f,.34f);
                seat=new Surface(lit,"Meranti bench",0x9c6041,.02f,.34f,0,"Mineral",.9f);
                pale=new Surface(lit,"Travertine",0xebe4d7,.03f,.6f,0,"Mineral",1.7f);
                green=new Surface(lit,"Planted leaves",0x406a40,0f,.4f);
                bronze=new Surface(lit,"Gilded relief",0x906438,.54f,.47f);
                amber=new Surface(lit,"Cinema marquees",0xf0bd80,.02f,.38f,.86f);
                ice=new Surface(lit,"East aperture",0xc6dbd4,.06f,.36f,.63f);
                paper=new Surface(lit,"Porcelain lettering",0xf5eee1,.01f,.31f,.93f);
                sky=new Surface(lit,"Midnight roof glazing",0x333e48,.10f,.61f,.16f);
                glass=new Surface(lit,"Smoked glass",0x14252f,.49f,.85f);
                slats=new Surface(lit,"Fluted panels",0x71808b,.31f,.7f,0,"Louvre",1.55f);
                foreach(var finish in new[]{stone,wall,ink,rail,brass,teal,wine,seat,pale,green,bronze,amber,ice,paper,sky,glass,slats})
                    owner.generated.Add(finish.mat);
            }
            void Sector(string name)
            {
                foreach (var b in batches.Values) owner.generated.Add(b.Bake(part));
                batches.Clear();
                if(name!=null) part=Node(root,name).transform;
            }
            Batch B(Surface surf)
            {
                if(!batches.TryGetValue(surf,out var batch)) batches.Add(surf,batch=new Batch(surf));
                return batch;
            }
            void Q(Surface surf,Vector3 c,Vector3 right,Vector3 up) => B(surf).Plane(c,right,up);
            void Box(Surface surf,float x,float y,float z,float w,float h,float d)
                => Box(surf,V(x,y,z),R*w,U*h,F*d);
            void Box(Surface s,Vector3 c,Vector3 r,Vector3 u,Vector3 f)
            {
                var b=B(s);
                b.Plane(c-f*.5f,r,u);b.Plane(c+f*.5f,-r,u);
                b.Plane(c-r*.5f,-f,u);b.Plane(c+r*.5f,f,u);
                b.Plane(c+u*.5f,r,f);b.Plane(c-u*.5f,r,-f);
            }
            [Flags]
            enum ReturnFace { West=1, East=2, South=4, North=8 }

            // Tenant side walls are already finished linings. A pier still
            // owns the same façade, but does not duplicate those return faces.
            void LinedPier(float x,float z,float w,float depth,ReturnFace lined)
            {
                var c=V(x,1.425f,z);
                var r=R*w; var d=F*depth; var u=U*2.85f;
                if((lined&ReturnFace.South)==0) Q(wall,c-d*.5f,r,u);
                if((lined&ReturnFace.North)==0) Q(wall,c+d*.5f,-r,u);
                if((lined&ReturnFace.West)==0) Q(wall,c-r*.5f,-d,u);
                if((lined&ReturnFace.East)==0) Q(wall,c+r*.5f,d,u);
                Q(wall,c+u*.5f,r,d);
                Q(wall,c-u*.5f,r,-d);
            }

            void Body(string name,float x,float z,float w,float d,float h,float bottom=0)
            {
                var col=Node(part,name).AddComponent<BoxCollider>();
                col.center=V(x,bottom+h*.5f,z); col.size=V(w,h,d);
            }
            void Solid(string name,Surface s,float x,float z,float w,float d,float h)
            {
                Box(s,x,h*.5f,z,w,h,d); Body(name,x,z,w,d,h);
            }
            void LightPool(string label,float x,float y,float z,int rgb,float intensity,float range,float angle=115)
            {
                var light=Node(part,label).AddComponent<Light>();
                light.transform.localPosition=V(x,y,z);
                light.transform.localRotation=Quaternion.Euler(90f,0,0);
                light.color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                light.type=angle>0?LightType.Spot:LightType.Point;
                light.intensity=intensity; light.range=range;
                if(angle>0){light.spotAngle=angle;light.innerSpotAngle=angle*.54f;}
                light.shadows=LightShadows.None;
            }

            // Raised, single-stroke wayfinding characters. The same local basis
            // controls the face and script; rear plates read correctly from +Z.
            readonly Dictionary<char,string> Alphabet=new Dictionary<char,string>{
                {'A',"07104057 1444"}, {'B',"07004051524303 4354564707"},
                {'C',"501001061757"}, {'D',"07003051563707"}, {'E',"50000757 0343"},
                {'F',"500007 0343"}, {'G',"501001061747565343"}, {'H',"0007 5057 0353"},
                {'I',"1050 3037 1757"}, {'J',"00505647170605"}, {'K',"0007 5005 2357"},
                {'L',"000757"}, {'M',"0700235057"}, {'N',"07005750"}, {'O',"104051564717060110"},
                {'P',"07004051524303"}, {'Q',"104051564717060110 3457"}, {'R',"07004051524303 2357"},
                {'S',"50100102134354564707"}, {'T',"0050 3037"}, {'U',"000617475650"},
                {'V',"00273750"}, {'W',"00061723475650"}, {'X',"0057 0750"}, {'Y',"002450 2427"},
                {'Z',"00500757"}, {'0',"104051564717060110 0651"}, {'1',"123037 1757"}, {'2',"01104051520757"},
                {'3',"004051524333 4354564707"}, {'4',"400454 4047"}, {'5',"5000034354564707"},
                {'6',"40100106174756544303"}, {'7',"005017"}, {'8',"104051524313020110 134354564717060513"},
                {'9',"17475651401001021353"}, {'&',"574312112031320506174754"}, {'/',"0750"},
                {'-',"0353"}, {'<',"300337 0353"}, {'>',"205327 0353"}, {'+',"0353 3036"}
            };
            void Text(string line,Vector3 c,Vector3 right,float height,float maxWidth,Surface paint)
            {
                float pitch=Mathf.Min(height*.9f,maxWidth/line.Length);
                float drawing=pitch*.74f;
                float stroke=Mathf.Min(.106f*height,pitch*.145f);
                var axis=Vector3.Cross(U,right);
                for(int index=0;index<line.Length;index++)
                {
                    if(!Alphabet.TryGetValue(line[index],out var path))continue;
                    Vector3 origin=c+right*((index-(line.Length-1)*.5f)*pitch-drawing*.5f)+U*(height*.5f);
                    for(int j=0;j<path.Length;)
                    {
                        Vector3 prev=Vector3.zero;
                        bool has=false;
                        while(j<path.Length && path[j]!=' ')
                        {
                            Vector3 pt=origin+right*((path[j++]-'0')*.2f*drawing)-U*((path[j++]-'0')*height/7);
                            if(has && (pt-prev).sqrMagnitude>.0000001f)
                            {
                                var tangent=(pt-prev).normalized;
                                var perp=Vector3.Cross(tangent,axis).normalized;
                                Q(paint,(pt+prev)*.5f,pt-prev+tangent*(stroke*.76f),perp*stroke);
                            }
                            prev=pt;has=true;
                        }
                        j++;
                    }
                }
            }

            void Board(string label,string small,Vector3 c,Vector3 right,float width,float height,Surface accent,bool mounted=true)
            {
                var n=Vector3.Cross(U,right);
                var r=right*width; var thickness=-n*.115f;
                Box(ink,c,r,U*height,thickness);
                Q(glass,c+n*.060f,r*.978f,U*(height*.89f));
                Q(accent,c+n*.062f-U*(height*.409f),r*.965f,U*.025f);
                Q(accent,c+n*.062f-r*.462f,right*.039f,U*(height*.68f));
                float h=Mathf.Min(height*.35f,width*.76f/label.Length);
                Text(label,c+n*.068f+U*(small.Length>0?height*.105f:0),right,h,width*.854f,paper);
                if(small.Length>0)Text(small,c+n*.069f-U*(height*.232f),right,height*.133f,width*.72f,accent);
                if(mounted)
                {
                    float span=H-c.y-height*.5f;
                    for(int i=-1;i<=1;i+=2)Box(rail,c+U*(height+span)*.5f+right*(width*.34f*i),R*.027f,U*span,F*.027f);
                }
            }

            void Tile(float x,float z,float length,float depth)
            {
                Q(stone,V(x,0,z),R*length,F*depth);
                Q(wall,V(x,H,z),R*length,-F*depth);
                Body("Mall floor",x,z,length,depth,.2f,-.2f);
                Body("Mall roof",x,z,length,depth,.20f,H);
            }

            public void Build()
            {
                Sector("01 / Concourse");
                Tile(0,16.25f,66,7.5f);
                // Shared perimeter. Leave the entire 6.4 m pharmacy link open.
                for(int s=-1;s<=1;s+=2)
                {
                    // Watsons service lane exits west of the first staff lift.
                    if(s<0)
                    {
                        Solid("South boundary W",wall,-24.025f,12.4f,17.95f,.2f,H);
                        Solid("South boundary E",wall,-9.575f,12.4f,7.15f,.2f,H);
                        Body("Delivery lintel",-14.1f,12.4f,1.90f,.2f,H-2.45f,2.45f);
                        Box(wall,-14.1f,(H+2.45f)*.5f,12.4f,1.90f,H-2.45f,.2f);
                        Box(ink,-23.995f,.19f,12.535f,17.89f,.38f,.095f);
                        Box(ink,-9.575f,.19f,12.535f,7.15f,.38f,.095f);
                    }
                    else
                    {
                        // Common lift reveal. The wall east of the lift and
                        // its collision are swapped as a unit per game mode.
                        Box(wall,7.825f,H*.5f,12.4f,3.65f,H,.2f);
                        Box(wall,11f,(H+2.45f)*.5f,12.4f,2.70f,H-2.45f,.2f);
                        Box(ink,7.825f,.19f,12.535f,3.65f,.38f,.095f);
                    }
                    Box(rail,s*19.47f,4.17f,12.56f,26.94f,.13f,.16f);
                    for(int i=0;i<27;i++)
                        if(s>0 ? i<4 : (i<7 || i>8))
                            Box(rail,s*(6.25f+i),2.3f,12.516f,.015f,4.52f,.02f);
                    // The working east lift is furnished by ShopperAlcove.
                    for(int k=0;k<2;k++)
                        if(s<0 || k!=0) Lift((s*(11+15*k)),12.59f);
                    Box(ink,s*19.5f,5.44f,12.77f,27,1.02f,.5f);
                    Box(s<0?brass:rail,s*19.5f,4.923f,12.94f,27,.028f,.125f);
                    Bench(s*18,14,3.5f,1);
                    Plant(s*8,13.5f);
                    Box(brass,s*17,.003f,15.51f,30,.006f,.035f);
                    Box(s<0?wine:teal,s*17,.002f,15.39f,30,.004f,.132f);
                    for(int k=0;k<4;k++)
                    {
                        float x=s*(5.5f+7.5f*k);
                        if(!fixturePack)
                        {
                            Box(ink,x,5.93f,16,1.83f,.32f,.58f);
                            for(int j=-1;j<=1;j+=2) Box(j<0?ice:paper,x,5.755f,16+.12f*j,1.61f,.03f,.088f);
                        }
                        LightPool("Concourse downlight",x,5.4f,16,s<0?0xffd8aa:0x9cdfef,25,10);
                    }
                    // Physics remains at the glass line. Retain the opaque wall
                    // over the glazing and between the three 5.5 m side bays.
                    if(s<0) Body("Outer flank",s*33.12f,25.25f,.24f,25.5f,H);
                    else
                    {
                        Body("Outer flank south",33.12f,16.66f,.24f,8.32f,H);
                        Body("Outer flank north",33.12f,30.12f,.24f,15.76f,H);
                        Body("Electronics lintel",33.12f,21.53f,.24f,1.42f,H-2.17f,2.17f);
                    }
                    Box(wall,s*33.12f,(H+2.85f)*.5f,25.25f,.24f,H-2.85f,25.5f);
                    LinedPier(s*33.12f,16.525f,.24f,8.05f,ReturnFace.North);
                    for(int j=0;j<2;j++)
                        LinedPier(s*33.12f,26.15f+j*5.7f,.24f,.20f,ReturnFace.South|ReturnFace.North);
                    LinedPier(s*33.12f,37.725f,.24f,.55f,ReturnFace.South);
                    // Grilles at the avenue endpoints.
                    Box(slats,s*32.95f,1.73f,16.27f,.09f,3.45f,6.74f);
                    Board(s<0?"CINEMA WALK":"STYLE & TECH",L10n.T("GROUND / G", "ARAS BAWAH / G"),V(s*32.84f,3.44f,16.3f),-F*s,5.4f,.84f,s<0?amber:ice,false);
                    for(int j=0;j<7;j++)
                        Box(ink,s*(3.5f+j*4.5f),6.31f,16.25f,.089f,.38f,7.46f);
                }
                Box(wall,0,5.45f,12.52f,12,2.10f,.22f);
                Board("GALERI SERI","KUALA LUMPUR",V(0,3.957f,12.332f),R,5.91f,.765f,ice,false);
                Board("KELUAR","FARMASI / EXIT",V(0,3.957f,12.878f),-R,5.91f,.765f,ice,false);
                // The concourse sign is deliberately split: west and east appear
                // in their actual world directions when arriving from the pharmacy.
                Board("< CINEMA WALK","BEKALAN ELEKTRIK",V(-2.47f,3.72f,17.97f),R,4.79f,1f,amber);
                Board("STYLE & TECH >","KESELAMATAN",V(2.47f,3.72f,17.97f),R,4.79f,1f,ice);
                Board("KELUAR >","PINTU / G-04",V(-.07f,3.62f,15.42f),-F,3.7f,.87f,ice);
                Board("< KELUAR","PINTU / G-04",V(.07f,3.62f,15.42f),F,3.7f,.87f,ice);
                Sector("02 / Fountain court");
                Court();
                for(int s=-1;s<=1;s+=2)
                {
                    Sector(s<0?"03 / Cinema Walk":"04 / Style and Tech");
                    Wing(s);
                }
                CourtBoundary(false);
                CourtBoundary(true);
                Sector(null);
            }

            void CourtBoundary(bool paired)
            {
                const float half=CoopWingLayout.Half, head=CoopWingLayout.Head, door=CoopWingLayout.Door;
                const float west=CoopWingLayout.CourtWest, east=CoopWingLayout.CourtEast;
                Sector(paired?"G / Food court access":"G / South lining");
                CoopStores.WingWall(part,paired);
                for(int i=7;i<27;++i)
                {
                    float x=6.25f+i;
                    if(!paired || !CoopWingLayout.CourtMouth(x))
                        Box(rail,x,2.3f,12.516f,.015f,4.52f,.02f);
                }
                if(!paired)
                {
                    Body("South boundary",19.5f,12.4f,27,.2f,H);
                    Box(wall,22.675f,H*.5f,12.4f,20.65f,H,.2f);
                    Box(ink,22.645f,.19f,12.535f,20.59f,.38f,.095f);
                    return;
                }
                void Wall(float lo,float hi)
                {
                    Body("Concourse / south return",(lo+hi)*.5f,12.4f,hi-lo,.2f,H);
                    // The sealed lift has its own jambs and animated front.
                    lo=Mathf.Max(12.35f,lo);
                    Box(wall,(lo+hi)*.5f,H*.5f,12.4f,hi-lo,H,.2f);
                    hi=Mathf.Min(32.94f,hi);
                    Box(ink,(lo+hi)*.5f,.19f,12.535f,hi-lo,.38f,.095f);
                }
                Wall(6f,west-half);
                Wall(west+half,east-half);
                Wall(east+half,33f);
                for(int i=0;i<2;++i)
                {
                    float x=i==0?west:east;
                    Body("Food court / lintel",x,12.4f,door,.2f,H-head,head);
                    Box(wall,x,(H+head)*.5f,12.4f,door,H-head,.2f);
                    Body("Food court / sill",x,12.4f,door,.2f,.2f,-.2f);
                    Q(stone,V(x,0,12.4f),R*door,F*.2f);
                    Box(brass,x,.004f,12.49f,door,.008f,.022f);
                    // Recessed bronze jambs outside the clearance envelope.
                    for(int side=-1;side<=1;side+=2)
                    {
                        float j=x+side*(half+.069f);
                        Box(ink,j,head*.5f,12.558f,.138f,head,.106f);
                        Box(brass,j,head*.5f,12.617f,.038f,head,.017f);
                    }
                    Box(ink,x,head+.073f,12.558f,door+.276f,.146f,.106f);
                    Box(amber,x,head+.038f,12.617f,door,.022f,.017f);
                    Board(L10n.T("FOOD COURT", "MEDAN SELERA"),i==0?L10n.T("MEDAN SELERA / 01", "PINTU / 01"):L10n.T("MEDAN SELERA / 02", "PINTU / 02"),
                        V(x,3.695f,12.646f),-R,3.02f,.743f,amber,false);
                }
            }

            void Lift(float x,float z)
            {
                Box(ink,x,1.53f,z,3.18f,3.06f,.15f);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(rail,x+s*.647f,1.32f,z+.096f,1.282f,2.64f,.037f);
                    Box(brass,x+s*1.35f,1.38f,z+.10f,.045f,2.76f,.056f);
                    Box(ink,x+s*1.448f,1.31f,z+.115f,.134f,.38f,.055f);
                    Box(amber,x+s*1.448f,1.35f,z+.147f,.044f,.038f,.014f);
                }
                Box(glass,x,2.852f,z+.136f,.67f,.3f,.042f);
                Text("G",V(x,2.86f,z+.163f),-R,.154f,.38f,amber);
                Box(bronze,x,3.14f,z+.127f,3.45f,.117f,.494f);
                Box(paper,x,3.07f,z+.24f,2.45f,.025f,.06f);
            }

            void Bench(float x,float z,float w,int front)
            {
                float d=w<3.25f?.8f:.86f;
                Body("Low banquette",x,z,w,d,.94f);
                for(int k=-1;k<=1;k+=2)
                {
                    Box(ink,x+w*.368f*k,.217f,z,.14f,.42f,d-.14f);
                    Box(rail,x+w*.368f*k,.041f,z,.26f,.082f,d-.07f);
                    Box(rail,x+w*.368f*k,.64f,z-front*(d*.5f-.114f),.074f,.59f,.068f);
                }
                Box(ink,x,.36f,z,w-.11f,.064f,d-.085f);
                for(int i=0;i<5;i++) Box(seat,x,.436f,z+front*(i-1.45f)*.135f,w,.084f,.119f);
                for(int i=0;i<3;i++)Box(seat,x,.579f+i*.146f,z-front*(d*.5f-.072f),w,.126f,.079f);
                for(int k=-1;k<=1;k+=2)
                {
                    Box(rail,x+(w*.5f-.065f)*k,.542f,z+.14f*front,.055f,.32f,.048f);
                    Box(brass,x+(w*.5f-.065f)*k,.709f,z,.064f,.044f,.59f);
                }
            }

            void Plant(float x,float z)
            {
                Solid("Planter",pale,x,z,.81f,.81f,.74f);
                Box(brass,x,.701f,z,.842f,.028f,.842f);
                Box(ink,x,.747f,z,.745f,.036f,.745f);
                for(int i=0;i<19;i++)
                {
                    float a=2.39996f*i;
                    var ray=V(Mathf.Cos(a),0,Mathf.Sin(a));
                    var cross=Vector3.Cross(U,ray);
                    var origin=V(x,.76f,z)+ray*.097f;
                    var stem=U*(.51f+.057f*(i%8))+ray*(.31f-.007f*i);
                    var tip=ray*.12f+U*((i%5)*.056f-.082f);
                    Q(green,origin+stem*.5f,cross*.113f,stem);
                    Q(green,origin+stem*.5f,-cross*.113f,stem);
                    Q(green,origin+stem+tip*.5f,cross*.081f,tip);
                    Q(green,origin+stem+tip*.5f,-cross*.081f,tip);
                }
            }

            void Court()
            {
                Tile(0,29,14,18);
                Solid("Mezzanine core",wall,0,30.25f,14,2.5f,3.70f);
                for(int s=-1;s<=1;s+=2)
                {
                    Solid("Atrium return",wall,s*7,25.75f,.26f,11.5f,H);
                    // The moulded plinth wraps the front of the return with a
                    // 10 mm nose; its back end and the wall collider do not move.
                    Box(ink,s*6.894f,.18f,25.715f,.15f,.36f,11.45f);
                    Box(bronze,s*6.879f,4.436f,25.7f,.19f,.075f,11.49f);
                    for(int i=0;i<22;i++) Box(bronze,s*6.842f,3.14f,20.3f+i*.39f,.109f,5.57f,.044f);
                }
                Box(ink,0,4.18f,28.31f,7.10f,.47f,1.51f);
                Box(brass,0,4.33f,27.544f,7.10f,.078f,.044f);
                Box(brass,0,3.917f,27.752f,7.08f,.037f,.07f);
                // Preserve the central clock, leaving the outer lanes clear for the two landings.
                Box(glass,0,2.098f,28.938f,6.1f,4.17f,.13f);
                Board("GALERI SERI","KUALA LUMPUR / 1989",V(0,1.53f,28.75f),R,5.62f,1.12f,amber,false);
                for(int i=-9;i<=9;i++)
                    Box(rail,i*.389f,4.98f,27.65f,.029f,1.17f,.045f);
                Box(rail,0,5.57f,27.65f,7.08f,.076f,.09f);
                if(!realClock)
                {
                    var dial=V(0,4.044f,27.242f);
                    Box(ink,dial,R*2.46f,U*2.46f,F*.121f);
                    Box(glass,dial-F*.064f,R*2.36f,U*2.36f,F*.018f);
                    for(int i=0;i<60;i++)
                    {
                        var a=i*2*Mathf.PI/60;
                        var v=R*Mathf.Sin(a)+U*Mathf.Cos(a);
                        var t=R*Mathf.Cos(a)-U*Mathf.Sin(a);
                        Q(brass,dial+v*1.103f-F*.079f,t*.122f,v*.043f);
                        Q(i%5==0?paper:bronze,dial+v*.955f-F*.08f,t*(i%5==0?.052f:.023f),v*(i%5==0?.165f:.054f));
                    }
                    Q(paper,dial+V(-.226f,.148f,-.092f),V(.047f,.07f,0),V(-.512f,.335f,0));
                    Q(amber,dial+V(.246f,.291f,-.096f),V(.046f,-.039f,0),V(.558f,.662f,0));
                    Box(brass,0,dial.y,dial.z-.102f,.128f,.128f,.038f);
                }


                // Keep gameplay on the original low rim and thin mast. Water
                // and bevelled stone are render-only; no walkable shortcuts,
                // invisible walls, taller sight blockers or relocated lanes.
                Body("Dry fountain",0,23,4,4,.68f);
                Body("Fountain mast",0,23,.44f,.44f,1.59f);
                if(!realFountain)
                {
                    Box(ink,0,.087f,23,4,.174f,4);
                    Box(pale,0,.316f,23,3.88f,.43f,3.88f);
                    Box(glass,0,.546f,23,3.842f,.041f,3.842f);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Box(pale,s*1.926f,.59f,23,.148f,.18f,4);
                        Box(pale,0,.59f,23+s*1.926f,3.704f,.18f,.148f);
                        Box(brass,s*1.921f,.684f,23,.037f,.01f,3.86f);
                        Box(brass,0,.684f,23+s*1.921f,3.83f,.01f,.037f);
                    }
                    Box(rail,0,.905f,23,.44f,.98f,.44f);
                    for(int i=0;i<24;i++)
                    {
                        var a=i*Mathf.PI/12;
                        Vector3 v=R*Mathf.Sin(a)+F*Mathf.Cos(a), t=R*Mathf.Cos(a)-F*Mathf.Sin(a);
                        Box(bronze,V(0,1.164f,23)+v*.397f,t*.126f,U*.036f-v*.063f,U*.263f+v*.15f);
                        Box(brass,V(0,1.307f,23)+v*.493f,t*.134f,U*.055f,v*.054f);
                        Q(rail,V(0,.575f,23)+v*1.62f,t*.118f,v*.106f);
                    }
                    Box(bronze,0,1.459f,23,.082f,.195f,.082f);
                }

                // Recessed, ribbed skylight above the clock and water.
                Box(sky,0,6.452f,24.35f,9.35f,.065f,9.05f);
                for(int i=-5;i<=5;i++)
                    Box(rail,i*.904f,6.322f,24.35f,.09f,.194f,9.11f);
                for(int i=-3;i<=3;i++)
                    Box(ink,0,6.239f,24.35f+i*1.49f,9.35f,.144f,.109f);
                for(int s=-1;s<=1;s+=2)
                    Box(rail,s*4.55f,6.177f,24.35f,.026f,.033f,8.92f);
                LightPool("Moon pool",0,5.97f,22.96f,0x76b8d7,52,11);
                // Same existing warm lamp, centred on the thicker enamel face.
                LightPool("Clock face",0,realClock?4.40f:4.92f,realClock?26.12f:26.43f,0xfeda96,5,4,0);

                // Cross passage is open from east to west: a quieter, shorter
                // route from the distribution panel to the security desk.
                // Ten 4.9 m north bays, separated by 100 mm party piers.
                // Ground service passage remains sealed. Above the deck the
                // same wall opens a full 13.7 m portal to the second gallery.
                Body("North service wall",0,38.12f,13.70f,.24f,3.70f);
                Box(wall,0,3.275f,38.12f,13.70f,.85f,.24f);
                for(int s=-1;s<=1;s+=2)
                {
                    Body("North service wing",s*19.925f,38.12f,26.15f,.24f,H);
                    Box(wall,s*19.925f,(H+2.85f)*.5f,38.12f,26.15f,H-2.85f,.24f);
                }
                LinedPier(0,38.12f,15.10f,.24f,ReturnFace.West|ReturnFace.East);
                for(int s=-1;s<=1;s+=2)
                {
                    for(int j=0;j<4;j++)
                        LinedPier(s*(12.5f+j*5),38.12f,.10f,.24f,ReturnFace.West|ReturnFace.East);
                    LinedPier(s*32.725f,38.12f,.55f,.24f,s<0?ReturnFace.East:ReturnFace.West);
                }
                Box(ink,0,1.82f,37.962f,14.33f,3.64f,.1f);
                for(int i=-4;i<=4;i++)Box(slats,i*1.534f,1.86f,37.864f,1.462f,3.45f,.081f);
                Box(rail,0,.167f,37.726f,14.28f,.334f,.17f);
                Board("LALUAN SERVIS","< CINEMA   /   STYLE >",V(0,3.15f,37.70f),R,6.85f,.83f,ice,false);
                // The service lamps now hang from the underside of the deck.
                for(int i=-1;i<=1;i++)
                {
                    if(!fixturePack)
                    {
                        Box(ink,i*5,3.50f,34.6f,1.76f,.17f,.361f);
                        Box(i==0?ice:paper,i*5,3.406f,34.6f,1.48f,.028f,.19f);
                    }
                    LightPool("Service utility",i*5,3.30f,34.6f,0x85ffe2,12,7);
                }
                for(int s=-1;s<=1;s+=2)
                    Box(brass,0,.002f,34.37f+s*1.16f,14,.004f,.038f);
                Board("LALUAN SERVIS",L10n.T("EAST  /  WEST", "TIMUR  /  BARAT"),V(0,3.15f,31.61f),-R,5.65f,.8f,amber,false);
            }

            // Visible gate returns are finished by the coloured jambs. The
            // partition and its skirting must not supply a second face in the
            // same plane behind the jamb. Bare ends keep their dark skirting.
            void BladeShell(Surface finish,float x,float span,float depth,float height,
                float leftStart,float rightStart)
            {
                Vector3 c=V(x,height*.5f,20f), r=R*span, d=F*depth, u=U*height;
                Q(finish,c-d*.5f,r,u);
                Q(finish,c+d*.5f,-r,u);
                if(leftStart<height)
                    Q(finish,V(x-span*.5f,(leftStart+height)*.5f,20f),-d,U*(height-leftStart));
                if(rightStart<height)
                    Q(finish,V(x+span*.5f,(rightStart+height)*.5f,20f),d,U*(height-rightStart));
                Q(finish,c+u*.5f,r,d);
                Q(finish,c-u*.5f,r,-d);
            }

            void Wing(int s)
            {
                bool west=s<0;
                float mid=s*20;
                Surface glow=west?amber:ice, accent=west?wine:teal;
                string wing=west?"CINEMA WALK":"STYLE & TECH";
                Tile(mid,29,26,18);
                // Parallel bypasses around a deep blade wall. The jambs are
                // outside the 6 m / 5 m apertures at the concourse thresholds.
                foreach(var pair in new[]{new Vector2(8,2),new Vector2(20,10),new Vector2(31.5f,3)})
                {
                    float x=s*pair.x, span=pair.y;
                    const float toe=.364f, jamb=4.626f;
                    // The centre blade faces a gate on both ends. The inner
                    // and outer blades each expose a single gated end.
                    bool towardLeft=pair.x==20f || (s<0?pair.x==8f:pair.x==31.5f);
                    bool towardRight=pair.x==20f || (s<0?pair.x==31.5f:pair.x==8f);
                    Body("Gallery partition",x,20,span,.4f,H);
                    BladeShell(wall,x,span,.4f,H,towardLeft?jamb:toe,towardRight?jamb:toe);
                    BladeShell(ink,x,span,.502f,toe,towardLeft?toe:0f,towardRight?toe:0f);
                    for(int i=0;i<(int)(span*3);i++)
                        Box(west?bronze:rail,x-span*.5f+(i+.5f)/3,2.43f,20,.033f,4.116f,.45f);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    Box(ink,s*20,3.638f,20+side*.276f,9.91f,.757f,.157f);
                    Box(west?brass:rail,s*20,3.304f,20+side*.361f,9.59f,.03f,.021f);
                    Text(wing,V(s*20,3.695f,20+side*.369f),-side*R,.395f,7.72f,paper);
                    for(int i=-1;i<=1;i++)
                        Poster(V(s*20+i*2.24f,1.681f,20+side*.31f),-R*side,glow,accent,i,west);
                }
                for(int gate=0;gate<2;gate++)
                {
                    float x=(gate==0?12:27.5f)*s, w=gate==0?6:5;
                    string code=(west?"W":"E")+(gate+1);
                    Box(ink,x,5.079f,20,w+.12f,2.842f,.55f);
                    Board(wing,code+(west?" / PANGGUNG":" / FESYEN"),V(x,3.547f,19.681f),R,w-.08f,.982f,glow,false);
                    Board("ATRIUM",code+" / KELUAR",V(x,3.547f,20.319f),-R,w-.08f,.982f,glow,false);
                    for(int edge=-1;edge<=1;edge+=2)
                    {
                        float xx=x+edge*(w*.5f+.105f);
                        Box(accent,xx,2.313f,20,.21f,4.626f,.786f);
                        Box(west?brass:rail,xx,2.015f,19.6f,.033f,3.721f,.02f);
                        Box(west?brass:rail,xx,2.015f,20.4f,.033f,3.721f,.02f);
                    }
                    Box(brass,x,.002f,20,w,.004f,.085f);
                    // Butt the coloured floor channels against the existing
                    // brass threshold rather than painting over the same face.
                    const float thresholdEnd=20.0425f, channelEnd=27.0825f;
                    for(int j=-1;j<=1;j+=2)
                        Box(accent,x+j*(w*.5f-.425f),.002f,(thresholdEnd+channelEnd)*.5f,
                            .133f,.004f,channelEnd-thresholdEnd);
                }
                // Balcony clerestory and upper soffit, never obstructing
                // the 5 northern or 3 side storefronts supplied by the art team.
                Box(ink,mid,4.351f,37.331f,26,.474f,1.334f);
                Box(brass,mid,4.246f,36.645f,26,.055f,.064f);
                Box(glow,mid,4.109f,36.84f,25.74f,.027f,.055f);
                Box(ink,s*32.426f,4.351f,28.43f,1.148f,.474f,16.835f);
                Box(glow,s*31.995f,4.105f,28.43f,.067f,.033f,16.61f);
                for(int i=0;i<26;i++)
                {
                    Box(glass,s*(7.5f+i),5.487f,37.921f,.951f,1.819f,.099f);
                    Box(rail,s*(7.5f+i),5.11f,36.82f,.033f,1.107f,.04f);
                }
                Box(rail,mid,5.67f,36.82f,25.86f,.052f,.076f);
                Box(rail,s*31.957f,5.67f,28.45f,.076f,.052f,16.826f);
                for(int i=0;i<17;i++)
                {
                    Box(glass,s*32.91f,5.487f,20.51f+i,.091f,1.819f,.954f);
                    Box(rail,s*31.957f,5.11f,20.51f+i,.041f,1.107f,.046f);
                }
                // Brass-and-terrazzo paths, with the two ends of the service
                // crossover held clear. Shop signs face toward these lanes.
                for(int k=-1;k<=1;k+=2)
                {
                    Box(brass,mid,.001f,34.37f+k*1.16f,26,.002f,.038f);
                    Box(brass,mid,.001f,22.8f+k*.86f,25.72f,.002f,.038f);
                    Box(brass,s*(30.11f+k*1.16f),.001f,28.25f,.038f,.002f,15f);
                }
                Bench(16.6f*s,25.5f,3.5f,-1);
                Bench(16.6f*s,31,3.5f,1);
                Bench(28*s,31,3,1);
                Pylon(s*9,27,glow);
                Pylon(s*21.5f,35.8f,glow);
                // Off-axis freestanding, backlit directory: cover that genuinely
                // interrupts the pursuer's eye ray, unlike the two low benches.
                Solid("Directory monolith",ink,s*18.8f,27.7f,1.1f,1.5f,2.52f);
                Box(rail,s*18.8f,.127f,27.7f,1.15f,.254f,1.554f);
                for(int j=-1;j<=1;j+=2)
                {
                    var c=V(s*18.8f+.558f*j,1.377f,27.7f);
                    Q(glass,c,F*j*1.36f,U*2.01f);
                    Text(west?"CINEMA":"STYLE",c+U*.788f+R*j*.014f,F*j,.143f,1.16f,glow);
                    for(int i=0;i<5;i++)
                    {
                        var row=c+U*(.406f-.264f*i)+R*(j*.014f);
                        Q(accent,row,F*j*1.138f,U*.201f);
                        Q(glow,row-F*j*.48f+R*(j*.005f),F*j*.062f,U*.11f);
                        Q(paper,row+R*(j*.006f),F*j*(i%2==0?.78f:.57f),U*.032f);
                    }
                    Q(glow,V(s*18.8f,2.347f,27.7f+j*.754f),-R*j*.843f,U*.043f);
                }

                Board(west?"BEKALAN ELEKTRIK":"KESELAMATAN",west?L10n.T("02 / SWITCH ROOM", "02 / BILIK SUIS"):L10n.T("03 / SECURITY", "03 / BILIK KAWALAN"),
                    V(s*22,3.147f,30.294f),R,4.135f,.866f,glow);
                Board(west?"BEKALAN ELEKTRIK":"KESELAMATAN",west?L10n.T("02 / SWITCH ROOM", "02 / BILIK SUIS"):L10n.T("03 / SECURITY", "03 / BILIK KAWALAN"),
                    V(s*22,3.147f,30.426f),-R,4.135f,.866f,glow,false);
                // A ring of low-level floor marks describes the focus of each
                // objective without adding a step to either route.
                for(int i=0;i<30;i++)
                {
                    float a=i*Mathf.PI/15f;
                    Vector3 ray=R*Mathf.Sin(a)+F*Mathf.Cos(a), t=R*Mathf.Cos(a)-F*Mathf.Sin(a);
                    Q(i%5==0?glow:brass,V(s*22,.006f,30)+ray*1.73f,t*.29f,ray*.058f);
                }

                // The two wings have different ceiling systems, not just different
                // wall colours: concentric theatre marquee vs. linear light fins.
                if(west)
                {
                    Box(wine,mid,6.43f,28.64f,15.2f,.10f,11.51f);
                    for(int j=0;j<3;j++)
                    {
                        float radius=2.103f+j*1.29f, y=5.074f+j*.37f;
                        for(int i=0;i<40;i++)
                        {
                            float a=i*Mathf.PI/20;
                            Vector3 ray=R*Mathf.Sin(a)+F*Mathf.Cos(a),t=R*Mathf.Cos(a)-F*Mathf.Sin(a);
                            Vector3 pos=V(mid,y,28.64f)+ray*radius;
                            Box(bronze,pos,t*(radius*.159f),U*.142f,ray*.139f);
                            // The outer ring and alternate inner bulbs are off.
                            // The brass rings remain part of the Cinema Walk identity.
                            Box(j<2 && (i+j)%3==0?amber:pale,pos-U*.102f,t*.075f,U*.062f,ray*.079f);
                            if(i%10==0) Box(ink,pos+U*((H-y)*.5f),R*.038f,U*(H-y),F*.038f);
                        }
                    }
                }
                else
                {
                    for(int j=-11;j<=11;j++)
                    {
                        float x=mid+j*.919f, h=.337f+.62f*(.5f+.5f*Mathf.Cos(j*.883f));
                        Box(j%3==0?teal:ink,x,H-h*.5f,28.65f,.17f,h,14.59f);
                        for(int k=0;k<3;k++)
                            Box(rail,x,H-h-.024f,23.924f+4.718f*k,.124f,.039f,4.525f);
                    }
                }
                for (int i=0;i<3;i++)
                for (int k=0;k<2;k++)
                {
                    float x=s*(11.85f+i*8.2f), z=23.308f+k*9.38f;
                    Box(ink,x,4.924f,z,1.634f,.172f,.373f);
                    Box(glow,x,4.828f,z,1.54f,.033f,.135f);
                    for(int j=-1;j<=1;j+=2) Box(rail,x+.67f*j,5.745f,z,.032f,1.5f,.032f);
                    LightPool("Wing downlight",x,4.716f,z,west?0xffbc85:0x9bd6ff,29,10.4f,126);
                }
                LightPool("Recovery desk spill",s*22,3.605f,28.34f,west?0xffd9aa:0x9bffe5,17.82f,7.25f,110);
                var probe=Node(part,"Storefront reflections").AddComponent<ReflectionProbe>();
                probe.transform.localPosition=V(s*23,1.78f,26.39f);
                probe.mode=ReflectionProbeMode.Realtime;
                probe.refreshMode=ReflectionProbeRefreshMode.OnAwake;
                probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
                probe.resolution=128;
                probe.boxProjection=true;
                probe.center=V(-s*3,1.48f,2.61f);
                probe.size=V(26,6.62f,18);
                probe.cullingMask=1<<8;
                probe.clearFlags=ReflectionProbeClearFlags.SolidColor;
                probe.backgroundColor=RenderSettings.fogColor;
                probe.nearClipPlane=.08f;
                probe.farClipPlane=30f;
                probe.intensity=.66f;
            }

            void Pylon(float x,float z,Surface glow)
            {
                Solid("Structural column",wall,x,z,1,1,H);
                Box(ink,x,.235f,z,1.033f,.47f,1.033f);
                Box(brass,x,.47f,z,1.044f,.04f,1.044f);
                Box(ink,x,5.997f,z,1.201f,.968f,1.201f);
                Box(brass,x,5.496f,z,1.184f,.038f,1.184f);
                for(int side=-1;side<=1;side+=2)
                {
                    Box(rail,x+.476f*side,2.91f,z,.06f,4.82f,1.033f);
                    Box(rail,x,2.91f,z+.476f*side,1.033f,4.82f,.061f);
                    Box(rail,x,2.72f,z+.512f*side,.033f,2.32f,.021f);
                }
            }

            void Poster(Vector3 c,Vector3 r,Surface glow,Surface accent,int index,bool west)
            {
                var n=Vector3.Cross(U,r);
                Box(brass,c,r*1.461f,U*2.01f,-n*.136f);
                c+=n*.071f;
                Q(ink,c,r*1.39f,U*1.94f);
                Q(accent,c+n*.003f+U*.134f,r*1.24f,U*1.48f);
                var sun=c+n*.007f+r*(.235f*index)+U*.303f;
                // Poster artwork: a different skyline and eclipse in each frame.
                for(int j=-17;j<=17;j++)
                {
                    float width=Mathf.Sqrt(1f-(j*j)/(18f*18f))*.64f;
                    Q(glow,sun+U*(.0178f*j),r*width,U*.018f);
                }
                for(int j=-6;j<=6;j++)
                {
                    float h=.151f+Mathf.Abs(Mathf.Sin(j*25.3f+index*.719f))*.479f;
                    var foot=c+n*.015f+r*(j*.093f)-U*.584f;
                    Q(glass,foot+U*(h*.5f),r*.085f,U*h);
                    if(j%2==0)Q(paper,foot+n*.005f+U*(h*.7f),r*.024f,U*.021f);
                }
                string title=west?(index==0?"AFTER DARK":index<0?"MIDNIGHT":"BAYANG"):(index==0?"REBOOT":index<0?"NIGHT SHIFT":"REMOTE");
                Text(title,c+n*.019f-U*.768f,r,.102f,1.16f,paper);
            }
        }
    }
}
