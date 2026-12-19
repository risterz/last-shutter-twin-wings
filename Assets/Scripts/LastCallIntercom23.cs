using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastShutter
{
    // Only instantiated by the single-guard shift. Metres; local +Z faces the aisle.
    // One atlas body + one independent emissive lens. No extra renderer, light or update loop.
    public sealed class LastCallIntercom23 : MonoBehaviour
    {
        const string Packet = "TwinWings23/GS-Intercom23";
        Mesh near, far, glass;
        Material metal, indicator, matteInk;
        // Linear exposure multipliers: matte aluminium print, not a glowing sign.
        const float InkAmbient = .34f, InkBeam = .82f;
        Texture2D enamel, finish;
        int last = -1;
        float lastBodyExposure = 1f;
        static readonly int BodyTint = Shader.PropertyToID("_BaseColor");
        public int State => last;

        public static LastCallIntercom23 Create(Transform parent, Vector3 centerLocal, Quaternion rotationLocal)
        {
            var go = new GameObject("GS-MEP 04 / Emergency voice station");
            go.SetActive(false);
            if (parent) go.transform.SetParent(parent, false);
            go.transform.localPosition = centerLocal;
            go.transform.localRotation = rotationLocal;
            var model = go.AddComponent<LastCallIntercom23>();
            try
            {
                model.Load();
                model.SetState(0);
                go.SetActive(true);
                return model;
            }
            catch (Exception ex)
            {
                Destroy(go);
                Debug.LogError("GS-MEP 04 intercom art could not load: " + ex.Message);
                return null;
            }
        }

        void Load()
        {
            var asset = Resources.Load<TextAsset>(Packet);
            var retained = Resources.Load<Material>("PharmacyShaders/GlowStoneLit");
            var flat = Resources.Load<Material>("PharmacyShaders/Flat");
            if (!asset || !retained || !flat) throw new InvalidDataException("Missing intercom packet or retained material");
            using (var bytes = new MemoryStream(asset.bytes, false))
            using (var stream = new GZipStream(bytes, CompressionMode.Decompress))
            using (var rd = new BinaryReader(stream))
            {
                if (rd.ReadUInt32() != 0x33324349) throw new InvalidDataException("Bad intercom header");
                enamel = Map(rd, 1024, false);
                finish = Map(rd, 256, true);
                near = ReadMesh(rd, "GS-MEP / metal and perforations", true);
                far = ReadMesh(rd, "GS-MEP / distance", true);
                glass = ReadMesh(rd, "GS-MEP / status light pipe");
                if (stream.ReadByte() != -1) throw new InvalidDataException("Trailing intercom data");
            }
            metal = new Material(retained) { name = "GS-MEP / engraved stainless and powder coat" };
            metal.SetTexture("_BaseMap", enamel);
            metal.SetTexture("_MetallicGlossMap", finish);
            metal.SetColor("_BaseColor", Color.white);
            metal.SetFloat("_Metallic", 1f);
            // A satin anti-glare finish; retain higher polish on the individually mapped hardware.
            metal.SetFloat("_Smoothness", .55f);
            metal.SetTexture("_BumpMap", null);
            metal.SetFloat("_BumpScale", 0f);
            metal.SetTexture("_EmissionMap", Texture2D.whiteTexture);
            metal.SetColor("_EmissionColor", Color.black);
            indicator = new Material(metal) { name = "GS-MEP / call status" };
            indicator.SetTexture("_BaseMap", Texture2D.whiteTexture);
            indicator.SetTexture("_MetallicGlossMap", Texture2D.blackTexture);
            indicator.SetFloat("_Smoothness", .42f);
            // Only the original fascia cap and recessed black cloth are matte. The screws,
            // punched sheet, switch and housing still catch their own real highlights.
            matteInk = new Material(flat) { name = "GS-MEP / matte printed fascia" };
            matteInk.SetTexture("_BaseMap", enamel);
            matteInk.SetVector(BodyTint, new Vector4(InkAmbient, InkAmbient, InkAmbient, 1f));
            var detailed = Part(near, metal);
            var distant = Part(far, metal);
            var bodySlots = new[] { metal, matteInk };
            detailed.sharedMaterials = bodySlots;
            distant.sharedMaterials = bodySlots;
            Part(glass, indicator);
            var lod = gameObject.AddComponent<LODGroup>();
            // The cheap mesh still depicts the controls, grille and full printed artwork;
            // never cull the target or the independent state indicator at a distance.
            lod.fadeMode = LODFadeMode.None;
            lod.SetLODs(new[] { new LOD(.19f,new Renderer[]{ detailed }), new LOD(0f,new Renderer[]{ distant }) });
            lod.RecalculateBounds();
        }

        // The 14-intensity gameplay torch is deliberately powerful. At arm's length it
        // saturates even satin metal in the low-cost WebGL pipeline. Apply a local
        // highlight shoulder only to the lit body, not to the independently driven lens.
        // The bound shader still supplies the actual light, texture, normals and shadows.
        // No world-light, player-camera, postprocess or shared material is changed.
        internal void ReadableFinish(Light torch)
        {
            if (!metal) return;
            float gain=1f;
            if (torch && torch.isActiveAndEnabled)
            {
                var from=torch.transform;
                var delta=transform.TransformPoint(new Vector3(0f,0f,.070f))-from.position;
                float ds=delta.sqrMagnitude;
                if(ds<36f && ds>0.0001f)
                {
                    var ray=delta/Mathf.Sqrt(ds);
                    float incidence=Mathf.Max(0f,Vector3.Dot(-ray,transform.forward));
                    float outer=Mathf.Cos(.5f*torch.spotAngle*Mathf.Deg2Rad);
                    float inner=Mathf.Cos(.5f*torch.innerSpotAngle*Mathf.Deg2Rad);
                    float cone=Mathf.InverseLerp(outer,inner,Vector3.Dot(ray,from.forward));
                    float lux=torch.intensity*incidence*cone*cone/Mathf.Max(ds,.018f);
                    gain=1f/(1f+1.10f*Mathf.Max(0f,lux-.55f));
                }
            }
            if(Mathf.Abs(gain-lastBodyExposure)<.002f && !(gain==1f && lastBodyExposure!=1f))return;
            lastBodyExposure=gain;
            // Write a linear radiometric multiplier, not an sRGB authoring colour.
            metal.SetVector(BodyTint,new Vector4(gain,gain,gain,1f));
            // The retained unlit variant samples the original sRGB printing but has
            // no additive/specular term. It darkens off-beam and never reaches white.
            float inkGain=Mathf.Lerp(InkAmbient,InkBeam,1f-gain);
            matteInk.SetVector(BodyTint,new Vector4(inkGain,inkGain,inkGain,1f));
        }

        static uint U32(byte[] a, int i) => (uint)(a[i]<<24 | a[i+1]<<16 | a[i+2]<<8 | a[i+3]);
        static Texture2D Map(BinaryReader rd, int dimension, bool linear)
        {
            int bytes=rd.ReadInt32();
            if(bytes<32 || bytes>1500000) throw new InvalidDataException("Bad intercom texture length");
            var png=rd.ReadBytes(bytes);
            if(png.Length!=bytes || U32(png,0)!=0x89504e47u || U32(png,12)!=0x49484452u ||
                U32(png,16)!=(uint)dimension || U32(png,20)!=(uint)dimension)
                throw new InvalidDataException("Bad intercom image");
            var tex = new Texture2D(dimension, dimension, TextureFormat.RGBA32, true, linear);
            if (!ImageConversion.LoadImage(tex, png, true)) { Destroy(tex); throw new InvalidDataException("Unreadable intercom image"); }
            tex.name = linear?"GS-MEP / metallic polish":"GS-MEP / bilingual etched finish";
            tex.wrapMode=TextureWrapMode.Clamp; tex.filterMode=FilterMode.Trilinear; tex.anisoLevel=2;
            return tex;
        }

        static Mesh ReadMesh(BinaryReader rd, string label, bool splitFascia=false)
        {
            int v=rd.ReadInt32(), i=rd.ReadInt32();
            if(v<3 || v>16000 || i<3 || i>30000 || i%3!=0) throw new InvalidDataException("Bad intercom mesh dimensions");
            var pos=new Vector3[v]; var normal=new Vector3[v]; var uv=new Vector2[v];
            for(int k=0;k<v;k++)
            {
                pos[k]=new Vector3(rd.ReadInt16()*.00001f,rd.ReadInt16()*.00001f,rd.ReadInt16()*.00001f);
                normal[k]=new Vector3(rd.ReadInt16()/32767f,rd.ReadInt16()/32767f,rd.ReadInt16()/32767f);
                if (Mathf.Abs(normal[k].sqrMagnitude-1f)>.001f) throw new InvalidDataException("Bad intercom normal");
                uv[k]=new Vector2(rd.ReadUInt16()/65535f,rd.ReadUInt16()/65535f);
            }
            var tri=new int[i];
            for(int k=0;k<i;k++) { int ix=rd.ReadUInt16(); if(ix>=v) throw new InvalidDataException("Bad intercom index"); tri[k]=ix; }
            var m=new Mesh { name=label, vertices=pos, normals=normal, uv=uv };
            if (splitFascia)
            {
                // Authoring/model.py reserves u=10..570/1024 for the printed cap;
                // every hardware island starts at 592/1024 or farther right.
                // Only the black acoustic fabric behind the real punched holes uses the
                // separate padded y=506..600 island. Keep metal webs on the Lit pass.
                bool IsMatte(int j)
                {
                    var t=uv[j];
                    return t.x<581f/1024f || (t.y>1f-601f/1024f && t.y<1f-505f/1024f);
                }
                int faceCount=0;
                for(int k=0;k<i;k+=3)
                {
                    bool f=IsMatte(tri[k]);
                    if((IsMatte(tri[k+1]))!=f || (IsMatte(tri[k+2]))!=f)
                        throw new InvalidDataException("Intercom triangle crosses printed atlas island");
                    if(f)faceCount+=3;
                }
                if(faceCount==0 || faceCount==i)throw new InvalidDataException("Missing intercom print or hardware");
                var hardware=new int[i-faceCount]; var fascia=new int[faceCount];
                int hi=0,fi=0;
                for(int k=0;k<i;k+=3)
                {
                    if(IsMatte(tri[k])){Array.Copy(tri,k,fascia,fi,3);fi+=3;}
                    else {Array.Copy(tri,k,hardware,hi,3);hi+=3;}
                }
                m.subMeshCount=2;
                m.SetTriangles(hardware,0,false);
                m.SetTriangles(fascia,1,false);
            }
            else m.triangles=tri;
            m.RecalculateBounds();
            m.RecalculateTangents();
            m.UploadMeshData(true);
            return m;
        }

        MeshRenderer Part(Mesh mesh, Material shared)
        {
            var part = new GameObject(mesh.name);
            part.transform.SetParent(transform, false);
            var filter=part.AddComponent<MeshFilter>(); filter.sharedMesh=mesh;
            var render=part.AddComponent<MeshRenderer>(); render.sharedMaterial=shared;
            render.shadowCastingMode=ShadowCastingMode.Off;
            render.receiveShadows=true;
            return render;
        }

        // 0=standby (unlit smoked lens); 1=incoming; 2=connected; 3=logged.
        // Narrative is also conveyed by the localized quest/HUD; color is supplementary.
        public void SetState(int value)
        {
            value=Mathf.Clamp(value,0,3);
            if(value==last || !indicator)return;
            last=value;
            Color color=value==1 ? new Color(1f,.51f,.055f) :
                        value==2 ? new Color(.16f,.90f,.49f) :
                        value==3 ? new Color(.25f,.64f,1f) :
                                   new Color(.15f,.19f,.17f);
            indicator.SetColor("_BaseColor",color);
            indicator.SetColor("_EmissionColor",value==0 ? Color.black : color*1.22f);
        }

        void OnDestroy()
        {
            if(near)Destroy(near); if(far)Destroy(far); if(glass)Destroy(glass);
            if(metal)Destroy(metal); if(indicator)Destroy(indicator); if(matteInk)Destroy(matteInk);
            if(enamel)Destroy(enamel); if(finish)Destroy(finish);
        }
    }
}

