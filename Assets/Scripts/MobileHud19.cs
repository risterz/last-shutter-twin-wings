using System;
using System.Runtime.InteropServices;
using UnityEngine;
namespace LastShutter
{
    // UI and renderer only, never an alternative gameplay/state machine.
    internal static class MobileViewport19 {
        internal static bool Active { get; private set; }
        internal static void Select(){
#if UNITY_WEBGL && !UNITY_EDITOR
            Active=TW19_UIReadMode()!=0;
            if(Active)TW19_UIArmAudio();
#endif
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]static extern int TW19_UIReadMode();
        [DllImport("__Internal")]static extern void TW19_UIArmAudio();
#endif
    }
    internal sealed partial class SliceDisplay {
        GUIStyle mobileStyle19;
        readonly GUIContent mobileContent19=new GUIContent();
        float MobileUnit19 => Mathf.Min(w/640f,h/355f);
        void Card19(float x,float y,float width,float height,string message,float size,Color tint,bool center=false) {
            if(string.IsNullOrEmpty(message)||width<1||height<1)return;
            WorldHudMask21.Paint(new Rect(x,y,width,height));
            if(mobileStyle19==null)mobileStyle19=new GUIStyle(GUI.skin.label){wordWrap=true,richText=false,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0)};
            float u=MobileUnit19;
            Fill(x,y,width,height,Ink); Fill(x,y,2*u,height,tint);
            var rect=new Rect(x+7*u,y+u,width-14*u,height-2*u);
            mobileContent19.text=message;
            mobileStyle19.fontStyle=FontStyle.Bold; mobileStyle19.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            mobileStyle19.normal.textColor=tint;
            int font=Mathf.Max(1,Mathf.RoundToInt(size*u)), lower=Mathf.Max(1,Mathf.RoundToInt((size-3)*u));
            mobileStyle19.fontSize=font;
            while(font>lower && mobileStyle19.CalcHeight(mobileContent19,rect.width)>rect.height)mobileStyle19.fontSize=--font;
            GUI.color=Color.white;GUI.Label(rect,mobileContent19,mobileStyle19);
        }
        // Keep objective text at native CSS resolution; no layout/DOM work on unchanged frames.
        // Only presentation is bridged; a hidden objective never changes progress or marker logic.
        string postedTask21,postedMeta21;
        int postedStamina21=-1;
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]static extern void TW21_UIObjective(string task,string meta,int stamina);
#endif
        void MobileObjective21(string task,string meta,float stamina){
#if UNITY_WEBGL && !UNITY_EDITOR
            int st=Mathf.RoundToInt(Mathf.Clamp01(stamina)*25);
            if(postedTask21==task && postedMeta21==meta && st==postedStamina21)return;
            postedTask21=task;postedMeta21=meta;postedStamina21=st;
            TW21_UIObjective(task??"",meta??"",st*4);
#endif
        }
        void MobileSoloHUD19(Camera camera,int leg,Vector3 goal,int prompt,bool hidden,float stamina,float danger,bool muted,Vector3 player,int relay,string notice,bool warn) {
            float u=MobileUnit19;
            var accent=leg==6?Tide:Gold;
            string floor=player.y< -8.5f?"B2":Dock?"B1":BetweenFloors(player)?L10n.T("TRANSIT","TRANSIT"):player.y>=2?"L2":"G";
            string right=Chapters[leg]+"   /   "+floor;
            if(Dock)right+="   "+Mathf.RoundToInt(100f*Mathf.Clamp01(DockProgress))+"%";
            if(muted)right+=L10n.T("   MUTED","   SENYAP");
            MobileObjective21(CurrentTask(player,leg),right,stamina);
            string alert=!string.IsNullOrEmpty(notice)?notice:SoundCue;
            if(string.IsNullOrEmpty(alert)&&DockPursuit)alert=L10n.T("She is in the loading bay","Dia sudah di dok pemunggahan");
            float mid=w*.5f,cw=w*.47f;
            if(!string.IsNullOrEmpty(alert))Card19(mid-cw*.5f,53*u,cw,37*u,alert,13,warn?Danger:Tide,true);
            if(!hidden) {
                Fill(mid-1.5f*u,h*.5f-1.5f*u,3*u,3*u,Paper);
                if(!BetweenFloors(player)&&(prompt==0||prompt==4)){
                    var dest=ObjectivePin(player,goal,leg);if(TryGuide(player,dest,leg,out var pinned))
                        Marker(camera,pinned,Dock?(DockOpen?L10n.T("EXIT","KELUAR"):L10n.T("CRANK","ENGKOL")):dest!=goal?(leg<3?L10n.T("WEST UP","NAIK BARAT"):L10n.T("EAST DN","TURUN TIMUR")):Tags[leg],accent);
                }
            }
            string msg=prompt==10?L10n.T("Feed control: choose 1, 2 or 3","Suis: pilih 1, 2 atau 3")+"   "+relay+"/3":
                prompt>10?SidePrompt:(prompt>0&&prompt<Prompts.Length?Prompts[prompt]:null);
            if(!string.IsNullOrEmpty(msg))Card19(mid-cw*.5f,h*.78f,cw,43*u,msg,15,Paper,true);
            if(danger>.3f&&!ReducedMotion){var tint=new Color(.65f,.1f,.04f,(danger-.3f)*.7f);Fill(0,0,w,2*u,tint);Fill(0,h-2*u,w,2*u,tint);}
        }
        void MobilePairHUD19(CoopSessionState d,int who,Vector3 p,Vector3 buddy,bool live,Camera camera,Vector3 goal,string marker,string order,string prompt,int id,float stamina,float threat,bool mute,string caption,bool warn,string signal,Vector3 ping,string pingLabel,bool hidden) {
            float u=MobileUnit19,mid=w*.5f,cw=w*.47f;
            bool locked=(d.down&(1<<who))!=0;
            string mate=live?CoopZone(buddy):L10n.T("Awaiting partner","Menunggu rakan");
            MobileObjective21(order,(who==0?"02  /  ":"01  /  ")+mate,stamina);
            var alert=!string.IsNullOrEmpty(signal)?signal:caption;
            if(!string.IsNullOrEmpty(alert))Card19(mid-cw*.5f,53*u,cw,37*u,alert,13,warn||d.down!=0?Danger:Tide,true);
            if(locked) {
                Card19(mid-cw*.5f,h*.41f,cw,70*u,L10n.T("Trapped. Knock or signal clear to your partner.","Terperangkap. Ketuk atau beri isyarat selamat kepada rakan."),16,Gold,true);
                if(d.rescue>0f)Fill(mid-cw*.5f,h*.41f+69*u,cw*Mathf.Clamp01(d.rescue/d.ReleaseSeconds),2*u,Tide);
            } else if(!hidden) {
                Marker(camera,goal,marker,d.down!=0?Danger:Gold);
                if(d.pingUntil>SliceDemo.CoopClock)Marker(camera,ping,pingLabel,d.pingKind>=4?Danger:Badge(d.pingBy));
                Fill(mid-1.5f*u,h*.5f-1.5f*u,3*u,3*u,Paper);
            }
            if(!string.IsNullOrEmpty(prompt)){
                float y=h*.78f; Card19(mid-cw*.5f,y,cw,43*u,prompt,15,Paper,true);
                float t=(id==59||id==60)?d.balance/CoopSessionState.BalanceSeconds:id>=50&&id<=54&&d.deskBy>=0&&(id==(int)d.FoodDesk||id==(int)d.FoodStamp)?(d.clock-d.chargeAt)/CoopSessionState.ShutterSeconds:id==(int)CoopId.Bypass&&d.bypass>=0?(d.clock-d.contactAt)/CoopSessionState.ContactTime:id==12?d.arm/12f:id==14?d.crank/20f:id==20||id==(int)CoopId.StaffRelease?d.rescue/d.ReleaseSeconds:id==(int)CoopId.Brace?1f-d.braceUsed/CoopSessionState.BraceLimit:0f;
                if(t>0)Fill(mid-cw*.5f,y+41*u,cw*Mathf.Clamp01(t),2*u,Tide);
            }
            if(threat>.3f&&!ReducedMotion){var tint=new Color(.65f,.1f,.04f,(threat-.3f)*.7f);Fill(0,0,w,2*u,tint);Fill(0,h-2*u,w,2*u,tint);}
        }
    }
}
