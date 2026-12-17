using System;
using System.Collections.Generic;
using LastShutter;
using System.Text.Json;

static class Tests
{
    static int checkedCount;
    static void Check(bool v, string message)
    {
        ++checkedCount;
        if (!v) throw new Exception(message);
    }
    static readonly JsonSerializerOptions Wire = new JsonSerializerOptions
    {
        IncludeFields=true, IgnoreReadOnlyProperties=true
    };
    static int peak;
    // Check the size and round-trip invariants of the public field schema.
    // The real Unity transport (JsonUtility) is tested separately in WebGL.
    static void CheckWire(CoopSessionState d)
    {
        var json=JsonSerializer.Serialize(d,Wire);
        peak=Math.Max(peak,json.Length);
        var read=JsonSerializer.Deserialize<CoopSessionState>(json,Wire);
        Check(json.Length<=2560 && !json.Contains("hostClock"),"transport field budget");
        Check(read!=null && read.Valid() && JsonSerializer.Serialize(read,Wire)==json,"field round trip");
        read.step=5;
        Check(!read.Valid(),"invalid relay step");
        read=d.Copy();read.doorMask=16;
        Check(!read.Valid(),"invalid door");
        read=d.Copy();read.down=1;read.trap=-1;
        Check(!read.Valid(),"unknown capture site");
    }
    static void Run(int seed, int first)
    {
        int other=1-first;
        var d=new CoopSessionState { seed=seed };
        var r=new CoopSeed(seed);
        Check(d.Valid(),"initial");
        CheckWire(d);
        Check(!d.Use(first,CoopId.FuseG) && !d.Use(other,CoopId.Card),"premature items");
        Check(d.Use(first,CoopId.Pass)&&!d.Use(other,CoopId.Pass),"pass race");
        Check(d.Use(first,CoopId.Watsons)&&!d.Use(other,CoopId.Watsons),"Watsons race");
        Check(d.Use(other,CoopId.Fob)&&!d.Use(other,CoopId.Torch)&&d.Use(first,CoopId.Torch),"role tool split");
        Check(d.Use(first,CoopId.Swap)&&d.fob==first&&d.torch==other,"swap");
        Check(!d.Radio(other,true)&&d.Radio(first,true)&&!d.Radio(first,true),"fob ownership");
        var radio=d.Copy();
        for (int n=0;n<99;++n) radio.AdvanceFrame(.25f,-1,-1,-1,false,false);
        Check(radio.radioEnd<=radio.clock && !radio.Radio(first,true),"cooldown at 24.75s");
        radio.AdvanceFrame(.25f,-1,-1,-1,false,false);
        Check(radio.Radio(first,true)&&radio.radioEnd>radio.clock,"cooldown at 25s");
        Check(d.Use(first,CoopId.Drink)&&!d.Use(other,CoopId.Drink),"drink once");
        Check(!d.Trap(first,0),"dormancy");
        Check(d.Use(first,CoopId.Locker0)&&!d.Use(other,CoopId.Locker0)&&!d.Use(first,CoopId.MemoG),"locker lock");
        Check(d.Use(first,CoopId.Leave),"leave");
        for(int a=0;a<3;++a)
        {
            Check(d.Use(a%2,(CoopId)(4+a))&&!d.Use(1-a%2,(CoopId)(4+a)),"memo race");
            Check(d.Use(a%2,(CoopId)(25+a)),"notes");
        }
        Check(d.Ready && d.notes==7,"ready");
        for(int a=0;a<3;++a)
            Check(d.Use(a%2,(CoopId)(7+a))&&!d.Use(1-a%2,(CoopId)(7+a))&&d.Count==a+1,"fuse race");
        var e=d.Copy();
        Check(e.Trap(other,2)&&e.Trap(first,0)&&e.result==3,"double capture");
        e=d.Copy(); Check(e.Trap(first,3),"timed trap");
        for (int n=0;n<180;n++) e.Advance(.25f,-1,-1,-1,false,false);
        Check(e.result==4,"45s timeout");
        CheckWire(e);
        Check(d.Trap(first,0)&&!d.Use(first,CoopId.Breaker),"trapped mutation");
        for(int n=0;n<9;++n)d.Advance(.25f,-1,-1,other,false,false);
        Check(d.down!=0 && d.rescues==0,"no early rescue");
        d.Advance(.1f,-1,-1,-1,false,false);
        Check(d.rescue==0f,"release resets rescue");
        for(int n=0;n<10;++n)d.Advance(.25f,-1,-1,other,false,false);
        Check(d.down==0&&d.rescues==1&&!d.Trap(first,1),"rescued grace");
        for(int n=0;n<13;++n)d.Advance(.25f,-1,-1,-1,false,false);
        Check(d.Vulnerable(first),"grace ends");
        Check(d.Use(first,CoopId.Breaker)&&!d.Use(first,CoopId.Breaker),"breaker one shot");
        Check(!d.Digit(first,1,r),"require CCTV");
        Check(!d.ReadOut(other, 0), "no unscanned callouts");
        Check(!d.Available(first,CoopId.Bypass),"early bypass");
        for(int k=0;k<4;++k)
        {
            Check(d.SeeChannel(other,k),"channel");
            Check(d.ReadOut(other,k)&&!d.ReadOut(other,k),"silent callout once");
            Check(!d.SeeChannel(first,k),"duplicate channel");
        }
        Check(!d.Digit(first,r.Contacts[0],r),"cached code cannot replace a live partner");
        Check(d.PowerCrew(other,-1)&&!d.Digit(other,r.Contacts[0],r),"watcher cannot enter");
        Check(d.Digit(first,r.Contacts[0],r)&&d.step==1,"first live contact");
        Check(d.Digit(first,r.Contacts[0],r)&&d.step==1&&d.strikes==1&&d.channels==15,"strike retains contact");
        CheckWire(d);
        d.PowerCrew(-1,-1);
        Check(!d.Digit(first,r.Contacts[1],r),"camera departure");
        d.PowerCrew(other,-1);
        Check(d.Digit(first,r.Contacts[1],r)&&d.FeedCut&&d.reader<0,"feed cut at two");
        Check(!d.SeeChannel(other,2)&&!d.Available(first,CoopId.Cctv),"no CCTV during outage");
        Check(!d.Digit(first,r.Contacts[2],r)&&d.Available(other,CoopId.Bypass),"manual needed");
        d.PowerCrew(-1,other);
        for(int n=0;n<4;++n)d.Advance(.25f,-1,-1,-1,false,false);
        Check(!d.Digit(first,r.Contacts[2],r),"premature spring input");
        d.Advance(.15f,-1,-1,-1,false,false);
        Check(d.ManualReady&&!d.Digit(other,r.Contacts[2],r),"lever holder cannot enter");
        Check(d.Digit(first,r.Contacts[2],r)&&d.step==3,"third contact");
        Check(d.Digit(first,r.Contacts[2],r)&&d.step==3&&d.strikes==2,"no progress loss under bypass");
        CheckWire(d);
        var held=d.Copy();
        Check(held.Trap(other,3)&&held.bypass<0&&!held.Digit(first,r.Contacts[3],r),"capture releases bypass");
        held=d.Copy();held.AdvanceFrame(1f,-1,-1,-1,false,false);
        Check(held.bypass<0&&!held.Digit(first,r.Contacts[3],r),"suspended tab cannot bank a hold");
        d.PowerCrew(-1,-1);
        Check(!d.Digit(first,r.Contacts[3],r),"no latched pressure");
        d.PowerCrew(-1,first);
        Check(!d.Digit(other,r.Contacts[3],r),"swapping hands resets pressure");
        for(int n=0;n<5;++n)d.Advance(.25f,-1,-1,-1,false,false);
        Check(d.Digit(other,r.Contacts[3],r)&&d.step==4&&d.bypass<0,"either guard can finish");
        Check(d.Available(other,CoopId.Cctv)&&!d.Available(first,CoopId.Bypass)&&
              !d.Digit(other,r.Contacts[3],r),"restoration closes quest");
        Check(d.Powered&&d.Use(first,CoopId.Card)&&!d.Use(other,CoopId.Card),"card");
        Check(!d.Use(other,CoopId.Gate),"early gate");
        CheckClosing(d,r,first);
        CheckRescueAndCoverage(d,first);
        var b=d.Copy();
        for(int n=0;n<23;++n)d.Advance(.25f,first,-1,-1,false,false);
        Check(!d.Use(other,CoopId.Gate),"5.75s");
        d.Advance(.25f,-1,-1,-1,false,false);
        Check(d.arm==0f,"unheld override resets");
        for(int n=0;n<24;++n)d.Advance(.25f,first,-1,-1,false,false);
        Check(!d.Use(first,CoopId.Gate)&&d.Use(other,CoopId.Gate),"other guard gate");
        for(int n=0;n<4;++n)d.Advance(.25f,-1,-1,-1,false,false);
        Check(d.result==0,"single exit blocked");
        d.Advance(.25f,-1,-1,-1,true,false);
        Check(d.result==1&&!d.Trap(first,0)&&d.Valid(),"south success");
        for (int n=0;n<79;++n)b.Advance(.25f,-1,n%2,-1,false,true);
        Check(b.result==0&&b.crank==19.75f,"no early crank");
        b.Advance(.25f,-1,-1,-1,false,false);
        Check(b.crank==19.75f,"retention");
        b.Advance(.25f,-1,first,-1,false,false);
        Check(b.result==0,"both required");
        e=b.Copy();
        Check(e.Trap(first,0),"extract trap");
        e.Advance(.25f,-1,-1,-1,true,true);
        Check(e.result==0,"downed blocks escape");
        b.Advance(.25f,-1,-1,-1,false,true);
        Check(b.result==2&&b.Valid(),"B1 success");
        CheckWire(d);CheckWire(b);
    }
    static void CheckClosing(CoopSessionState d,CoopSeed route,int first)
    {
        int other=1-first;
        var closed=d.Copy();
        for (int n=0;n<90;n++) closed.Advance(.25f,first,other,-1,true,true);
        Check(!closed.ExitReady && closed.crank==0f && !closed.gate && closed.arm==0f &&
              closed.result==0 && !closed.Available(other,CoopId.Brace),"no early departure");
        closed.crank=.01f; Check(!closed.Valid(),"reject winch shortcut");
        closed=d.Copy();closed.inspected=0; Check(!closed.Valid(),"reject missing stamps");
        closed=d.Copy();closed.balance=float.NaN; Check(!closed.Valid(),"reject NaN");
        closed=d.Copy();closed.chargeAt=closed.clock+.5f; Check(!closed.Valid(),"future hold");
        closed=d.Copy();closed.stamps=1; Check(!closed.Valid(),"missing runner");
        Check(d.SealActive && d.stamps==0 && d.inspected==-1 && !d.HoldingSeal &&
              !d.UseSeal(other,CoopId.PlantBoard,route),"fresh checklist");
        Check(!d.UseSeal(first,CoopId.StampA,route) && !d.UseSeal(other,CoopId.FoodDesk1,route)
              && !d.Available(first,CoopId.FoodDesk2),"no unattended stamp or client-authorized hold");
        d.SealCrew(first,other,first);
        Check(d.deskBy==first && d.panelA==-1 && d.panelB==-1,"camera only");
        for(int n=0;n<3;n++) d.Advance(.25f,-1,-1,-1,false,false);
        Check(!d.ShutterReady && !d.UseSeal(other,CoopId.StampA,route),"physical shutter delay");
        d.SealCrew(other,-1,-1);
        d.Advance(.25f,-1,-1,-1,false,false);
        Check(!d.ShutterReady && d.deskBy==other,"desk transfer loses stale charge");
        d.SealCrew(first,-1,-1);
        d.AdvanceFrame(.6f,-1,-1,-1,false,false);
        Check(!d.HoldingSeal && !d.ShutterReady,"no banked shutter hold");
        d.SealCrew(first,-1,-1);
        for(int n=0;n<4;n++) d.Advance(.25f,-1,-1,-1,false,false);
        Check(d.ShutterReady && !d.UseSeal(first,CoopId.StampA,route) &&
              !d.UseSeal(other,CoopId.StampB,route),"runner and hatch enforcement");
        CheckWire(d);
        Check(d.UseSeal(other,CoopId.StampA,route) && d.stamps==1 && d.stampBy==other &&
              !d.ShutterReady && !d.UseSeal(other,CoopId.StampA,route),"stamp A once");
        var e=d.Copy();
        Check(e.Trap(other,2) && !e.HoldingSeal && e.stamps==1 && !e.Available(first,CoopId.FoodDesk1),"capture drops shutter");
        CheckWire(e);
        for(int n=0;n<10;n++) e.Advance(.25f,-1,-1,first,false,false);
        Check(e.down==0 && e.SealActive && e.stamps==1 && !e.ShutterReady,"rescue leaves hatch progress");
        e=d.Copy();
        Check(e.Use(first,CoopId.Locker0) && !e.HoldingSeal && !e.Available(first,CoopId.FoodDesk1),"hide drops camera");
        for(int n=0;n<4;n++) d.Advance(.25f,-1,-1,-1,false,false);
        Check(d.UseSeal(other,CoopId.StampB,route) && d.stamps==2 && d.deskBy==-1,"second stamp");
        Check(!d.Available(first,CoopId.FoodDesk2) && d.Available(other,CoopId.FoodDesk2) &&
              !d.Available(other,CoopId.FoodDesk1),"camera reversal required");
        d.SealCrew(first,-1,-1);
        Check(d.deskBy==-1,"wrong spotter cannot hold CCTV 2");
        d.SealCrew(other,-1,-1);
        for(int n=0;n<4;n++) d.Advance(.25f,-1,-1,-1,false,false);
        CheckWire(d);
        Check(!d.UseSeal(other,CoopId.StampC,route) && d.UseSeal(first,CoopId.StampC,route) &&
              d.deskBy<0 && d.stamps==3,"stamp C after exchange");
        Check(!d.UseSeal(first,CoopId.Gauge1,route) && d.UseSeal(first,CoopId.PlantBoard,route) &&
              !d.UseSeal(other,CoopId.PlantBoard,route) && d.inspected==0,"shared inspection order");
        CoopId wrong=(CoopId)(56+route.Gauges[2]);
        Check(d.UseSeal(other,wrong,route) && d.eventId==62 && d.inspected==0 &&
              !d.UseSeal(other,wrong,route),"wrong gauge local cooldown");
        for(int n=0;n<3;n++)
        {
            CoopId target=(CoopId)(56+route.Gauges[n]);
            Check(d.UseSeal(n%2,target,route) && d.eventId==(int)target && d.inspected==n+1 &&
                  !d.UseSeal(1-n%2,target,route),"ordered gauge read once");
            if(n==0)
            {
                d.AdvanceFrame(1.2f,-1,-1,-1,false,false);
                Check(d.UseSeal(first,wrong,route) && d.eventId==62 && d.inspected==1,"wrong gauge retains prior readings");
            }
            CheckWire(d);
        }
        d.SealCrew(-1,first,first);
        for(int n=0;n<22;n++) d.Advance(.25f,-1,-1,-1,false,false);
        Check(d.panelA==first && d.panelB<0 && d.balance==0f,"one guard cannot hold both panels");
        d.SealCrew(-1,first,other);
        for(int n=0;n<19;n++) d.Advance(.25f,-1,-1,-1,false,false);
        Check(!d.ExitReady && d.balance==4.75f && !d.Available(other,CoopId.Crank),"no early hold credit");
        CheckWire(d);
        e=d.Copy(); e.panelB=e.panelA; Check(!e.Valid(),"reject duplicate seat");
        e=d.Copy(); e.balance=5.01f; Check(!e.Valid(),"reject high balance");
        e=d.Copy(); e.AdvanceFrame(.7f,-1,-1,-1,false,false);
        Check(!e.HoldingSeal && e.balance==0f && !e.ExitReady,"unfocused tab drops plates");
        e=d.Copy(); e.ClearSealCrew();
        Check(e.balance==0f && e.inspected==3 && e.stamps==3 && e.Valid(),"reconnect clears hands not progress");
        CheckWire(e);
        e=d.Copy(); Check(e.Trap(first,3) && !e.ExitReady && e.balance==0f && !e.HoldingSeal &&
                          e.inspected==3 && e.stamps==3,"capture during final hold");
        CheckWire(e);
        d.SealCrew(-1,first,-1);
        Check(d.balance==0f && !d.ExitReady,"release resets hold");
        d.SealCrew(-1,first,other);
        d.Advance(.25f,-1,-1,-1,false,false);
        d.SealCrew(-1,other,first);
        Check(d.balance==0f,"pad swap requires fresh hold");
        for(int n=0;n<20;n++) d.Advance(.25f,first,other,-1,true,true);
        Check(d.ExitReady && d.eventId==61 && !d.HoldingSeal && d.balance==5f &&
              d.crank==0f && d.arm==0f && d.result==0,"both exits enabled on next frame only");
        d.ClearSealCrew();
        Check(d.ExitReady && d.Available(other,CoopId.Crank) && d.Available(first,CoopId.Override) &&
              !d.Available(first,CoopId.PlantA),"completed inspection survives link loss");
        CheckWire(d);
        var rematch=new CoopSessionState { seed=d.seed };
        rematch.SealCrew(first,first,other);
        Check(!rematch.HoldingSeal && !rematch.ExitReady && !rematch.SealActive && rematch.inspected==-1 &&
              !rematch.UseSeal(other,CoopId.PlantBoard,route) && rematch.Valid(),"rematch clear");
    }

