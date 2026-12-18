using UnityEngine;
using System.Collections.Generic;

namespace LastShutter
{
    internal sealed partial class SliceDisplay
    {
        readonly List<Vector3> pathPair = new List<Vector3>(72);
        Vector3 pairStart,pairGoal;
        int pairMask=-1;
        bool pairUpper;

        bool MapDeck(Vector3 p) => Dock ? p.y< -3f && p.y> -8.5f : upperPlan ? p.y>=2f : p.y>=-3f && p.y<2f;

        // Labels offset into the wall or onto the back of the appliance.
        // The approach, partner positions and route remain on the walkable side.
        void WingTag(Vector2 o,Vector3 p,string text,float offX,float offY,float width,Color tint)
        {
            Vector2 anchor=Project(o,p), label=anchor+new Vector2(offX,offY);
            Stroke(anchor,label,1.3f,tint);
            Fill(anchor.x-2,anchor.y-2,4,4,tint);
            Fill(label.x-width*.5f-1,label.y-9,width+2,18,Night);
            Fill(label.x-width*.5f,label.y-8,width,16,tint);
            Text(label.x-width*.5f,label.y-8,width,16,text,11,Night,true,true);
        }

        void WingStations(Vector2 o,float x,float y)
        {
            if (Dock)
            {
                Text(x+38,y+95,234,24,L10n.T("LOADING BAY", "DOK PEMUNGGAHAN"),14,Tide,true,true);
                Fill(x+39,y+123,232,2,Rim);
                Text(x+280,y+150,318,23,L10n.T("PLANT ROOM   /   BILIK LOJI", "BILIK LOJI"),14,East,true,true);
                Text(x+280,y+173,318,20,L10n.T("01 - 03   GAUGES      /      A + B   PANELS", "01 - 03   TOLOK      /      A + B   PANEL"),11,Grey,true,true);
                Fill(x+281,y+199,316,2,Rim);
                WingTag(o,MaintenanceWing.Stand(0),"LOG",29,0,35,Paper);
                WingTag(o,MaintenanceWing.Stand(1),"01",-25,17,23,East);
                WingTag(o,MaintenanceWing.Stand(2),"02",18,-22,23,East);
                WingTag(o,MaintenanceWing.Stand(3),"03",-25,-17,23,East);
                WingTag(o,MaintenanceWing.Stand(4),"A",24,17,19,Tide);
                WingTag(o,MaintenanceWing.Stand(5),"B",24,-17,19,Tide);
            }
            else
            {
                Text(x+419,y+519,202,22,L10n.T("FOOD COURT   /   MEDAN SELERA", "MEDAN SELERA"),11,Gold,true,true);
                WingTag(o,FoodCourtWing.Stand(0),"CCTV 1",39,-8,51,Paper);
                WingTag(o,FoodCourtWing.Stand(1),"CCTV 2",39,5,51,Paper);
                WingTag(o,FoodCourtWing.Stand(2),"A",-15,-21,18,Tide);
                WingTag(o,FoodCourtWing.Stand(3),"B",-25,14,18,Tide);
                WingTag(o,FoodCourtWing.Stand(4),"C",15,-21,18,Tide);
            }
        }

