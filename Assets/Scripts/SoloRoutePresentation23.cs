using UnityEngine;
using System.Runtime.InteropServices;
namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        readonly SoloRouteNotes23 routeNotes23=new SoloRouteNotes23();
        bool routeOpen23;
        int routeSignature23=-1, phase23;
        string routePlace23="",routeLead23="",routeDetail23="",routeTrip23="";
#if UNITY_WEBGL && !UNITY_EDITOR
        bool ownsNotebookTab23;
        [DllImport("__Internal")]static extern void TW23_NotebookTab(int owned);
        [DllImport("__Internal")]static extern int TW23_RouteCommand();
        [DllImport("__Internal")]static extern void TW23_RouteView(int mode,int bm,string place,string lead,string detail,string trip);
#endif
        // Called before the original state dispatch. Simulation/input ownership stays with v22.
        void RouteFrame23()
        {
            bool solo=duo==null && !reloading && Playing && player && CoopNetClient.AllowGameplay;
            bool map=solo && mapOpen && !ReadingRecord && !EpilogueActive && !paused;
            bool touch=MobileViewport19.Active && MobileInput19.Active;
            #if UNITY_WEBGL && !UNITY_EDITOR
            bool tab=Optional17Usable && !touch && Application.isFocused && CoopNetClient.AllowGameplay &&
                !cctv.Viewing && Time.unscaledTime<caseBookUntil;
            if(tab!=ownsNotebookTab23){ownsNotebookTab23=tab;TW23_NotebookTab(tab?1:0);}
#endif
            bool upper=solo && player.transform.position.y>=2f;
            if(solo){
                var pk=soloPark18;
                bool b2=(pk.b2Mask18&1)!=0;
                phase23=SoloRouteNotes23.Phase(Leg,InBasement,b2,InBasement && bay.Open,pk.b2Dispatch18!=0,pk.b2Step18);
                bool free=Application.isFocused && !mapOpen && !paused && !Filming && !ReadingRecord && !EpilogueActive &&
                    !player.Hidden && !cctv.Viewing && !(Time.unscaledTime<caseBookUntil);
                routeNotes23.See(phase23,free,Time.unscaledDeltaTime);
            }
            if(!map)routeOpen23=false;
            else{
                bool pressed=MobileInput19.Down(KeyCode.Q);
#if UNITY_WEBGL && !UNITY_EDITOR
                if(touch && TW23_RouteCommand()!=0)pressed=true;
#endif
                if(!touch && Input.GetMouseButtonDown(0) && hud.RouteButtonHit23(Input.mousePosition,phase23>=9,routeOpen23))pressed=true;
                if(pressed)routeOpen23=!routeOpen23;
            }
            int status=!map?0:routeOpen23?2:1;
            // Cache all state affecting copy; no DOM writes, string composition or UI layouts in play.
            int sig=!map?0:(status | (phase23<<2) | ((NightSite+1)<<7) | (routeNotes23.Tier<<10) |
                (upper?1<<12:0) | (L10n.BM?1<<13:0) | (routeNotes23.Tripped?1<<14:0) | (touch?1<<15:0));
            if(sig==routeSignature23)return;
            int prior=routeSignature23;routeSignature23=sig;
            if(map){
                bool bm=L10n.BM;
                routePlace23=SoloRouteNotes23.Place(phase23,NightSite,bm);
                routeLead23=routeNotes23.Tier<1?L10n.T("Keep exploring. A landmark will be noted here if this task takes a while.","Teruskan mencari. Jika tugas ini mengambil masa, petunjuk lokasi akan muncul di sini."):SoloRouteNotes23.Landmark(phase23,NightSite,upper,bm);
                routeDetail23=routeNotes23.Tier<2?"":SoloRouteNotes23.Detail(phase23,bm);
                routeTrip23=routeNotes23.Tripped?SoloRouteNotes23.Recovery(bm):"";
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            if((touch && map)||(prior>=0&&(prior&(1<<15))!=0))
                TW23_RouteView(touch?status:0,L10n.BM?1:0,routePlace23,routeLead23,routeDetail23,routeTrip23);
#endif
        }
        void DrawRouteMap23(){
            bool mob=MobileViewport19.Active && MobileInput19.Active;
            if(!routeOpen23 || mob)hud.Map(player.transform.position,Goal,Leg,player.transform.eulerAngles.y,RelayHint);
            if(!mob)hud.RouteDraw23(phase23>=9,routeOpen23,routePlace23,routeLead23,routeDetail23,routeTrip23);
        }
        void SoloRelayTrip23(){
            routeNotes23.RelayTripped();
            string copy=MobileViewport19.Active&&MobileInput19.Active?
                L10n.T("Switches reset. Your feed order is under Tools > Map.","Suis ditetapkan semula. Semak urutan di Alat > Peta."):
                L10n.T("Switches reset. Your saved feed order is on the map [M].","Suis ditetapkan semula. Semak urutan pada peta [M].");
            Notify(copy,3.1f,true);
        }
    }
    internal sealed partial class SliceDisplay
    {
        GUIStyle routeStyle23;
        static Rect RouteButton23(float width,float height,bool b2,bool open)
        {
            if(open)return new Rect((width-670f)*.5f+449f,(height-370f)*.5f+16f,205f,40f);
            return b2?new Rect((width-920f)*.5f+485f,(height-560f)*.5f+10f,211f,40f):
                new Rect((width-988f)*.5f+262f,(height-600f)*.5f+10f,246f,40f);
        }
        internal bool RouteButtonHit23(Vector3 position,bool b2,bool open)
        {
            float s=UiScale;
            return RouteButton23(Screen.width/s,Screen.height/s,b2,open).Contains(new Vector2(position.x/s,(Screen.height-position.y)/s));
        }
        void RouteParagraph23(float x,ref float y,float width,string msg,int font,Color color)
        {
            if(string.IsNullOrEmpty(msg))return;
            if(routeStyle23==null)routeStyle23=new GUIStyle(GUI.skin.label){wordWrap=true,richText=false,alignment=TextAnchor.UpperLeft,padding=new RectOffset(0,0,0,0)};
            routeStyle23.fontSize=font;routeStyle23.normal.textColor=color;
            var content=new GUIContent(msg);float ht=Mathf.Ceil(routeStyle23.CalcHeight(content,width))+2;
            GUI.color=Color.white;GUI.Label(new Rect(x,y,width,ht),content,routeStyle23);y+=ht+15f;
        }
        internal void RouteDraw23(bool b2,bool open,string place,string lead,string extra,string trip)
        {
            if(open){
                float x=(w-670f)*.5f,y=(h-370f)*.5f;
                Fade(.83f);Fill(x,y,670,370,Night);Fill(x,y,670,3,Tide);
                Text(x+23,y+17,400,34,L10n.T("SOLO  /  FIELD NOTES","SOLO  /  NOTA RONDAAN"),18,Tide,true);
                Fill(x+23,y+65,624,1,Rim);
                float top=y+84;
                RouteParagraph23(x+24,ref top,620,place,27,Gold);
                RouteParagraph23(x+24,ref top,620,lead,20,Paper);
                RouteParagraph23(x+24,ref top,620,extra,19,Paper);
                RouteParagraph23(x+24,ref top,620,trip,17,Gold);
            }
            Rect b=RouteButton23(w,h,b2,open);
            Fill(b.x,b.y,b.width,b.height,Night);Fill(b.x,b.y,b.width,2,Tide);
            Text(b.x+7,b.y+4,b.width-14,b.height-8,open?L10n.T("[Q]  Back to map","[Q]  Kembali ke peta"):L10n.T("[Q]  Field notes","[Q]  Nota rondaan"),16,Paper,true,true);
        }
    }
}