    static void CheckRescueAndCoverage(CoopSessionState card, int first)
    {
        int other=1-first;
        var d=card.Copy();
        // Ignore the earlier rescue's immunity only by waiting it out.
        for(int n=0;n<13;++n)d.Advance(.25f,-1,-1,-1,false,false);
        Check(!d.RescueSignal(first,1)&&!d.Available(other,CoopId.StaffRelease),"no rescue without trap");
        Check(d.Trap(first,0)&&d.Available(other,CoopId.StaffRelease),"captured after grace");
        int knocks=d.knock;
        Check(!d.RescueSignal(other,1)&&!d.RescueSignal(first,0),"no free guard signal or early knock");
        Check(d.RescueSignal(first,1)&&!d.RescueSignal(first,1)&&d.knock==knocks&&
              d.approachUntil>d.clock,"silent call, individually rate limited");
        for(int n=0;n<6;++n)d.Advance(.25f,-1,-1,-1,false,false);
        Check(d.RescueSignal(first,0)&&!d.RescueSignal(first,0)&&d.knock==knocks+1&&
              d.approachUntil==0f,"knock cancels all clear");
        for(int n=0;n<8;++n)d.Advance(.25f,-1,-1,other,false,false);
        d.Advance(.25f,-1,-1,other,false,false,true);
        Check(d.staffHold&&d.rescue==.25f,"changing rescue routes cannot transfer credit");
        d.AdvanceFrame(.51f,-1,-1,other,false,false,true);
        Check(!d.staffHold&&d.rescue==0&&d.down!=0,"staff hold lost on stale sample");
        for(int n=0;n<19;++n)d.Advance(.25f,-1,-1,other,false,false,true);
        Check(d.staffHold&&d.down!=0&&d.rescue==4.75f,"staff not early");
        CheckWire(d);
        d.Advance(.25f,-1,-1,other,false,false,true);
        Check(d.down==0&&d.rescues==card.rescues+1&&!d.Vulnerable(first)&&!d.staffHold,"five second staff release");
        d=card.Copy();
        d.StairPressure(.25f,other);
        Check(d.alarm==0&&!d.braced,"card alone does not wake the dock");
        d.Advance(.25f,-1,first,-1,false,false);
        d.StairPressure(.25f,first);
        Check(d.winding&&d.winchBy==first&&d.alarm>d.clock&&!d.braced&&d.braceUsed==0f,"cannot brace own winch");
        float due=d.alarm;
        for(int n=0;n<32;++n){
            d.Advance(.25f,-1,first,-1,false,false);
            d.StairPressure(.25f,other);
        }
        Check(Math.Abs(d.alarm-due-8f)<.0001f&&d.braceUsed==8f,"paired brace grants eight seconds");
        CheckWire(d);
        d.Advance(.25f,-1,-1,-1,false,false);
        d.StairPressure(.25f,other);
        Check(!d.braced&&!d.winding&&d.winchBy==-1&&d.crank==8.25f,"released ratchet holds progress");
        d.Advance(.25f,-1,other,-1,false,false);
        d.StairPressure(.25f,first);
        Check(!d.braced&&d.braceUsed==8f&&Math.Abs(d.alarm-due-8f)<.0001f,"switching seats cannot mint cover time");
        for(int n=0;n<18;++n){
            d.Advance(.25f,-1,other,-1,false,false);
            d.StairPressure(.25f,first);
        }
        Check(d.breach&&!d.Available(first,CoopId.Brace),"finite cover still exposes final crank");
    }

