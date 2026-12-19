using System.Runtime.InteropServices;
using UnityEngine;

namespace LastShutter
{
    // Native cards are drawn on the WebGL canvas, not DOM nodes. Remember exactly what was painted.
    // All rectangles are normalized top-left screen UV; no per-frame lists/allocations or per-move JS work.
    internal static class WorldHudMask21
    {
        static readonly Rect[] boxes=new Rect[32];static int frame=-100,count;
        internal static void Paint(Rect r)
        {
            if(!MobileViewport19.Active || Event.current==null || Event.current.type!=EventType.Repaint || r.width<4 || r.height<4)return;
            int f=Time.frameCount;if(frame!=f){frame=f;count=0;}if(count>=boxes.Length)return;
            var m=GUI.matrix;var a=m.MultiplyPoint3x4(new Vector3(r.xMin,r.yMin,0));var b=m.MultiplyPoint3x4(new Vector3(r.xMax,r.yMax,0));
            boxes[count++]=Rect.MinMaxRect(a.x/Screen.width,a.y/Screen.height,b.x/Screen.width,b.y/Screen.height);
        }
        internal static bool Covers(float x,float y)
        {
            if(Time.frameCount-frame>1)return false;
            var p=new Vector2(x,1f-y);for(int i=0;i<count;i++)if(boxes[i].Contains(p))return true;return false;
        }
    }
    internal sealed partial class SliceProps
    {
        // Exact source meshes are better than their stand's movement collider, especially for
        // the credit-card-sized pass and the three independent feed toggles.
        internal Transform TouchPart21(int key) {
            switch(key) {
                case 0:return pass; case 1:return stockDoor;case 2:return fuse;
                case 3:return keycard;case 4:return lever;
                case 9:return fob?fob.transform:null;
                case 10:case 11:case 12:case 13:return assignment[key-10]?assignment[key-10].transform:null;
                case 14:case 15:return wallBoxes[key-14]?wallBoxes[key-14].transform.Find("Fuse"):null;
                case 16:return overrideGrip;
                case 17:return staffHandle;
                case 18:return braceHandle;
                default:return key>=5 && key<=8 && key-5<switches.Length?switches[key-5]:null;
            }
        }
    }
    public sealed partial class SliceDemo
    {
        [StructLayout(LayoutKind.Sequential)] struct TouchFrame21 { public int state,gesture;public float x,y; }
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void TW21_ReadTap(out TouchFrame21 p);
#endif
        struct TouchHit21 { public int kind,id,sub;public float distance; }
        TouchHit21 twHit21,twPin21;
        int twGesture21; bool twHold21,twTap21,twFilter21,twDidHold21;
        ActionPoint twWant21; int twSub21;
        Ray twRay21;
        readonly RaycastHit[] twBlocks21=new RaycastHit[12];
        readonly Renderer[][] twArt21=new Renderer[150][];
        internal void TwCache21(int ix,GameObject g) { if(g)twArt21[ix]=g.GetComponentsInChildren<Renderer>(true); }
        bool Want21(ActionPoint point)=>!twFilter21||twWant21==point;
        Vector3 TwAim21=>twFilter21?twRay21.direction:view.transform.forward;
        bool TwOptional21=>twTap21 && twHit21.kind==3;
        static bool HoldId21(int id)=>id==12||id==14||id==20||id==29||id==33||id==34||id==50||id==51||id==59||id==60;
        // Old peers receive only the grip bit. Do not send a screen hold that could be resolved as another eligible station.
        static readonly int[] twGrips21={12,14,20,29,33,34,50,51,59,60};
        bool UniqueGrip21(int selected){
            if(IsHost)return true;
            foreach(int id in twGrips21)if(id!=selected && duo.Available(guard,(CoopId)id) && Reach(guard,(CoopId)id))return false;
            return true;
        }
        void TwRead21()
        {
            twTap21=twHold21=false; twHit21=default;
#if UNITY_WEBGL && !UNITY_EDITOR
            if(!MobileInput19.Active){twGesture21=0;return;}
            TW21_ReadTap(out var p);
            if(p.state==0){twGesture21=0;return;}
            if(!Optional17Usable || !view || cctv==null || cctv.Viewing || Time.unscaledTime<caseBookUntil ||
                !CoopNetClient.AllowGameplay || (duo!=null && (!CoopNetClient.Active || CoopNetClient.LinkHeld || linkBarrierFrame==Time.frameCount))){
                twGesture21=p.gesture;twPin21=default;return;
            }
            // Normalized viewport coordinates stay independent of CSS, DPR and dynamic 3D render scale.
            if(!(p.x>=0f&&p.x<=1f&&p.y>=0f&&p.y<=1f) || WorldHudMask21.Covers(p.x,p.y)){twGesture21=p.gesture;twPin21=default;return;}
            twRay21=view.ViewportPointToRay(new Vector3(p.x,p.y,0f));
            twHit21.distance=6f;
            if(duo==null) PickSolo21(); else PickCoop21();
            PickCases21();
            if(twGesture21!=p.gesture) {twPin21=twHit21;twGesture21=p.gesture;twDidHold21=false;}
            bool same=twHit21.kind!=0 && twPin21.kind==twHit21.kind && twPin21.id==twHit21.id && twPin21.sub==twHit21.sub;
            if(!same) {twPin21=default;return;} // drift off the bound target never transfers a hold to its neighbour
            bool continuous=twHit21.kind==1 ? twHit21.id==(int)ActionPoint.Crank : twHit21.kind==2 && HoldId21(twHit21.id);
            twHold21=p.state==2 && continuous && (twHit21.kind!=2 || UniqueGrip21(twHit21.id));
            twDidHold21|=twHold21;
            twTap21=p.state==1 && !continuous && !twDidHold21;
#endif
        }
        bool Clear21(float distance,Bounds b,string support)
        {
            // Query only in front of the touched visual. No through-wall actions. A few v20
            // movement boxes intentionally cover the art mounted on them (especially low seats).
            // Ignore only the named item's own support, geometrically matched, never another wall.
            float limit=distance-.008f;if(limit<=0)return true;
            int n=Physics.RaycastNonAlloc(twRay21,twBlocks21,limit,1<<8,QueryTriggerInteraction.Ignore);
            if(n==twBlocks21.Length)return false;
            for(int i=0;i<n;i++){
                Collider c=twBlocks21[i].collider;
                if(support!=null && c.name==support && c.bounds.SqrDistance(b.center)<.13f)continue;
                return false;
            }
            return true;
        }
        void Hit21(int kind,int id,int sub,Bounds b,string support=null)
        {
            // Small fixed padding makes thin paper and individual switches usable without expanding a station into a full screen button.
            b.Expand(.026f);
            if(!b.IntersectRay(twRay21,out float t) || !(t>=0f && t<twHit21.distance) || !Clear21(t,b,support))return;
            if(kind==1 && !SoloLegal21((ActionPoint)id,sub))return;
            if(kind==2 && (!duo.Available(guard,(CoopId)id)||!Reach(guard,(CoopId)id)))return;
            twHit21=new TouchHit21{kind=kind,id=id,sub=sub,distance=t};
        }
        void Box21(int k,int id,int sub,Vector3 c,float x,float y,float z,string support=null) =>
            Hit21(k,id,sub,new Bounds(c,new Vector3(x,y,z)),support);
        void Art21(int k,int id,int sub,int index,string support=null)
        {
            var parts=twArt21[index]; if(parts==null)return;
            for(int n=0;n<parts.Length;n++){var r=parts[n];if(r && !(r is UnityEngine.ParticleSystemRenderer) && r.enabled && r.gameObject.activeInHierarchy)Hit21(k,id,sub,r.bounds,support);}
        }
        void Part21(int k,int id,int sub,int part,string support=null)
        {
            int index=130+part;
            if(twArt21[index]==null && props.TouchPart21(part))TwCache21(index,props.TouchPart21(part).gameObject);
            Art21(k,id,sub,index,support);
        }
        bool SoloLegal21(ActionPoint id,int sub)
        {
            int locker=nearbyLocker,shop=shopId,rec=recordId;string hint=shopHint;
            twFilter21=true;twWant21=id;twSub21=sub;
            try {return Nearby()==id && (id!=ActionPoint.Shop||shopId==sub);}
            finally {twFilter21=false;nearbyLocker=locker;shopId=shop;recordId=rec;shopHint=hint;}
        }
        void UseSolo21()
        {
            ActionPoint id=(ActionPoint)twHit21.id;twFilter21=true;twWant21=id;twSub21=twHit21.sub;
            try {
                if(Nearby()!=id || (id==ActionPoint.Shop && shopId!=twSub21))return;
                if(id==ActionPoint.Relay && twSub21>0){EnterRelay(twSub21);return;}
                Interact(id);
            } finally {twFilter21=false;}
            available=Nearby();
        }
        void PickSolo21()
        {
            if(props==null||shops==null||bay==null)return;
            if(InBasement){
                Box21(1,(int)ActionPoint.ReturnLift,0,bay.ReturnCall,.38f,.68f,.25f);
                Box21(1,(int)ActionPoint.Crank,0,bay.CrankPoint,.79f,.79f,.23f);
                Box21(1,(int)ActionPoint.LoadingExit,0,bay.EscapePoint+Vector3.up*1.24f,3.5f,2.45f,.26f);
                return;
            }
            PickLastCall23();
            if(stage==Stage.Pass){
                Part21(1,(int)ActionPoint.Pass,0,0,"Dispatch desk");
                Box21(1,(int)ActionPoint.Pass,1,SliceProps.Diagram,.65f,.63f,.11f,"Feed order stand");
            }
            if(stage==Stage.Cabinet)Part21(1,(int)ActionPoint.Cabinet,0,1,"Stores locker");
            if(stage==Stage.Fuse)Part21(1,(int)ActionPoint.Cartridge,0,2,"Stores locker");
            if(stage==Stage.Breaker){
                Part21(1,(int)ActionPoint.Switch,0,4,"Distribution box");
                Box21(1,(int)ActionPoint.Switch,0,SliceProps.Breaker+Vector3.back*.17f,.75f,.72f,.15f,"Distribution box");
                Box21(1,(int)ActionPoint.Switch,0,SliceProps.Relay,.78f,.87f,.17f,"Feed control");
            }
            if(stage==Stage.Sequence)for(int i=1;i<=3;i++)Part21(1,(int)ActionPoint.Relay,i,4+i,"Feed control");
            if(stage==Stage.Keycard)Part21(1,(int)ActionPoint.Card,0,3,"Security return");
            if(stage==Stage.Exit){
                Box21(1,(int)ActionPoint.Gate,0,SliceProps.Exit+Vector3.up*1.4f,3.15f,2.8f,.50f,"South exit");
                Box21(1,(int)ActionPoint.Lift,0,bay.HallCall,.38f,.68f,.25f);
            }
            for(int i=0;i<props.LockerCount;i++)Box21(1,(int)ActionPoint.Locker,i,props.LockerTarget(i)+Vector3.down*.25f,.15f,2.0f,.94f);
            Box21(1,(int)ActionPoint.Cctv,0,cctv.EyePoint,.92f,.53f,.20f);
            Box21(1,(int)ActionPoint.Radio,0,cctv.RadioPoint,.32f,.40f,.24f);
            if(shops.TryFind(view.transform.position,twRay21.direction,out int id,out _)){
                Vector3 c=id==ShopAccess.Cell?shops.BatteryPoint:id==ShopAccess.Lever?shops.ShortcutPoint:id==ShopAccess.LeftDock?shops.LeftPoint:shops.RightPoint;
                Box21(1,(int)ActionPoint.Shop,id,c,.25f,id<=2?.4f:.24f,.25f);
            }
            for(int i=0;i<3;i++)Box21(1,(int)ActionPoint.Record,i,RecordFace(i),.34f,.45f,.15f);
        }
        void PickCoop21()
        {
            if(!OnDuty||props==null)return;
            for(int i=0;i<=60;i++){
                if(i==24 || (i>=30 && i!=33&&i!=34&&i<50))continue;
                Vector3 p=CoopPoint(i);
                if((p-twRay21.origin).sqrMagnitude>36f)continue;
                if(i==0){Part21(2,0,0,0,"Dispatch desk");continue;}
                if(i==11){Part21(2,11,0,3,"Security return");continue;}
                if(i==3){Part21(2,i,0,9,"Feed order stand");continue;}
                if(i==4||i==5||i==6||i==19){Part21(2,i,0,i==4?13:i==5?12:i==6?10:11);continue;}
                if(i==7||i==8||i==9){Part21(2,i,0,i==7?2:i==8?14:15,i==7?"Stores locker":"Night Works | Cabinet");continue;}
                if(i==10 && duo.installed){for(int j=1;j<=4;j++)Part21(2,i,j,4+j,"Feed control");continue;}
                if(i==10 && !duo.installed)Box21(2,i,0,SliceProps.Breaker+Vector3.back*.18f,.75f,.72f,.18f,"Distribution box");
                float w=.38f,h=.42f,d=.25f;
                if(i==13){w=3.15f;h=2.8f;d=.5f;}
                else if(i==14){w=h=.79f;}
                else if(i>=20&&i<=23){w=.18f;h=1.91f;d=.94f;p.y-=.20f;}
                else if(i==10||i==12||i==29||i==17||i==50||i==51||i==55){w=.81f;h=.58f;}
                else if(i==7){w=.67f;h=.86f;}
                else if(i==1||i==33){w=.22f;d=.45f;h=.55f;}
                Box21(2,i,0,p,w,h,d,i==13?"South exit":i==10?"Feed control":null);
            }
        }
        void PickCases21()
        {
            int a=Guard17Actor;
            for(int id=70;id<=74;id++)if(!float.IsInfinity(Guard17Distance(a,id)))Art21(3,id,0,id);
            int f=Screening17Target();if(f>=80)Art21(3,f,0,f==80?80:81,f==80?"Low banquette":"CSG / cast base footprint");
            int flow=Ah18Target();if(flow>=0)Box21(3,flow,0,new Vector3(2.15f,1.16f,-5.58f),1.10f,.99f,.105f);
            int v=B218Target();if(v>=0){
                if(v==100)Box21(3,v,0,new Vector3(-2.4f,-4.65f,12.205f),.77f,1.05f,.12f);
                else if(v==101)Box21(3,v,0,new Vector3(-17.8f,-9.72f,13.20f),.77f,1.05f,.12f);
                else if(v==102)Box21(3,v,0,new Vector3(-28,-9.55f,17.25f),1.20f,.72f,.15f);
                else if(v<=105)Box21(3,v,0,new Vector3(-28+(v-103)*5,-10.36f,28),.38f,1.28f,.36f);
                else Box21(3,v,0,new Vector3(-23,-10.96f,35.45f),5.3f,.12f,2.9f);
            }
            if(!bagArt)return;
            for(int k=0;k<5;k++){
                if((k==0&&B18S.bag18Outcome>0)||float.IsInfinity(Bag18Range(Bag18Actor,k)))continue;
                int id=k==3?123+bagChoice:k==4?127:120+k,ix=115+k;
                if(twArt21[ix]==null)TwCache21(ix,bagArt.props[k]);
                Art21(3,id,k,ix,k<2?"Low banquette":null);
            }
        }
    }
}
