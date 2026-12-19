using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        float caseBookUntil;
        int caseVisitFrames;
        int casePage18;
        GUIStyle caseBody, caseLabel, caseKey;

        bool Optional17Usable => Playing && !reloading && !paused && !mapOpen && !ReadingRecord &&
            !Filming && !EpilogueActive && player && !player.Hidden &&
            (duo == null || (OnDuty && !Trapped && duo.Locker(guard)<0));

        // Simulate the world, not the local menu: pausing a host's own screen
        // in a co-op room must not pause the other player's projector.
        void Optional17Tick(float dt)
        {
            if (!Playing || !player || reloading || (duo!=null && !OnDuty)) return;
            Guard17Tick(dt);
            Screening17Tick(dt);
            Ah18Tick(dt); B218Tick(dt); Bag18Tick(dt);
            if (!Optional17Usable) return;
            if (caseVisitFrames<3) ++caseVisitFrames;
            if(Time.unscaledTime<caseBookUntil && MobileInput19.Down(KeyCode.Tab)) casePage18=(casePage18+1)%(duo==null?4:3);
            if (MobileInput19.Down(KeyCode.I) || TwOptional21)
            {
                int id=TwOptional21?twHit21.id:Guard17Target(); if(id<0) id=Screening17Target();
                if(id<0)id=Ah18Target();if(id<0)id=B218Target();if(id<0)id=Bag18Target();
                if(id<0) caseBookUntil=Time.unscaledTime<caseBookUntil?0f:float.PositiveInfinity;
                else
                {
                    caseBookUntil=0f;
                    if(duo==null) Optional17Apply(0,id,0);
                    else Request("use",id,0);
                }
            }
#if TWINS_QA
            Optional17Probe(); Observe18();
#endif
        }

        bool Optional17Apply(int actor,int id,int extra)
        {
            if (extra!=0 || id<70 || id>139 || player==null || reloading) return false;
            if (duo==null)
            {
                if(actor!=0 || !Optional17Usable) return false;
            }
            else
            {
                if(!IsHost || !OnDuty || !duo.Free(actor) || duo.Locker(actor)>=0) return false;
                if(actor==guard && !Optional17Usable) return false;
                if(actor!=guard && (!Present || Partner.Age>.40f || (PeerFlag&(4|16))!=0)) return false;
            }
            if(id<80)return Guard17Apply(actor,id,extra);
            if(id<90)return Screening17Apply(actor,id,extra);
            if(id<100)return Ah18Apply(actor,id,extra);
            if(id<120)return B218Apply(actor,id,extra);
            return Bag18Apply(actor,id,extra);
        }

        void OnGUI()
        {
            DrawOriginalHUD17();
            if (Event.current.type!=EventType.Repaint || !Optional17Usable || hud.Clean || caseVisitFrames<=0) return;
            DrawOptional17();
            Guard17Draw(); Bag18Draw();
        }

        static void CaseRect17(Rect r,Color c)
        {
            WorldHudMask21.Paint(r);
            Color was=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=was;
        }
        void DrawOptional17()
        {
            string hint=Guard17Prompt();
            if(string.IsNullOrEmpty(hint))hint=Screening17Prompt();
            if(string.IsNullOrEmpty(hint))hint=Ah18Prompt();
            if(string.IsNullOrEmpty(hint))hint=B218Prompt();
            if(string.IsNullOrEmpty(hint))hint=Bag18Prompt();
            bool book=Time.unscaledTime<caseBookUntil;
            bool intro=elapsed>2f && elapsed<12f;
            if(!book && string.IsNullOrEmpty(hint) && !intro)return;
            Matrix4x4 before=GUI.matrix;
            Color prior=GUI.color;
            try
            {
                bool phone=MobileViewport19.Active;
                float s=phone?Mathf.Min(Screen.width/700f,Screen.height/430f):Mathf.Min(Screen.width/1152f,Screen.height/648f);
                if(s<=0f)return;
                float sw=Screen.width/s,sh=Screen.height/s;
                GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
                GUI.color=Color.white;
                if(caseBody==null)
                {
                    caseBody=new GUIStyle(GUI.skin.label){fontSize=15,wordWrap=true,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(0,0,0,0)};
                    caseBody.normal.textColor=new Color(.94f,.95f,.92f);
                    caseLabel=new GUIStyle(caseBody){fontSize=12,fontStyle=FontStyle.Bold};
                    caseLabel.normal.textColor=new Color(.8f,.76f,.52f);
                    caseKey=new GUIStyle(caseBody){fontSize=15,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
                }
                string top=L10n.T("NIGHT SHIFT   /   OPTIONAL CASE FILES","SYIF MALAM   /   FAIL KES PILIHAN");
                if(book)
                {
                    float w=phone?Mathf.Min(520f,sw*.68f):Mathf.Min(410f,sw*.40f),x=phone?(sw-w)*.5f:sw-w-26,y=phone?sh*.18f:sh*.26f;
                    string a,b,ta,tb;
                    if(casePage18==0){ta=L10n.T("AFTER HOURS","SYIF LEWAT");a=Ah18Lead();tb=L10n.T("CAR PARK B2","TEMPAT LETAK KERETA B2");b=B218Lead();}
                    else if(casePage18==1){ta=L10n.T("THE UNCLAIMED BAG","BEG TANPA PEMILIK");a=Bag18Lead();tb=L10n.T("FIELD PROCEDURE","TATACARA SIASATAN");b=L10n.T("Inspect each record with I. At the register, compare descriptions before filing.","Tekan I untuk menyiasat. Di kaunter, bandingkan keterangan sebelum merekodkan padanan.");}
                    else if(duo==null && casePage18==3){ta=L10n.T("LAST CALL","PANGGILAN TERAKHIR");a=LastCallLead23;tb=L10n.T("INCIDENT RECORD","REKOD KEJADIAN");b=LastCallRecord23;}
                    else{ta=L10n.T("MISSING GUARD","PENGAWAL HILANG");a=Guard17Lead();tb=L10n.T("LAST SCREENING","TAYANGAN TERAKHIR");b=Screening17Lead();}
                    float ha=Mathf.Max(38f,caseBody.CalcHeight(new GUIContent(a),w-36));
                    float hb=Mathf.Max(38f,caseBody.CalcHeight(new GUIContent(b),w-36));
                    float h=112+ha+hb;
                    CaseRect17(new Rect(x,y,w,h),new Color(.035f,.067f,.066f,.96f));
                    CaseRect17(new Rect(x,y,3,h),new Color(.76f,.61f,.28f,1));
                    GUI.Label(new Rect(x+17,y+9,w-35,21),top,caseLabel);
                    GUI.Label(new Rect(x+17,y+37,w-35,17),ta,caseLabel);
                    GUI.Label(new Rect(x+17,y+55,w-35,ha),a,caseBody);
                    GUI.Label(new Rect(x+17,y+62+ha,w-35,17),tb,caseLabel);
                    GUI.Label(new Rect(x+17,y+81+ha,w-35,hb),b,caseBody);
                    GUI.Label(new Rect(x+17,y+h-24,w-35,18),(casePage18+1)+"/"+(duo==null?"4":"3")+(phone?L10n.T("    Next page  ·  Close notes","    Hal. berikut  ·  Tutup nota"):"    [Tab] "+L10n.T("Next    [I] Close notebook","Seterusnya    [I] Tutup buku nota")),caseLabel);
                }
                else
                {
                    string msg=string.IsNullOrEmpty(hint)?L10n.T("Optional cases: open your notebook","Kes pilihan: buka buku nota"):hint;
                    float w=Mathf.Clamp(caseBody.CalcSize(new GUIContent(msg)).x+68,230f,Mathf.Min(545f,sw*.58f)),x=(sw-w)*.5f;
                    float textH=Mathf.Max(20,caseBody.CalcHeight(new GUIContent(msg),w-61));
                    float y=phone?sh*.63f:sh*.70f,h=textH+13;
                    CaseRect17(new Rect(x,y,w,h),new Color(.025f,.05f,.053f,.91f));
                    CaseRect17(new Rect(x+7,y+4,33,h-8),new Color(.30f,.40f,.37f,1));
                    GUI.Label(new Rect(x+7,y+2,33,h-4),"I",caseKey);
                    GUI.Label(new Rect(x+48,y+4,w-55,h-8),msg,caseBody);
                }
            }
            finally {GUI.matrix=before;GUI.color=prior;}
        }
    }
}
