using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        float coopDarkness;
        void CoopUpdate()
        {
            if (reloading || !CoopNetClient.Active || CoopNetClient.LinkHeld) return;
            if (linkBarrierFrame==Time.frameCount)
            {
                CoopControls();
                return;
            }
            float dt=Mathf.Clamp(Time.unscaledDeltaTime,0f,.10f);
            untilFrame-=Time.unscaledDeltaTime;
            untilGhost-=Time.unscaledDeltaTime;
            grip=false;
            if (MobileInput19.Down(KeyCode.V)) ToggleSoundPreference();
            if (MobileInput19.Down(KeyCode.H) && !EpilogueActive) ToggleMotionPreference();
            if (MobileInput19.Down(KeyCode.F3)) hud.Metrics=!hud.Metrics;
            if (MobileInput19.Down(KeyCode.F4)) hud.Clean=!hud.Clean;
            if (duo.result!=0)
            {
                if (EpilogueActive)
                {
                    EpilogueInput(MobileInput19.Down(KeyCode.Return)||Input.GetMouseButtonDown(0));
                    AdvanceEpilogue(dt);
                }
                else
                {
                    int button=Input.GetMouseButtonDown(0)?SliceDisplay.CoopButton(Input.mousePosition):-1;
                    if (SecretEnding && MobileInput19.Down(KeyCode.J)) BeginEpilogue();
                    else if (IsHost && (button==0 || MobileInput19.Down(KeyCode.R))) CoopNetClient.Rematch();
                    else if (button==1 || MobileInput19.Down(KeyCode.Escape)) CoopNetClient.Leave();
                }
                if (!reloading) CoopPublish();
                return;
            }
            noticeTime=Mathf.Max(0f,noticeTime-dt);
            liftFade=Mathf.Max(0f,liftFade-dt);
            lockerMotion=Mathf.Max(0f,lockerMotion-dt);
            hud.Sample(Time.unscaledDeltaTime,view.pixelWidth,view.pixelHeight);
            FeedTargets();
            if (duo.movie!=0)
            {
                MovieTick(dt);
                CoopPublish();
                if (IsHost && untilFrame<=0f) Broadcast();
                return;
            }
            opening.Tick(dt,muted,false,hud.ReducedMotion);
            effects.Announcement=opening.Active;
            CoopInput(dt);
            Optional17Tick(dt);
            if (reloading || !CoopNetClient.Active) return;
            CoopPublish();
            if (duo.movie!=0) return;
            CoopStores.Tick(Here,Other,ghost,Mathf.Min(.25f,Time.unscaledDeltaTime));
            if (IsHost)
            {
                if (duo.doorMask!=CoopStores.Mask) { duo.doorMask=CoopStores.Mask; needsSend=true; }
                HostClock(Time.unscaledDeltaTime);
                HostScareSchedule();
                if (needsSend || duo.change!=seen.change || duo.result!=seen.result) FlushChange();
                else if (untilFrame<=0f) Broadcast();
            }
            if (duo.result!=0) return;
            CoopClock=duo.clock+(IsHost?0f:Mathf.Clamp(Time.realtimeSinceStartup-guestAt,0f,.34f));
            elapsed=CoopClock;
            FeedTargets();
            if (!IsHost && incomingGhost!=null)
            {
                var g=incomingGhost;
                ghost.ReplicaPose(dt,new Vector3(g.x,g.y,g.z),g.yaw,g.state,g.target,g.speed);
            }
            SharedWorld(dt);
            CoopControls();
        }

        void CoopInput(float dt)
        {
            bool esc=MobileInput19.Down(KeyCode.Escape), pause=MobileInput19.Down(KeyCode.P);
            bool click=Input.GetMouseButtonDown(0), enter=MobileInput19.Down(KeyCode.Return);
            bool read=MobileInput19.Down(KeyCode.J), map=MobileInput19.Down(KeyCode.M);
            bool use=MobileInput19.Down(KeyCode.E);
            if (ReadingRecord) { RecordInput(esc,enter); return; }
            if (paused)
            {
                int hit=click?SliceDisplay.CoopButton(Input.mousePosition):-1;
                if (hit==1 || MobileInput19.LeaveRoom) { CoopNetClient.Leave(); return; }
                if (pause || esc || enter || click) CoopPause(false);
                return;
            }
            if (pause) { CoopPause(true); return; }
            if (mapOpen)
            {
                RescueRouteKey();
                ExitRouteKey();
                if (map || esc || click) SetMap(false);
                return;
            }
            // Physical X remains the original location warning, even on a tablet
            // with a keyboard. The phone's Mark ghost requests a host-verified sighting.
            if (MobileInput19.Down(KeyCode.X)) CallWarning(Input.GetKeyDown(KeyCode.X) ? 4 : MobileGhost21);
            else if (MobileInput19.Down(KeyCode.B)) CallWarning(5);
            if (cctv.Viewing)
            {
                if (use || esc || !Reach(guard,CoopId.Cctv))
                {
                    cctv.Close(); CoopControls(); return;
                }
                float wheel=Input.mouseScrollDelta.y;
                int direction=MobileInput19.Down(KeyCode.LeftArrow)||wheel<0f?-1:
                    MobileInput19.Down(KeyCode.RightArrow)||MobileInput19.Down(KeyCode.Q)||wheel>0f?1:0;
                if (direction!=0) cctv.Cycle(direction);
                if (MobileInput19.Down(KeyCode.R)) Request("radio",(int)CoopId.Cctv);
                cctv.Tick(dt);
                if (cctv.CoopDigit>0 && observedChannel!=cctv.ChannelIndex)
                {
                    observedChannel=cctv.ChannelIndex;
                    Request("tool",(int)CoopId.Cctv,cctv.ChannelIndex);
                }
                PowerCallout();
                if (cctv.SubjectVisible && !lastSeenMonitor) Request("tool",(int)CoopId.Cctv,8);
                lastSeenMonitor=cctv.SubjectVisible;
                return;
            }
            if (esc) { CoopPause(true); return; }
            if (map) { SetMap(true); return; }
            if (Trapped)
            {
                if (MobileInput19.Down(KeyCode.Space)) Request("rescue");
                else if (MobileInput19.Down(KeyCode.R)) Request("rescue",-1,1);
                return;
            }
            RescueRouteKey();
            ExitRouteKey();
            if (read && CanOpenJournal) { OpenJournal(); return; }
            if (MobileInput19.Down(KeyCode.F) && !player.Hidden) effects.Torch(flash.enabled);
            if (MobileInput19.Down(KeyCode.T)) CoopLure();
            if (!player.Hidden && (MobileInput19.Down(KeyCode.G)||Input.GetMouseButtonDown(2))) CoopPing();
            grip=MobileInput19.Held(KeyCode.E) || (twHold21 && twHit21.kind==2 && HoldId21(twHit21.id));
            CoopQaHold(ref grip);
            if (use || (twTap21 && twHit21.kind==2))
            {
                int id=twTap21 && twHit21.kind==2 ? twHit21.id : CoopNearby();
                if (twTap21 && twHit21.kind==2 && id==(int)CoopId.Breaker && twHit21.sub>0) CoopDigit(twHit21.sub);
                else if (id>=0) CoopUse(id);
                else if (Reach(guard,CoopId.Gate)) Notify(!duo.card?L10n.T("Security keycard required.", "Kad akses diperlukan."):!duo.ExitReady?SealMission():
                    duo.owner==guard && duo.arm>=12f?L10n.T("Your partner must raise the South shutter.", "Rakan perlu buka pintu gulung selatan."):L10n.T("Hold the loud Security override for 6s.", "Di Bilik Kawalan, tahan suis kecemasan 6s. Bunyinya kuat."));
                else if (Reach(guard,CoopId.Lift)) Notify(L10n.T("Take the L2 Dispatch pass first.", "Ambil pas di Dispatch, Aras 2 dahulu."));
                else if (Reach(guard,CoopId.Torch) || Reach(guard,CoopId.Fob)) Notify(L10n.T("One tool per guard. Swap together at Dispatch.", "Satu alat setiap pengawal. Tukar alat bersama di Dispatch."));
                else Notify(CoopObjective(),2.6f);
                if (cctv.Viewing || mapOpen || player.Hidden || duo.movie!=0) grip=false;
            }
            if (duo.FeedCut) PowerCallout();
            if (duo.installed && !duo.Powered && Reach(guard,CoopId.Breaker))
                for (int digit=1;digit<=4;++digit)
                    if (MobileInput19.Down(KeyCode.Alpha0+digit) || MobileInput19.Down(KeyCode.Keypad0+digit))
                    { CoopDigit(digit); break; }
        }

        bool Holds(int i,CoopId id)
        {
            bool active=i==guard ? grip && !paused && !mapOpen && !cctv.Viewing :
                Present && Partner.Age<.26f && (PeerFlag&60)==32;
            return active && (i!=guard || !twHold21 || twHit21.kind!=2 || MobileInput19.Held(KeyCode.E) || twHit21.id==(int)id) && duo.Available(i,id) && Reach(i,id);
        }
        int Operator(CoopId id) => Holds(0,id)?0:Holds(1,id)?1:-1;
        static bool SouthZone(Vector3 p) => Mathf.Abs(p.y)<.35f && Mathf.Abs(p.x)<1.2f && p.z<=-11.8f && p.z>=-12.48f;
        static bool DockZone(Vector3 p) => Mathf.Abs(p.y+6f)<.35f && Mathf.Abs(p.x)<2f && p.z>=32.2f && p.z<=37f;
        void HostClock(float dt)
        {
            bool together=Present && Partner.Age<.4f;
            bool manual=duo.ManualReady;
            SamplePowerCrew();
            SampleSealCrew();
            bool wasWinding=duo.winding, wasArming=duo.arm>0f;
            int lead=duo.owner==1 && Holds(1,CoopId.Override) ? 1 : Operator(CoopId.Override);
            RunRescueAndExits(dt,lead,together);
            if (duo.result!=0) return;
            if (manual!=duo.ManualReady) needsSend=true;
            if (wasWinding!=duo.winding || wasArming!=(duo.arm>0f)) needsSend=true;
            if (duo.fuses==0) return;
            bool dock=(duo.Free(0) && Here.y< -3f) || (duo.Free(1) && Present && Other.y< -3f);
            bool broadcast=ghost.RadioDistracts(duo.radioEnd,duo.clock);
            if (broadcast && duo.clock>=nextRadio)
            {
                nextRadio=duo.clock+1.45f;
                if (ghost.InBasement && !ghost.CanSeePlayer)
                {
                    ghost.ReturnToMall();
                    ghost.RefreshBasement();
                    dockWait=duo.clock+ghost.RadioBayWait;
                    duo.alarm=0f; duo.breach=false; needsSend=true;
                }
                ghost.HearRadio(cctv.LurePoint,86f);
            }
            DockPressure(dt,dock,broadcast);
            if (duo.clock>=nextAlert && (duo.winding || (duo.arm>0f && duo.arm<12f)))
            {
                nextAlert=duo.clock+1f;
                ghost.InvestigateNoise(duo.winding?bay.CrankPoint+Vector3.back:new Vector3(23f,0,28f),90f);
            }
            if (duo.fuses==7 && duo.nextEcho>0f && duo.clock>=duo.nextEcho)
            {
                var pos=EmptyAisle();
                duo.nextEcho=duo.clock+35f+route.Next(16);
                duo.echoX=pos.x;duo.echoY=pos.y;duo.echoZ=pos.z;
                ++duo.echo; needsSend=true;
            }
        }

        Vector3 EmptyAisle()
        {
            Vector3 listener=Feet(duo.down==1?1:duo.down==2?0:route.Next(2));
            int offset=route.Next(12);
            for (int n=0;n<12;++n)
            {
                Vector3 p=listener+Quaternion.Euler(0,30f*(n+offset),0)*Vector3.forward*(n%2==0?7.5f:5.5f);
                if (Vector3.Distance(p,Here)<3f || Vector3.Distance(p,Other)<3f ||
                    Vector3.Distance(p,ghost.transform.position)<2.5f ||
                    !Physics.Raycast(p+Vector3.up*.4f,Vector3.down,1f,1<<8,QueryTriggerInteraction.Ignore) ||
                    Physics.CheckSphere(p+Vector3.up*.72f,.41f,1<<8,QueryTriggerInteraction.Ignore)) continue;
                return p+Vector3.up*.86f;
            }
            return bay.HallCall;
        }

        void SharedWorld(float dt)
        {
            PaintSeals();
            cctv.CoopLive=duo.FeedLive;
            bool radio=duo.radioEnd>CoopClock;
            if (radio!=cctv.RadioOn)
            {
                cctv.SetRadio(radio);
                effects.Radio(cctv.RadioPoint,radio);
            }
            lureCooldown=Mathf.Max(0f,duo.radioReady-CoopClock);
            if (duo.winding && CoopClock>=nextRattle)
            {
                nextRattle=CoopClock+.72f;
                effects.Ratchet(bay.CrankPoint);
                if (IsHost) ghost.InvestigateNoise(bay.CrankPoint+Vector3.back,33f);
            }
            if (duo.arm>0f && duo.arm<12f && CoopClock>=nextCall)
            {
                nextCall=CoopClock+1.35f;
                effects.Ratchet(SliceProps.OverridePin);
                effects.Ratchet(SliceProps.Exit+Vector3.up);
            }
            float dim=duo.Powered ? 0f : duo.Count==3 ? 1f : duo.Count==2 ? .49f : 0f;
            coopDarkness=Mathf.SmoothStep(duo.Powered?1f:duo.Count==3?.49f:0f,dim,
                Mathf.Clamp01((CoopClock-duo.flashAt)/1.75f));
            blackoutLighting?.Apply(coopDarkness);
            bool breached=bay.Breached;
            bay.TickCoop(dt,duo.crank/20f,duo.breach,!IsHost);
            if (!breached && duo.breach) Notify(L10n.T("B1   /   The stair door is opening.", "B1   /   Pintu tangga mula terbuka."),2.2f,true);
            shops.Tick(dt);
            props.TwinTick(dt,duo);
            atriumClock?.Tick(dt);
            if (!hud.ReducedMotion) fountain?.Tick(dt);
        }

        void PublishShopper()
        {
            var p=ghost.transform.position;
            liveGhost.x=p.x;liveGhost.y=p.y;liveGhost.z=p.z;
            liveGhost.yaw=Mathf.Repeat(ghost.transform.eulerAngles.y,360f);
            liveGhost.state=ghost.PoseCode;
            liveGhost.speed=Mathf.Clamp(ghost.PoseSpeed,0f,8f);
            liveGhost.target=ghost.TargetGuard;
            liveGhost.seq=++sentGhost;
            CoopNetClient.Send(JsonUtility.ToJson(liveGhost));
        }

        void CoopLate()
        {
            if (!OnDuty || !CoopNetClient.Active || linkBarrierFrame==Time.frameCount) return;
            float dt=Mathf.Clamp(Time.unscaledDeltaTime,0f,.0667f);
            if (IsHost && untilGhost<=0f && duo.fuses!=0)
            {
                untilGhost=1f/15f+Mathf.Max(-.025f,untilGhost);
                PublishShopper();
            }
            float swing=Mathf.Sin(Mathf.PI*Mathf.Clamp01(lockerMotion/.43f));
            props.Tick(dt,swing,duo.gate);
            if (duo.forceDoor>=0)
                props.LockerDoorAt(duo.forceDoor).localRotation=Quaternion.Euler(0,Mathf.Clamp01(duo.force)*96f,0);
            if (player.Hidden)
            {
                if (activeLocker==3)
                    view.transform.SetPositionAndRotation(new Vector3(11f,1.46f,12.892f),Quaternion.identity);
                else
                {
                    float show=duo.forceDoor==activeLocker && !hud.ReducedMotion ?
                        Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.52f,.89f,duo.force)):0f;
                    Vector3 centre=props.LockerHide(activeLocker);
                    Vector3 direction=(props.LockerApproach(activeLocker)-centre).normalized;
                    view.transform.SetPositionAndRotation(centre+direction*Mathf.Lerp(.49f,.02f,show)+Vector3.up*1.71f,
                        LockerRotation(hud.ReducedMotion?0f:3f));
                }
                view.fieldOfView=hud.ReducedMotion?NormalFov:Trapped?46f:61f;
            }
            Vector3 at=ghost.transform.position;
            bool same=Mathf.Abs(at.y-Here.y)<.75f;
            bool localSeen=ghost.CanSeePlayer && ghost.TargetGuard==guard;
            float nearby=1f-Mathf.InverseLerp(.8f,9f,Vector3.Distance(at,Here));
            danger=Mathf.MoveTowards(danger,duo.fuses!=0 && (localSeen||same) ? nearby : 0f,dt*2f);
            effects.InSight=localSeen;
            float stalk=Vector3.Distance(at,previousGhost);
            HearSearch(dt,same,stalk>.001f);
            effects.Tick(dt,player.Hidden?0f:player.GroundDistanceThisFrame,
                same && stalk<.85f?stalk:0f,player.IsSprinting,danger);
            previousGhost=at;previousPlayer=Here;
        }
    }
}

