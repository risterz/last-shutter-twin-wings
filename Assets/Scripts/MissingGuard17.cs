// Twin Wings v17: local archive playback + host-checked optional evidence interactions.
using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        // Fixed storefronts, not the moving glazed doors. Two southern bays
        // of Plot Twist are accessible from the shared concourse in solo and co-op.
        internal static Vector3 Guard17Anchor(int id)
        {
            if (id==70) return new Vector3(24.255f,.860f,29.965f);
            if (id==74) return new Vector3(-8.45f,1.27f,.102f);
            return new Vector3(-5.855f,1.15f,-11.68f+(id-71)*1.03f);
        }
        readonly CoopSessionState guard17Solo=new CoopSessionState();
        CoopSessionState Guard17State => duo??guard17Solo;
        int Guard17Seed => duo!=null?duo.seed:(NightShift?NightSeed:17);
        int Guard17Actor => duo==null?0:guard;
        const float GuardTapeDuration=7.1f;
        int guard17Shown=-1, guard17Clip=-1;
        float guard17Age;
        bool guard17Installed;
        GameObject guard17Badge,guard17Slip;
        readonly Texture2D[] guard17Contact=new Texture2D[2];
        GUIStyle guard17Caption,guard17Clock;

        bool Guard17Able(int i)
        {
            if (!player || reloading || (uint)i>1u) return false;
            if (!IsCoop)
                return i==0 && Playing && !Filming && !paused && !mapOpen && !ReadingRecord && !player.Hidden;
            if (!OnDuty || !duo.Free(i) || duo.Locker(i)>=0) return false;
            if (i==guard) return !paused&&!mapOpen&&!ReadingRecord&&!player.Hidden;
            // Check the runner on the authoritative host using a fresh peer pose;
            // a paused host reading their own notebook is never a veto on the runner.
            return Present && Partner.Age<=.48f && (PeerFlag&20)==0;
        }

        float Guard17Distance(int i,int id)
        {
            if (!Guard17Able(i) || id<70||id>74) return float.PositiveInfinity;
            Vector3 f=IsCoop?Feet(i):Here, p=Guard17Anchor(id);
            if (Mathf.Abs(f.y)>.58f) return float.PositiveInfinity;
            float dx=f.x-p.x,dz=f.z-p.z;
            // Stand in front of the actual panel, never through a wall or on L2/B1.
            if (id==70 && (dz>.05f || Mathf.Abs(dx)>1.64f)) return float.PositiveInfinity;
            if (id>=71&&id<=73 && (dx<0f||Mathf.Abs(dz)>.78f)) return float.PositiveInfinity;
            if (id==74 && (f.x> -6.03f || dz<.01f)) return float.PositiveInfinity;
            float dist=dx*dx+dz*dz, radius=id==70?1.92f:id==74?1.52f:1.61f;
            if (dist>radius*radius) return float.PositiveInfinity;
            // In front of the cabinet; offset above/on-front of the prop, not through the solid it rests on.
            Vector3 eye=f+Vector3.up*SlicePlayer.EyeHeight;
            Vector3 face=id==70?p+new Vector3(0,.15f,-.06f):id==74?p+new Vector3(0,0,.055f):p+new Vector3(.08f,0,0);
            return Physics.Linecast(eye,face,1<<8,QueryTriggerInteraction.Ignore)?float.PositiveInfinity:dist;
        }

        int Guard17Target()
        {
            int a=Guard17Actor,best=-1;
            if (!Guard17Able(a)) return -1;
            float reach=float.PositiveInfinity;
            for(int id=70;id<=74;++id)
            {
                float d=Guard17Distance(a,id);
                if (d<reach) {reach=d;best=id;}
            }
            return best;
        }

        static string Guard17Letter(int target) => ((char)('A'+target-71)).ToString();
        string Guard17Lead()
        {
            int s=Guard17State.guardCase;
            if(s==0)return L10n.T("Missing Guard: play the old tape on the Security desk (G).","Pengawal Hilang: mainkan pita lama di meja Bilik Kawalan (G).");
            bool reader=Guard17Actor+1==Guard17State.guardReader;
            if(s==1)
            {
                if (!IsCoop || reader) return L10n.T("Tape A: Plot Twist, return pocket ","Pita A: Plot Twist, poket pulangan ")+Guard17Letter(GuardCase17.CorrectPocket(Guard17Seed))+
                    (IsCoop?L10n.T(". Tell your partner.",". Beritahu rakan anda."):".");
                return L10n.T("Meet your reader by radio. Which return pocket outside Plot Twist?","Hubungi rakan di meja rakaman. Poket pulangan mana di luar Plot Twist?");
            }
            if(s==2) return L10n.T("The slip says 03:14. Replay Tape B at Security.","Slip tertera 03:14. Mainkan Pita B di Bilik Kawalan.");
            if(s==3) return L10n.T("Tape B: recover the ID clipped to the south wall INSIDE Dr. Aduh.","Pita B: ambil kad pengenalan pada dinding selatan DI DALAM Dr. Aduh.");
            if(s==4) return L10n.T("Badge 04 recovered. Log the safe exit at the Security desk.","Kad 04 ditemui. Catat laporan keluar selamat di meja Bilik Kawalan.");
            return L10n.T("Missing Guard: closed. No. 04 escorted the last customer out.","Pengawal Hilang: kes selesai. Pengawal 04 mengiringi pelanggan terakhir keluar.");
        }

        string Guard17Prompt()
        {
            int id=Guard17Target(); if (id<0) return null;
            int s=Guard17State.guardCase;bool reader=Guard17Actor+1==Guard17State.guardReader;
            if(id==70)
            {
                if(s==0)return L10n.T("Play Tape A: the missing guard","Mainkan Pita A: pengawal hilang");
                if(s==1)return L10n.T("Replay Tape A: Plot Twist","Ulang Pita A: Plot Twist");
                if(s==2) return IsCoop&&!reader?L10n.T("Reader needed here for Tape B","Rakan di meja rakaman perlu mainkan Pita B"):L10n.T("Play Tape B at 03:14","Mainkan Pita B pada 03:14");
                if(s==3)return L10n.T("Replay Tape B: Dr. Aduh","Ulang Pita B: Dr. Aduh");
                if(s==4) return IsCoop&&!reader?L10n.T("Reader needed here to file the report","Rakan di meja rakaman mesti failkan laporan"):L10n.T("File the guard's clearance report","Failkan laporan keluar pengawal");
                return L10n.T("Review the closed case","Semak laporan kes selesai");
            }
            if(id==74) return s<3?L10n.T("Guard ID: check the archive first","Kad pengawal: semak rakaman dahulu"):
                s>3?L10n.T("ID recovered","Kad pengawal sudah ditemui"):
                (reader&&IsCoop?L10n.T("Your partner must recover the ID","Rakan anda perlu ambil kad pengawal"):L10n.T("Recover the guard's ID","Ambil kad pengawal"));
            if(s==1&&reader&&IsCoop)return L10n.T("Radio your partner the pocket letter","Beritahu rakan huruf poket melalui radio");
            return L10n.T("Inspect Plot Twist return pocket ","Periksa poket pulangan Plot Twist ")+Guard17Letter(id);
        }

        bool Guard17Apply(int i,int target,int extra)
        {
            if ((IsCoop&&!IsHost)||extra!=0 || float.IsInfinity(Guard17Distance(i,target))) return false;
            var q=Guard17State;
            return GuardCase17.Advance(ref q.guardCase,ref q.guardReader,Guard17Seed,IsCoop,i,target);
        }

        void Guard17Tick(float dt)
        {
            if (!guard17Installed && player && (Playing||IsCoop)) Guard17Build();
            var q=Guard17State;
            if (guard17Badge) guard17Badge.SetActive(q.guardCase<4);
            if (guard17Slip) guard17Slip.SetActive(q.guardCase<2);
            if (!Guard17Able(Guard17Actor)) {guard17Clip=-1;return;}
            int target=TwOptional21?twHit21.id:Guard17Target();
            if (target==70 && (TwOptional21 || MobileInput19.Down(KeyCode.I)))
            {
                guard17Clip=q.guardCase<2?0:q.guardCase<4?1:2;
                guard17Age=0f;
            }
            else if (target>=71 && target<=73 && (TwOptional21 || MobileInput19.Down(KeyCode.I)))
            {
                if(q.guardCase==1 && (!IsCoop||guard+1!=q.guardReader) && target!=GuardCase17.CorrectPocket(Guard17Seed))
                    Notify(L10n.T("Only till receipts. Check the pocket letter in Tape A.","Resit kedai sahaja. Semak huruf poket dalam Pita A."),3f);
                else if(q.guardCase==0) Notify(Guard17Lead(),3f);
            }
            if (guard17Clip>=0) {
                if (target!=70) guard17Clip=-1;
                else {guard17Age+=Mathf.Clamp(dt,0f,.10f);if(guard17Age>GuardTapeDuration)guard17Clip=-1;}
            }
            if(guard17Shown!=q.guardCase) {
                if(guard17Shown>=0 && q.guardCase>=2)Notify(Guard17Lead(),4.3f);
                guard17Shown=q.guardCase;
            }
        }

        void Guard17Build()
        {
            guard17Installed=true;
            var evidence=new GameObject("Case 04 / missing guard");evidence.transform.SetParent(transform,false);
            TwCache21(70,TwinQuestArt.Spawn("tape",evidence.transform,Guard17Anchor(70),Quaternion.identity));
            for(int n=0;n<3;++n){
                int id=71+n;var p=Guard17Anchor(id);var pack=TwinQuestArt.Spawn("evidence",evidence.transform,p,Quaternion.Euler(0,0,-90));
                TwCache21(id,pack);
                if(id==GuardCase17.CorrectPocket(Guard17Seed))guard17Slip=pack;
                var g=new GameObject("Pocket "+Guard17Letter(id));g.transform.SetParent(evidence.transform,false);g.transform.localPosition=p+new Vector3(.026f,.19f,0);
                // Unity TextMesh front is -Z; stock shop sign reads facing +X.
                g.transform.localRotation=Quaternion.Euler(0,-90,0);
                var t=g.AddComponent<TextMesh>();t.text=Guard17Letter(id);t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.characterSize=.052f;t.fontSize=56;t.color=new Color32(255,233,182,255);
            }
            guard17Badge=TwinQuestArt.Spawn("badge",evidence.transform,Guard17Anchor(74),Quaternion.Euler(90,0,0));TwCache21(74,guard17Badge);
        }

        // Independent from the live CCTV renderer: works when the relay cuts its
        // live feeds and cannot disturb its selected camera, radio or rescue puzzle.
        void Guard17Draw()
        {
            if(guard17Clip<0 || !Guard17Able(Guard17Actor) || hud==null || hud.Clean) return;
            int clip=guard17Clip;
            if(clip<2 && !guard17Contact[clip])guard17Contact[clip]=Resources.Load<Texture2D>("GuardArchive17/"+(clip==0?"Plot":"Clinic"));
            var oldMatrix=GUI.matrix;var oldTint=GUI.color;int oldDepth=GUI.depth;
            try {
                GUI.depth=-98;GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;
                bool mobile19=MobileViewport19.Active;float scaled=mobile19?Mathf.Min(Screen.width/760f,Screen.height/472f):Mathf.Min(Screen.width/1050f,Screen.height/680f);
                float w=460*scaled,h=193*scaled,x=mobile19?(Screen.width-w)*.5f:16*scaled,y=mobile19?Screen.height*.20f:88*scaled;
                GUI.matrix=Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.identity,Vector3.one*scaled);
                WorldHudMask21.Paint(new Rect(0,0,460,193));
                GUI.color=new Color(.035f,.064f,.068f,.96f);GUI.DrawTexture(new Rect(0,0,460,193),Texture2D.whiteTexture);
                GUI.color=new Color(.57f,.82f,.73f,1f);GUI.DrawTexture(new Rect(0,0,460,2),Texture2D.whiteTexture);GUI.color=Color.white;
                if(guard17Caption==null){
                    guard17Caption=new GUIStyle(GUI.skin.label){fontSize=14,fontStyle=FontStyle.Bold,alignment=TextAnchor.UpperLeft,wordWrap=true};
                    guard17Caption.normal.textColor=new Color(.91f,.91f,.82f);
                    guard17Clock=new GUIStyle(guard17Caption){fontSize=11,alignment=TextAnchor.MiddleLeft};
                    guard17Clock.normal.textColor=new Color(.53f,.84f,.76f);
                }
                GUI.Label(new Rect(10,5,444,22),clip==2?L10n.T("SECURITY   /   INCIDENT 04","KAWALAN   /   INSIDEN 04"):L10n.T("LOCAL DVR   /   RECOVERED SAMPLES","DVR TEMPATAN   /   SAMPEL RAKAMAN")+"     DVR-"+(clip==0?"A":"B"),guard17Clock);
                if(clip==2){
                    GUI.Label(new Rect(13,52,422,99),Guard17Lead(),guard17Caption);
                    GUI.Label(new Rect(13,154,400,26),L10n.T("LOG VERIFIED / END OF CASE","LOG DISAHKAN / KES SELESAI"),guard17Clock);return;
                }
                var tex=guard17Contact[clip];int f=Mathf.Clamp((int)(guard17Age/1.17f),0,4);
                if(tex) GUI.DrawTextureWithTexCoords(new Rect(10,30,236,138),tex,new Rect(f*.2f,0,.2f,1));
                GUI.Label(new Rect(257,30,196,23),(clip==0?"02:51:":"03:14:")+((clip==0?6:12)+f).ToString("00")+"  /  0"+(f+1),guard17Clock);
                string line;
                if (clip==0) line=f<2?L10n.T("No. 04 passes the bookshop alone.","Pengawal 04 melalui kedai buku seorang diri."):
                    L10n.T("He checks the returns at Plot Twist. Pocket ","Dia memeriksa barang pulangan di Plot Twist. Poket ")+Guard17Letter(GuardCase17.CorrectPocket(Guard17Seed))+".";
                else line=f<2?L10n.T("Dr. Aduh, 03:14. The guard turns back for a customer.","Dr. Aduh, 03:14. Pengawal berpatah balik untuk membantu pelanggan."):
                    L10n.T("His badge is clipped inside, on the south wall.","Kadnya disangkut di dalam kedai, pada dinding selatan.");
                GUI.Label(new Rect(257,59,193,105),line,guard17Caption);
                GUI.Label(new Rect(10,167,446,23),L10n.T("I  REPLAY     /     WALK AWAY TO LEAVE","I  ULANG     /     BEREDAR UNTUK KELUAR"),guard17Clock);
            } finally {GUI.color=oldTint;GUI.matrix=oldMatrix;GUI.depth=oldDepth;}
        }
    }
}
