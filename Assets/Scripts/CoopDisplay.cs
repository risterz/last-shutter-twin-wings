using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        string FuseLabel(int k) => k==0 ? (route.L2==0?L10n.T("L2 / West gallery", "Aras 2 / Galeri barat"):route.L2==1?
            L10n.T("L2 / Stores entrance", "Aras 2 / Pintu stor"):L10n.T("L2 / Stores east aisle", "Aras 2 / Lorong timur stor")) :
            k==1 ? "G / "+CoopStores.Name(route.Shop) : route.Bay==0?L10n.T("B1 / West dock", "B1 / Dok barat"):L10n.T("B1 / East dock", "B1 / Dok timur");
        string TrapLabel => duo.trap==3?L10n.T("Lift 04 / G", "Lif 04 / G"):duo.trap==0?L10n.T("Arcade locker", "Loker arked"):
            duo.trap==1?L10n.T("Cinema Walk locker", "Loker Cinema Walk"):L10n.T("Style & Tech locker", "Loker Style & Tech");
        string SignalName => duo.pingKind==1?L10n.T("OBJECTIVE", "TUGAS"):duo.pingKind==2?L10n.T("SHOPPER", "SI PEMBELI"):duo.pingKind==3?L10n.T("KNOCK", "KETUKAN"):
            duo.pingKind==4?L10n.T("GHOST HERE", "HANTU DI SINI"):duo.pingKind==5?L10n.T("WAIT", "TUNGGU"):L10n.T("MEET", "JUMPA");
        Vector3 SignalPoint => new Vector3(duo.pingX,duo.pingY,duo.pingZ);
        string CoopObjective()
        {
            if (Trapped) return L10n.T("Signal your partner from ", "Beri isyarat kepada rakan: ")+TrapLabel;
            if (duo.down!=0) return ShowStaff ? L10n.T("Dr. Aduh staff release  /  Q: direct", "Suis staf Dr. Aduh  /  Q: terus") : TrapLabel+L10n.T("  /  Q: staff route", "  /  Q: laluan staf");
            if (!duo.Ready)
            {
                if (!duo.pass && guard==0) return L10n.T("Take the pass at L2 Dispatch", "Ambil pas di Dispatch, Aras 2");
                if ((duo.memos&1)==0) return L10n.T("Read the memo inside Plot Twist", "Baca memo di Plot Twist");
                if (!duo.watsons) return L10n.T("Open the Dr. Aduh staff shortcut", "Buka jalan pintas staf Dr. Aduh");
                if ((duo.memos&2)==0) return L10n.T("Find the memo in CSG / Cinema Walk", "Cari memo di CSG / Cinema Walk");
                if ((duo.memos&4)==0) return L10n.T("Find the memo inside Skru Longgar", "Cari memo di Skru Longgar");
                return L10n.T("Take the pass at L2 Dispatch", "Ambil pas di Dispatch, Aras 2");
            }
            if (duo.fuses!=7) return L10n.T("Collect a fuse at ", "Ambil fius: ")+FuseLabel((int)NextStop()-7);
            if (!duo.installed) return L10n.T("Fit all three fuses at Cinema Walk", "Pasang tiga fius di Cinema Walk");
            if (!duo.Powered) return PowerMission();
            if (!duo.card) return L10n.T("Collect the keycard at Security", "Ambil kad akses di Bilik Kawalan");
            if (!duo.ExitReady) return SealMission();
            if (SouthViaLift) return L10n.T("Lift 04 back to G / South exit", "Naik Lif 04 ke G / Pintu selatan");
            if (GuideDock)
                return duo.crank>=20f ? L10n.T("Both through the B1 shutter", "Keluar berdua melalui pintu B1") : CanWatchStairs ? L10n.T("Cover the winch: hold E at stairs", "Tahan E di pintu tangga") :
                    duo.winding && duo.winchBy!=guard ? L10n.T("Cover your partner at the B1 winch", "Kawal tangga semasa rakan putar engkol") : L10n.T("B1 / Crank 20s. Partner covers stairs", "B1 / Putar 20s. Rakan kawal tangga");
            if (duo.gate) return L10n.T("Cross KELUAR together", "Lalui pintu KELUAR bersama");
            if (duo.arm>=12f) return duo.owner==guard?L10n.T("Meet your partner at KELUAR", "Jumpa rakan di pintu KELUAR"):L10n.T("Raise the South shutter", "Buka pintu gulung selatan");
            return NextStop()==CoopId.Override?L10n.T("South: loud 6s override, or B1", "Selatan: suis kecemasan 6s atau B1"):L10n.T("Wait at KELUAR or choose B1", "Tunggu di KELUAR atau pilih B1");
        }

        CoopId NextStop()
        {
            if (duo.down!=0) return ShowStaff ? CoopId.StaffRelease : CoopId.Rescue;
            if (SouthViaLift) return CoopId.Return;
            if (GuideDock && CanWatchStairs) return CoopId.Brace;
            if (!duo.Ready)
            {
                if (guard==0 && !duo.pass) return CoopId.Pass;
                if ((duo.memos&1)==0) return CoopId.MemoL;
                if (!duo.watsons) return CoopId.Watsons;
                if ((duo.memos&2)==0) return CoopId.MemoG;
                if ((duo.memos&4)==0) return CoopId.MemoB;
                return CoopId.Pass;
            }
            if (duo.fuses!=7)
            {
                if (InBasement && (duo.fuses&4)==0) return CoopId.FuseB;
                if ((guard==0 || Here.y>=2f) && (duo.fuses&1)==0) return CoopId.FuseL;
                return (duo.fuses&2)==0 ? CoopId.FuseG : (duo.fuses&4)==0 ? CoopId.FuseB : CoopId.FuseL;
            }
            if (!duo.installed) return CoopId.Breaker;
            if (!duo.Powered) return PowerStop;
            if (!duo.card) return CoopId.Card;
            if (!duo.ExitReady) return SealStop();
            if (GuideDock) return CoopId.Crank;
            if (duo.gate || duo.arm>=12f) return CoopId.Gate;
            return (duo.owner<0?0:duo.owner)==guard ? CoopId.Override:CoopId.Gate;
        }

        Vector3 LocalPin(out string label)
        {
            CoopId next=NextStop();
            Vector3 goal=CoopPoint((int)next);
            label=next==CoopId.Bypass?L10n.T("BYPASS", "PINTAS"):next==CoopId.Cctv?"CCTV":next==CoopId.Gate?"KELUAR":
                next==CoopId.MemoL?"PLOT TWIST":next==CoopId.MemoG?"CSG":
                next==CoopId.MemoB?"SKRU":next==CoopId.Pass?L10n.T("DISPATCH", "PAS"):
                next==CoopId.Crank?L10n.T("B1 CRANK", "ENGKOL B1"):next==CoopId.Override?L10n.T("OVERRIDE", "SUIS KECEMASAN"):
                next==CoopId.Card?L10n.T("KEYCARD", "KAD AKSES"):next==CoopId.Breaker?L10n.T("RELAY", "GEGANTI"):
                next==CoopId.Watsons?"DR. ADUH":next==CoopId.Rescue?L10n.T("RESCUE", "SELAMATKAN"):L10n.T("FUSE", "FIUS");
            if (next==CoopId.StaffRelease) label=L10n.T("STAFF", "STAF");
            if (next==CoopId.Brace) label=L10n.T("BRACE", "TAHAN");
            if (next==CoopId.Return) label=L10n.T("LIFT / G", "LIF / G");
            if (CoopSessionState.IsSeal(next)) label=SealLabel(next);
            if (next==CoopId.Gate && duo.gate)
            { label=L10n.T("CROSS", "LALUI");goal=SliceProps.Exit+Vector3.back*.24f+Vector3.up; }
            if (next==CoopId.Crank && bay.Open) { label=L10n.T("EXIT", "KELUAR"); goal=bay.EscapePoint+Vector3.up; }
            if (InBasement && goal.y> -3f) { label=L10n.T("LIFT / G", "LIF / G"); return bay.ReturnCall; }
            if (Here.y>=2f && goal.y<2f) { label=L10n.T("EAST DN", "TURUN TIMUR");return SliceProps.DownLanding+Vector3.up; }
            if (Here.y<2f && goal.y>2f) { label=L10n.T("WEST UP", "NAIK BARAT");return SliceProps.UpLanding+Vector3.up; }
            if (!InBasement && goal.y< -3f) { label=L10n.T("LIFT / B1", "LIF / B1");return bay.HallCall; }
            int store=StoreFor(next);
            if (store>=0 && (CoopStores.OpenMask & (1<<store))==0)
                return CoopStores.DoorPoint(store)+CoopStores.Normal(store)*.51f+Vector3.up;
            if (next==CoopId.Watsons && Here.x> -6f) return new Vector3(-5.72f,1.08f,1.26f);
            return goal;
        }

        // A green route must finish where a guard can actually stand; the
        // gold pin stays on the item, not in the middle of an aisle.
        Vector3 LocalApproach(Vector3 pin)
        {
            CoopId next=NextStop();
            Vector3 goal=CoopPoint((int)next);
            if (InBasement && goal.y> -3f) return bay.DownArrival;
            if (Here.y>=2f && goal.y<2f) return SliceProps.DownLanding+Vector3.forward*1.3f;
            if (Here.y<2f && goal.y>2f) return SliceProps.UpLanding+Vector3.back*.9f;
            if (!InBasement && goal.y< -3f) return bay.UpArrival;
            if (next==CoopId.Return) return bay.DownArrival;
            if (CoopSessionState.IsSeal(next)) return SealStand(next);
            int store=StoreFor(next);
            if (store>=0)
            {
                Vector3 anchor=(CoopStores.OpenMask & (1<<store))==0 ?
                    CoopStores.DoorPoint(store) : CoopStores.Point(store);
                return anchor+CoopStores.Normal(store)*1.1f;
            }
            switch (next)
            {
                case CoopId.StaffRelease: return pin+Vector3.right*.79f;
                case CoopId.Brace: return pin+Vector3.forward*.95f;
                case CoopId.Rescue: return duo.trap==3 ? bay.UpArrival : props.LockerApproach(duo.trap);
                case CoopId.Watsons: return pin+Vector3.right*(Here.x> -6f?.68f:1.03f);
                case CoopId.FuseL: return pin+(route.L2==0?Vector3.forward:Vector3.back);
                case CoopId.Gate: return duo.gate ? pin : pin+Vector3.forward*.9f;
                case CoopId.Crank: return bay.Open ? pin : pin+Vector3.back*1.25f;
                case CoopId.Override: return pin+Vector3.left*1.03f;
                default: return pin+Vector3.back;
            }
        }

        string CoopPrompt(int id)
        {
            if (CoopSessionState.IsSeal((CoopId)id)) return SealPrompt((CoopId)id);
            switch ((CoopId)id)
            {
                case CoopId.Pass:return L10n.T("Collect Dispatch pass", "Ambil pas Dispatch");
                case CoopId.Watsons:return L10n.T("Release Dr. Aduh shortcut", "Buka jalan pintas Dr. Aduh");
                case CoopId.Torch:return L10n.T("Fit ManjaTek super-torch", "Pasang lampu suluh ManjaTek");
                case CoopId.Fob:return L10n.T("Take remote lure fob", "Ambil alat kawalan radio");
                case CoopId.MemoL:
                case CoopId.MemoG:
                case CoopId.MemoB:return L10n.T("Read shift memo 0", "Baca memo syif 0")+(id-3);
                case CoopId.FuseL:
                case CoopId.FuseG:
                case CoopId.FuseB:return L10n.T("Pull circuit fuse", "Cabut fius litar");
                case CoopId.Breaker:return PowerPrompt();
                case CoopId.Bypass:return BypassPrompt();
                case CoopId.Card:return L10n.T("Take security keycard", "Ambil kad akses");
                case CoopId.Override:return L10n.T("Hold 6s / loud South override", "Tahan suis kecemasan 6s (bising)");
                case CoopId.Gate:return L10n.T("Raise South shutter", "Buka pintu gulung selatan");
                case CoopId.Crank:return L10n.T("Hold / noisy B1 crank (20s total)", "Tahan / putar engkol B1 (bising, 20s)");
                case CoopId.Lift:return L10n.T("Take lift to B1", "Turun ke B1 dengan lif");
                case CoopId.Return:return L10n.T("Take lift to G", "Naik lif ke G");
                case CoopId.Cctv:return L10n.T("Watch live CCTV", "Lihat siaran langsung CCTV");
                case CoopId.Radio:return cctv.RadioOn?L10n.T("Stop radio lure", "Matikan radio umpan"):L10n.T("Play radio lure", "Hidupkan radio umpan");
                case CoopId.Drink:return L10n.T("Drink to restore stamina", "Minum untuk pulihkan stamina");
                case CoopId.Rescue:return L10n.T("Force latch / loud (2.5s)", "Umpil selak / bising (2.5s)");
                case CoopId.StaffRelease:return L10n.T("Hold 5s / silent staff release", "Tahan 5s / suis staf (senyap)");
                case CoopId.Brace:return duo.winding?L10n.T("Hold to delay stair entry", "Tahan untuk sekat laluan tangga"):L10n.T("Hold while partner turns crank", "Tahan semasa rakan memutar engkol");
                case CoopId.Locker0:
                case CoopId.Locker1:
                case CoopId.Locker2:return L10n.T("Hide in locker", "Sembunyi di dalam loker");
                case CoopId.Leave:return duo.forceDoor==activeLocker?L10n.T("Get out now!", "Keluar sekarang!"):L10n.T("Leave locker", "Keluar dari loker");
                case CoopId.Record0:
                case CoopId.Record1:
                case CoopId.Record2:return records.Prompt(id-25);
                case CoopId.Swap:return L10n.T("Swap tools with partner", "Bertukar alat dengan rakan");
                default:return null;
            }
        }

        string CoopSignal()
        {
            if (duo.down!=0) return RescueStatus();
            if (duo.pingKind==2 && duo.pingUntil>CoopClock && MobileViewport19.Active)
                return (duo.pingBy==guard?L10n.T("You marked the ghost","Anda menanda hantu"):L10n.T("Partner marked the ghost","Rakan menanda hantu"))+"  /  "+SliceDisplay.CoopZone(SignalPoint);
            if (duo.pingUntil>CoopClock) return "0"+(duo.pingBy+1)+"   /   "+SignalName+"   /   "+SliceDisplay.CoopZone(SignalPoint);
            if (duo.arm>0f && duo.arm<12f) return L10n.T("SOUTH ALARM   /   ", "PENGGERA SELATAN   /   ")+Mathf.CeilToInt((12f-duo.arm)/CoopSessionState.DetentsPerSecond)+"s";
            if (duo.winding) return DockStatus();
            if (duo.SealActive) return SealSignal();
            if (CanChangeExit)
                return GuideDock ? L10n.T("Q   /   Switch directions to South", "Q   /   Tukar laluan ke selatan") : L10n.T("Q   /   Switch directions to B1", "Q   /   Tukar laluan ke B1");
            return null;
        }

        void CoopDraw()
        {
            if (Event.current.type!=EventType.Repaint || reloading || ReadingRecord || EpilogueActive) return;
            if (Filming) { film.Draw(hud.Clean); return; }
            string status=CoopSignal();
            if (duo.pingKind>=4 && duo.pingUntil>CoopClock)
            {
                string call=duo.pingKind==4?L10n.T("GHOST HERE", "HANTU DI SINI"):L10n.T("DON'T COME YET", "JANGAN DATANG DULU");
                if (duo.pingKind==4 && MobileViewport19.Active)
                    call=L10n.T("GHOST WARNING (AREA)", "AMARAN HANTU (KAWASAN)");
                string place=duo.down!=0?TrapLabel+"  /  "+Mathf.CeilToInt(Mathf.Max(0f,duo.deadline-CoopClock))+"s":
                    SliceDisplay.CoopZone(SignalPoint);
                status=(duo.pingBy==guard?L10n.T("YOU", "ANDA"):"0"+(duo.pingBy+1))+"  /  "+call+"  /  "+place;
            }
            if (cctv.Viewing && !paused && !mapOpen)
            {
                cctv.CoopMarker=status ?? PowerMonitorHelp();
                cctv.CoopAlert=duo.down!=0;
                cctv.CoopReduced=hud.ReducedMotion;
                cctv.CoopWorldTag=cctv.CoopAlert?L10n.T("RESCUE", "SELAMATKAN"):duo.pingUntil>CoopClock?SignalName:null;
                cctv.CoopWorld=cctv.CoopAlert?CoopPoint((int)CoopId.Rescue):SignalPoint;
                cctv.Draw(lureCooldown,lureCooldown<=0f || cctv.RadioOn);
                return;
            }
            hud.Begin();
            try
            {
                if (duo.result!=0 || paused)
                {
                    hud.CaseReport18=Bag18Debrief();hud.CoopCard(duo,paused,IsHost,muted);
                    return;
                }
                string order=CoopObjective();
                var goal=LocalPin(out string marker);
                if (mapOpen)
                {
                    hud.Dock=InBasement; hud.DockOpen=bay.Open; hud.Shortcut=shops.ShortcutOpen;
                    hud.CoopMap(duo,Here,Other,Present,goal,LocalApproach(goal),marker,order,status,SignalPoint,
                        FuseLabel(0),FuseLabel(1),FuseLabel(2),CoopPoint(20));
                    return;
                }
                if (player.Hidden) hud.Slits(duo.forceDoor==activeLocker?duo.force:0f);
                if (liftFade>0f && !hud.ReducedMotion) hud.Fade(Mathf.Clamp01(liftFade/.32f));
                if (hud.Clean && !Trapped) return;
                int id=CoopNearby();
                string caption=opening.Active?opening.Caption:noticeTime>0f?notice:soundTime>0f?soundCaption:null;
                hud.CoopPlay(duo,guard,Here,Other,Present,view,goal,marker,order,CoopPrompt(id),id,
                    player.Stamina,danger,muted,caption,warning && noticeTime>0f,status,SignalPoint,SignalName,player.Hidden);
                if (hud.Metrics) hud.Stats(ghost.StateLabel,ghost.CanSeePlayer);
            }
            finally { hud.End(); }
        }
    }

    internal sealed partial class SliceDisplay
    {
        static readonly Color CyanGuard=new Color32(100,223,244,255);
        static readonly Color Vest=new Color32(255,217,94,255);
        static Color Badge(int who) => who==0?Vest:CyanGuard;
        static string Duration(float t) => ((int)t/60).ToString("00")+":"+((int)t%60).ToString("00");
        internal static string CoopZone(Vector3 p)
        {
            if(p.y< -8.5f)return L10n.T("B2 / CAR PARK","B2 / PARKIR");
            if (p.y< -3f && p.x>9f) return L10n.T("B1 / PLANT ROOM", "B1 / BILIK LOJI");
            if (p.x>=12f && p.z<12.5f && p.y>=-2f && p.y<2f) return L10n.T("G / FOOD COURT", "G / MEDAN SELERA");
            if (p.y< -3f) return p.z>31.8f?L10n.T("B1 / SHUTTER", "B1 / PINTU GULUNG"):L10n.T("B1 / LOADING BAY", "B1 / DOK PEMUNGGAHAN");
            if (BetweenFloors(p)) return p.x<0f?L10n.T("WEST / UP", "BARAT / NAIK"):L10n.T("EAST / DOWN", "TIMUR / TURUN");
            if (p.y>=2f) return p.z>48f && p.x>7f ? L10n.T("L2 / STORES", "ARAS 2 / STOR") :
                p.z<38.4f?L10n.T("L2 / DISPATCH", "ARAS 2 / DISPATCH"):L10n.T("L2 / GALLERY", "ARAS 2 / GALERI");
            if (p.z<12.5f)
            {
                if (p.x< -9.45f) return L10n.T("G / STAFF PASSAGE", "G / LALUAN STAF");
                if (p.z< -9.8f && Mathf.Abs(p.x)<3f) return "G / KELUAR";
                string tenant=(p.x<0?CoreWest:CoreEast)[Mathf.Clamp((int)((p.z+12.5f)/6.25f),0,3)];
                return L10n.T("G / ARCADE / ", "G / ARKED / ")+tenant;
            }
            if (p.x>=8f && p.x<=14f && p.z<16f) return L10n.T("G / LIFT 04", "G / LIF 04");
            if (p.x>20f && p.x<25.3f && p.z>26.5f && p.z<31f) return L10n.T("G / SECURITY", "G / BILIK KAWALAN");
            if (Mathf.Abs(p.x)<7f) return p.z>=31.5f?L10n.T("G / NORTH LINK", "G / LALUAN UTARA"):"G / ATRIUM";
            int side=p.x<0?-1:1;
            float nearest=float.PositiveInfinity;
            int shop=0;
            for(int i=0;i<8;++i)
            {
                var v=i<5 ? new Vector3(side*(10+5*i),p.y,38):new Vector3(side*33,p.y,OuterShops[i-5]);
                float d=(v-p).sqrMagnitude;
                if (d<nearest) { nearest=d; shop=i; }
            }
            return (side<0?"G / CINEMA WALK / ":"G / STYLE & TECH / ")+MallWingStores.Label(side,shop);
        }

        internal static int CoopButton(Vector3 mouse)
        {
            float s=UiScale;
            Vector2 point=new Vector2((mouse.x-Screen.width*.5f)/s,(Screen.height*.5f-mouse.y)/s);
            return new Rect(-233,90,286,44).Contains(point)?0:new Rect(65,90,168,44).Contains(point)?1:-1;
        }

        internal void CoopCard(CoopSessionState d,bool stopped,bool host,bool mute)
        {
            bool survived=d.result==1||d.result==2||d.result==5;
            Color accent=stopped?Gold:survived?Tide:Danger;
            float x=w*.5f-260f, y=h*.5f-166f;
            Fade(.73f); Fill(x,y,520,332,Night); Fill(x,y,520,3,accent);
            Text(x+27,y+21,465,23,"GALERI SERI    /    TWIN WINGS       •       "+Duration(d.clock),14,accent,true);
            Text(x+26,y+48,476,52,stopped?L10n.T("Partner still on duty", "Rakan masih bertugas"):survived?L10n.T("Both guards escaped", "Kedua-duanya selamat"):L10n.T("Shift lost", "Syif gagal"),34,Paper,true);
            Text(x+27,y+108,468,26,stopped?L10n.T("Your controls are paused. The mall is still live.", "Kawalan dijeda. Permainan masih berjalan."):
                d.result==1?L10n.T("South arcade   /   KELUAR", "Arked selatan   /   KELUAR"):d.result==2?L10n.T("B1   /   Loading bay", "B1   /   Dok pemunggahan"):
                d.result==5?L10n.T("B2   /   Car park ramp","B2   /   Tanjakan parkir"):
                d.result==3?L10n.T("Both guards were trapped.", "Kedua-dua pengawal terperangkap."):L10n.T("The rescue window closed.", "Masa untuk menyelamatkan rakan tamat."),17,accent,true);
            Fill(x+27,y+146,466,1,Rim);
            if (stopped)
            {
                Text(x+27,y+157,462,26,L10n.T("V   Sound ", "V   Bunyi ")+(mute?L10n.T("off", "mati"):L10n.T("on", "hidup"))+L10n.T("      H   Reduced motion ", "      H   Kurangkan gerakan: ")+(ReducedMotion?L10n.T("on", "hidup"):L10n.T("off", "mati")),15,Paper);
                Text(x+27,y+193,466,24,L10n.T("WASD move     Shift sprint     E use     T lure     G ping", "WASD Gerak     Shift Pecut     E Guna     T Umpan     G Tanda"),14,Grey);
                Text(x+27,y+216,466,22,L10n.T("F torch      M map      J records      P pause      Middle click ping", "F Lampu suluh    M Peta    J Rekod    P Jeda    Klik tengah: Tanda"),14,Grey);
                Text(x+27,y+236,466,18,L10n.T("X   Ghost here       B   Don't come yet       Q   Change route", "X  Hantu di sini     B  Jangan datang dulu     Q  Tukar laluan"),13,Gold,true);
            }
            else
            {
                Text(x+27,y+156,465,29,L10n.T("RESCUES   ", "DISELAMATKAN   ")+d.rescues+L10n.T("      CCTV SPOTS   ", "      PENGESANAN CCTV   ")+d.spots+
                    L10n.T("      FUSES   ", "      FIUS   ")+d.Count+" / 3",16,Paper,true);
                Text(x+27,y+190,465,27,L10n.T("Visitor 17   /   ", "Pelawat 17   /   ")+CoopSessionState.Bits(d.notes)+L10n.T(" of 3 records", " daripada 3 rekod")+
                    (survived && d.notes==7?L10n.T("     J   Replay ending", "     J   Ulang penamat"):""),15,Gold,true);
                Fit(x+27,y+217,466,21,L10n.T("STAMPS  ", "COP  ")+d.stamps+L10n.T("/3     GAUGES  ", "/3     TOLOK  ")+Mathf.Max(0,d.inspected)+
                    "/3     /     Made by Risterz",13,Grey);
                if(survived && !string.IsNullOrEmpty(CaseReport18))Fit(x+27,y+236,466,18,CaseReport18,12,Tide);
            }
            Fill(x+27,y+256,286,44,host||stopped?accent:Dim);
            Text(x+27,y+256,286,44,stopped?L10n.T("Resume    /    P", "Sambung    /    P"):host?L10n.T("New shift    /    R", "Syif baharu    /    R"):L10n.T("Waiting for host", "Menunggu hos"),16,
                host||stopped?Night:Grey,true,true);
            Fill(x+325,y+256,168,44,Dim);
            Text(x+325,y+256,168,44,L10n.T("Leave room", "Keluar dari bilik"),15,Paper,true,true);
        }

        internal void CoopPlay(CoopSessionState d,int who,Vector3 p,Vector3 buddy,bool live,Camera camera,
            Vector3 goal,string marker,string order,string prompt,int id,float stamina,float threat,bool mute,
            string caption,bool warn,string signal,Vector3 ping,string pingLabel,bool hidden)
        {
            if(MobileViewport19.Active){MobilePairHUD19(d,who,p,buddy,live,camera,goal,marker,order,prompt,id,stamina,threat,mute,caption,warn,signal,ping,pingLabel,hidden);return;}
            bool locked=(d.down&(1<<who))!=0;
            int act=d.ExitReady?5:d.stamps==3?4:d.card?3:d.Ready?2:1;
            float right=w-342f, mid=w*.5f;
            Fill(23,21,396,84,Ink); Fill(23,21,3,84,Badge(who));
            Text(38,27,358,21,L10n.T("TWIN WINGS   /   ACT 0", "TWIN WINGS   /   BAB 0")+act+"      "+Duration(d.clock),13,Badge(who),true);
            Fit(38,49,365,25,order,17,Paper);
            if (d.card)
                Fit(38,75,359,21,L10n.T("STAMPS  ", "COP  ")+d.stamps+L10n.T("/3      GAUGES  ", "/3      TOLOK  ")+Mathf.Max(0,d.inspected)+
                    L10n.T("/3      RECORDS  ", "/3      REKOD  ")+CoopSessionState.Bits(d.notes)+"/3",13,Grey);
            else Fit(38,75,359,21,L10n.T("MEMOS  ", "MEMO  ")+CoopSessionState.Bits(d.memos)+L10n.T("/3      FUSES  ", "/3      FIUS  ")+d.Count+
                L10n.T("/3      RECORDS  ", "/3      REKOD  ")+CoopSessionState.Bits(d.notes)+"/3",13,Grey);
            Fill(right,21,319,61,Ink);
            Fit(right+11,25,298,23,"01   "+CoopZone(who==0?p:buddy),14,who==0||live?Vest:Grey);
            Fit(right+11,51,298,23,"02   "+CoopZone(who==1?p:buddy),14,who==1||live?CyanGuard:Grey);
            if (!live) signal=L10n.T("Waiting for partner signal", "Menunggu isyarat rakan");
            if (!string.IsNullOrEmpty(signal))
            {
                bool hazard=d.down!=0 || d.winding || (d.SealActive && d.alarm>0f) || (d.arm>0f && d.arm<12f) ||
                    (d.pingKind>=4 && d.pingUntil>SliceDemo.CoopClock);
                Fill(mid-228,113,456,31,Night);
                bool warningActive=d.pingKind>=4 && d.pingUntil>SliceDemo.CoopClock;
                Color statusColor=!warningActive && d.down!=0 && d.approachUntil>SliceDemo.CoopClock ?
                    Tide : hazard ? Danger : Gold;
                if (signal.Length>48) Fit(mid-219,113,438,31,signal,14,statusColor);
                else Text(mid-228,113,456,31,signal,15,statusColor,true,true);
            }
            if (locked)
            {
                Fill(mid-246,h*.5f-47,492,111,Ink);
                Text(mid-243,h*.5f-42,486,39,L10n.T("SPACE   Knock       R   Call clear", "SPACE   Ketuk       R   Isyarat selamat"),23,Paper,true,true);
                Text(mid-243,h*.5f-4,486,29,d.rescue>0f ? (d.staffHold?L10n.T("Staff release in progress", "Suis pelepas staf diaktifkan"):L10n.T("Your partner is forcing the latch", "Rakan sedang mengumpil selak")) :
                    L10n.T("Knocking draws her closer. Call clear when safe.", "Ketukan menarik perhatiannya. Tekan R jika selamat."),15,Gold,true,true);
                Fill(mid-183,h*.5f+39,366,5,Dim);
                Fill(mid-183,h*.5f+39,366*Mathf.Clamp01(d.rescue/d.ReleaseSeconds),5,Tide);
            }
            else if (!hidden)
            {
                Marker(camera,goal,marker,d.down!=0?Danger:Gold);
                if (d.pingUntil>SliceDemo.CoopClock)
                    Marker(camera,ping,pingLabel,d.pingKind>=4?Danger:Badge(d.pingBy));
                Fill(mid-2,h*.5f-2,4,4,Paper);
            }
            if (!string.IsNullOrEmpty(caption))
            {
                Fill(mid-303,h-140,606,32,Ink);
                Text(mid-303,h-140,606,32,caption,14,warn?Danger:Tide,true,true);
            }
            if (!string.IsNullOrEmpty(prompt))
            {
                float a=mid-208f,b=h-99f;
                Fill(a,b,416,46,Night);
                bool closed=CoopSessionState.IsSeal((CoopId)id) && !d.Available(who,(CoopId)id);
                Key(a+12,b+12,48,closed?"-":id==10 && d.installed?"1 - 4":"E",closed?Grey:Paper);
                Fit(a+75,b,333,46,prompt,17,Paper);
                float progress=(id==59 || id==60) ? d.balance/CoopSessionState.BalanceSeconds :
                    id>=50 && id<=54 && d.deskBy>=0 && (id==(int)d.FoodDesk || id==(int)d.FoodStamp) ?
                    (d.clock-d.chargeAt)/CoopSessionState.ShutterSeconds :
                    id==(int)CoopId.Bypass && d.bypass>=0 ?
                    (d.clock-d.contactAt)/CoopSessionState.ContactTime:id==12?d.arm/12f:id==14?d.crank/20f:id==20||id==(int)CoopId.StaffRelease ?
                    d.rescue/d.ReleaseSeconds : id==(int)CoopId.Brace ? 1f-d.braceUsed/CoopSessionState.BraceLimit : 0f;
                Fill(a,b+43,416*Mathf.Clamp01(progress),3,Tide);
            }
            Fill(23,h-43,225,28,Ink);
            Text(33,h-43,210,27,who==d.torch?L10n.T("SUPER-TORCH", "LAMPU BERKUASA TINGGI"):who==d.fob?
                (d.radioReady>d.clock?L10n.T("FOB   /   ", "ALAT KAWALAN   /   ")+Mathf.CeilToInt(d.radioReady-d.clock)+"s":L10n.T("T   /   RADIO LURE", "T   /   RADIO UMPAN")):
                L10n.T("STANDARD TORCH", "LAMPU SULUH BIASA"),13,Badge(who),true);
            Fill(23,h-16,225,3,Rim); Fill(23,h-16,225*stamina,3,Badge(who));
            Fill(w-396,h-43,373,28,Ink);
            Fit(w-385,h-43,352,28,L10n.T("G Pin    X Ghost here    B Wait    M Map    P Pause", "G Tanda    X Hantu    B Tunggu    M Peta    P Jeda")+(mute?L10n.T("   /   MUTED", "   /   SENYAP"):""),13,Grey);
            if (threat>.3f && !ReducedMotion)
            {
                var red=new Color(.67f,.08f,.04f,(threat-.3f)*.77f);
                Fill(0,0,w,4,red);Fill(0,h-4,w,4,red);
            }
        }
    }
}

