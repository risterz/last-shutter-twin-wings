// BM world art: selected locally before scene load. Asset IDs stay stable.
// GALERI SERI | closing shift, 02:17
// A one-shot piece of the mall, not a cutscene. No listener, Update, input,
// colliders, player writes, mission state, saved flags or time-scale changes.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace LastShutter
{
    public sealed class ClosingShift : IDisposable
    {
        public const float Duration=8.50f;
        const float Travel=1.76f;
        const int Rate=24000, MotorFrames=66000, PaFrames=204000;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static Color32 Tone(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        readonly List<Object> owned=new List<Object>(16);
        readonly List<Transform> laths=new List<Transform>(24);
        Transform root, curtain, back, plate, left, right;
        Vector3 rest, backSize, backPlace;
        AudioSource pa, motor;
        Material closing, guide, naik;
        Color naikOriginal;
        Light amber, wash;
        bool begun, finished, disposed, startedAudio, suspended;
        double elapsed;

        public bool Active => begun && !finished && !disposed;
        public float Seconds => (float)elapsed;
        public float GateHeight { get; private set; }
        public float WestLight { get; private set; }
        public string Caption => Active ? Subtitle(Seconds) : string.Empty;

        ClosingShift() {}
        static GameObject Node(Transform parent,string name)
        {
            var g=new GameObject(name){layer=8};
            g.transform.SetParent(parent,false);
            return g;
        }
        T Keep<T>(T item) where T:Object {owned.Add(item);return item;}

        public static ClosingShift Build(Transform parent)
        {
            if(!parent) throw new ArgumentNullException(nameof(parent));
            var s=new ClosingShift();
            try
            {
                s.root=Node(parent,"G04 | Closing shift").transform;
                s.Bind(parent);
                new Joinery(s).Build();
                s.amber=s.Lamp("02:17 | closing relay",V(-.26f,2.606f,.02f),0xffb46b,4.3f);
                s.wash=s.Lamp("West UP | comb wash",V(-5f,2.60f,20.34f),0xe3eee0,4.8f);
                s.pa=s.Output("PA | final call",V(0f,2.63f,.22f),false);
                s.motor=s.Output("G-04 | roller drive",V(0f,1.37f,-11.73f),true);
                s.LoadAudio();
                // The original gate stays closed on the title screen. Only
                // Begin on a new run pulls the visible laths into the hood.
                s.Illuminate(0f,0f);
                return s;
            }
            catch { s.Dispose(); throw; }
        }

        void Bind(Transform parent)
        {
            curtain=parent.Find("Pharmacy | interactive set/South exit | shutter 04/Roller curtain");
            if(!curtain) throw new InvalidOperationException("Build the G-04 roller before the opening.");
            rest=curtain.localPosition;
            back=curtain.Find("Roller backing");
            if(!back) throw new InvalidOperationException("Missing G-04 backing.");
            backSize=back.localScale;
            backPlace=back.localPosition;
            for(int i=0;i<curtain.childCount;++i)
            {
                Transform part=curtain.GetChild(i);
                if(part.name=="Folded lath") laths.Add(part);
            }
            // The existing west rail paint is unique to the ascending flight;
            // the east tread train, support and Powered state are untouched.
            var pair=parent.GetComponentInChildren<Escalator>(true);
            if(pair)
            {
                foreach(var r in pair.GetComponentsInChildren<MeshRenderer>(true))
                    if(r.name=="Naik / L2" && r.sharedMaterial)
                    {
                        naik=r.sharedMaterial;
                        naikOriginal=naik.GetColor("_EmissionColor");
                        break;
                    }
            }
        }

        Light Lamp(string name,Vector3 p,int hex,float range)
        {
            var l=Node(root,name).AddComponent<Light>();
            l.enabled=false;
            l.transform.localPosition=p;
            l.transform.localRotation=Quaternion.Euler(90f,0f,0f);
            l.type=LightType.Spot;
            l.color=Tone(hex);
            l.range=range; l.spotAngle=114f; l.innerSpotAngle=65f;
            l.shadows=LightShadows.None;
            return l;
        }

        AudioSource Output(string label,Vector3 p,bool spatial)
        {
            var source=Node(root,label).AddComponent<AudioSource>();
            source.transform.localPosition=p;
            source.playOnAwake=false;
            source.loop=false;
            source.dopplerLevel=0f;
            source.volume=spatial?.78f:.74f;
            source.priority=spatial?41:26;
            if(spatial)
            {
                source.spatialBlend=.80f;
                source.rolloffMode=AudioRolloffMode.Linear;
                source.minDistance=4.5f; source.maxDistance=21f;
            }
            return source;
        }

        AudioClip Decode(BinaryReader rd,int frames,string title)
        {
            byte[] bytes=rd.ReadBytes(frames*2);
            if(bytes.Length!=frames*2) throw new EndOfStreamException("Incomplete G-04 recording.");
            var samples=new float[frames];
            for(int i=0;i<frames;i++)
                samples[i]=unchecked((short)(bytes[2*i]|(bytes[2*i+1]<<8)))*(1f/32768f);
            var clip=Keep(AudioClip.Create(title,frames,1,Rate,false));
            if(!clip || !clip.SetData(samples,0)) throw new InvalidDataException("G-04 PCM could not be loaded.");
            return clip;
        }

        void LoadAudio()
        {
            try
            {
                using var file=PacketIO.OpenPacket(L10n.T("ClosingShift.bytes", "ClosingShiftBM.bytes"));
                if(file.Length<128 || file.Length>600000) throw new InvalidDataException("Unexpected G-04 clip size.");
                using var stream=new GZipStream(file,CompressionMode.Decompress);
                using var rd=new BinaryReader(stream);
                if(rd.ReadUInt32()!=0x41343047 || rd.ReadInt32()!=Rate ||
                   rd.ReadInt32()!=MotorFrames || rd.ReadInt32()!=PaFrames)
                    throw new InvalidDataException("Unknown G-04 recording.");
                var gate=Decode(rd,MotorFrames,"G-04 | slats and drop bolts");
                var call=Decode(rd,PaFrames,"Galeri Seri | last call");
                if(stream.ReadByte()!=-1) throw new InvalidDataException("Trailing G-04 data.");
                motor.clip=gate;
                pa.clip=call;
            }
            catch(Exception ex) when(ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
            {
                // Damage to this optional sound must not strand a player on
                // the title screen. The visual opening and captions still run.
                Debug.LogWarning("Opening audio unavailable: "+ex.Message);
            }
        }

        static float Ease(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.Clamp01((t-a)/(b-a)));
        static string Subtitle(float t)
        {
            if(t<1.94f) return L10n.T("[The south shutter rolls down behind you.]", "[Pintu gulung selatan turun di belakang anda.]");
            if(t<2.86f) return L10n.T("[Bolts lock. The PA chimes.]", "[Selak terkunci. Loceng pengumuman berbunyi.]");
            if(t<(L10n.BM ? 3.97f : 4.07f)) return L10n.T("PA   /   Attention, please.", "PA   /   Perhatian.");
            if(t<5.68f) return L10n.T("PA   /   The mall is now closed.", "PA   /   Premis kini ditutup.");
            if(t<6.46f) return L10n.T("PA   /   Please use...", "PA   /   Sila guna...");
            if(t<7.05f) return L10n.T("[The announcement cuts out.]", "[Pengumuman tiba-tiba terputus.]");
            return L10n.T("WEST UP   /   NAIK   •   Follow the lights to Level 2.", "ESKALATOR BARAT   /   Ikut lampu ke Aras 2.");
        }

        public void Begin()
        {
            if(disposed || begun || finished) return;
            begun=true;
            SetHeight(Travel);
            Illuminate(0f,.80f);
        }

        void SetHeight(float value)
        {
            GateHeight=value;
            curtain.localPosition=rest+Y*value;
            // Hide each lath only once inside the fixed valance, including
            // the backing. Moving a full-height solid would poke through it.
            back.localScale=backSize-Y*value;
            back.localPosition=backPlace-Y*(.5f*value);
            foreach(var part in laths)
            {
                bool visible=part.localPosition.y+value<2.556f;
                if(part.gameObject.activeSelf!=visible) part.gameObject.SetActive(visible);
            }
        }

        void Illuminate(float west,float warning)
        {
            WestLight=west;
            if(naik) naik.SetColor("_EmissionColor",naikOriginal*(.07f+.93f*west));
            guide.SetColor("_EmissionColor",new Color(.19f,.75f,.49f)*west);
            closing.SetColor("_EmissionColor",new Color(1.53f,.63f,.17f)*warning);
            amber.enabled=warning>.001f;
            wash.enabled=west>.001f;
            amber.intensity=warning*6.75f;
            wash.intensity=west*6.2f;
        }

        void Sound(bool muted,bool pause)
        {
            if(motor.mute!=(muted||pause)) motor.mute=muted||pause;
            if(pa.mute!=(muted||pause)) pa.mute=muted||pause;
            if(!startedAudio)
            {
                if(pause) return;
                startedAudio=true;
                if(motor.clip) motor.Play();
                if(pa.clip) pa.Play();
            }
            if(suspended==pause) return;
            suspended=pause;
            if(pause) { motor.Pause(); pa.Pause(); }
            else { motor.UnPause(); pa.UnPause(); }
        }

        public void Tick(float dt,bool muted,bool paused,bool reducedMotion)
        {
            if(!Active) return;
            Sound(muted,paused);
            if(paused || !(dt>0f)) return;
            elapsed+=dt;
            if(elapsed>=Duration) { Finish(); return; }
            float t=Seconds;
            if(t-dt<2.33f || GateHeight>0f)
            {
                float drop=Travel*(1f-Ease(t,.14f,2.04f));
                float rebound=reducedMotion?0f:.016f*(Ease(t,2.04f,2.092f)-Ease(t,2.092f,2.175f));
                SetHeight(drop+rebound);
                float click=Ease(t,2.015f,2.16f)-Ease(t,2.16f,2.31f);
                left.localPosition=-X*(click*.068f);
                right.localPosition=X*(click*.068f);
            }
            float glow=Ease(t,6.43f,7.26f);
            Illuminate(glow,.80f*(1f-Ease(t,1.99f,2.43f)));
        }

        // Can also be called before Begin for practice and checkpoint
        // starts. Never play a deferred sound or fight the late exit lift.
        public void Finish()
        {
            if(disposed || finished) return;
            finished=true; elapsed=Duration;
            if(startedAudio) { pa.Stop(); motor.Stop(); }
            SetHeight(0f);
            left.localPosition=right.localPosition=Vector3.zero;
            Illuminate(1f,0f);
        }

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            if(naik) naik.SetColor("_EmissionColor",naikOriginal);
            if(curtain && back && !finished && begun) SetHeight(0f);
            if(plate) { plate.gameObject.SetActive(false); Release(plate.gameObject); }
            if(root) { root.gameObject.SetActive(false); Release(root.gameObject); }
            foreach(var item in owned) if(item) Release(item);
            owned.Clear();
        }

        static void Release(Object o)
        {
            if(Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }

        sealed class Joinery
        {
            const int Cells=8, Stride=32, Sheet=Cells*Stride;
            const int Glow=0x1000000, Grain=0x2000000;
            const int black=0x0d1519, rubber=0x1a2227, iron=Grain|0x364348,
                steel=Grain|0x667780, nickel=Grain|0xabb8b5, chalk=0xd8d0b7,
                basecoat=Grain|0x395757, teal=Grain|0x1c5659, pine=Grain|0x133438,
                brass=Grain|0xb6864e, ochre=Grain|0xe5ab4b, clay=Grain|0x894632,
                olive=Grain|0x657064, dirty=Grain|0x44493f, rust=Grain|0x643e2f,
                cream=Glow|0xffe4b4, mint=Glow|0x8edbda, red=Glow|0xd54025,
                amber=Glow|0xfeb55d, dim=Glow|0x84523a, jade=Glow|0x74d89b;
            readonly ClosingShift owner;
            readonly Shader shader;
            readonly Dictionary<int,int> swatches=new Dictionary<int,int>();
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector3> normals=new List<Vector3>();
            readonly List<Vector4> tangents=new List<Vector4>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> triangles=new List<int>();
            Material finish;

            public Joinery(ClosingShift owner)
            {
                this.owner=owner;
                shader=Shader.Find("Universal Render Pipeline/Lit");
                if(!shader) throw new InvalidOperationException("The G04 route requires URP Lit.");
            }

            Texture2D Texture(string label,Color32[] pixels)
            {
                var t=owner.Keep(new Texture2D(Sheet,Sheet,TextureFormat.RGBA32,false) {
                    name=label,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
                });
                t.SetPixels32(pixels);
                t.Apply(false,true);
                return t;
            }

            static byte Shift(byte c,int k) => (byte)Mathf.Clamp((int)c+k,0,255);
            void Palette()
            {
                var enamel=new Color32[Sheet*Sheet];
                var lamps=new Color32[enamel.Length];
                foreach(var pair in swatches)
                {
                    int rgb=pair.Key;
                    bool lit=(rgb&Glow)!=0, textured=(rgb&Grain)!=0;
                    Color32 c=Tone(rgb);
                    int start=pair.Value%Cells*Stride + pair.Value/Cells*Stride*Sheet;
                    for(int row=0;row<Stride;row++)
                    for(int col=0;col<Stride;col++)
                    {
                        int i=start+row*Sheet+col;
                        int k=0;
                        if(textured)
                        {
                            // Fine longitudinal brushing, dark dirt edges and
                            // one irregular rub through the paint at the toe.
                            int seed=col*997+pair.Value*59;
                            k=((seed*seed>>5)&15)-7+((row*113+seed*13)%7)-3;
                            if(col<=1 || col>=30 || row>=30) k-=13;
                            if(row<2+(seed%4)) k-=(5-row)*3;
                        }
                        enamel[i]=new Color32(Shift(c.r,k),Shift(c.g,k),Shift(c.b,k),255);
                        lamps[i]=lit ? c : new Color32(0,0,0,255);
                    }
                }
                finish.SetTexture("_BaseMap",Texture("Closing shift / anodised finish",enamel));
                finish.SetTexture("_EmissionMap",Texture("Closing shift / sign lenses",lamps));
                finish.EnableKeyword("_EMISSION");
                finish.SetColor("_EmissionColor",Color.white*1.27f);
            }

            void Quad(int mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n=vertices.Count;
                // Pre-normalize before crossing: millimetre dial marks can have
                // areas below Vector3.Normalize epsilon in square metres.
                Vector3 normal=Vector3.Cross((b-a).normalized,(d-a).normalized).normalized;
                Vector3 dir=(d-a).normalized;
                Vector4 t=new Vector4(dir.x,dir.y,dir.z,-1);
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                for (int i=0;i<4;i++) { normals.Add(normal); tangents.Add(t); }
                float u,v,span;
                {
                    if (!swatches.TryGetValue(mat,out int j))
                    {
                        j=swatches.Count;
                        if (j>=Cells*Cells) throw new InvalidOperationException("Closing shift paint overflow.");
                        swatches.Add(mat,j);
                    }
                    u=(j%Cells*Stride+1f)/Sheet;
                    v=(j/Cells*Stride+1f)/Sheet;
                    span=(Stride-2f)/Sheet;
                }
                uv.Add(new Vector2(u,v));uv.Add(new Vector2(u,v+span));
                uv.Add(new Vector2(u+span,v+span));uv.Add(new Vector2(u+span,v));
                triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);
                triangles.Add(n);triangles.Add(n+2);triangles.Add(n+3);
            }

            void Panel(int mat, Vector3 p, Vector3 r, Vector3 up)
            {
                Vector3 a=p-(r+up)*.5f;
                Quad(mat,a,a+up,a+up+r,a+r);
            }

            void Box(int mat, Vector3 p, Vector3 r, Vector3 u, Vector3 f)
            {
                Panel(mat,p-f*.5f,r,u); Panel(mat,p+f*.5f,-r,u);
                Panel(mat,p-r*.5f,-f,u); Panel(mat,p+r*.5f,f,u);
                Panel(mat,p+u*.5f,r,f); Panel(mat,p-u*.5f,r,-f);
            }

            void B(int mat,float x,float y,float z,float w,float h,float d) =>
                Box(mat,V(x,y,z),X*w,Y*h,Z*d);

            void Disk(int mat,Vector3 p,float radius,float depth,int sides=16)
            {
                Vector3 Rim(int i)
                {
                    float angle=i*(Mathf.PI*2/sides);
                    return p+V(Mathf.Sin(angle)*radius,Mathf.Cos(angle)*radius,0);
                }
                for (int j=0;j<sides;j++)
                {
                    Vector3 b=Rim(j),c=Rim(j+1);
                    Quad(mat,b,b+Z*depth,c+Z*depth,c);
                    if ((j&1)==0) Quad(mat,p+Z*depth,Rim(j+2)+Z*depth,c+Z*depth,b+Z*depth);
                }
            }

            Transform Bake(string name,Material surface=null)
            {
                if(vertices.Count>65534 || vertices.Count==0)
                    throw new InvalidOperationException("Closing shift mesh size: "+name);
                var mesh=owner.Keep(new Mesh {name=name});
                mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetTangents(tangents);
                mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
                var g=Node(owner.root,name);
                g.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=g.AddComponent<MeshRenderer>();
                r.sharedMaterial=surface ? surface : finish;
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.reflectionProbeUsage=ReflectionProbeUsage.Simple;
                mesh.UploadMeshData(true);
                vertices.Clear(); normals.Clear(); tangents.Clear(); uv.Clear(); triangles.Clear();
                return g.transform;
            }

            // Use the same cut-brass stroke alphabet as the upper gallery.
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

            void Letter(string text,Vector3 c,Vector3 right,float h,float span,int mat)
            {
                float pitch=Mathf.Min(h*.89f,span/text.Length);
                float w=pitch*.73f, radius=Mathf.Min(h*.108f,pitch*.136f);
                var n=Vector3.Cross(Y,right);
                for(int i=0;i<text.Length;i++)
                {
                    if (!Alphabet.TryGetValue(text[i],out var glyph)) continue;
                    var a=c+right*((i-(text.Length-1)*.5f)*pitch-w*.5f)+Y*(h*.5f);
                    Vector3 last=Vector3.zero;
                    bool inked=false;
                    for(int j=0;j<glyph.Length;)
                    {
                        if(glyph[j]==' ') { j++; inked=false; continue; }
                        var b=a+right*((glyph[j++]-'0')*w*.2f)-Y*((glyph[j++]-'0')*h/7);
                        if(inked)
                        {
                            var v=(b-last).normalized;
                            Panel(mat,(b+last)*.5f,b-last+v*(radius*.85f),Vector3.Cross(v,n)*radius);
                        }
                        last=b; inked=true;
                    }
                }
            }

            void Front(int mat,float x,float y,float z,float w,float h) =>
                Panel(mat,V(x,y,z),-X*w,Y*h);

            Material Pilot(string name,int rgb)
            {
                var m=owner.Keep(new Material(shader){name=name});
                m.SetColor("_BaseColor",Tone(rgb));
                m.SetFloat("_Smoothness",.38f);
                m.SetFloat("_Metallic",.07f);
                m.SetColor("_EmissionColor",Color.black);
                m.EnableKeyword("_EMISSION");
                return m;
            }

            void Landing()
            {
                // A set of locked, inset steel doors behind the roller keeps
                // the immutable exit believable while the laths are moving.
                B(rubber,0,1.22f,-12.103f,2.82f,2.44f,.052f);
                for(int s=-1;s<=1;s+=2)
                {
                    float x=s*.66f;
                    B(pine,x,1.19f,-12.062f,1.28f,2.372f,.032f);
                    B(iron,x,1.19f,-12.039f,1.155f,2.262f,.021f);
                    Front(black,x,1.451f,-12.026f,.823f,1.045f);
                    Front(basecoat,x,1.451f,-12.022f,.761f,.979f);
                    for(int i=0;i<7;i++)
                        Front(pine,x,1.02f+i*.139f,-12.018f,.754f,.04f);
                    B(steel,x,.796f,-11.999f,1.079f,.089f,.082f);
                    Front(brass,x,.806f,-11.955f,.917f,.012f);
                    Front(nickel,x,.205f,-12.021f,1.116f,.18f);
                    Front(black,x,.546f,-12.02f,.759f,.214f);
                    Letter(s<0?"SELATAN":"G-04",V(x,.546f,-12.016f),-X,.101f,.611f,ochre);
                    B(iron,s*1.625f,1.243f,-12.207f,.222f,2.486f,.564f);
                    B(steel,s*1.625f,1.248f,-11.904f,.167f,2.457f,.053f);
                    Front(rubber,s*1.625f,1.272f,-11.871f,.101f,2.311f);
                    for(int i=0;i<8;i++)
                        Disk(nickel,V(1.625f*s,.184f+i*.299f,-11.871f),.014f,.009f,8);
                }
                B(black,0,2.73f,-12.19f,3.51f,.45f,.564f);
                B(iron,0,3.06f,-12.106f,3.56f,.47f,.779f);
                B(pine,0,3.051f,-11.692f,3.446f,.403f,.054f);
                Front(black,0,3.05f,-11.662f,3.335f,.343f);
                Front(brass,0,2.88f,-11.658f,3.335f,.017f);
                Letter("PINTU SELATAN",V(.33f,3.05f,-11.655f),-X,.17f,2.189f,chalk);
                Letter("G-04",V(-1.108f,3.05f,-11.655f),-X,.186f,.837f,cream);
                Front(ochre,-.637f,3.052f,-11.654f,.016f,.248f);
                for(int s=-1;s<=1;s+=2)
                {
                    B(iron,s*1.083f,2.635f,-11.549f,.643f,.246f,.049f);
                    Front(rubber,s*1.083f,2.635f,-11.521f,.582f,.183f);
                    for(int i=-3;i<=3;i++)
                        Front(steel,s*1.083f+i*.071f,2.63f,-11.516f,.018f,.133f);
                }
            }

            void Plate()
            {
                B(iron,0,.128f,-11.711f,2.426f,.123f,.032f);
                Front(black,0,.129f,-11.692f,2.407f,.093f);
                B(rubber,0,.027f,-11.719f,2.57f,.036f,.062f);
                for(int i=-8;i<=8;i++)
                    Panel(ochre,V(i*.128f,.13f,-11.687f),-X*.055f,Y*.080f+X*.048f);
                for(int s=-1;s<=1;s+=2)
                {
                    B(steel,s*1.138f,.143f,-11.678f,.244f,.165f,.059f);
                    Front(black,s*1.138f,.143f,-11.644f,.189f,.092f);
                    Disk(iron,V(s*1.071f,.196f,-11.646f),.018f,.009f,8);
                }
            }

            void Catch(int side)
            {
                B(brass,side*1.193f,.143f,-11.639f,.181f,.073f,.031f);
                B(iron,side*1.213f,.143f,-11.617f,.043f,.096f,.026f);
                Disk(nickel,V(side*1.213f,.143f,-11.603f),.015f,.007f,10);
            }

            void Canopy()
            {
                // Bolt the PA fascia to the existing south-facing suspended
                // board, not to any shopfront. Lowest trim is 2.405 m high.
                B(iron,0,2.646f,.22f,3.446f,.447f,.183f);
                B(black,0,2.649f,.117f,3.346f,.378f,.034f);
                B(brass,0,2.427f,.218f,3.484f,.044f,.241f);
                B(pine,-.521f,2.657f,.089f,2.172f,.333f,.027f);
                Letter(L10n.T("WEST UP", "NAIK BARAT"),V(L10n.BM ? -.558f : -.367f,2.655f,.069f),X,.188f,1.465f,cream);
                B(steel,.229f,2.642f,.087f,.039f,.323f,.034f);
                Letter("L2",V(.498f,2.645f,.066f),X,.186f,.375f,cream);
                B(iron,1.197f,2.65f,.092f,.844f,.338f,.052f);
                B(black,1.197f,2.65f,.059f,.788f,.284f,.016f);
                Letter("TUTUP",V(1.194f,2.568f,.047f),X,.066f,.504f,chalk);
                for(int i=0;i<9;i++)
                    Panel(steel,V(.889f+.077f*i,2.708f,.045f),X*.014f,Y*.092f);
                for(int s=-1;s<=1;s+=2)
                {
                    B(steel,s*1.497f,2.868f,.22f,.117f,.071f,.166f);
                    B(black,s*1.181f,2.421f,.19f,.584f,.029f,.136f);
                    B(steel,s*1.182f,2.405f,.19f,.496f,.018f,.102f);
                }
                Letter("ARAS 2 / NAIK",V(0f,2.666f,.315f),-X,.129f,2.339f,ochre);
            }

            // Return faces, not another board over the opening. Both arrows
            // point right *as read*: +X toward Naik and -X toward Cinema.
            void ServicePlate(Vector3 c,Vector3 right,float width,string line,string sub,int lens)
            {
                var n=Vector3.Cross(Y,right);
                Box(steel,c,right*width,Y*.792f,-n*.084f);
                Panel(black,c+n*.047f,right*(width-.043f),Y*.749f);
                Panel(brass,c+n*.052f-Y*.343f,right*(width-.089f),Y*.017f);
                var face=c+n*.055f;
                Letter(line,face-right*.166f+Y*.113f,right,.207f,width-.52f,cream);
                Letter(sub,face-right*.166f-Y*.176f,right,.122f,width-.53f,lens);
                Panel(lens,face+right*(width*.5f-.388f),right*.019f,Y*.52f);
                Letter(">",face+right*(width*.5f-.204f),right,.295f,.277f,lens);
            }

            void Warning()
            {
                // Fixed colour change only. Neither array flashes or cycles.
                for(int i=0;i<8;i++)
                    B(amber,.928f+.077f*i,2.708f,.036f,.053f,.088f,.019f);
                for(int s=-1;s<=1;s+=2)
                {
                    B(amber,1.18f*s,2.396f,.19f,.455f,.011f,.086f);
                    B(amber,s*1.083f,2.627f,-11.51f,.514f,.034f,.014f);
                }
            }

            void Up()
            {
                // Recessed tactile studs, aligned to the actual opening
                // (x +/-3.2 m), then the west comb at (-5, 20.5).
                const float h=.009f;
                for(int i=0;i<12;i++)
                {
                    float z=-3.20f+i*2.04f;
                    float p=Ease(z,13.1f,18.28f);
                    float x=-1.35f-.78f*Ease(z,-3f,8f)-2.87f*p;
                    float dx=-2.87f*(Ease(z+.5f,13.1f,18.28f)-Ease(z-.5f,13.1f,18.28f));
                    var f=V(dx,0,1).normalized;
                    var r=Vector3.Cross(Y,f);
                    for(int s=-1;s<=1;s+=2)
                    {
                        var c=V(x,h,z)+r*(.094f*s);
                        Panel(mint,c,r*.174f-f*(.167f*s),f*.060f);
                        Panel(mint,c+r*(s*.189f)-f*.11f,r*.046f,f*.065f);
                    }
                }
                // The new lamps live exclusively at the ascending flight.
                B(mint,-5f,2.612f,20.44f,2.057f,.021f,.093f);
                B(mint,-.522f,2.516f,.07f,2.124f,.018f,.022f);
                var b=V(-1.348f,2.649f,.058f);
                Panel(mint,b,V(.177f,-.177f,0),V(.032f,.032f,0));
                Panel(mint,b+V(-.009f,.088f,0),X*.173f,Y*.038f);
                Panel(mint,b+V(-.08f,.024f,0),X*.038f,Y*.148f);
                for(int i=-1;i<=1;i+=2)
                {
                    float x=-5f+1.25f*i;
                    B(mint,x,.608f,20.366f,.202f,.023f,.018f);
                    B(mint,x,.754f,20.366f,.202f,.023f,.018f);
                }
            }

            public void Build()
            {
                finish=owner.Keep(new Material(shader){name="G04 / folded brass"});
                finish.SetColor("_BaseColor",Color.white);
                finish.SetFloat("_Metallic",.271f);
                finish.SetFloat("_Smoothness",.40f);
                owner.closing=Pilot("G04 / closing signal",0x663b24);
                owner.guide=Pilot("L2 / west lamps",0x164e4c);
                Landing(); Bake("Pintu selatan | gate and drive");
                Canopy(); Bake("PA | west up");
                Plate(); owner.plate=Bake("G04 | moving boot");
                Catch(-1); owner.left=Bake("West | pawl");
                Catch(1); owner.right=Bake("East | pawl");
                owner.left.SetParent(owner.plate,false);
                owner.right.SetParent(owner.plate,false);
                owner.plate.SetParent(owner.curtain,true);
                Warning(); Bake("PA | relay",owner.closing);
                Up(); Bake("West up | guidance",owner.guide);
                // The blade left of the up flight and the reverse of the
                // pharmacy jamb are blank at eye height on the original route.
                ServicePlate(V(-8f,1.715f,19.745f),X,1.76f,L10n.T("WEST UP", "NAIK BARAT"),"L2 DISPATCH",jade);
                ServicePlate(V(4.63f,1.715f,12.731f),-X,2.26f,"CINEMA WALK",L10n.T("W1 / POWER", "W1 / KUASA"),amber);
                Bake("G | after-hours directions");
                Palette();
            }
        }
    }
}