    static void IndependentLockerDoors()
    {
        for (int occupant=0; occupant<2; ++occupant)
        for (int door=0; door<3; ++door)
        for (int side=0; side<3; ++side)
        {
            if (side==door) continue;
            int partner=1-occupant;
            foreach (float swing in new[]{0f, .046f, .2585098f, .89f, 1f})
            {
                var s=new CoopSessionState { seed=1, pass=true, watsons=true, memos=7, fuses=1 };
                Check(s.Use(partner,(CoopId)(21+side)) && s.Use(occupant,(CoopId)(21+door)),"two independent lockers");
                s.forceDoor=door; s.force=swing;
                int before=s.change;
                Check(s.Use(partner,CoopId.Leave) && !s.Use(partner,CoopId.Leave),"side locker exit only once");
                Check(s.change==before+1 && s.who==partner && s.eventId==(int)CoopId.Leave,"leave event preserved");
                Check(s.Locker(partner)<0 && s.Locker(occupant)==door && s.down==0,"correct guard leaves");
                Check(s.forceDoor==door && s.force==swing,"partner exit must not interrupt the Shopper");
                CheckWire(s);
                Check(!s.Use(partner,(CoopId)(21+door)),"forced locker stays occupied");
                Check(s.Use(occupant,CoopId.Leave) && s.forceDoor==-1 && s.force==0f,"occupant exit ends forced opening");
                Check(s.Use(partner,(CoopId)(21+door)) && s.forceDoor==-1 && s.force==0f,"fresh entry starts closed");
            }
        }
    }

