// Local visual receiver only: no camera, input, collider, request or quest
// dependency. Both screen meshes sample the original material's feed.
using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    internal sealed class SeriCctvControl
    {
        const int SetLayer = 8;
        const int ScreenLayer = 2; // same exclusion as both existing CCTV feeds
        static readonly string[] Kinds = {"03","Food1","Food2"};
        readonly GameObject live;
        readonly Material readout;
        int row=-1;
        bool shown;

        SeriCctvControl(GameObject live, Material readout)
        {
            this.live=live;
            this.readout=readout;
            live.SetActive(false);
            Paint(0,false);
        }

        // row 0 = idle, 1..6 = Security; 7..9 = Selera A/B/C; 10 = offline.
        // No per-frame allocations or material writes when the cue is stable.
        internal void Paint(int digits,bool picture)
        {
            if(row!=digits)
            {
                row=digits;
                readout.SetTextureOffset("_BaseMap",new Vector2(0,(473f-40f*row)/512f));
            }
            if(shown!=picture)
            {
                live.SetActive(picture);
                shown=picture;
            }
        }

        static T Require<T>(string name) where T:Object
        {
            var o=Resources.Load<T>(name);
            if(!o) throw new InvalidOperationException("Missing CCTV surface "+name);
            return o;
        }

        static Material Surface(Func<Material,Material> retain)
        {
            var m=retain(new Material(Require<Material>("PharmacyShaders/GlowStoneLit"))
                {name="Galeri Seri / switcher, ABS and nickel"});
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap",Require<Texture2D>("SeriCctvBody"));
            m.SetTexture("_BumpMap",Require<Texture2D>("SeriCctvNormal"));
            m.SetTexture("_MetallicGlossMap",Require<Texture2D>("SeriCctvFinish"));
            m.SetTexture("_EmissionMap",Require<Texture2D>("SeriCctvInk"));
            m.SetColor("_EmissionColor",new Color(.72f,.70f,.66f,1f));
            m.SetFloat("_BumpScale",.37f);
            m.SetFloat("_Smoothness",1f);
            m.SetFloat("_SmoothnessTextureChannel",0f);
            m.EnableKeyword("_EMISSION");
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            return m;
        }

        static Material Digits(string kind,Func<Material,Material> retain)
        {
            var m=retain(new Material(Require<Material>("PharmacyShaders/GlowLit"))
                {name="Galeri Seri / LCD cue "+kind});
            var digits=Require<Texture2D>("SeriCctvDigits");
            m.SetTexture("_BaseMap",digits);
            m.SetTexture("_EmissionMap",digits);
            m.SetTextureScale("_BaseMap",new Vector2(1,38f/512f));
            m.SetColor("_BaseColor",new Color(.42f,.52f,.43f,1));
            m.SetColor("_EmissionColor",new Color(.77f,.89f,.73f,1));
            m.SetFloat("_Metallic",0f);
            m.SetFloat("_Smoothness",.17f);
            return m;
        }

        static void CheckShape(string kind, Transform mount, MeshRenderer r,Mesh mesh)
        {
            if(!mesh || mesh.subMeshCount!=1 || mesh.vertexCount<3 || mesh.vertexCount>64000 ||
               mesh.GetTopology(0)!=MeshTopology.Triangles)
                throw new InvalidOperationException("Invalid console mesh "+r.name);
            Matrix4x4 toMount=mount.worldToLocalMatrix*r.transform.localToWorldMatrix;
            var b=mesh.bounds;
            float half=kind=="03"?.862f:1.42f;
            for(int i=0;i<8;i++)
            {
                var e=b.extents;
                Vector3 v=b.center+new Vector3((i&1)==0?-e.x:e.x,(i&2)==0?-e.y:e.y,(i&4)==0?-e.z:e.z);
                var p=toMount.MultiplyPoint3x4(v);
                // Local +Z faces the player. Even the widest model remains
                // inside the legacy desktop envelope.
                if(!(Mathf.Abs(p.x)<=half && p.y>=-.006f && p.y<=.446f && p.z>=-.576f && p.z<=.042f))
                    throw new InvalidOperationException("Console bounds or axis "+r.name+" / "+p);
            }
            if(r.name=="SC_Lcd" || r.name=="SC_Digits")
            {
                if(mesh.GetIndexCount(0)!=6 || toMount.MultiplyPoint3x4(b.center).z>=-.018f)
                    throw new InvalidOperationException("Invalid LCD plane "+r.name);
            }
        }

        static SeriCctvControl Attach(Transform mount,string kind,Material body,Material feed,
                                       Func<Material,Material> retain,out int triangles)
        {
            var prefab=Require<GameObject>("SeriCctv"+kind);
            var model=Object.Instantiate(prefab,mount,false);
            var all=model.GetComponentsInChildren<MeshRenderer>(true);
            if(all.Length!=3 || model.GetComponentInChildren<Collider>(true) ||
               model.GetComponentInChildren<SkinnedMeshRenderer>(true) ||
               model.GetComponentInChildren<Light>(true) ||
               model.GetComponentInChildren<Camera>(true))
                throw new InvalidOperationException("CCTV prefab is not 3 visual meshes.");
            var digits=Digits(kind,retain);
            GameObject screen=null;
            bool shell=false,tally=false;
            triangles=0;
            foreach(var r in all)
            {
                var mf=r.GetComponent<MeshFilter>();
                if(!mf) throw new InvalidOperationException("Missing console MeshFilter.");
                var mesh=mf.sharedMesh;
                CheckShape(kind,mount,r,mesh);
                triangles+=(int)mesh.GetIndexCount(0)/3;
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
                r.probeAnchor=mount;
                switch(r.name)
                {
                    case "SC_Shell":
                        if(shell) throw new InvalidOperationException("Duplicate CCTV shell.");
                        shell=true;r.sharedMaterial=body;r.gameObject.layer=SetLayer;break;
                    case "SC_Lcd":
                        if(screen) throw new InvalidOperationException("Duplicate CCTV feed panel.");
                        screen=r.gameObject;r.sharedMaterial=feed;r.gameObject.layer=ScreenLayer;break;
                    case "SC_Digits":
                        if(tally) throw new InvalidOperationException("Duplicate CCTV status strip.");
                        tally=true;r.sharedMaterial=digits;r.gameObject.layer=ScreenLayer;break;
                    default:throw new InvalidOperationException("Unknown CCTV mesh "+r.name);
                }
            }
            if(!shell || !tally || !screen || triangles>(kind=="03"?14000:9000))
                throw new InvalidOperationException("Incomplete model or CCTV budget / "+kind+" / "+triangles);
            return new SeriCctvControl(screen,digits);
        }

        internal static bool TryPlace(Transform parent,Vector3 at,Vector3 toward,string kind,
                                      Material feed,ref Material shell,Func<Material,Material> retain,
                                      out SeriCctvControl control)
        {
            var mount=new GameObject("Seri CCTV / "+kind) {layer=SetLayer};
            mount.SetActive(false);
            mount.transform.SetParent(parent,false);
            mount.transform.SetLocalPositionAndRotation(at,Quaternion.LookRotation(toward,Vector3.up));
            try
            {
                if(!shell) shell=Surface(retain);
                control=Attach(mount.transform,kind,shell,feed,retain,out int triangles);
                mount.SetActive(true);
                Debug.Log("GS_CCTV_ART console="+kind+" meshes=3 tris="+triangles+
                          " feed=shared preset="+(TwinWebQuality.Low?"low":"high"));
                return true;
            }
            catch(Exception err)
            {
                Object.Destroy(mount);
                Debug.LogWarning("GS_CCTV_ART_FALLBACK "+kind+" / "+err.Message);
                control=null;return false;
            }
        }

#if UNITY_EDITOR
        public static void VerifyForBuild()
        {
            var root=new GameObject("Validate only / CCTV") {hideFlags=HideFlags.HideAndDontSave};
            root.SetActive(false);
            var made=new System.Collections.Generic.List<Material>(5);
            Material Retain(Material m){made.Add(m);return m;}
            try
            {
                var shell=Surface(Retain);
                var feed=Require<Material>("PharmacyShaders/GlowLit");
                foreach(string kind in Kinds)
                {
                    var mount=new GameObject(kind).transform;
                    mount.SetParent(root.transform,false);
                    Attach(mount,kind,shell,feed,Retain,out int count);
                    Debug.Log("GS_CCTV_IMPORT_OK console="+kind+" meshes=3 triangles="+count);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                foreach(var m in made) if(m) Object.DestroyImmediate(m);
            }
        }
#endif
    }
}