        internal void CoopMap(CoopSessionState d,Vector3 p,Vector3 buddy,bool live,
            Vector3 pin,Vector3 approach,string marker,string order,string signal,Vector3 ping,
            string top,string ground,string lower,Vector3 rescueAt)
        {
            if(p.y< -8.5f){ParkMap18(p,buddy,live);return;}
            upperPlan=p.y>=2f;
            int open=CoopStores.OpenMask;
            bool changed=!floorBuilt || Dock!=surveyedDock || DockOpen!=surveyedDoor ||
                Shortcut!=surveyedShortcut || pairMask!=open || pairUpper!=upperPlan;
            if (changed) { SurveyFloor();pairMask=open;pairUpper=upperPlan; }
            float x=(w-988f)*.5f,y=(h-600f)*.5f, sx=x+654f;
            var origin=new Vector2(x+318,y+306);
            if(Dock && CoopStores.Expanded) origin.x-=12.5f*ScaleMetres;
            Fade(.84f);Fill(x,y,988,600,Night);Fill(x,y,988,3,Tide);
            Fill(x+634,y+64,1,510,Rim);Fill(x+22,y+61,944,1,Rim);
            Text(x+22,y+12,310,38,Dock?L10n.T("B1 / SERVICE FLOOR", "B1 / ARAS SERVIS"):upperPlan?L10n.T("LEVEL 2", "ARAS 2"):L10n.T("GROUND FLOOR", "ARAS BAWAH"),24,Paper,true);
            Text(x+351,y+15,361,33,L10n.T("TWIN WINGS   /   NIGHT DIRECTORY", "TWIN WINGS   /   DIREKTORI MALAM"),13,Grey,true);
            Key(x+799,y+20,66,"M / ESC",Tide);Text(x+877,y+15,98,32,L10n.T("Close map", "Tutup peta"),14,Paper,true);
            if (Dock) DrawDock(origin);
            else if (upperPlan) DrawUpper(origin);
            else
            {
                for(int i=0;i<4;++i)
                {
                    var centre=CoopStores.Point(i);
                    Region(origin,centre.x<0?centre.x-.22f:centre.x-3.23f,centre.z-(i==2?2.75f:3.05f),
                        3.45f,i==2?5.50f:6.10f,centre.x<0?WestFloor:EastFloor);
                }
                DrawFloor(origin);DrawStores(x,y,origin);
                foreach(var l in Hides) LockerPin(Project(origin,l));
            }
            if (!Dock) DrawEscalators(origin);
            if (CoopStores.Expanded && !upperPlan) WingStations(origin,x,y);
            if (changed || (p-pairStart).sqrMagnitude>.24f || (approach-pairGoal).sqrMagnitude>.04f)
            {
                pairStart=p;pairGoal=approach;
                Vector3 far=approach;far.y=Dock?-6f:upperPlan?4f:0f;
                pathPair.Clear();
                if (!BetweenFloors(p)) GhostPursuit.TryMapRoute(p,far,pathPair);
            }
            for (int n=1;n<pathPair.Count;++n)
                Stroke(Project(origin,pathPair[n-1]),Project(origin,pathPair[n]),2.9f,RouteInk);
            if (MapDeck(pin)) Diamond(Project(origin,pin),13,Gold);
            if (d.pingUntil>SliceDemo.CoopClock && MapDeck(ping)) Diamond(Project(origin,ping),15,Badge(d.pingBy));
            if (d.down!=0 && d.watsons && MapDeck(SliceProps.StaffReleasePin))
                Diamond(Project(origin,SliceProps.StaffReleasePin),11,Tide);
            if (Dock && d.ExitReady && !d.breach && d.crank<20f && d.braceUsed<CoopSessionState.BraceLimit)
                Diamond(Project(origin,SliceProps.BracePin),11,Tide);
            if (d.down!=0 && MapDeck(rescueAt)) Diamond(Project(origin,rescueAt),
                ReducedMotion?18:18+Mathf.Sin(SliceDemo.CoopClock*6f)*4f,Danger);
            if (live && MapDeck(buddy))
            {
                var q=Project(origin,buddy);
                Fill(q.x-7,q.y-7,14,14,Night);Fill(q.x-5,q.y-5,10,10,CyanGuard);
            }
            var you=Project(origin,p); Fill(you.x-7,you.y-7,14,14,Night);Fill(you.x-5,you.y-5,10,10,RouteInk);
            Fill(x+23,y+547,591,1,Rim);
            Text(x+29,y+552,115,36,L10n.T("YOU", "ANDA"),13,RouteInk,true);
            Text(x+153,y+552,110,36,L10n.T("PARTNER", "RAKAN"),13,CyanGuard,true);
            Fit(x+279,y+552,247,36,L10n.T("NEXT   /   ", "SETERUSNYA   /   ")+marker,13,Gold);
            Text(x+540,y+552,63,36,L10n.T("N   ^", "U   ^"),13,Grey,true);

            Text(sx,y+77,313,20,L10n.T("BOTH GUARDS   /   LIVE", "KEDUDUKAN PENGAWAL"),13,Tide,true);
            Fit(sx,y+101,313,24,L10n.T("You   /   ", "Anda   /   ")+CoopZone(p),16,Paper);
            Fit(sx,y+126,313,22,live?L10n.T("Partner   /   ", "Rakan   /   ")+CoopZone(buddy):L10n.T("Waiting for signal", "Menunggu isyarat"),14,CyanGuard);
            // A callout may include both a full wing name and a tenant. Leave
            // space for a second line rather than dropping the location.
            bool wrapSignal=L10n.BM && signal!=null && signal.Length>39;
            float signalHeight=wrapSignal?66f:56f;
            Fill(sx,y+162,313,signalHeight,Dim); Fill(sx,y+162,3,signalHeight,Gold);
            Fit(sx+12,y+166,291,25,order,15,Paper);
            if (wrapSignal)
            {
                style.wordWrap=true;
                Text(sx+12,y+191,291,34,signal,12,Danger);
                style.wordWrap=false;
            }
            else Fit(sx+12,y+191,291,21,signal??L10n.T("Keep moving. The map is not a pause.", "Permainan terus berjalan."),13,signal==null?Grey:Danger);
            if (d.card && !d.ExitReady && d.down==0) DrawSealOrders(d,sx,y);
            else
            {
                Text(sx,y+235,313,20,L10n.T("SHIFT MEMOS   /   CIRCUITS", "MEMO SYIF   /   LITAR"),13,Gold,true);
                for(int k=0;k<3;++k)
                {
                    bool ready=(d.memos&(1<<k))!=0, done=(d.fuses&(1<<k))!=0;
                    string clue=k==0?top:k==1?ground:lower;
                    string source=k==0?L10n.T("Plot Twist / South arcade", "Plot Twist / Arked selatan"):k==1?"CSG / Cinema Walk":L10n.T("Skru Longgar / Arcade", "Skru Longgar / Arked");
                    Fit(sx,y+262+k*26,313,24,(done?(d.installed?L10n.T("FITTED  ", "DIPASANG  "):L10n.T("TAKEN   ", "DIAMBIL   ")):ready?L10n.T("FUSE   ", "FIUS   "):"MEMO   ")+(ready?clue:source),
                        15,done?Tide:ready?Paper:Grey);
                }
                Fill(sx,y+349,313,1,Rim);
                Fit(sx,y+359,313,24,d.pass?L10n.T("Dispatch pass shared   /   Lift 04 open", "Pas dikongsi   /   Lif 04 dibuka"):L10n.T("L2 Dispatch   /   Pass + remote fob", "Dispatch Aras 2   /   Pas + alat kawalan"),15,d.pass?Tide:Paper);
                Fit(sx,y+384,313,24,d.watsons?L10n.T("Dr. Aduh   /   West shortcut open", "Dr. Aduh   /   Jalan pintas barat dibuka"):L10n.T("Dr. Aduh   /   Staff release inside", "Dr. Aduh   /   Suis pelepas staf di dalam"),15,d.watsons?Tide:Paper);
                Fit(sx,y+409,313,24,d.torch<0?L10n.T("ManjaTek   /   Super-torch", "ManjaTek   /   Lampu berkuasa tinggi"):L10n.T("Super-torch   /   Guard 0", "Lampu berkuasa tinggi   /   Pengawal 0")+(d.torch+1),14,Grey);
                Fit(sx,y+434,313,24,d.fob<0?L10n.T("Dispatch   /   Remote radio fob", "Dispatch   /   Alat kawalan radio"):L10n.T("Radio fob   /   Guard 0", "Kawalan radio   /   Pengawal 0")+(d.fob+1),14,Grey);
                Fit(sx,y+459,313,24,L10n.T("Swap together at L2 Dispatch.", "Bertukar alat di Dispatch, Aras 2."),14,Grey);
            }
            Fill(sx,y+491,313,1,Rim);
            if (d.down!=0)
            {
                Fit(sx,y+498,313,22,L10n.T("DIRECT   Force the latch / 2.5s, loud", "TERUS   Umpil selak / 2.5s, bising"),14,Danger);
                Fit(sx,y+522,313,22,L10n.T("STAFF   Behind Dr. Aduh / 5s, silent", "STAF   Belakang Dr. Aduh / 5s, senyap"),14,Tide);
                Fit(sx,y+553,313,23,L10n.T("Free guard: Q changes rescue route.", "Pengawal bebas: Q tukar laluan bantuan."),14,Paper);
            }
            else
            {
                Fit(sx,y+498,313,22,L10n.T("SOUTH   Security alarm 6s / KELUAR", "SELATAN   Penggera 6s / KELUAR"),14,Gold);
                Fit(sx,y+522,313,22,L10n.T("B1   Crank 20s / brace stairs up to 8s", "B1   Putar 20s / sekat tangga hingga 8s"),14,Tide);
                Fit(sx,y+553,313,23,d.ExitReady && d.crank<20f && !d.gate
                    ? L10n.T("Q: South/B1. B2: freight panel beside B1 lift.", "Q: selatan/B1. B2: panel barang di sisi lif B1.") : L10n.T("Both guards must cross the same exit.", "Keluar berdua melalui pintu yang sama."),14,Paper);
            }
        }
    }
}

