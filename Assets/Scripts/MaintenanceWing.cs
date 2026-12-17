// BM world art: selected locally before scene load. Asset IDs stay stable.
// Twin Wings | Galeri Seri B1 / Bilik Loji
// All plant geometry is local to the B1 slab. The only state source is the
// shared shift. There are no private action timers, trigger zones or input.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    internal sealed class MaintenanceWing : MonoBehaviour
    {
        const float Deck = -6f;
        static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;
        static Vector3 P(float x,float y,float z) => new Vector3(x,y,z);
        static Color RGB(int x) => new Color32((byte)(x>>16),(byte)(x>>8),(byte)x,255);
        // Board, dials 1..3, and paired spring stations A/B. Sockets are on
        // the player side of each solid so the use ray reaches the real prop.
        static readonly Vector3[] Sockets = {
            P(9.77f,1.38f,19.25f),P(15f,1.38f,12.8f),P(33.2f,1.38f,21.75f),
            P(15f,1.38f,30.7f),P(27.25f,1.38f,12.8f),P(27.25f,1.38f,30.7f)
        };
        static readonly Vector3[] Facings = { X,Z,-X,-Z,Z,-Z };
        internal static Vector3 Point(int i) => Sockets[i]+Y*Deck;
        internal static Vector3 Normal(int i) => Facings[i];
        internal static Vector3 Stand(int i) => Point(i)+Normal(i)-Y*1.38f;

        static MaintenanceWing current;
        readonly List<Object> owned=new List<Object>(64);
        readonly Renderer[] pilots=new Renderer[6];
        readonly Transform[] numbers=new Transform[3], needles=new Transform[3];
        readonly Transform[] progressBars=new Transform[2], pushPads=new Transform[2];
        readonly Renderer[] columns=new Renderer[2];
        Transform visuals;
        Material off,amber,green;
        internal static void Build(Transform parent)
        {
            var shell=Node(parent,"B1  /  Bilik Loji",Y*Deck);
            var room=shell.gameObject.AddComponent<MaintenanceWing>();
            room.visuals=Node(shell,"Air plant / fittings",Vector3.zero);
            new Kit(room).Assemble();
            current=room;
            PaintPlant(0,1,2,-1,0f,false,false);
        }
        Camera eye;
        void LateUpdate()
        {
            // The service lift changes decks instantaneously. Only the player
            // camera visits B1; CCTV cameras stay in the concourse and gallery.
            // The other guard and ghost still need the permanent collision hull.
            if (!eye) eye=Camera.main;
            bool show=!eye || !eye.isActiveAndEnabled || eye.transform.position.y < -1.15f;
            if (visuals && visuals.gameObject.activeSelf!=show) visuals.gameObject.SetActive(show);
        }
        static Transform Node(Transform parent,string label,Vector3 pos)
        {
            var o=new GameObject(label){layer=8};
            o.transform.SetParent(parent,false);
            o.transform.localPosition=pos;
            return o.transform;
        }
        T Own<T>(T asset) where T : Object { owned.Add(asset);return asset; }
        void OnDestroy()
        {
            if (current==this) current=null;
            foreach (var a in owned)
            {
                if (!a) continue;
                if (Application.isPlaying) Object.Destroy(a);
                else Object.DestroyImmediate(a);
            }
            owned.Clear();
        }
        // The paper cards retain their own numbers: the order in which they
        // hang from the rail is the current seeded inspection sequence.
        internal static void PaintPlant(int g1,int g2,int g3,int inspected,float progress,bool readyA,bool readyB)
        {
            if (!current) return;
            current.Show(g1,g2,g3,inspected,Mathf.Clamp01(progress),readyA,readyB);
        }
        void Set(Renderer r, Material value)
        {
            if (r.sharedMaterial!=value) r.sharedMaterial=value;
        }
        void Show(int a,int b,int c,int count,float charge,bool left,bool right)
        {
            Set(pilots[0],count<0?amber:green);
            for (int i=0;i<3;++i)
            {
                var digit=numbers[i];
                if (digit.gameObject.activeSelf!=(count>=0)) digit.gameObject.SetActive(count>=0);
                int index=(a==i?0:b==i?1:c==i?2:-1);
                digit.localPosition=P(0f,0f,(index-1)*.147f);
                bool done=index>=0 && index<count;
                needles[i].localRotation=Quaternion.AngleAxis(done?-32f:68f,Facings[1+i]);
                Set(pilots[1+i],done?green:index==count && count>=0?amber:off);
            }
            for (int i=0;i<2;++i)
            {
                bool held=(i==0?left:right) || charge>=1f;
                Set(pilots[4+i],held?green:count>=3?amber:off);
                Set(columns[i],charge>=1f?green:amber);
                pushPads[i].localPosition=Facings[4+i]*(held?-.023f:0f);
                progressBars[i].localScale=P(Mathf.Max(.001f,charge),1,1);
                if (columns[i].enabled!=(charge>0f)) columns[i].enabled=charge>0f;
            }
        }

        // One mesh per static finish, not per bolt/pipe/slat. The six pilot
        // lights, needles, card digits, bars and pressure pads move separately.
        sealed class Sheet
        {
            readonly List<Vector3> v=new List<Vector3>();
            readonly List<int> t=new List<int>();
            readonly List<Vector2> uv=new List<Vector2>();
            public void Quad(Vector3 c,Vector3 r,Vector3 u,bool slab=false)
            {
                int k=v.Count;
                Vector3 p=c-(r+u)*.5f;
                v.Add(p);v.Add(p+u);v.Add(p+u+r);v.Add(p+r);
                float x=Vector3.Dot(p,r.normalized)*.55f,y=Vector3.Dot(p,u.normalized)*.55f;
                float w=r.magnitude*.55f,h=u.magnitude*.55f;
                if(slab) { x=0f;y=0f;w=1f;h=1f; }
                uv.Add(new Vector2(x,y));uv.Add(new Vector2(x,y+h));
                uv.Add(new Vector2(x+w,y+h));uv.Add(new Vector2(x+w,y));
                t.Add(k);t.Add(k+1);t.Add(k+2); t.Add(k);t.Add(k+2);t.Add(k+3);
            }
            public void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int k=v.Count;
                v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                float w=(b-a).magnitude*.55f,h=(d-a).magnitude*.55f;
                uv.Add(Vector2.zero);uv.Add(new Vector2(w,0));uv.Add(new Vector2(w,h));uv.Add(new Vector2(0,h));
                t.Add(k);t.Add(k+1);t.Add(k+2);t.Add(k);t.Add(k+2);t.Add(k+3);
            }
            public void End(Vector3 a,Vector3 b,Vector3 c)
            {
                int k=v.Count;
                v.Add(a);v.Add(b);v.Add(c);
                uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.up);
                t.Add(k);t.Add(k+1);t.Add(k+2);
            }
            public Renderer Commit(MaintenanceWing owner,Transform parent,string label,Material finish,Vector3 pivot)
            {
                var mesh=owner.Own(new Mesh{name="B1 / "+label});
                if (v.Count>65535) mesh.indexFormat=IndexFormat.UInt32;
                if (pivot!=Vector3.zero) for (int i=0;i<v.Count;++i) v[i]-=pivot;
                mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);
                mesh.RecalculateNormals();if(finish.IsKeywordEnabled("_NORMALMAP")) mesh.RecalculateTangents();mesh.RecalculateBounds();mesh.UploadMeshData(true);
                var piece=Node(parent,label,pivot).gameObject;
                piece.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=piece.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=finish;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                return renderer;
            }
        }

        sealed class Kit
        {
            readonly MaintenanceWing room;
            readonly Dictionary<Material,Sheet> runs=new Dictionary<Material,Sheet>();
            readonly Shader shader;
            readonly Material floor,cast,black,iron,tin,teal,brick,paint,cream,glass,honey,mint;
            public Kit(MaintenanceWing owner)
            {
                room=owner;
                shader=Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) throw new InvalidOperationException("B1 plant needs the mall Lit shader.");
                floor=Finish("Sealed screed",0x7b807b,.06f,.52f,0f,true);
                cast=Finish("Cement board",0xc0b7a6,.02f,.21f,0f,true);
                black=Finish("Rubber seal",0x151e24,.04f,.28f);
                iron=Finish("Cast iron",0x394449,.36f,.37f);
                tin=Finish("Brushed zinc",0xbabfb9,.55f,.47f);
                teal=Finish("Sea green",0x267578,.18f,.29f);
                brick=Finish("Oxide red",0xb54d31,.17f,.35f);
                paint=Finish("Saffron",0xeeb043,.12f,.34f);
                cream=Finish("Eggshell",0xf3e4bf,.02f,.29f,.11f);
                glass=Finish("Batten",0xecece0,.05f,.41f,1.18f);
                honey=Finish("Amber glass",0xffb54e,.02f,.33f,1.30f);
                mint=Finish("Jade lens",0x80eca2,.02f,.32f,1.28f);
                WingDetail.Slab(floor,"WingPlant",.93f,.81f);
                WingDetail.Patina(iron,"WingBrush"); WingDetail.Patina(tin,"WingBrush");
                WingDetail.Patina(teal,"WingEnamel"); WingDetail.Patina(brick,"WingEnamel");
                WingDetail.Patina(paint,"WingEnamel"); WingDetail.Patina(black,"WingEnamel");
                room.off=black;room.amber=honey;room.green=mint;
            }
            Material Finish(string label,int rgb,float metallic,float sheen,float glow=0f,bool flecks=false)
            {
                var m=room.Own(new Material(shader){name="Air plant / "+label});
                Color c=RGB(rgb);
                m.SetColor("_BaseColor",c);
                m.SetFloat("_Metallic",metallic);
                m.SetFloat("_Smoothness",sheen);
                if (flecks)
                {
                    var map=Resources.Load<Texture2D>("Corridor/Mineral");
                    if (map) m.SetTexture("_BaseMap",map);
                }
                if (glow>0)
                {
                    m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c.linear*glow);
                }
                return m;
            }
            Sheet Batch(Material m)
            {
                if (!runs.TryGetValue(m,out var sheet)) runs.Add(m,sheet=new Sheet());
                return sheet;
            }
            void Q(Material m,Vector3 c,Vector3 r,Vector3 u) => Batch(m).Quad(c,r,u);
            static void Box(Sheet s,Vector3 c,Vector3 r,Vector3 u,Vector3 f)
            {
                s.Quad(c-f*.5f,r,u);s.Quad(c+f*.5f,-r,u);
                s.Quad(c+r*.5f,f,u);s.Quad(c-r*.5f,-f,u);
                s.Quad(c+u*.5f,r,f);s.Quad(c-u*.5f,r,-f);
            }
            void B(Material m,Vector3 c,Vector3 r,Vector3 u,Vector3 f) => Box(Batch(m),c,r,u,f);
            void B(Material m,float x,float y,float z,float w,float h,float d) =>
                B(m,P(x,y,z),X*w,Y*h,Z*d);
            // Axial prop line with a bevel-friendly radial basis and real caps.
            static void Rod(Sheet sheet,Vector3 a,Vector3 b,float radius,int faces,bool ends)
            {
                var shaft=b-a;
                var axis=shaft.normalized;
                var first=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?X:Y).normalized*radius;
                var across=Vector3.Cross(axis,first);
                var prev=first;
                for (int i=1;i<=faces;++i)
                {
                    float angle=i*(2*Mathf.PI/faces);
                    Vector3 next=i==faces?first:first*Mathf.Cos(angle)+across*Mathf.Sin(angle);
                    sheet.Quad((a+b+prev+next)*.5f,shaft,next-prev);
                    if (ends) { sheet.End(a,a+next,a+prev);sheet.End(b,b+prev,b+next); }
                    prev=next;
                }
            }
            void Tube(Material m,Vector3 a,Vector3 b,float radius,int faces=10,bool ends=true) =>
                Rod(Batch(m),a,b,radius,faces,ends);
            void Stop(string label,Vector3 c,Vector3 s)
            {
                var col=Node(room.transform,label,c).gameObject.AddComponent<BoxCollider>();
                col.size=s;
            }
            void Mark(string word,Material m,Vector3 where,Vector3 right,float height,float span) =>
                Letter(Batch(m),word,where,right,height,span);
            public void Assemble()
            {
                Shell();
                Lighting();
                AirBank(18f,0);
                AirBank(25.5f,1);
                Storage();
                if(WingDetail.Fine) PlantDress();
                InspectionBoard();
                for (int i=0;i<3;++i) Gauge(i);
                for (int i=0;i<2;++i) Press(i);
                foreach (var entry in runs)
                    entry.Value.Commit(room,room.visuals,entry.Key.name,entry.Key,Vector3.zero);
                runs.Clear();
            }

            // Enamel stencil lettering. The front is Y x right, including on
            // the back of the gantry: no reversed or mirrored wayfinding.
            static readonly Dictionary<char,byte[]> Type=new Dictionary<char,byte[]>
            {
                {'0',new byte[]{14,17,19,21,25,17,14}},
                {'1',new byte[]{4,12,4,4,4,4,14}},
                {'2',new byte[]{14,17,1,6,8,16,31}},
                {'3',new byte[]{30,1,1,14,1,1,30}},
                {'4',new byte[]{2,6,10,18,31,2,2}},
                {'5',new byte[]{31,16,16,30,1,1,30}},
                {'6',new byte[]{14,16,16,30,17,17,14}},
                {'7',new byte[]{31,1,2,4,4,8,8}},
                {'8',new byte[]{14,17,17,14,17,17,14}},
                {'9',new byte[]{14,17,17,15,1,1,14}},
                {'A',new byte[]{14,17,17,31,17,17,17}},
                {'B',new byte[]{30,17,17,30,17,17,30}},
                {'C',new byte[]{15,16,16,16,16,16,15}},
                {'D',new byte[]{30,17,17,17,17,17,30}},
                {'E',new byte[]{31,16,16,30,16,16,31}},
                {'F',new byte[]{31,16,16,30,16,16,16}},
                {'G',new byte[]{15,16,16,23,17,17,15}},
                {'H',new byte[]{17,17,17,31,17,17,17}},
                {'I',new byte[]{14,4,4,4,4,4,14}},
                {'J',new byte[]{7,2,2,2,2,18,12}},
                {'K',new byte[]{17,18,20,24,20,18,17}},
                {'L',new byte[]{16,16,16,16,16,16,31}},
                {'M',new byte[]{17,27,21,17,17,17,17}},
                {'N',new byte[]{17,25,25,21,19,19,17}},
                {'O',new byte[]{14,17,17,17,17,17,14}},
                {'P',new byte[]{30,17,17,30,16,16,16}},
                {'Q',new byte[]{14,17,17,17,21,18,13}},
                {'R',new byte[]{30,17,17,30,20,18,17}},
                {'S',new byte[]{15,16,16,14,1,1,30}},
                {'T',new byte[]{31,4,4,4,4,4,4}},
                {'U',new byte[]{17,17,17,17,17,17,14}},
                {'V',new byte[]{17,17,17,17,10,10,4}},
                {'W',new byte[]{17,17,17,17,21,27,17}},
                {'X',new byte[]{17,17,10,4,10,17,17}},
                {'Y',new byte[]{17,17,10,4,4,4,4}},
                {'Z',new byte[]{31,1,2,4,8,16,31}},
                {'/',new byte[]{1,1,2,4,8,16,16}},
                {'-',new byte[]{0,0,0,31,0,0,0}},
                {'>',new byte[]{16,8,4,2,4,8,16}},
                {'<',new byte[]{1,2,4,8,4,2,1}}
            };
            static void Letter(Sheet s,string line,Vector3 c,Vector3 right,float h,float width)
            {
                float dx=Mathf.Min(width/(line.Length*6-1),h/7f),dy=h/7f;
                Vector3 start=c-right*((6*line.Length-1)*dx*.5f)+Y*(h*.5f);
                for (int i=0;i<line.Length;++i)
                {
                    if (!Type.TryGetValue(line[i],out var rows)) continue;
                    for (int y=0;y<7;++y)
                    for (int x=0;x<5;)
                    {
                        if ((rows[y]&(16>>x))==0) { ++x;continue; }
                        int lo=x++;
                        while (x<5 && (rows[y]&(16>>x))!=0) ++x;
                        var p=start+right*((6*i+(lo+x)*.5f)*dx)-Y*((y+.5f)*dy);
                        s.Quad(p,right*((x-lo)*dx),Y*dy);
                    }
                }
            }
            void Sign(Vector3 c,Vector3 normal,string label,string sub,float width,float height,Material accent)
            {
                var r=Vector3.Cross(normal,Y);
                B(iron,c,r*width,Y*height,-normal*.068f);
                Q(black,c+normal*.036f,r*(width-.05f),Y*(height-.046f));
                Q(accent,c+normal*.039f-r*(width*.451f),r*.037f,Y*(height*.78f));
                Mark(label,glass,c+normal*.04f+Y*(height*.125f),r,height*.335f,width*.81f);
                Mark(sub,accent,c+normal*.04f-Y*(height*.224f),r,height*.153f,width*.81f);
            }
            void Surface(Vector3 p,Vector3 normal,float length)
            {
                var r=Vector3.Cross(normal,Y);
                // Solid wall front plane on p, build outwards.
                var center=p+Y*2.3f-normal*.075f;
                B(cast,center,r*length,Y*4.6f,-normal*.15f);
                Stop("B1 / Plant wall",center,
                    P(Mathf.Abs(r.x)*length+Mathf.Abs(normal.x)*.15f,4.6f,
                    Mathf.Abs(r.z)*length+Mathf.Abs(normal.z)*.15f));
                Q(teal,p+Y*.65f+normal*.009f,r*length,Y*1.3f);
                Q(cream,p+Y*1.334f+normal*.007f,r*length,Y*.044f);
                B(iron,p+Y*.131f+normal*.038f,r*(length-.154f),Y*.26f,-normal*.074f);
                for (float i=2.05f;i<length-.15f;i+=2.05f)
                {
                    var v=p+r*(i-length*.5f);
                    Q(iron,v+Y*2.94f+normal*.006f,r*.016f,Y*3.16f);
                    for (int j=0;j<4;++j)
                        Q(iron,v+r*.13f+Y*(1.59f+j*.82f)+normal*.006f,r*.047f,Y*.047f);
                }
            }
            void Entrance(float z)
            {
                // Open permanently for escape and AI routes, with actual return reveals.
                B(cast,9.275f,3.875f,z,.15f,1.45f,2.6f);
                Stop("B1 / Plant lintel",P(9.275f,3.875f,z),P(.15f,1.45f,2.6f));
                B(black,9.35f,3.185f,z,.09f,.066f,2.77f);
                for (int side=-1;side<=1;side+=2)
                {
                    float edge=z+side*1.35f;
                    B(iron,9.36f,1.581f,edge,.14f,3.156f,.099f);
                    B(paint,9.427f,.565f,edge,.018f,1.12f,.093f);
                    for(int i=0;i<4;++i)
                        Q(black,P(9.44f,.14f+i*.241f,edge),Z*.083f+Y*.068f,Y*.112f);
                    B(tin,9.47f,3.174f,edge,.21f,.034f,.122f);
                }
                Sign(P(9.427f,3.619f,z),X,L10n.T("LIF / DOCK", "LIF / DOK"),L10n.T("B1 RETURN", "KEMBALI KE DOK"),2.46f,.679f,mint);
                Q(paint,P(9.52f,.005f,z),X*.079f,Z*2.53f);
                for(int i=-4;i<=4;++i)
                    Q(cream,P(9.741f,.006f,z+i*.26f),X*.18f-Z*.108f,Z*.09f);
            }
            void Shell()
            {
                Batch(floor).Quad(P(21.6f,0,21.75f),X*24.8f,Z*19.5f,true);
                Stop("B1 / Plant load-bearing slab",P(21.6f,-.10f,21.75f),P(24.8f,.20f,19.5f));
                Q(cast,P(21.6f,4.6f,21.75f),X*24.8f,-Z*19.5f);
                Stop("B1 / Plant ceiling",P(21.6f,4.68f,21.75f),P(24.8f,.16f,19.5f));
                Surface(P(21.6f,0,12f), Z,24.8f);
                Surface(P(21.6f,0,31.5f),-Z,24.8f);
                Surface(P(34f,0,21.75f),-X,19.5f);
                Surface(P(9.35f,0,13.975f),X,3.95f);
                Surface(P(9.35f,0,19.25f),X,1.4f);
                Surface(P(9.35f,0,27.025f),X,8.95f);
                Entrance(17.25f); Entrance(21.25f);
                for(int i=0;i<8;++i)
                    Q(iron,P(11.4f+i*2.97f,.002f,21.75f),X*.014f,Z*19.47f);
                for(int i=0;i<6;++i)
                    Q(iron,P(21.63f,.003f,14.32f+i*3.03f),X*24.69f,Z*.014f);
                // Drain slots at the perimeter and the yellow circulation loop.
                for(int side=-1;side<=1;side+=2)
                {
                    float z=21.75f+side*7.98f;
                    for (int bank=0;bank<3;++bank)
                    {
                        float x=12f+bank*9.2f;
                        Q(black,P(x,.006f,z),X*2.035f,Z*.32f);
                        for(int j=0;j<20;++j)
                            Q(iron,P(x+(j-9.5f)*.1f,.011f,z),X*.062f,Z*.286f);
                    }
                    float edge=21.75f+side*6.89f;
                    Q(paint,P(22.8f,.006f,edge),X*15.75f,Z*.078f);
                    float corner=22.8f+side*7.835f;
                    Q(paint,P(corner,.006f,21.75f),X*.079f,Z*13.702f);
                    Q(cream,P(20.91f,.005f,21.75f+side*.92f),X*10.78f,Z*.046f);
                    for(int j=0;j<8;++j)
                        Q(cream,P(16.04f+j*1.36f,.005f,edge+side*.175f),X*.62f,Z*.05f);
                }
                for (float z=17.25f;z<21.5f;z+=4f)
                {
                    for(int step=0;step<3;++step)
                    for (int s=-1;s<=1;s+=2)
                        Q(cream,P(10.86f+.48f*step,.006f,z+.18f*s),X*.123f,Z*.36f+X*(.22f*s));
                }
                // Tubular struts and folded returns make the corridor frame thick
                // enough to read against a moving torch without coplanar decals.
                for (int k=0;k<4;++k)
                {
                    float x=12.45f+6.3f*k;
                    B(iron,x,4.378f,21.75f,.142f,.409f,19.48f);
                    B(tin,x,4.174f,21.75f,.33f,.087f,19.46f);
                }
            }

            void Batten(float x,float z,bool active,bool warm)
            {
                for (int s=-1;s<=1;s+=2)
                {
                    B(iron,x+s*.836f,4.027f,z,.032f,1.075f,.032f);
                    B(iron,x+s*1.007f,3.456f,z,.079f,.18f,.421f);
                }
                B(iron,x,3.507f,z,2.042f,.125f,.378f);
                B(tin,x,3.44f,z,1.99f,.043f,.35f);
                for (int s=-1;s<=1;s+=2)
                    Tube(!active?tin:warm?honey:glass,P(x-.96f,3.383f,z+.082f*s),
                         P(x+.96f,3.383f,z+.082f*s),.035f,8,false);
                for(int i=-3;i<=3;++i) B(black,x+i*.259f,3.334f,z,.012f,.012f,.372f);
                if (!active) return;
                var at=Node(room.visuals,"B1 / plant pool",P(x,3.298f,z));
                var spot=at.gameObject.AddComponent<Light>();
                spot.type=LightType.Spot;spot.shadows=LightShadows.None;
                spot.color=RGB(warm?0xffd29b:0xd3ebeb);
                spot.spotAngle=122f;spot.innerSpotAngle=79f;
                spot.range=8.72f;spot.intensity=warm?21.7f:25.8f;
                at.localRotation=Quaternion.Euler(90,0,0);
            }

            void Lighting()
            {
                Batten(12.28f,19.25f,true,true);
                Batten(20.53f,21.75f,false,false);
                Batten(28.89f,15.33f,true,false);
                Batten(28.89f,28.17f,true,true);
                Batten(12.28f,26.9f,false,true);
                Batten(31.6f,21.75f,false,false);
                // Supply and return headers hang clear of the egress path.
                for (int s=-1;s<=1;s+=2)
                {
                    float z=21.75f+s*8.61f;
                    Tube(teal,P(9.38f,3.84f,z),P(33.96f,3.84f,z),.145f,14,false);
                    Tube(brick,P(9.38f,3.76f,z-s*.38f),P(33.96f,3.76f,z-s*.38f),.10f,12,false);
                    for (int k=0;k<8;++k)
                    {
                        float x=10.53f+k*3.13f;
                        Tube(iron,P(x-.045f,3.84f,z),P(x+.045f,3.84f,z),.181f,12);
                        Tube(tin,P(x-.035f,3.76f,z-s*.38f),P(x+.035f,3.76f,z-s*.38f),.119f,10);
                        B(iron,x,3.614f,z-s*.18f,.169f,.079f,.84f);
                        B(tin,x,4.083f,z-s*.18f,.036f,1.018f,.039f);
                    }
                }
                for(int i=0;i<2;++i)
                {
                    float x=19.69f+i*1.62f;
                    B(iron,x,3.827f,21.75f,1.25f,.47f,19.46f);
                    B(tin,x,3.844f,21.75f,1.193f,.52f,19.43f);
                    for (int j=0;j<12;++j) B(iron,x,3.837f,13.98f+1.43f*j,1.314f,.568f,.064f);
                }
            }

            // Intake cartridges / load side. The blades sit in dark occluded
            // wells behind radial safety cages. They are never nav obstacles.

            // Draw closed rings with round wire and a real stand-off, including
            // radial braces, hub cage, cap screws and captive washers.
            void MeshGuard(Vector3 o,Vector3 r,Vector3 n)
            {
                var core=o+n*.118f;
                for(int k=0;k<7;++k)
                {
                    float length=.089f+.081f*k;
                    Vector3 last=core+r*length;
                    for(int j=1;j<=32;j++)
                    {
                        float angle=j*Mathf.PI/16f;
                        var next=core+(r*Mathf.Cos(angle)+Y*Mathf.Sin(angle))*length;
                        Tube(k==6?tin:iron,last,next,k==6?.012f:.007f,6,false);
                        last=next;
                    }
                }
                for(int j=0;j<8;j++)
                {
                    float theta=(j+.5f)*Mathf.PI*.25f;
                    var rad=r*Mathf.Cos(theta)+Y*Mathf.Sin(theta);
                    var tang=-r*Mathf.Sin(theta)+Y*Mathf.Cos(theta);
                    var boss=o+rad*.621f;
                    Tube(tin,boss+n*.026f,boss+n*.15f,.023f,9);
                    Tube(black,boss+n*.145f,boss+n*.156f,.035f,10);
                    Tube(tin,boss+n*.155f,boss+n*.173f,.021f,6);
                    B(tin,core+n*.013f+rad*.352f,rad*.543f,tang*.024f,-n*.018f);
                }
                Tube(tin,core-n*.015f,core+n*.025f,.104f,16);
                Tube(black,core+n*.024f,core+n*.036f,.076f,16);
                Tube(tin,core+n*.035f,core+n*.043f,.036f,6);
            }
            // Easily removed filter cassettes with quick-release butterfly latches.
            void Clips(Vector3 c,Vector3 n,Vector3 r)
            {
                for(int k=-1;k<=1;k++)
                {
                    var frame=c+r*(k*1.397f);
                    foreach(int j in new[]{-1,1})
                    {
                        var bar=frame+Y*(j*.791f)+n*.055f;
                        B(tin,bar,r*1.289f,Y*.099f,-n*.095f);
                        B(black,bar+n*.053f,r*1.018f,Y*.024f,-n*.016f);
                        foreach(int i in new[]{-1,1})
                        {
                            var bolt=bar+r*(i*.56f);
                            Tube(iron,bolt+n*.039f,bolt+n*.064f,.044f,10);
                            Tube(tin,bolt+n*.062f,bolt+n*.08f,.025f,6);
                            var lip=frame+r*(i*.624f)+Y*(j*.664f)+n*.076f;
                            B(black,lip,r*.114f,Y*.138f,-n*.073f);
                            B(tin,lip+n*.048f,r*.08f,Y*.102f,-n*.04f);
                            B(iron,lip+n*.078f,r*.154f-Y*.032f,Y*.018f+r*.004f,-n*.022f);
                        }
                    }
                }
            }

            void Impeller(Vector3 center,Vector3 normal,int offset)
            {
                Vector3 r=Vector3.Cross(normal,Y);
                Tube(tin,center-normal*.011f,center+normal*.032f,.648f,24);
                Tube(black,center+normal*.027f,center+normal*.047f,.594f,24);
                for (int blade=0;blade<7;++blade)
                {
                    float t=(blade+offset*.29f)*Mathf.PI*2f/7f;
                    var ray=r*Mathf.Cos(t)+Y*Mathf.Sin(t);
                    var tangent=-r*Mathf.Sin(t)+Y*Mathf.Cos(t);
                    var root=center+normal*.053f+ray*.107f;
                    var tip=center+normal*.059f+ray*.495f+tangent*.198f;
                    var point=root+tangent*.139f;
                    Batch(iron).End(root,point,tip);
                    Batch(iron).End(root,tip,tip-tangent*.213f+ray*.04f);
                }
                Tube(teal,center+normal*.052f,center+normal*.084f,.157f,14);
                Tube(iron,center+normal*.072f,center+normal*.109f,.078f,10);
                if(WingDetail.Fine){MeshGuard(center,r,normal);return;}
                // Flat wire annuli, backed by the nickel guard struts.
                for(int j=0;j<24;++j)
                {
                    float t=j*2f*Mathf.PI/24f;
                    var ray=r*Mathf.Cos(t)+Y*Mathf.Sin(t);
                    var along=-r*Mathf.Sin(t)+Y*Mathf.Cos(t);
                    for (int ring=1;ring<4;++ring)
                    {
                        float radius=.142f+ring*.143f;
                        Q(iron,center+normal*.111f+ray*radius,ray*.015f,along*(radius*.254f));
                    }
                    if (j%3==0)
                        Q(tin,center+normal*.119f+ray*.37f,ray*.536f,along*.014f);
                }
            }
            void AirBank(float z,int id)
            {
                Material jacket=(id==0?teal:brick);
                float x=20.5f;
                Stop("B1 / Condenser "+(id+1),P(x,1.32f,z),P(5f,2.64f,3.4f));
                B(cast,x,.134f,z,4.99f,.268f,3.39f);
                B(black,x,.324f,z,4.86f,.174f,3.169f);
                B(iron,x,1.497f,z,4.721f,2.22f,2.964f);
                B(tin,x,2.584f,z,4.793f,.111f,3.019f);
                B(jacket,x,2.44f,z,4.757f,.165f,2.999f);
                for(int s=-1;s<=1;s+=2)
                {
                    float sideZ=z+s*1.488f;
                    var N=Z*s;var R=Vector3.Cross(N,Y);
                    // Tension frame and removable service cassettes.
                    for(int k=-2;k<=2;++k)
                    {
                        float dx=k*1.143f;
                        if (Mathf.Abs(k)==2)
                        {
                            B(tin,x+dx,1.426f,sideZ,.095f,2.072f,.10f);
                            B(paint,x+dx,.60f,sideZ+s*.048f,.10f,.41f,.047f);
                        }
                        Q(paint,P(x+dx,.132f,z+s*1.701f),X*(-s*.095f),Y*.172f+X*(.071f*s));
                    }
                    bool face=(id==0?s<0:s>0);
                    if (WingDetail.Fine)Clips(P(x,1.411f,sideZ),N,R);
                    if (face)
                    {
                        for(int fan=-1;fan<=1;++fan)
                            Impeller(P(x+fan*1.397f,1.411f,sideZ),N,id+fan+1);
                    }
                    else
                    {
                        B(black,x,1.426f,sideZ,4.354f,1.69f,.063f);
                        for(int j=0;j<12;++j)
                        {
                            Vector3 v=P(x,.684f+.129f*j,sideZ)+N*.046f;
                            B(jacket,v,R*4.23f,Y*.093f-N*.043f,-N*.06f-Y*.028f);
                        }
                        for(int k=-1;k<=1;k++)
                            B(tin,x+k*1.393f,1.41f,sideZ+s*.099f,.068f,1.81f,.048f);
                    }
                    Mark(id==0?L10n.T("AHU / SUPPLY", "AHU / BEKALAN"):L10n.T("AHU / RETURN", "AHU / BALIK"),cream,P(x,2.445f,sideZ+s*.02f),R,.113f,2.04f);
                    for(int t=-1;t<=1;t+=2)
                    {
                        B(iron,x+2.346f*t,1.37f,z+s*1.379f,.129f,2.12f,.152f);
                        B(tin,x+2.393f*t,1.371f,z+s*1.379f,.089f,.292f,.085f);
                    }
                    // Painted directions reverse on the far end of each bank.
                    // Large bare AHU numbers could be mistaken for working dials.
                    var end=P(x+s*2.36f,1.444f,z);var normal=X*s;var right=Z*s;
                    B(jacket,end,right*2.45f,Y*1.855f,-normal*.049f);
                    B(black,end+normal*.03f,right*1.537f,Y*.868f,-normal*.034f);
                    Q(cream,end+normal*.051f+Y*.392f,right*1.47f,Y*.021f);
                    Q(paint,end+normal*.051f-Y*.386f,right*1.47f,Y*.021f);
                    bool east=(id==0)==(s<0);
                    string gauge=id==0?L10n.T("GAUGE 01", "TOLOK 01"):L10n.T("GAUGE 03", "TOLOK 03");
                    string panel=id==0?"PANEL A":"PANEL B";
                    Mark(east?gauge+" >":"< "+gauge,glass,end+normal*.055f+Y*.157f,right,.196f,1.40f);
                    Mark(east?panel+" >":"< "+panel,honey,end+normal*.055f-Y*.161f,right,.154f,1.34f);
                    for(int k=-1;k<=1;k+=2)
                    {
                        var socket=end+right*(k*.916f)+normal*.048f;
                        Tube(tin,socket-Y*.701f,socket+Y*.701f,.047f,8,false);
                        for(int y=-1;y<=1;y+=2)
                            Tube(iron,socket+Y*(y*.69f),socket+Y*(y*.757f),.089f,10);
                    }
                }
                for(int i=0;i<2;++i)
                {
                    float dx=i*1.62f+19.69f;
                    B(iron,dx,3.106f,z,1.054f,.955f,1.538f);
                    B(tin,dx,3.121f,z,1.074f,.769f,1.566f);
                    B(black,dx,2.701f,z,1.184f,.06f,1.664f);
                    B(black,dx,3.531f,z,1.184f,.054f,1.664f);
                }
            }
            void Storage()
            {
                // Paired vertical buffer vessels over a common skid. A central
                // ribbed spine fills the gap, sealing the line-of-sight proxy.
                const float x=27.7f,z=21.75f;
                Stop("B1 / Buffer skid",P(x,1.56f,z),P(3.4f,3.12f,4.7f));
                B(cast,x,.144f,z,3.397f,.288f,4.695f);
                B(iron,x,1.654f,z,2.379f,2.954f,.482f);
                for (int k=-1;k<=1;k+=2)
                {
                    var center=P(x,0,z+k*1.144f);
                    for(int i=0;i<2;++i)
                    {
                        float sign=(i==0?-1f:1f);
                        B(black,x+sign*.8f,.393f,center.z,.322f,.238f,1.745f);
                    }
                    Tube(iron,center+Y*.40f,center+Y*.63f,1.008f,22);
                    Tube(teal,center+Y*.556f,center+Y*2.774f,1.044f,24);
                    for(int y=0;y<3;++y)
                    {
                        float h=.661f+y*.998f;
                        Tube(tin,center+Y*h,center+Y*(h+.085f),1.065f,24);
                    }
                    Tube(iron,center+Y*2.756f,center+Y*2.914f,.94f,22);
                    Tube(tin,center+Y*2.891f,center+Y*2.983f,.749f,22);
                    Tube(black,center+Y*2.936f,center+Y*3.038f,.504f,18);
                    Tube(brick,center+Y*3.006f,center+Y*3.79f,.119f,12,false);
                    for (int side=-1;side<=1;side+=2)
                    {
                        var n=X*side;
                        var pipe=center+n*1.24f;
                        Tube(brick,pipe+Y*.299f,pipe+Y*2.712f,.104f,12);
                        for (int j=0;j<3;++j)
                        {
                            var stem=pipe+Y*(.58f+j*.889f);
                            Tube(iron,stem,stem+Y*.073f,.144f,12);
                            Tube(tin,stem+Y*.087f,stem+Y*.133f,.131f,12);
                        }
                        Tube(brick,pipe+Y*2.649f,center+n*.76f+Y*2.649f,.105f,10);
                        Tube(iron,pipe+Y*1.36f,pipe+n*.133f+Y*1.36f,.097f,10);
                        Tube(teal,pipe+n*.126f+Y*1.36f,pipe+n*.182f+Y*1.36f,.15f,12);
                        B(iron,x+side*1.52f,.607f,center.z,.117f,1f,1.823f);
                        B(paint,x+side*1.54f,1.132f,center.z,.135f,.092f,1.868f);
                    }
                }
                Tube(brick,P(x,3.738f,13.5f),P(x,3.738f,30f),.106f,12,false);
                for (int j=0;j<2;++j)
                {
                    var n=j==0?-X:X;
                    var c=P(x,1.89f,z)+n*1.252f;
                    B(iron,c-n*.061f,Vector3.Cross(n,Y)*.352f,Y*.461f,-n*.122f);
                    Sign(c,n,j==0?L10n.T("GAUGE 02", "TOLOK 02"):L10n.T("LIF / DOCK", "LIF / DOK"),L10n.T("< FAR SIDE >", "< SEBERANG >"),1.54f,.715f,j==0?honey:mint);
                }
            }

            // Service-side dressing stays inside the existing buffer skid footprint.
            // These are static instruments, deliberately separate from working Gauge/Press.
            void Bolt(Vector3 at,Vector3 n,float radius)
            {
                Tube(black,at-n*.001f,at+n*.005f,radius*1.45f,8);
                Tube(tin,at+n*.004f,at+n*.016f,radius,6);
                Q(iron,at+n*.0166f,Vector3.Cross(n,Y)*radius*1.51f,Y*radius*.39f);
            }
            void Bracket(Vector3 c,Vector3 n,Vector3 r,float width,float height)
            {
                B(iron,c,r*width,Y*height,-n*.06f);
                B(tin,c+n*.032f,r*(width-.023f),Y*(height-.027f),-n*.022f);
                for(int j=-1;j<=1;j+=2)
                for(int k=-1;k<=1;k+=2)
                    Bolt(c+n*.049f+r*(j*(width*.5f-.029f))+Y*(k*(height*.5f-.027f)),n,.012f);
            }
            // Opaque ring sections form continuous swept elbows. Every face uses
            // its actual four corners where an elbow's outside arcs lengthen.
            void SweptTube(Material finish,Vector3[] route,float radius,int faces,Vector3 side)
            {
                var sheet=Batch(finish);
                var prior=new Vector3[faces];
                var thisRing=new Vector3[faces];
                for(int i=0;i<route.Length;++i)
                {
                    var axis=(route[Mathf.Min(i+1,route.Length-1)]-route[Mathf.Max(0,i-1)]).normalized;
                    var a=(side-axis*Vector3.Dot(side,axis)).normalized*radius;
                    var b=Vector3.Cross(axis,a);
                    for(int j=0;j<faces;++j)
                    {
                        float th=j*2*Mathf.PI/faces;
                        thisRing[j]=route[i]+a*Mathf.Cos(th)+b*Mathf.Sin(th);
                    }
                    if(i>0)
                    for(int j=0;j<faces;++j)
                    {
                        int k=(j+1)%faces;
                        sheet.Panel(prior[j],prior[k],thisRing[k],thisRing[j]);
                    }
                    var next=prior;prior=thisRing;thisRing=next;
                }
            }
            void Collar(Vector3 pos,Vector3 axis,float neck,float flange)
            {
                Tube(black,pos-axis*.047f,pos+axis*.047f,neck,12,false);
                Tube(iron,pos-axis*.041f,pos-axis*.013f,flange,16);
                Tube(tin,pos+axis*.015f,pos+axis*.044f,flange,16);
                var u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?X:Y).normalized;
                var v=Vector3.Cross(axis,u);
                int screws=flange>.105f?6:4;
                for(int j=0;j<screws;++j)
                {
                    float a=j*(2f*Mathf.PI/screws);
                    var at=pos+(u*Mathf.Cos(a)+v*Mathf.Sin(a))*flange*.84f;
                    Tube(iron,at-axis*.05f,at+axis*.057f,flange*.101f,6);
                }
            }
            void Weld(Vector3 c,float radius)
            {
                const int Seg=24;
                var rim=new Vector3[Seg+1];
                for(int j=0;j<=Seg;++j)
                {
                    float t=j*(2*Mathf.PI/Seg);
                    rim[j]=c+P(Mathf.Sin(t)*radius,.0017f*Mathf.Sin(t*11),Mathf.Cos(t)*radius);
                }
                for(int j=0;j<Seg;++j)
                    Tube(tin,rim[j],rim[j+1],.0081f+.0014f*Mathf.Cos(j*3.41f),5,false);
            }
            void Handwheel(Vector3 c,Vector3 n,Vector3 r,float phase)
            {
                // Long stem, exposed stem nut, raised four-spoke handwheel.
                Tube(iron,c-n*.066f,c+n*.067f,.048f,10);
                Tube(tin,c+n*.061f,c+n*.079f,.029f,6);
                const int Seg=24;
                for(int j=0;j<Seg;++j)
                {
                    float a=j*(2*Mathf.PI/Seg),b=(j+1)*(2*Mathf.PI/Seg);
                    var p=c+(r*Mathf.Cos(a)+Y*Mathf.Sin(a))*.109f;
                    var q=c+(r*Mathf.Cos(b)+Y*Mathf.Sin(b))*.109f;
                    Tube(brick,p+n*.067f,q+n*.067f,.015f,6,false);
                }
                for(int j=0;j<4;++j)
                {
                    float t=j*Mathf.PI*.5f+phase;
                    var d=r*Mathf.Cos(t)+Y*Mathf.Sin(t);
                    var f=-r*Mathf.Sin(t)+Y*Mathf.Cos(t);
                    B(iron,c+d*.064f+n*.067f,d*.073f,f*.021f,-n*.023f);
                }
                Tube(tin,c+n*.077f,c+n*.091f,.024f,6);
            }
            void SightTube(Vector3 c,Vector3 n,Vector3 r,bool dirty)
            {
                Bracket(c,n,r,.316f,.87f);
                B(black,c+n*.056f,r*.124f,Y*.648f,-n*.037f);
                // Deliberately use an opaque, polished meter: no alpha sorting
                // or shader changes around the working pressure stations.
                var up=c+n*.087f;
                float fluid=dirty?.156f:.238f;
                Tube(tin,up-Y*.317f,up+Y*.321f,.032f,10,false);
                Tube(teal,up-Y*.273f+n*.009f,up+Y*fluid+n*.009f,.026f,10,false);
                Q(cream,up+n*.037f+r*.011f-Y*.093f,r*.0038f,Y*.347f);
                for(int j=-1;j<=1;j+=2)
                {
                    var valve=up+j*Y*.328f;
                    Tube(iron,valve-Y*.049f,valve+Y*.049f,.057f,12);
                    Tube(tin,valve-Y*.029f,valve+Y*.029f,.060f,8);
                    Tube(brick,valve-n*.048f,valve+n*.043f,.027f,10);
                }
                for(int j=0;j<=8;++j)
                {
                    bool major=j%4==0;
                    Q(iron,c+n*.045f+r*.083f+Y*(j*.067f-.268f),r*(major?.061f:.043f),Y*(major?.010f:.006f));
                }
                Mark(L10n.T("LEVEL", "PARAS"),iron,c+n*.046f+Y*.385f,r,.038f,.162f);
            }
            void PlantDress()
            {
                // Existing skid: x 26..29.4, z 19.4..24.1; preserve the collider,
                // dark task silhouettes and every interaction socket.
                const float x=27.7f,z=21.75f;
                for(int rack=-1;rack<=1;rack+=2)
                {
                    var baseAt=P(x,0,z+rack*1.144f);
                    Weld(baseAt+Y*1.35f,1.045f);
                    Weld(baseAt+Y*2.43f,1.045f);
                    Collar(baseAt+Y*3.15f,Y,.125f,.157f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var n=X*side;var r=Z*side;
                        // Offset from the return riser so the serial reads from the aisle.
                        // The deep welded neck extends into the curved shell.
                        var hatch=baseAt+n*.958f+r*(side*rack*.362f)+Y*1.462f;
                        Tube(black,hatch-n*.205f,hatch+n*.075f,.337f,22);
                        Tube(iron,hatch+n*.071f,hatch+n*.108f,.311f,22);
                        Tube(tin,hatch+n*.105f,hatch+n*.123f,.274f,22);
                        Tube(teal,hatch+n*.120f,hatch+n*.142f,.246f,22);
                        for(int j=0;j<10;++j)
                        {
                            float th=(j+.5f)*Mathf.PI/5f;
                            var fastener=hatch+n*.112f+(r*Mathf.Sin(th)+Y*Mathf.Cos(th))*.285f;
                            Bolt(fastener,n,.016f);
                        }
                        // Service serial and two retaining cheeks stay dull; the
                        // bright yellow puzzle wayfinding remains a separate system.
                        var badge=hatch+n*.145f+Y*.029f;
                        Q(black,badge,r*.382f,Y*.129f);
                        Q(tin,badge+n*.004f-Y*.048f,r*.347f,Y*.009f);
                        Mark(rack<0?L10n.T("BUFFER / IN", "MASUK"):L10n.T("BUFFER / OUT", "KELUAR"),cream,badge+n*.006f,r,.041f,.33f);
                        B(iron,hatch+n*.151f-Y*.153f,r*.151f,Y*.041f,-n*.039f);
                        for(int j=-1;j<=1;j+=2)
                        {
                            var clamp=hatch+n*.106f+r*(j*.19f)-Y*.195f;
                            B(iron,clamp,r*.046f,Y*.108f,-n*.099f);
                            Bolt(clamp+n*.052f,n,.011f);
                        }
                        var sight=baseAt+n*.877f+r*(side*rack*.59f)+Y*2.168f;
                        SightTube(sight,n,r,rack<0);
                        var p=baseAt+n*1.24f+Y*.903f;
                        Collar(p,Y,.101f,.143f);
                        var valve=baseAt+n*1.278f+Y*.865f-r*.301f;
                        // Cross-over spindle is fixed to the real return pipe.
                        var cross=baseAt+n*1.229f+Y*.865f;
                        SweptTube(iron,new[]{cross,cross-r*.118f,cross-r*.181f,
                            cross-r*.222f+n*.016f,cross-r*.247f+n*.050f,
                            cross-r*.292f+n*.053f},.044f,10,n);
                        Collar(cross-r*.169f,r,.045f,.078f);
                        Tube(iron,valve-n*.023f,valve+n*.045f,.071f,12);
                        Handwheel(valve,n,r,(rack+side)*.452f);
                        var a=baseAt+n*1.244f+Y*.51f;
                        var b=baseAt+n*1.423f+Y*.67f-r*.418f;
                        var route=new[]{
                            a, a+Y*.089f, a+Y*.132f-r*.028f,
                            a+Y*.151f-r*.077f, a+Y*.156f-r*.235f,
                            b+r*.095f, b+r*.046f+Y*.019f,b+Y*.076f,
                            b+Y*.143f
                        };
                        SweptTube(tin,route,.029f,9,n);
                        Collar(b+Y*.121f,Y,.035f,.057f);
                        Collar(a+Y*.048f,Y,.033f,.051f);
                        Tube(iron,b+Y*.126f,b+Y*.209f,.055f,12);
                        B(iron,b+n*.007f+Y*.206f,r*.178f,Y*.112f,-n*.082f);
                        Bolt(b+n*.054f+Y*.227f-r*.058f,n,.011f);
                        Bolt(b+n*.054f+Y*.227f+r*.058f,n,.011f);
                        Q(teal,b+n*.051f+Y*.193f,r*.118f,Y*.038f);
                        // Insulated probe trunk at the shoulder, with cap insert,
                        // clipped route and compression unions at both ends.
                        var high=baseAt+n*.221f+Y*3.021f;
                        SweptTube(brick,new[]{
                            high,high+n*.28f,high+n*.343f-Y*.01f,
                            high+n*.39f-Y*.049f,high+n*.416f-Y*.111f,
                            high+n*.425f-Y*.318f,high+n*.462f-Y*.371f,
                            high+n*.546f-Y*.389f,high+n*.937f-Y*.389f
                        },.054f,12,r);
                        Collar(high+n*.147f,n,.057f,.092f);
                        Collar(high+n*.80f-Y*.389f,n,.056f,.093f);
                    }
                }
                // Two vertically separated corrugated sleeves bridge each air
                // bank to the existing ductwork. Backplates, hanging cleats
                // and fasteners occupy the existing overhead envelope only.
                for(int bank=0;bank<2;++bank)
                {
                    float az=bank==0?18f:25.5f;
                    for(int j=0;j<2;++j)
                    {
                        float px=19.69f+j*1.62f;
                        for(int side=-1;side<=1;side+=2)
                        {
                            var n=Z*side;var r=-X*side;
                            var c=P(px,3.28f,az);
                            B(tin,c+n*.812f,r*.973f,Y*.459f,-n*.056f);
                            B(black,c+n*.845f,r*.878f,Y*.387f,-n*.04f);
                            // Transverse steel ribs are on the canvas, never
                            // floating coplanar above the enclosure.
                            B(iron,c+n*.919f,r*.889f,Y*.35f,-n*.12f);
                            for(int k=0;k<6;++k)
                                B(black,c+n*(.87f+k*.024f),r*.902f,Y*.367f,-n*.01f);
                            B(tin,c+n*.997f,r*.940f,Y*.411f,-n*.038f);
                            B(iron,c+n*1.15f+Y*.101f,r*.863f,Y*.372f,-n*.294f-Y*.123f);
                            B(tin,c+n*1.30f+Y*.165f,r*.868f,Y*.431f,-n*.034f);
                            for(int k=-1;k<=1;k+=2)
                            {
                                var joint=c+n*1.025f+r*(k*.422f);
                                for(int y=-1;y<=1;y+=2)
                                    Bolt(joint+Y*(y*.16f),n,.015f);
                                B(iron,c+n*1.454f+r*(k*.329f)+Y*.673f,r*.035f,Y*.69f,-n*.035f);
                                B(iron,c+n*1.454f+r*(k*.329f)+Y*.815f,r*.071f,Y*.055f,-n*.165f);
                            }
                            B(tin,c+n*1.451f+Y*.326f,r*.89f,Y*.037f,-n*.104f);
                            var mark=c+n*1.322f+Y*.171f;
                            Q(black,mark,r*.379f,Y*.105f);
                            Mark(j==0?L10n.T("OUT / AIR", "KELUAR"):L10n.T("IN / AIR", "MASUK"),cream,mark+n*.003f,r,.048f,.327f);
                        }
                    }
                }
            }
            void Pilot(int index, Vector3 c,Vector3 n,Vector3 r)
            {
                B(black,c-n*.014f,r*.309f,Y*.089f,-n*.026f);
                var lens=new Sheet();
                lens.Quad(c+n*.003f,r*.265f,Y*.053f);
                room.pilots[index]=lens.Commit(room,room.visuals,"Pilot / "+index,honey,c);
            }
            void InspectionBoard()
            {
                var c=Sockets[0];
                // A real clip, rail, cream card, rivets and three rearrangeable
                // number tabs. The player can read the same order as the HUD.
                Stop("Plant / shift clipboard",c-Y*.282f-X*.226f,P(.356f,2.196f,.98f));
                B(iron,c-X*.251f,Z*.98f,Y*1.479f,-X*.266f);
                B(brick,c-X*.116f,Z*.891f,Y*1.375f,-X*.09f);
                B(cream,c-X*.064f,Z*.727f,Y*1.003f,-X*.027f);
                for(int i=-1;i<=1;i+=2)
                {
                    Tube(tin,c+Z*(i*.386f)-Y*.578f-X*.072f,c+Z*(i*.386f)-Y*.578f-X*.043f,.023f,8);
                    Tube(tin,c+Z*(i*.386f)+Y*.578f-X*.072f,c+Z*(i*.386f)+Y*.578f-X*.043f,.023f,8);
                    B(tin,c+Z*(i*.363f)-Y*.163f-X*.054f,Z*.027f,Y*.605f,-X*.052f);
                }
                B(black,c+Y*.484f-X*.043f,Z*.374f,Y*.113f,-X*.055f);
                B(tin,c+Y*.465f-X*.029f,Z*.296f,Y*.072f,-X*.043f);
                Mark(L10n.T("PLANT B1", "LOJI B1"),iron,c+Y*.332f-X*.045f,Z,.078f,.636f);
                Mark(L10n.T("INSPECT IN ORDER", "IKUT URUTAN"),brick,c+Y*.217f-X*.045f,Z,.046f,.634f);
                Q(teal,c+Y*.144f-X*.044f,Z*.592f,Y*.011f);
                for (int slot=0;slot<3;++slot)
                {
                    B(black,c+Z*((slot-1)*.147f)+Y*.006f-X*.042f,Z*.132f,Y*.187f,-X*.023f);
                    var glyph=new Sheet();
                    Letter(glyph,(slot+1).ToString(),c-X*.025f+Y*.007f,Z,.113f,.091f);
                    room.numbers[slot]=glyph.Commit(room,room.visuals,"Dial card "+(slot+1),honey,Vector3.zero).transform;
                }
                Mark(L10n.T("2 GUARDS", "2 PENGAWAL"),teal,c-Y*.191f-X*.045f,Z,.064f,.627f);
                Mark(L10n.T("HOLD E / 5S", "TAHAN E / 5S"),iron,c-Y*.31f-X*.045f,Z,.054f,.606f);
                for(int k=-1;k<=1;k+=2)
                    Q(iron,c-Y*.397f-X*.044f+Z*(k*.16f),Z*.236f,Y*.009f);
                Pilot(0,c+Y*.595f-X*.036f,X,Z);
                // Post lies entirely on the median between the two clear doors.
                B(iron,c-X*.252f-Y*1.005f,Z*.591f,Y*.74f,-X*.177f);
                B(black,c-X*.255f-Y*1.286f,Z*.744f,Y*.171f,-X*.297f);
                B(iron,c+Y*1.077f-X*.279f,Z*.612f,Y*.205f,-X*.27f);
                Sign(c+Y*1.087f-X*.109f,X,L10n.T("CLIPBOARD", "PAPAN KLIP"),"B1 / LOG",1.248f,.532f,honey);
                // Double-sided blade visible in profile when entering either door.
                var blade=c+X*.223f+Y*1.602f;
                B(iron,blade,X*1.294f,Y*.312f,Z*.074f);
                for(int side=-1;side<=1;side+=2)
                {
                    var front=blade+Z*(.041f*side);
                    Q(black,front,-X*(side*1.24f),Y*.276f);
                    Mark(L10n.T("CLIPBOARD", "PAPAN KLIP"),glass,front+Z*(side*.005f),-X*side,.151f,1.147f);
                }
            }
            void Cabinet(int index,string title,string hint,Material color)
            {
                var c=Sockets[index];
                var n=Facings[index];
                var r=Vector3.Cross(n,Y);
                Stop("Plant / "+title,c-Y*.324f-n*.413f,
                     index==2?P(.702f,2.112f,1.555f):P(1.555f,2.112f,.702f));
                B(black,c-Y*1.272f-n*.391f,r*1.543f,Y*.211f,-n*.662f);
                B(iron,c-Y*.311f-n*.413f,r*1.443f,Y*1.866f,-n*.623f);
                B(color,c-Y*.296f-n*.102f,r*1.342f,Y*1.747f,-n*.079f);
                B(tin,c+Y*.645f-n*.394f,r*1.542f,Y*.119f,-n*.687f);
                B(black,c+Y*.606f-n*.39f,r*1.486f,Y*.076f,-n*.667f);
                for(int k=-1;k<=1;k+=2)
                {
                    for(int j=0;j<3;++j)
                    {
                        var bolt=c+r*(k*.609f)+Y*(.519f-j*.783f);
                        Tube(tin,bolt-n*.076f,bolt-n*.041f,.023f,8);
                    }
                    var pipe=c+r*(k*.548f)-n*.53f;
                    Tube(iron,pipe+Y*.686f,pipe+Y*3.213f,.067f,10,false);
                    Tube(tin,pipe+Y*1.797f,pipe+Y*1.88f,.091f,10);
                    Tube(tin,pipe+Y*.691f,pipe+Y*.771f,.097f,10);
                }
                for (int j=0;j<5;++j)
                {
                    var slot=c-Y*(.786f+j*.065f);
                    Q(black,slot-n*.055f,r*.764f,Y*.037f);
                    Q(iron,slot+Y*.024f-n*.046f,r*.801f,Y*.023f-n*.012f);
                }
                Q(black,c-n*.048f-Y*.651f,r*1.172f,Y*.112f);
                Mark("G S / 1989",cream,c-n*.044f-Y*.652f,r,.058f,.881f);
                Pilot(index,c+Y*.498f-n*.031f,n,r);
                Sign(c+Y*1.193f-n*.165f,n,index>=1 && index<=3 ? L10n.T(title, "TOLOK 0"+index) : title,hint,2.078f,.74f,honey);
                for(int k=-1;k<=1;k+=2)
                    B(iron,c+Y*1.227f-n*.357f+r*(k*.55f),r*.061f,Y*.107f,-n*.386f);
                // Station stripe and apron are not colliders, so reaching from
                // an angle cannot snag the player or the ghost on a painted line.
                Q(paint,c-Y*1.373f+n*.139f,r*1.47f,-n*.043f);
                for (int j=0;j<6;++j)
                    Q(cream,c-Y*1.373f+n*.266f+r*((j-2.5f)*.236f),r*.082f,-n*.124f+r*.088f);
            }
            void Gauge(int i)
            {
                int id=i+1;
                Cabinet(id,"GAUGE 0"+id,L10n.T("INSPECT / E", "SEMAK / E"),teal);
                var c=Sockets[id];var n=Facings[id];var r=Vector3.Cross(n,Y);
                Tube(iron,c-n*.08f,c-n*.042f,.402f,32);
                Tube(tin,c-n*.046f,c-n*.032f,.375f,32);
                Tube(black,c-n*.036f,c-n*.027f,.34f,32);
                Tube(cream,c-n*.032f,c-n*.023f,.321f,32);
                for (int k=0;k<=24;++k)
                {
                    float angle=(k-12)*Mathf.PI/18;
                    var ray=Y*Mathf.Cos(angle)+r*Mathf.Sin(angle);
                    var along=r*Mathf.Cos(angle)-Y*Mathf.Sin(angle);
                    bool large=(k%4)==0;
                    Q(k<3 || k>21?brick:black,c+ray*(large?.265f:.279f)-n*.019f,
                       along*(large?.018f:.009f),ray*(large?.076f:.037f));
                }
                Mark("G / 0"+id,iron,c-Y*.159f-n*.019f,r,.047f,.241f);
                var pointer=new Sheet();
                pointer.Quad(c+Y*.094f-n*.014f,r*.022f,Y*.339f);
                room.needles[i]=pointer.Commit(room,room.visuals,"Inspection needle 0"+id,brick,c).transform;
                Tube(iron,c-n*.021f,c-n*.008f,.045f,12);
                Tube(tin,c-n*.011f,c-n*.004f,.022f,12);
                for(int k=-1;k<=1;k+=2)
                    Q(cream,c+r*(k*.491f)-n*.052f,r*.035f,Y*.567f);
                Mark(L10n.T("CHECK", "SEMAK"),cream,c-n*.048f-Y*.488f,r,.078f,.717f);
            }
            void Press(int i)
            {
                int id=i+4;
                Cabinet(id,i==0?"PANEL A":"PANEL B",L10n.T("HOLD E TOGETHER / 5S", "TAHAN E SERENTAK / 5S"),brick);
                var c=Sockets[id];var n=Facings[id];var r=Vector3.Cross(n,Y);
                B(black,c-n*.066f,r*.922f,Y*.685f,-n*.054f);
                for(int k=-1;k<=1;k+=2)
                {
                    B(tin,c+r*(k*.445f)-n*.056f,r*.061f,Y*.783f,-n*.071f);
                    B(iron,c+r*(k*.348f)-n*.04f,r*.061f,Y*.578f,-n*.028f);
                }
                // Travel through the return box; the front face remains safely
                // ahead of the inner bed throughout the entire switch stroke.
                var push=new Sheet();
                Box(push,c-n*.018f,r*.615f,Y*.422f,-n*.032f);
                room.pushPads[i]=push.Commit(room,room.visuals,"Counterweighted plate "+(i==0?"A":"B"),paint,Vector3.zero).transform;
                // Lettering travels with the actual pad, not with the casing.
                var print=new Sheet();
                Letter(print,i==0?"A":"B",c+n*.001f,r,.262f,.323f);
                print.Commit(room,room.pushPads[i],"Pair mark",black,Vector3.zero);
                var start=c-Y*.483f-n*.038f-r*.426f;
                Q(black,c-Y*.483f-n*.048f,r*.915f,Y*.124f);
                var meter=new Sheet();
                meter.Quad(start+r*.426f,r*.852f,Y*.077f);
                room.columns[i]=meter.Commit(room,room.visuals,"Shared progress "+(i+1),honey,start);
                room.progressBars[i]=room.columns[i].transform;
            }
        }
    }
}

