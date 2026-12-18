using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace LastShutter
{
    internal sealed class CarParkRoom18:MonoBehaviour
    {
        internal static readonly Vector3 EmergencyDoor18=new Vector3(-32f,-11f,15f);
        Transform shell; CarParkB2Art art; Camera lens;RenderTexture rt;
        readonly List<Material> materials=new List<Material>();
        UniversalRenderPipeline.SingleCameraRequest request;
        Material steel,green,amber,black,screen; TextMesh readout;
        #if TWINS_QA
        int captures18,auditKey18=-1;
        void Report18(CoopSessionState s,bool sampled)
        {
            int key=(s.b2Lights18<<8)+s.b2Step18*8+s.b2Dispatch18*2+(traversable?1:0);
            if(!sampled && key==auditKey18)return;
            auditKey18=key;
            Debug.Log("TWIN18_B2_WORLD lights="+s.b2Lights18+" gate="+s.b2Gate18.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+
                " blocked="+barrier.enabled+" renders="+captures18+" texture="+(rt && rt.IsCreated()?rt.width+"x"+rt.height:"none")+" door="+traversable);
        }
#endif
        float nextCamera;BoxCollider barrier;bool traversable;int priorPanel=-1;
        internal bool RampOpen18=>traversable && barrier && !barrier.enabled;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        Material Mk(string tag,Color color,bool glow=false)
        {
            var m=new Material(Resources.Load<Material>("PharmacyShaders/"+(glow?"GlowLit":"PlainLit"))){name="B2 / "+tag};
            m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",glow?.18f:.42f);if(glow){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*.75f);}
            materials.Add(m);return m;
        }
        GameObject Node(Transform parent,string name,Vector3 p)
        {var g=new GameObject(name){layer=8};g.transform.SetParent(parent,false);g.transform.localPosition=p;return g;}
        BoxCollider Box(string tag,Vector3 p,Vector3 size)
        { var c=Node(shell,tag,p).AddComponent<BoxCollider>();c.size=size;return c;}
        void SolidFoot(string tag,float x0,float x1,float z0,float z1,float y0,float h)
        { Box(tag,V((x0+x1)*.5f,y0+h*.5f,(z0+z1)*.5f),V(x1-x0,h,z1-z0));}
        MeshRenderer Plate(Transform parent,string name,Vector3 pos,Vector3 size,Material m)
        {
            var b=GameObject.CreatePrimitive(PrimitiveType.Cube);b.layer=8;b.name=name;b.transform.SetParent(parent,false);
            b.transform.localPosition=pos;b.transform.localScale=size;
            var col=b.GetComponent<Collider>();col.enabled=false;Destroy(col);
            var r=b.GetComponent<MeshRenderer>();r.sharedMaterial=m;r.shadowCastingMode=ShadowCastingMode.Off;return r;
        }
        TextMesh Txt(Transform parent,string name,string msg,Vector3 pos,float metres,bool north=true)
        {
            var obj=Node(parent,name,pos);obj.transform.localRotation=Quaternion.Euler(0,north?180:0,0);
            var t=obj.AddComponent<TextMesh>();t.fontSize=84;t.characterSize=metres;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.text=msg;
            t.color=new Color(.91f,.97f,.85f); var r=t.GetComponent<MeshRenderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            return t;
        }
        public void Build()
        {
            steel=Mk("powder coated enclosure",new Color(.11f,.14f,.14f));black=Mk("moulded bezel",new Color(.018f,.026f,.024f));green=Mk("phosphor strip",new Color(.27f,.85f,.58f),true);amber=Mk("amber call lamp",new Color(1f,.52f,.12f),true);
            screen=Mk("CCTV feed",Color.white,true);screen.SetColor("_BaseColor",Color.black);screen.SetColor("_EmissionColor",Color.white);
            // Floor-addressed call plate deliberately separate from the existing G return reader in B1.
            Plate(transform,"B1 / B2 freight call",V(-2.4f,-4.65f,12.205f),V(.77f,1.05f,.12f),steel);
            Plate(transform,"Freight call key",V(-2.4f,-4.91f,12.287f),V(.14f,.14f,.052f),green);
            Txt(transform,"B2 FREIGHT",L10n.T("B2 / FREIGHT\nCAR PARK","B2 / KARGO\nPARKIR"),V(-2.4f,-4.48f,12.29f),.021f);
            var r=Node(transform,"B2 / collision, interactive equipment and architecture",Vector3.zero);shell=r.transform;
            Box("B2 structural slab",V(-22,-11.15f,25.5f),V(24.4f,.3f,25.4f));
            Box("B2 north retaining wall",V(-22,-9.15f,38.08f),V(24.4f,3.7f,.16f));
            Box("B2 south retaining wall",V(-22,-9.15f,12.92f),V(24.4f,3.7f,.16f));
            Box("B2 west retaining wall",V(-34.08f,-9.15f,25.5f),V(.16f,3.7f,25.4f));
            Box("B2 east retaining wall",V(-9.92f,-9.15f,25.5f),V(.16f,3.7f,25.4f));
            foreach(float x in new float[]{-30,-16})Box("B2 structural column",V(x,-9.3f,23),V(.55f,3.4f,.55f));
            // Visual car shells are supplied by A5; no wheel, mirror or lamp collider snagging.
            SolidFoot("Compact / curb collision",-33.42f,-29.57f,24.92f,26.66f,-11f,1.31f);
            SolidFoot("MPV / curb collision",-14.78f,-10.52f,19.62f,21.48f,-11f,1.57f);
            SolidFoot("Sedan / curb collision",-33.54f,-29.14f,29.25f,31.08f,-11f,1.37f);
            Box("B2 CCTV desk",V(-28,-10.54f,17.28f),V(1.86f,.92f,.70f));
            Box("West barrier railing",V(-30.06f,-10.31f,33f),V(7.88f,1.38f,.30f));
            Box("East barrier railing",V(-14.94f,-10.31f,33f),V(9.88f,1.38f,.30f));
            barrier=Box("B2 motor interlock",V(-23f,-10.26f,33),V(6.2f,1.48f,.28f));
            Plate(shell,"B2 freight return",V(-17.80f,-9.72f,13.20f),V(.80f,1.03f,.15f),steel);
            Plate(shell,"Return call illumination",V(-17.8f,-9.95f,13.30f),V(.15f,.15f,.035f),green);
            Txt(shell,"B1 RETURN",L10n.T("B1 / RETURN","B1 / KEMBALI"),V(-17.80f,-9.56f,13.29f),.025f);
            for(int i=0;i<3;i++)
            {
                float x=-28+i*5;string letter="ABC".Substring(i,1);
                Plate(shell,"B2 loop post "+letter,V(x,-10.36f,28),V(.38f,1.28f,.36f),steel);
                Box("Callpost cabinet "+letter,V(x,-10.36f,28),V(.39f,1.28f,.37f));
                Plate(shell,"B2 call key "+letter,V(x,-9.95f,27.80f),V(.13f,.09f,.06f),amber);
                Txt(shell,"Lane "+letter,letter,V(x,-10.17f,27.804f),.09f,false);
            }
            Plate(shell,"Operator CCTV bezel",V(-28,-9.55f,17.25f),V(1.20f,.72f,.11f),black);
            var surface=Plate(shell,"B2 live panel",V(-28,-9.528f,17.32f),V(1.056f,.568f,.014f),screen);
            surface.gameObject.layer=10;
            Plate(shell,"B2 booth route indicator",V(-28,-9.99f,17.36f),V(1.43f,.19f,.09f),black);
            readout=Txt(shell,"CCTV dispatch LCD","",V(-28,-9.99f,17.412f),.020f);
            lens=Node(shell,"B2 / isolated operator camera",V(-23,-7.84f,19.4f)).AddComponent<Camera>();
            lens.enabled=false;lens.transform.rotation=Quaternion.LookRotation(V(-23,-10.55f,28.0f)-lens.transform.position,Vector3.up);
            lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=new Color(.035f,.049f,.053f);
            lens.cullingMask=~(1<<10);lens.farClipPlane=25; lens.nearClipPlane=.14f;lens.aspect=16/9f;lens.fieldOfView=58;lens.allowHDR=false;lens.allowMSAA=false;
            var data=lens.GetUniversalAdditionalCameraData();data.renderShadows=false;data.renderPostProcessing=false;data.requiresColorTexture=false;data.requiresDepthTexture=false;
            request=new UniversalRenderPipeline.SingleCameraRequest(); r.SetActive(false);
        }
        internal void Present(CoopSessionState s,Vector3 viewer,bool active,GhostPursuit ghost)
        {
            bool show=s.b2Mask18!=0 || viewer.y<-8.5f || (ghost && ghost.IsPark18);
            if(shell.gameObject.activeSelf!=show){shell.gameObject.SetActive(show);Physics.SyncTransforms();}
            if(!show){if(rt && rt.IsCreated())rt.Release();return;}
            if(art==null){art=CarParkB2Art.Build(shell);Physics.SyncTransforms();}
            bool open=s.b2Gate18>=1;
            if(open!=traversable){barrier.enabled=!open;traversable=open;Physics.SyncTransforms();if(ghost)ghost.RefreshPark18();}
            art.Apply(s.b2Lights18,s.b2Gate18);
#if TWINS_QA
            Report18(s,false);
#endif
            int lane=s.b2Step18<3?s.B2Lane18(s.b2Step18):-1;
            int key=100+s.b2Step18*16+s.b2Dispatch18*4+lane;
            if(key!=priorPanel){priorPanel=key;readout.text=lane<0?"RAMP   /   OPEN":(s.b2Dispatch18==0?"CAM   /   ":"TX   /   ")+"ABC".Substring(lane,1)+"   "+(s.b2Step18+1)+"/3";}
            float dx=viewer.x+28,dz=viewer.z-17.5f;
            if(!active || viewer.y>-8.5f || dx*dx+dz*dz>20.25f || Time.unscaledTime<nextCamera)return;
            nextCamera=Time.unscaledTime+.36f;
            if(!rt){rt=new RenderTexture(256,144,16,RenderTextureFormat.ARGB32){name="B2 / CCTV 18",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};}
            if(!rt.IsCreated() && !rt.Create())return;
            if(!RenderPipeline.SupportsRenderRequest(lens,request))return;
            request.destination=rt;screen.SetTexture("_EmissionMap",rt);
            RenderPipeline.SubmitRenderRequest(lens,request);
#if TWINS_QA
            captures18++;if(captures18==1 || captures18%8==0)Report18(s,true);
#endif
        }
        void OnDestroy()
        {
            if(rt){rt.Release();Destroy(rt);} foreach(var m in materials)if(m)Destroy(m);
        }
    }
}
