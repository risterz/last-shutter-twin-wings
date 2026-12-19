using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace LastShutter
{
    // Camera-local conservative room visibility. Layer 29 is unused in this project. We
    // only re-layer renderer leaves without colliders; other guards, scripts, triggers,
    // doors, lights, CCTV and the underlying scene state are not turned off.
    [DefaultExecutionOrder(10000)]
    internal sealed class MobileVisibility20:MonoBehaviour
    {
        const int Hidden=29, Bit=1<<Hidden;
        Camera eye; SliceDemo game; bool covered;int savedMask;bool originallyIncluded;
        readonly List<ReflectionProbe> probes=new List<ReflectionProbe>();
        struct Item {public GameObject o;public int layer;public Bounds bounds;public bool bulky,hidden;}
        readonly List<Item> items=new List<Item>(1024);
        Vector3 cell;bool primed;
        internal static void Attach(Camera main)
        {
            if(!main || !MobileViewport19.Active) return;
            var v=main.gameObject.AddComponent<MobileVisibility20>();v.eye=main;v.game=main.GetComponentInParent<SliceDemo>();
        }
        void Start()
        {
            if(!eye||!game)return;
            StartCoroutine(ResolveQuality22());
            foreach(var r in game.GetComponentsInChildren<MeshRenderer>(true)){
                if(!r)continue;var o=r.gameObject;if(o.layer!=8&&o.layer!=0)continue;
                var t=r.transform;if(t.childCount!=0||o.GetComponent<Collider>()||!o.GetComponent<MeshFilter>())continue;
                var parent=t.parent;if(!parent)continue;string p=parent.name;
                bool room=p=="01 / Concourse"||p=="02 / Fountain court"||p=="03 / Cinema Walk"||p=="04 / Style and Tech"
                    ||p=="L2.01  /  Clock balcony"||p=="L2.02  /  Lantern court"||p=="L2.03  /  Stores"
                    ||p=="Cinema Walk | Tenants"||p=="Style & Tech | Tenants"||p=="G–04  •  Farmasi"
                    ||p=="G / Food court access"||p=="G / South lining"||p==MallFixtures.RootName||p==AtriumFountain.RootName;
                // Exclude every renderer under any of the four mounts that can move with
                // the solo/co-op shop swap. The other 20 static storefront assemblies can
                // have additional nesting inside their fixed product display.
                bool stock=false,mobileMount=false;
                var b=r.bounds;
                // Below-deck objects are deliberately only used for deck exclusion. Moving
                // shutters, dials and wheels stay inside their own B1 deck.
                bool basement=false;
                if(!room&&!stock)for(var it=parent;it && it!=game.transform;it=it.parent)
                    {
                        string n=it.name;
                        if(n=="B1 / Receiving dock"||n=="B1  /  Bilik Loji"){basement=true;break;}
                        if(n.StartsWith("Stock Display - ",StringComparison.Ordinal)){
                            mobileMount=n=="Stock Display - Gsc"||n=="Stock Display - Popular"||n=="Stock Display - MrDiy"||n=="Stock Display - FamilyMart";
                            stock=!mobileMount;break;
                        }
                    }
                if(mobileMount||(!room&&!stock&&!basement))continue;
                if(!Finite(b))continue;
                items.Add(new Item{o=o,layer=o.layer,bounds=b,bulky=basement});
            }
            originallyIncluded=(eye.cullingMask&Bit)!=0;
            eye.cullingMask &= ~Bit;
            // Realtime OnAwake reflection probes can be time-sliced across several frames.
            // Keep the original geometry in each existing environment-only capture.
            foreach(var probe in game.GetComponentsInChildren<ReflectionProbe>(true)){
                if(probe && (probe.cullingMask&(1<<8))!=0 && (probe.cullingMask&Bit)==0){probe.cullingMask|=Bit;probes.Add(probe);}
            }
            Debug.Log("TW20_VIS indexed="+items.Count);
            RenderPipelineManager.beginCameraRendering+=Begin;
            RenderPipelineManager.endCameraRendering+=End;
        }
        System.Collections.IEnumerator ResolveQuality22(){
            var boundary=new WaitForEndOfFrame();
            while(true){yield return boundary;TwinWebQuality.EndPhoneFrame22();}
        }
        static bool Finite(Bounds b)=>b.extents.sqrMagnitude>0 && b.extents.sqrMagnitude<1e7f;
        // Plane projection of a whole eye-cell to an object's AABB. Choose extrema of the
        // linear-fractional interpolation, not a single ray to its center. If any ray can
        // pass an aperture, keep the entire renderer. Bounds touching a wall fail open.
        static bool Interval(float e0,float e1,float b0,float b1,float a,float z,float mn,float mx){
            float lo=Mathf.Min(e0+(b0-e0)*a,e0+(b0-e0)*z);
            float hi=Mathf.Max(e1+(b1-e1)*a,e1+(b1-e1)*z);
            return lo<=mx && hi>=mn;
        }
        static bool Through(float e,float ePad,float near,float far,float wall,float x,float xp,float y,float yp,float x0,float x1,float y0,float y1,float left,float right,float bottom,float top)
        {
            if(far<wall)return false;
            if(e+ePad>=wall)return true;
            float t0=(wall-(e+ePad))/(far-(e+ePad));
            float t1=(wall-(e-ePad))/(Mathf.Max(near,wall)-(e-ePad));
            return Interval(x-xp,x+xp,x0,x1,t0,t1,left,right)&&Interval(y-yp,y+yp,y0,y1,t0,t1,bottom,top);
        }
        const float Pad=.65f,Vertical=.33f;
        internal static bool Reject(Vector3 at,Bounds b,bool cellar)
        {
            var lo=b.min;var hi=b.max;
            bool b2=at.y+Vertical< -8.15f && at.x-Pad> -34f&&at.x+Pad< -10f && at.z-Pad>13f && at.z+Pad<38f;
            if(b2) return lo.y> -7.2f;
            if(cellar) return at.y-Vertical> -.15f;
            if(at.y+Vertical>=4.23f||at.y-Vertical<=.04f||Mathf.Abs(at.x)+Pad>=5.9f||at.z-Pad< -12.25f||at.z+Pad>12.2f)return false;
            // Farmasi's eight shops have opaque sign band/ceiling, side returns, and
            // rear walls. For an eye inside the corridor, the only exits for a sight
            // line are the broad north jamb or the Dr Aduh rear service opening.
            // Widen both compared to the physical mesh; never cull the room's own shell.
            if(lo.x<9.75f&&hi.x> -9.75f&&lo.z<12.85f&&hi.z> -12.85f&&lo.y<4.65f&&hi.y>-.35f)return false;
            if(Through(at.z,Pad,lo.z,hi.z,12.50f,at.x,Pad,at.y,Vertical,lo.x,hi.x,lo.y,hi.y,-3.47f,3.47f,-.3f,3.81f))return false;
            return !Through(-at.x,Pad,-hi.x,-lo.x,9.44f,at.z,Pad,at.y,Vertical,lo.z,hi.z,lo.y,hi.y,1.80f,4.40f,-.35f,2.74f);
        }
        void Begin(ScriptableRenderContext ctx,Camera c)
        {
            if(c!=eye || !eye || !game || !MobileViewport19.Active)return;
            if(!game.MobileMonitorCover20)return;
            savedMask=eye.cullingMask;covered=true;eye.cullingMask=0;
        }
        void OnApplicationFocus(bool focus){TwinWebQuality.Focus20();}
        void OnApplicationPause(bool pause){TwinWebQuality.Focus20();}
        void LateUpdate(){
            if(!eye||!game||!MobileViewport19.Active)return;
            TwinWebQuality.Gameplay20(game.MobileFrameActive20 && !game.MobileMonitorCover20);
            // Projection checks don't depend on view direction. A cell covers all camera
            // motion within its padded bounds, including head bob and in-place turning.
            Vector3 p=eye.transform.position;
            if(!primed||Mathf.Abs(p.x-cell.x)>=Pad||Mathf.Abs(p.y-cell.y)>=Vertical||Mathf.Abs(p.z-cell.z)>=Pad)
            {
                cell=p;primed=true;
                for(int i=0;i<items.Count;i++){
                    var item=items[i];
                    bool h=Reject(p,item.bounds,item.bulky);
                    if(h==item.hidden)continue;
                    if(item.o)item.o.layer=h?Hidden:item.layer;
                    item.hidden=h;items[i]=item;
                }
            }
        }
        void End(ScriptableRenderContext ctx,Camera c){
            if(c==eye && covered){eye.cullingMask=savedMask;covered=false;}
        }
        void OnDestroy(){
            RenderPipelineManager.beginCameraRendering-=Begin;RenderPipelineManager.endCameraRendering-=End;
            if(eye&&covered)eye.cullingMask=savedMask;
            if(eye&&originallyIncluded)eye.cullingMask|=Bit;
            foreach(var probe in probes)if(probe)probe.cullingMask&=~Bit;
            for(int i=0;i<items.Count;i++){var item=items[i];if(item.o&&item.o.layer==Hidden)item.o.layer=item.layer;}
            items.Clear();
        }
    }
    public sealed partial class SliceDemo
    {
        internal bool MobileFrameActive20=> !reloading && !paused && !mapOpen && !ReadingRecord && !Filming && !EpilogueActive && (duo!=null?OnDuty:Playing);
        internal bool MobileMonitorCover20=> cctv!=null && cctv.Viewing && !reloading && !Filming && !paused && !mapOpen && !ReadingRecord && !EpilogueActive && (duo!=null||Playing);
    }
}