    static void Timing()
    {
        foreach (int hz in new[]{3,5,9,15,30,45,60,72,90,120,144,165,240,300})
        {
            var d=new CoopSessionState { seed=hz, fuses=7, memos=7, pass=true, watsons=true,
                installed=true, panel=0, channels=15, step=4, card=true, stamps=3, stampBy=0, inspected=3, balance=5f };
            float dt=1f/hz;
            float target=1f/hz+.0002f;
            for (int n=0;n<1200*hz;++n) d.AdvanceFrame(dt,-1,-1,-1,false,false);
            Check(Math.Abs(d.clock-1200f)<.0002f,"20 min host drift @ "+hz);
            var test=d.Copy();
            test.balance=0f;
            test.SealCrew(-1,1,0);
            for(int n=0;n<5*hz-1;n++) test.AdvanceFrame(dt,-1,-1,-1,false,false);
            Check(!test.ExitReady && test.balance<5f,"premature panel balance @ "+hz);
            test.AdvanceFrame(dt,-1,-1,-1,false,false);
            Check(test.ExitReady && Math.Abs(test.clock-1205f)<target,"five-second panel balance @ "+hz);
            var b=d.Copy();
            for (int n=0;n<6*hz-1;++n)d.AdvanceFrame(dt,1,-1,-1,false,false);
            Check(d.arm<12f,"premature hold @ "+hz);
            d.AdvanceFrame(dt,1,-1,-1,false,false); d.AdvanceFrame(dt,1,-1,-1,false,false);
            Check(d.owner==1 && d.arm==12 && Math.Abs(d.clock-1206f)<target,"6s override @ "+hz);
            for (int n=0;n<20*hz-1;++n)b.AdvanceFrame(dt,-1,0,-1,false,false);
            Check(b.crank<20f,"premature 20s @ "+hz);
            b.AdvanceFrame(dt,-1,0,-1,false,false); b.AdvanceFrame(dt,-1,0,-1,false,false);
            Check(b.crank==20 && Math.Abs(b.clock-1220f)<target,"20s crank @ "+hz);
            Check(d.Trap(0,1),"trap @ "+hz);
            int nres=0;
            while(d.down!=0 && nres<3*hz) { d.AdvanceFrame(dt,-1,-1,1,false,false);++nres; }
            Check(!d.Vulnerable(0)&&d.down==0 && nres*dt>=2.499f && nres*dt<=2.5f+target,"revive @ "+hz);
            d.AdvanceFrame(3.01f,-1,-1,-1,false,false);
            Check(d.Trap(0,1),"grace ends @ "+hz);
            d.AdvanceFrame(3f,-1,-1,1,false,false);
            Check(d.down==1&&d.rescue==0f,"sleep no hold @ "+hz);
            d.AdvanceFrame(60f,0,1,1,true,true);
            Check(d.result==4,"rescue deadline persists @ "+hz);
        }
    }
    public static void Main()
    {
        Timing();
        IndependentLockerDoors();
        var orders=new HashSet<string>();var contacted=new HashSet<string>();var sites=new HashSet<string>();
        for(int s=1;s<=1500;++s)
        {
            var r=new CoopSeed(s);
            var t=new CoopSeed(s);
            string code=string.Join("",r.Contacts);
            Check(code==string.Join("",t.Contacts)&&r.Shop==t.Shop&&r.Bay==t.Bay&&r.L2==t.L2&&r.Patrol==t.Patrol,"determinism");
            Check(new HashSet<int>(r.Contacts).SetEquals(new[]{1,2,3,4}),"permutation");
            contacted.Add(code);
            orders.Add(string.Join("",r.Gauges));
            Check(new HashSet<int>(r.Gauges).SetEquals(new[]{0,1,2}) &&
                  string.Join("",r.Gauges)==string.Join("",t.Gauges),"gauge permutation");
            sites.Add(r.L2+"-"+r.Shop+"-"+r.Bay+"-"+r.Patrol);
            Run(s,s%2);
        }
        Check(contacted.Count==24&&sites.Count==72 && orders.Count==6,"variety");
        Console.WriteLine("PASS: "+checkedCount+" assertions, 1500 sessions, 24 contact permutations, 6 gauge orders, 72 site/patrol assignments, both roles and both exits. Largest fixture: "+peak+" characters.");
    }
}
