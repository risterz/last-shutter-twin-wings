using System;
using UnityEngine;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        [Serializable] sealed class DuoHeader { public string type = ""; }
        [Serializable] sealed class DuoAction
        {
            public string type = "A", actionType;
            public int seq, targetId, extra;
        }
        [Serializable] sealed class DuoFrame
        {
            public string type = "E", data;
            public int rev;
        }
        [Serializable] sealed class DuoGhost
        {
            public string type = "G";
            public int seq, state, target;
            public float x,y,z,yaw,speed;
        }

        internal CoopSessionState duo;
        CoopSeed route;
        CoopSessionState seen;
        public bool IsCoop => duo != null;
        public bool IsHost => IsCoop && guard == 0;
        public static float CoopClock { get; private set; }
        int guard, sentAct, sentGhost, sentState, lastAct, lastState;
        bool grip, needsSend, wantsPointer, lastSeenMonitor;
        float untilFrame, untilGhost, nextRadio, nextRattle, nextCall, nextAlert;
        float guestAt, dockWait, swapReady;
        int observedMovie, stagedRecord = -1, observedChannel = -1;
        readonly float[] pingReady = new float[2];
        readonly float[] spotReady = new float[2];
        readonly DuoGhost liveGhost = new DuoGhost();
        DuoGhost incomingGhost;
        RemoteGuardAvatar Partner => CoopNetClient.Peer;
        bool Present => Partner != null && Partner.Ready && Partner.Age < .85f;
        bool Trapped => (duo.down & (1 << guard)) != 0;
        bool OnDuty => !CoopNetClient.LinkHeld && duo != null && duo.result == 0 && duo.movie == 0 && !reloading;
        Vector3 Here => player.transform.position;
        Vector3 Other => Partner != null && Partner.Ready ? Partner.Position :
            new Vector3(guard==0?.56f:-.56f,0,-7f);
        Vector3 Feet(int i) => guard == i ? Here : Other;
        int PeerFlag => Present ? Partner.Flags : 0;
        int Flags => (player.IsSprinting?1:0) | (flash.enabled?2:0) | (player.Hidden?4:0) |
                     (cctv.Viewing?8:0) | (Trapped?16:0) | (grip?32:0);
        partial void CoopQaHold(ref bool held);

        void Start()
        {
            CoopNetClient.Started += CoopStart;
            CoopNetClient.Stopped += CoopStop;
            CoopNetClient.Received += CoopPacket;
            CoopNetClient.LinkChanged += OnLinkHold;
            CoopNetClient.SyncRequired += ResyncShift;
            if (CoopNetClient.Active) CoopStart();
        }

        void CoopStart()
        {
            if (duo != null || !CoopNetClient.Active || stage != Stage.Title || reloading) return;
            int seed=CoopNetClient.Seed;
            guard=CoopNetClient.Host ? 0 : 1;
            duo = new CoopSessionState { seed=seed };
            route = new CoopSeed(seed);
            seen = new CoopSessionState { seed=seed };
            CoopClock=0f;
            exitGuide=-1;
            Practice=false;
            BeginRun();
            player.Travel(new Vector3(guard==0?-.56f:.56f,0,-7f));
            previousPlayer=Here;
            bay.OpenCoop();
            props.PlaceNightCabinet(NightCabinets[route.L2], route.L2==0);
            props.TwinFittings(route);
            shops.CoopSync(false,false);
            CoopStores.Tick(Here,Other,ghost,0f);
            Physics.SyncTransforms();
            ghost.Pair(IsHost,route.Patrol);
            ghost.RefreshGround();
            ghost.RefreshBasement();
            cctv.CoopContacts=route.Contacts;
            guestAt=Time.realtimeSinceStartup;
            wantsPointer=true;
            Notify(L10n.T("Split up. Dispatch holds the pass. Find the three shift memos.", "Berpecah. Ambil pas di Dispatch dan cari tiga memo syif."),5f);
            CoopPublish();
            if (IsHost) Broadcast();
        }

        void CoopStop()
        {
            if (duo == null) return;
            reloading=true;
            if (Filming) film.Finish();
            player.Paused=ghost.Paused=true;
            cctv.Close(); StopRadio(); effects.Pause(true);
            CursorMode(false);
        }

        void CoopDispose()
        {
            CoopNetClient.Started -= CoopStart;
            CoopNetClient.Stopped -= CoopStop;
            CoopNetClient.Received -= CoopPacket;
            CoopNetClient.LinkChanged -= OnLinkHold;
            CoopNetClient.SyncRequired -= ResyncShift;
            if (duo==null) return;
            CoopStores.Reset();
            CoopClock=0f;
        }

        int linkBarrierFrame = -1;
        void OnLinkHold(bool freeze)
        {
            if (duo==null || reloading) return;
            // Stop the guard before SlicePlayer.Update, not one frame later.
            // Don't permit a background-tab delta to spend the rescue timer.
            player.Paused=ghost.Paused=true;
            if (freeze)
            {
                grip=false;
                peerWatch=sentWatch=-1;
                peerWatchAt=nextWatchAt=-1f;
                CancelScarePresentation();
                if (IsHost) { duo.PowerCrew(-1,-1); duo.ClearSealCrew(); }
            }
            else
            {
                linkBarrierFrame=Time.frameCount;
                guestAt=Time.realtimeSinceStartup;
                untilFrame=untilGhost=0f;
            }
        }

        void ResyncShift()
        {
            if (duo==null || reloading) return;
            // Re-read holds instead of replaying an old interaction. The peer
            // gets a current pose and the guest gets the full world snapshot
            // over the ordered socket before the relay releases either clock.
            grip=!player.Hidden && !paused && !mapOpen && !ReadingRecord &&
                !cctv.Viewing && !Trapped && duo.movie==0 && duo.result==0 && MobileInput19.Held(KeyCode.E);
            CoopQaHold(ref grip);
            CoopPublish();
            if (!IsHost) return;
            Broadcast();
            if (duo.fuses!=0) PublishShopper();
        }

        void CoopPublish()
        {
            float pitch=Filming ? 0f : Mathf.DeltaAngle(0f,view.transform.localEulerAngles.x);
            CoopNetClient.PublishPose(Here,Mathf.Repeat(player.transform.eulerAngles.y,360f),
                Mathf.Clamp(pitch,-90f,90f),Flags);
        }

        void Broadcast()
        {
            if (!IsHost || !CoopNetClient.Active) return;
            needsSend=false;
            untilFrame=duo.movie != 0 || duo.down!=0 || duo.winding ||
                (duo.arm>0f && duo.arm<12f) || duo.forceDoor>=0 || duo.HoldingSeal ? .13f : .33f;
            CoopNetClient.Send(JsonUtility.ToJson(new DuoFrame { rev=++sentState, data=JsonUtility.ToJson(duo) }));
        }

        void CoopPacket(string payload)
        {
            if (duo==null || reloading || string.IsNullOrEmpty(payload)) return;
            string type=JsonUtility.FromJson<DuoHeader>(payload).type;
            if (IsHost)
            {
                if (type!="A") return;
                var a=JsonUtility.FromJson<DuoAction>(payload);
                if (a.seq<=lastAct || !Present) return;
                lastAct=a.seq;
                Resolve(1,a.actionType,a.targetId,a.extra);
            }
            else if (type=="G")
            {
                var g=JsonUtility.FromJson<DuoGhost>(payload);
                if (incomingGhost==null || g.seq>incomingGhost.seq) incomingGhost=g;
            }
            else if (type=="E")
            {
                var ev=JsonUtility.FromJson<DuoFrame>(payload);
                if (ev.rev<=lastState || string.IsNullOrEmpty(ev.data)) return;
                var next=JsonUtility.FromJson<CoopSessionState>(ev.data);
                if (next==null || next.seed!=duo.seed || !next.Valid()) return;
                lastState=ev.rev;
                duo=next;
                guestAt=Time.realtimeSinceStartup;
                CoopStores.ApplyMask(duo.doorMask);
                Reflect();
            }
        }

        void Request(string command, int id=-1, int extra=0)
        {
            if (!OnDuty || !CoopNetClient.Active) return;
            if (IsHost) Resolve(0,command,id,extra);
            else
            {
                CoopPublish();
                CoopNetClient.Send(JsonUtility.ToJson(new DuoAction {
                    seq=++sentAct,actionType=command,targetId=id,extra=extra
                }));
            }
        }

        void Resolve(int i,string command,int id,int extra)
        {
            if (!OnDuty || !IsHost || (uint)i>1u) return;
            if(command=="use" && id>=70 && id<=139)
            {
                if(Optional17Apply(i,id,extra)) FlushChange();
                return;
            }
            if (command=="watch")
            {
                AcceptScareWatch(i,id,extra);
                return;
            }
            if (command=="rescue")
            {
                if (id==-1) RescueCall(i,extra);
                return;
            }
            if (command=="ping" && (extra==4 || extra==5 || extra==MobileGhost21))
            {
                if (duo.clock<pingReady[i]) return;
                bool mark=extra==MobileGhost21;
                int kind=mark?4:extra;
                Vector3 anchor;
                if ((duo.down & (1<<i))!=0) anchor=CoopPoint((int)CoopId.Rescue);
                else if (i==guard ? cctv.Viewing : (PeerFlag&8)!=0)
                {
                    if (!Reach(i,CoopId.Cctv) || !cctv.SignalAnchor(id,out anchor)) return;
                }
                else if (mark && duo.Locker(i)<0 && TryVisibleGhost21(i,out anchor)) kind=2;
                else anchor=Feet(i)+Vector3.up*.86f;
                // Ordinary X or an unsuccessful sighting is only an area warning.
                // Both variants use a fixed world point and the normal five-second TTL.
                if ((duo.down & (1<<i))!=0) duo.approachUntil=0f;
                pingReady[i]=duo.clock+1.3f;
                PingAt(i,anchor,kind);
                FlushChange();
                return;
            }
            if (!duo.Free(i)) return;
            CoopId target=(CoopId)id;
            bool monitor=i==guard ? cctv.Viewing : (PeerFlag&8)!=0;
            bool valid=false;
            if (command=="ping" && duo.clock>=pingReady[i] && !monitor && duo.Locker(i)<0)
            {
                pingReady[i]=duo.clock+.7f;
                PlacePing(i);
                valid=true;
            }
            else if (command=="lure") valid=duo.Radio(i,true);
            else if (command=="radio")
            {
                if (duo.Locker(i)>=0 || !Reach(i,monitor?CoopId.Cctv:CoopId.Radio)) return;
                valid=duo.Radio(i,false);
            }
            else if (command=="tool" && target==CoopId.Cctv)
            {
                if (!monitor || duo.FeedCut || !Reach(i,CoopId.Cctv)) return;
                if (extra==8 && duo.fuses!=0 && spotReady[i]<=duo.clock)
                {
                    ++duo.spots;
                    spotReady[i]=duo.clock+3f;
                    valid=true;
                }
                else if (extra>=4 && extra<8) valid=duo.ReadOut(i,extra-4);
                else valid=duo.SeeChannel(i,extra);
            }
            else if (!monitor && command=="tool" && target==CoopId.Bypass && duo.FeedCut)
            {
                SamplePowerCrew();
                if (extra==4+duo.step && duo.bypass==i && duo.ManualReady)
                    valid=duo.ReadOut(i,duo.step);
            }
            else if (!monitor && command=="digit" && target==CoopId.Breaker && Reach(i,target))
            {
                SamplePowerCrew();
                int strikes=duo.strikes;
                valid=duo.Digit(i,extra,route);
                if (valid)
                {
                    if (duo.Powered) ghost.PowerSurge();
                    if (duo.Powered || duo.strikes!=strikes)
                        ghost.InvestigateNoise(SliceProps.Breaker+Vector3.back,duo.Powered?58f:84f);
                }
            }
            else if (!monitor && command=="use" && CoopSessionState.IsSeal(target))
                valid=ResolveSeal(i,target);
            else if (!monitor && command=="use" && (uint)id<=28u &&
                     duo.Available(i,target) && Reach(i,target))
            {
                if (id>=21 && id<=23)
                {
                    FeedTargets();
                    ghost.GuardHides(i,props.LockerApproach(id-21),props.LockerHide(id-21));
                }
                // Both players pressing E on the same handoff is one trade,
                // not two back-to-back reversals. The host alone owns this lock.
                if (target==CoopId.Swap && (duo.clock<swapReady || !Present || !Reach(1-i,target))) return;
                valid=duo.Use(i,target);
                if (valid)
                {
                    if (target==CoopId.Swap) swapReady=duo.clock+1.25f;
                    if (id>=7 && id<=9)
                    {
                        if (duo.Count==1) StartMovie(false);
                        else ghost.InvestigateNoise(CoopPoint(id),42f);
                    }
                    if (target==CoopId.Breaker || target==CoopId.Card || target==CoopId.Gate)
                        ghost.InvestigateNoise(CoopPoint(id),65f);
                    if (target==CoopId.Watsons) ghost.InvestigateNoise(shops.ShortcutPoint+Vector3.right,15f);
                }
            }
            if (valid) FlushChange();
        }

        void FlushChange()
        {
            Reflect();
            Broadcast();
        }

        internal Vector3 CoopPoint(int id)
        {
            if (CoopSessionState.IsSeal((CoopId)id)) return SealPoint((CoopId)id);
            switch((CoopId)id)
            {
                case CoopId.Pass: return SliceProps.Pass;
                case CoopId.Watsons: return shops.ShortcutPoint;
                case CoopId.Torch: return shops.BatteryPoint;
                case CoopId.Fob:
                case CoopId.Swap: return SliceProps.ToolPoint;
                case CoopId.MemoL: return SliceProps.ShopAnchor(3,false);
                case CoopId.MemoG: return SliceProps.ShopAnchor(2,false);
                case CoopId.MemoB: return SliceProps.ShopAnchor(0,false);
                case CoopId.FuseL: return NightCabinets[route.L2]+Vector3.up*1.22f+
                    (route.L2==0?Vector3.forward:Vector3.back)*.32f;
                case CoopId.FuseG: return SliceProps.ShopAnchor(route.Shop,true);
                case CoopId.FuseB: return SliceProps.DockAnchor(route.Bay);
                case CoopId.Breaker: return SliceProps.Relay;
                case CoopId.Bypass: return SliceProps.BypassPin;
                case CoopId.Card: return SliceProps.Keycard;
                case CoopId.Override: return SliceProps.OverridePin;
                case CoopId.Gate: return SliceProps.Exit+new Vector3(0,1.23f,.19f);
                case CoopId.Crank: return bay.CrankPoint;
                case CoopId.Lift: return bay.HallCall;
                case CoopId.Return: return bay.ReturnCall;
                case CoopId.Cctv: return cctv.EyePoint;
                case CoopId.Radio: return cctv.RadioPoint;
                case CoopId.Drink: return SliceProps.ShopAnchor(1,false);
                case CoopId.StaffRelease: return SliceProps.StaffReleasePin;
                case CoopId.Brace: return SliceProps.BracePin;
                case CoopId.Rescue: return duo.trap>=0 && duo.trap<3 ? props.LockerTarget(duo.trap) : bay.HallCall;
                case CoopId.Locker0:
                case CoopId.Locker1:
                case CoopId.Locker2: return props.LockerTarget(id-21);
                case CoopId.Record0:
                case CoopId.Record1:
                case CoopId.Record2: return RecordFace(id-25);
                case CoopId.Leave: return Here;
                default: return new Vector3(0f,-40f,0f);
            }
        }

        Vector3 FaceFor(int i)
        {
            if (i==guard) return view.transform.forward;
            return Present ? Quaternion.Euler(Partner.Pitch,Partner.Yaw,0f)*Vector3.forward : Vector3.forward;
        }

        int StoreFor(CoopId id)
        {
            switch (id)
            {
                case CoopId.MemoL: return 3;
                case CoopId.MemoG: return 2;
                case CoopId.MemoB: return 0;
                case CoopId.FuseG: return route.Shop;
                case CoopId.Drink: return 1;
                default: return -1;
            }
        }

        bool Reach(int i,CoopId id)
        {
            if (i!=guard && !Present) return false;
            if (id==CoopId.Leave) return duo.Locker(i)>=0;
            int store=StoreFor(id);
            if (store>=0 && (CoopStores.OpenMask & (1<<store))==0) return false;
            Vector3 p=Feet(i), target=CoopPoint((int)id);
            // Separate the left spring handle from the right relay. The old
            // central fuse socket is still a valid installation point.
            if (id==CoopId.Bypass && (p.x> -22.2f || p.z>target.z)) return false;
            if (id==CoopId.Breaker && duo.FeedCut && p.x<= -22.2f) return false;
            if (id==CoopId.Breaker && !duo.installed && (SliceProps.Breaker-p).sqrMagnitude < (target-p).sqrMagnitude)
                target=SliceProps.Breaker + Vector3.back*.22f;
            Vector3 v=target-p;
            if (v.y<.58f || v.y>2.02f) return false;
            float radius=(id==CoopId.Swap||id==CoopId.Lift||id==CoopId.Return)?2.1f:
                id==CoopId.Rescue?1.7f:id==CoopId.Bypass?1.45f:id==CoopId.Cctv?1.58f:1.78f;
            if (v.x*v.x+v.z*v.z>radius*radius) return false;
            if (CoopSessionState.IsSeal(id) && !SealSide(p,id,target)) return false;
            if (store>=0 && Vector3.Dot(p-target,CoopStores.Normal(store))<.02f) return false;
            if (id==CoopId.Watsons && (p.x<=-9.14f||p.x>=-6f)) return false;
            if (id==CoopId.Torch && (p.x<=33f || p.x>=35.8f)) return false;
            if (id==CoopId.Radio && p.z>22.28f) return false;
            if (id==CoopId.StaffRelease && (p.x<=target.x || p.x>=-13.15f || Mathf.Abs(v.z)>1.15f)) return false;
            if (id==CoopId.Brace && (p.z<=target.z || Mathf.Abs(v.x)>1.15f)) return false;
            if ((id==CoopId.Lift || id==CoopId.Return || id==CoopId.Gate) && p.z<target.z) return false;
            if ((id==CoopId.Pass || id==CoopId.Breaker || id==CoopId.Crank ||
                id==CoopId.Card || id==CoopId.Cctv || id==CoopId.Fob || id==CoopId.Swap) && p.z>target.z) return false;
            if (id==CoopId.FuseL && (p.z-target.z)*(route.L2==0?1f:-1f)<.02f) return false;
            if (id==CoopId.FuseB && p.z>=target.z) return false;
            if (id>=CoopId.Locker0 && id<=CoopId.Locker2 && Mathf.Abs(p.z-target.z)>.93f) return false;
            if (id>=CoopId.Record0 && id<=CoopId.Record2 &&
                Vector3.Dot(RecordNormal((int)id-25),p-target)<.02f) return false;
            return !Physics.Linecast(p+Vector3.up*SlicePlayer.EyeHeight,target,1<<8,QueryTriggerInteraction.Ignore);
        }

        internal int CoopNearby()
        {
            if (!OnDuty || paused || mapOpen || Trapped || cctv.Viewing) return -1;
            if (duo.Locker(guard)>=0) return (int)CoopId.Leave;
            if (duo.Available(guard,CoopId.Rescue) && Reach(guard,CoopId.Rescue)) return (int)CoopId.Rescue;
            if (duo.Available(guard,CoopId.StaffRelease) && Reach(guard,CoopId.StaffRelease)) return (int)CoopId.StaffRelease;
            if (duo.Available(guard,CoopId.Brace) && Reach(guard,CoopId.Brace)) return (int)CoopId.Brace;
            int best=-1; float cost=float.PositiveInfinity;
            for(int k=0;k<=(int)CoopId.Bypass;++k)
            {
                CoopId id=(CoopId)k;
                if (!duo.Available(guard,id) || !Reach(guard,id)) continue;
                Vector3 ray=CoopPoint(k)-view.transform.position;
                float weight=ray.sqrMagnitude+2.4f*(1f-Vector3.Dot(ray.normalized,view.transform.forward));
                if (id==CoopId.Card || id==CoopId.Pass) weight-=.38f;
                if (id>=CoopId.Record0 && id<=CoopId.Record2 &&
                    Vector3.Dot(ray.normalized,view.transform.forward)<.48f) continue;
                if (weight<cost) { cost=weight; best=k; }
            }
            return best<0 ? NearbySeal() : best;
        }

        internal void CoopUse(int id)
        {
            if (!OnDuty || paused || mapOpen || Trapped) return;
            CoopId target=(CoopId)id;
            if (cctv.Viewing)
            {
                if (target==CoopId.Cctv) { cctv.Close(); CoopControls(); }
                return;
            }
            if (CoopSessionState.IsSeal(target)) { TryUseSeal(target); return; }
            if (id<0 || !duo.Available(guard,target) || !Reach(guard,target)) return;
            if (target==CoopId.Cctv)
            {
                cctv.Open(); cctv.Tick(0f); CoopControls();
                observedChannel=-1; lastSeenMonitor=false;
                return;
            }
            if (target==CoopId.Lift || target==CoopId.Return)
            {
                bool into=target==CoopId.Lift;
                bay.InBasement=into;
                player.Travel(into?bay.DownArrival:bay.UpArrival);
                previousPlayer=Here;
                effects.Lift(into?bay.ReturnCall:bay.HallCall);
                liftFade=.32f;
                CoopPublish();
                return;
            }
            if (target==CoopId.Radio) { Request("radio",id); return; }
            if (target==CoopId.StaffRelease || target==CoopId.Brace) return;
            if (target==CoopId.Crank || target==CoopId.Override || target==CoopId.Rescue) return;
            if (target==CoopId.Bypass) return; // physical E hold; no latch action
            if (target==CoopId.Breaker && duo.installed)
            {
                Notify(PowerPrompt());
                return;
            }
            if (target==CoopId.Swap && (!Present || !Reach(1-guard,target)))
            {
                Notify(L10n.T("Both guards must stand at the Dispatch cradle to swap.", "Kedua-dua pengawal perlu berada di rak alat Dispatch untuk bertukar.")); return;
            }
            if (target>=CoopId.Record0 && target<=CoopId.Record2)
            {
                stagedRecord=id-25;
                if (records.Has(stagedRecord))
                {
                    records.Open(stagedRecord); stagedRecord=-1; OpenJournal(); return;
                }
            }
            Request("use",id);
        }

        internal void CoopDigit(int digit)
        {
            if (!OnDuty || paused || mapOpen || cctv.Viewing || Trapped || !Reach(guard,CoopId.Breaker)) return;
            if (!duo.installed || duo.Powered) return;
            if (!duo.SupportReady(guard)) { Notify(PowerPrompt(),1.8f); return; }
            Request("digit",(int)CoopId.Breaker,digit);
        }

        // "extra" is an intent only, never a peer-supplied target position.
        const int MobileGhost21 = 6;
        internal void CoopPing() => Request("ping");
        float lastWarning = -10f;
        void CallWarning(int kind)
        {
            if (duo.clock-lastWarning<1.3f)
            {
                Notify(L10n.T("Radio busy. Wait a moment.", "Radio sedang digunakan. Tunggu sebentar."),1.2f);
                return;
            }
            lastWarning=duo.clock;
            Request("ping",cctv.Viewing?cctv.ChannelIndex:-1,kind);
        }
        internal void CoopLure()
        {
            if (duo.fob!=guard) { Notify(L10n.T("Remote fob required. Check the Dispatch cradle.", "Alat kawalan diperlukan. Periksa rak alat di Dispatch.")); return; }
            if (duo.radioReady>duo.clock) { Notify(L10n.T("Lure charging: ", "Umpan sedang dicas: ")+Mathf.CeilToInt(duo.radioReady-duo.clock)+"s"); return; }
            Request("lure");
        }
        void PingAt(int i, Vector3 point, int kind)
        {
            duo.pingX=point.x;duo.pingY=point.y;duo.pingZ=point.z;
            duo.pingBy=i;duo.pingUntil=duo.clock+5f;duo.pingKind=kind;
        }
        bool TryVisibleGhost21(int i,out Vector3 point)
        {
            point=default;
            if (duo.fuses==0 || !ghost || !ghost.Markable21) return false;
            Vector3 origin=Feet(i)+Vector3.up*SlicePlayer.EyeHeight;
            Vector3 head=ghost.transform.position+Vector3.up*1.34f, delta=head-origin;
            Vector3 dir=FaceFor(i);
            float along=Vector3.Dot(delta,dir);
            if (along<=0f || delta.sqrMagnitude>32f*32f) return false;
            const float radius=1.02f; // same crosshair tolerance as the ordinary G pin
            if ((delta-dir*along).sqrMagnitude>=radius*radius) return false;
            if (Physics.Linecast(origin,head,1<<8,QueryTriggerInteraction.Ignore)) return false;
            point=head;return true;
        }
        void PlacePing(int i)
        {
            Vector3 origin=Feet(i)+Vector3.up*SlicePlayer.EyeHeight, dir=FaceFor(i);
            float depth=Physics.Raycast(origin,dir,out var hit,32f,1<<8,QueryTriggerInteraction.Ignore)?hit.distance:14f;
            Vector3 aim=origin+dir*depth;
            int kind=0;
            float radius=.78f;
            for (int k=0;k<=60;k=k==20?50:k+1)
            {
                if (!duo.Available(i,(CoopId)k)) continue;
                Vector3 pin=CoopPoint(k), to=pin-origin;
                float along=Vector3.Dot(to,dir);
                if (along<=0f || along>depth+.20f || Vector3.Distance(origin+along*dir,pin)>radius) continue;
                kind=1; aim=pin; depth=along;
            }
            Vector3 head=ghost.transform.position+Vector3.up*1.34f;
            float distance=Vector3.Dot(head-origin,dir);
            if (duo.fuses!=0 && distance>0 && distance<depth &&
                Vector3.Distance(origin+dir*distance,head)<1.02f)
            { kind=2; aim=head; }
            PingAt(i,aim,kind);
        }
    }
}

