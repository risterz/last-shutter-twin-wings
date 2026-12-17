#if TWINS_QA && UNITY_WEBGL && !UNITY_EDITOR
// Development-only local test input. All progression goes through actual game
// operations. The observer never edits a state event, seed, objective or timer.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        [Serializable] sealed class TwinInput
        {
            public string op = "";
            public int id = 0, seq = 0, seed = 0;
            public float x = 0, y = 0, z = 0;
        }
        [Serializable] sealed class TwinReadout
        {
            public CoopSessionState s;
            public string stage, mood, vest, tip;
            public int ack, frame, steps, fixtures, near, digit, channel, samples, mask, target, flags, renderers, beams, riding, backupLights;
            public float phase, darkness, age, t, stamina, emergency;
            public bool host, hidden, hold, playerPaused, ghostPaused, map, pause, monitor, subject, partnerInFeed, radio, battery, shortcut, dock, bayOpen, torch, peerReady, cut;
            public Vector3 me, peer, displayed, ghost;
        }
        int twinAck, twinRideDirection;
        bool twinHeld;
        partial void CoopQaHold(ref bool held) { if(twinHeld) held=true; }
        static bool TwinAllowed => TwinTestUrl("host") || TwinTestUrl("guest");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void TwinInstall()
        {
            if(TwinAllowed) CoopNetClient.Started += TwinObserve;
        }
        static void TwinObserve()
        {
            var game=UnityEngine.Object.FindAnyObjectByType<SliceDemo>();
            if(game)
            {
                game.StartCoroutine(game.TwinStream());
                game.StartCoroutine(game.TwinLockerReadouts());
            }
        }
        [Serializable] sealed class TwinHingeReadout
        {
            public int frame, change, eventId, who, forced, measured, rigDoor, locker0, locker1, down;
            public float clock, force, angle;
        }
        // Sample after LateUpdate has applied the actual hinge transform and grip.
        // Keep the last hinge for one extra sample to record legitimate resets.
        IEnumerator TwinLockerReadouts()
        {
            var afterPose=new WaitForEndOfFrame();
            int prior=-1;
            while(CoopNetClient.Active)
            {
                yield return afterPose;
                if(duo==null || !CoopNetClient.Active || reloading) yield break;
                int door=duo.forceDoor, measured=door>=0 ? door : prior;
                prior=door;
                if(measured<0) continue;
                int gripDoor=-1;
                for(int i=0;i<props.LockerCount;++i)
                    if(rig.LockerDoor==props.LockerDoorAt(i)) gripDoor=i;
                var row=new TwinHingeReadout {
                    frame=Time.frameCount, clock=duo.clock, eventId=duo.eventId, who=duo.who,
                    change=duo.change, down=duo.down, locker0=duo.locker0, locker1=duo.locker1,
                    forced=door, measured=measured, rigDoor=gripDoor, force=duo.force,
                    angle=Mathf.DeltaAngle(0f,props.LockerDoorAt(measured).localEulerAngles.y)
                };
                Debug.Log("TWIN_QA HINGE "+JsonUtility.ToJson(row));
            }
        }
        IEnumerator TwinStream()
        {
            float next=0; int sent=-1;
            while(CoopNetClient.Active)
            {
                yield return null;
                if(duo==null || !CoopNetClient.Active || !CoopNetClient.Peer) continue;
                if(twinRideDirection!=0)
                {
                    bool up=twinRideDirection>0;
                    for(int k=0;k<4;k++)
                    {
                        if(up?player.transform.position.z>=30.4f:player.transform.position.z<=19.4f)
                        { twinRideDirection=0; break; }
                        Escalator.Move(playerBody,Vector3.forward*(up?3.05f:-3.05f),.04f);
                        ++twinWalkSteps;
                    }
                }
                if(twinAck==sent && Time.realtimeSinceStartup<next) continue;
                next=Time.realtimeSinceStartup+.12f; sent=twinAck;
                var partner=CoopNetClient.Peer;
                float emergency=0f;
                int backupLights=0;
                var bank=transform.Find(BlackoutLighting.CircuitName);
                if(bank && bank.gameObject.activeInHierarchy)
                    foreach(var light in bank.GetComponentsInChildren<Light>())
                    { if(light.enabled && light.intensity>0){emergency+=light.intensity; ++backupLights;} }
                bool inFeed=false;
                if(cctv.Viewing && partner.Ready)
                {
                    var aim=partner.transform.position+Vector3.up*1.17f;
                    var pt=cctv.Lens.WorldToViewportPoint(aim);
                    inFeed=pt.x>=0 && pt.y>=0 && pt.x<=1 && pt.y<=1 && pt.z>=.1f && pt.z<cctv.Lens.farClipPlane &&
                        !Physics.Linecast(cctv.Lens.transform.position,aim,1<<8,QueryTriggerInteraction.Ignore);
                }
                var row=new TwinReadout {
                    emergency=emergency, backupLights=backupLights, partnerInFeed=inFeed, riding=twinRideDirection,
                    s=duo, ack=twinAck, frame=Time.frameCount, t=Time.realtimeSinceStartup,
                    host=CoopNetClient.Host, stage=stage.ToString(), me=player.transform.position,
                    mood=ghost.StateLabel, ghost=ghost.transform.position, target=ghost.TargetGuard,
                    peer=partner.Position, displayed=partner.transform.position, peerReady=partner.Ready,
                    vest=partner.name, flags=partner.Flags, age=partner.Ready?partner.Age:-1,
                    renderers=partner.GetComponentsInChildren<Renderer>().Length, beams=partner.GetComponentsInChildren<Light>().Length,
                    hold=twinHeld, near=duo.result==0?CoopNearby():-1, steps=twinWalkSteps, fixtures=twinFixtures,
                    tip=notice, hidden=player.Hidden, playerPaused=player.Paused, ghostPaused=ghost.Paused,
                    pause=paused, map=mapOpen, phase=Escalator.Current.Phase, mask=CoopStores.Mask,
                    monitor=cctv.Viewing, channel=cctv.ChannelIndex, samples=cctv.Samples, subject=cctv.SubjectVisible,
                    digit=cctv.CoopDigit, radio=cctv.RadioOn, battery=player.BatteryBoost, shortcut=shops.ShortcutOpen,
                    dock=InBasement, bayOpen=bay.Open, torch=flash.enabled, stamina=player.Stamina, darkness=coopDarkness, cut=Filming
                };
                Debug.Log("TWIN_STATE "+JsonUtility.ToJson(row));
            }
        }
        bool TwinClear(Vector3 p)
        {
            int world=1<<8;
            return !Physics.CheckCapsule(p+Vector3.up*.36f,p+Vector3.up*1.47f,.31f,world,QueryTriggerInteraction.Ignore)
              && Physics.Raycast(p+Vector3.up*.17f,Vector3.down,.38f,world,QueryTriggerInteraction.Ignore);
        }
        void TwinFace(Vector3 target)
        {
            Vector3 delta=target-player.transform.position;
            delta.y=0;
            if(delta.sqrMagnitude>.001f) player.transform.rotation=Quaternion.LookRotation(delta);
            Physics.SyncTransforms();
        }
        void TwinApproach(int id)
        {
            var point=CoopPoint(id);
            Vector3 anchor=new Vector3(point.x,point.y>2.7f?4f:point.y< -2.6f?-6f:0f,point.z);
            Vector3 bias=id==1||id==13||id==15||id==16 ? Vector3.forward:Vector3.back;
            bool placed=false;
            foreach(float r in new[]{.91f,1.16f,.68f,1.43f,.42f,1.66f})
            {
                for(int j=0;j<16;j++)
                {
                    Vector3 spot=anchor+Quaternion.Euler(0,j*22.5f,0)*bias*r;
                    if(!TwinClear(spot)) continue;
                    if(Physics.Linecast(spot+Vector3.up*1.62f,point,1<<8,QueryTriggerInteraction.Ignore))continue;
                    if(!placed) TwinAt(spot.x,spot.y,spot.z);
                    else {player.Travel(spot);++twinFixtures;}
                    placed=true;
                    TwinFace(point);
                    if(CoopNearby()==id)return;
                }
            }
            Debug.Log("TWIN_QA approach mismatch target="+id+" point="+point+" at="+player.transform.position+" nearby="+CoopNearby()+" placed="+placed);
        }

        void TwinDoor(int i,bool inside)
        {
            var n=CoopStores.Normal(i);
            var a=CoopStores.DoorPoint(i);
            var goal=a+n*(inside?-1.05f:1.03f);
            if(!inside) TwinAt(goal.x,goal.y,goal.z);
            else
            {
                var delta=goal-player.transform.position;
                delta.y=0;
                TwinAssert(delta.magnitude<=2.6f,"invalid door approach");
                for(int k=0;k<22;k++) { playerBody.Move(delta/22f-Vector3.up*.02f); ++twinWalkSteps; }
                Physics.SyncTransforms();
                TwinAssert(CoopStores.Contains(player.transform.position) && (player.transform.position-goal).magnitude<.16f,
                        "closed or blocked door "+i);
            }
            TwinFace(a-n*2.6f);
        }

        void TwinMeetShopper()
        {
            var at=ghost.transform.position;
            at.y=at.y>2?4:at.y< -3?-6:0;
            for(int j=0;j<16;j++)
            {
                var p=at+Quaternion.Euler(0,j*22.5f,0)*ghost.transform.forward*1.30f;
                p.y=at.y;
                if(!TwinClear(p)||Physics.Linecast(p+Vector3.up,at+Vector3.up,1<<8,QueryTriggerInteraction.Ignore))continue;
                player.Travel(p); ++twinFixtures;
                TwinFace(at); return;
            }
            Debug.Log("TWIN_QA no free capture approach at "+at);
        }

        void TwinCross(int which)
        {
            bool south=which==1;
            Vector3 start=new Vector3(guard==0?-.34f:.34f,south?0:-6,south?-10.46f:30.3f);
            TwinAt(start.x,start.y,start.z);
            TwinFace(start+Vector3.forward*(south?-1:1));
            for(int i=0;i<28;i++)
            {
                playerBody.Move(Vector3.forward*(south?-.059f:.088f)-Vector3.up*.02f);
                ++twinWalkSteps;
            }
            Physics.SyncTransforms();
            TwinAssert(south?Here.z<=-11.80f:Here.z>=32.2f,"body unable to cross shutter");
        }
        IEnumerator TwinFrame(int index)
        {
            yield return new WaitForEndOfFrame();
            var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0f,0f,Screen.width,Screen.height),0,0,false);
            tex.Apply(false);
            var encoded=Convert.ToBase64String(tex.EncodeToJPG(90));
            Destroy(tex);
            int amount=(encoded.Length+1199)/1200;
            for(int k=0;k<amount;k++)
                Debug.Log("TWIN_JPEG "+index+" "+k+" "+amount+" "+encoded.Substring(k*1200,Math.Min(1200,encoded.Length-k*1200)));
        }
        // QA-only paired browser route oracle. This does not grant access, clear
        // obstructions, alter the ghost, set quest values, or advance the clock.
        // Unlike "at", "march" never falls back to player.Travel.
        [Serializable] sealed class WingPathProbe
        {
            public int seq, id, near, next, steps, fixtures, checks, unsupported, blocked, casterHits, guideNodes;
            public bool mapPath, guidePath, walked, clear, reachable, enabled;
            public string objective, label, prompt, contact;
            public Vector3 start, finish, goal, point, pin, approach, firstHit, guideEnd;
            public Vector3[] nodes;
            public float metres, error, dt;
        }

        void TwinWing(TwinInput c)
        {
            Physics.SyncTransforms();
            var r=new WingPathProbe{seq=c.seq,id=c.id,dt=Time.unscaledDeltaTime,start=Here,goal=new Vector3(c.x,c.y,c.z)};
            bool socket=c.id>0 && c.id<=60;
            r.point=socket ? CoopPoint(c.id) : r.goal;
            var from=r.start;
            if(Mathf.Abs(from.y-r.goal.y)<.16f)from.y=r.goal.y;
            var path=new List<Vector3>();
            r.mapPath=GhostPursuit.TryMapRoute(from,r.goal,path);
            r.nodes=path.ToArray();
            if(c.op=="stride")path.Clear();
            path.Add(r.goal);
            foreach(Vector3 to in path)
            {
                float len=(to-from).magnitude;
                r.metres+=len;
                if(!PursuitGrid.CanWalk(from,to))++r.casterHits;
                int n=Mathf.Max(1,Mathf.CeilToInt(len/.16f));
                for(int k=1;k<=n;k++)
                {
                    Vector3 p=Vector3.Lerp(from,to,(float)k/n);
                    ++r.checks;
                    if(!Physics.Raycast(p+Vector3.up*.17f,Vector3.down,.38f,1<<8,QueryTriggerInteraction.Ignore))++r.unsupported;
                    if(!Physics.CheckCapsule(p+Vector3.up*.36f,p+Vector3.up*1.47f,.31f,1<<8,QueryTriggerInteraction.Ignore))continue;
                    if(r.blocked++==0)
                    {
                        r.firstHit=p;
                        var hits=Physics.OverlapCapsule(p+Vector3.up*.36f,p+Vector3.up*1.47f,.31f,1<<8,QueryTriggerInteraction.Ignore);
                        if(hits.Length>0)r.contact=hits[0].name;
                    }
                }
                from=to;
            }
            int steps=twinWalkSteps,fixtures=twinFixtures;
            r.enabled=playerBody.enabled&&!player.Paused&&!player.Hidden&&!mapOpen&&!paused&&!Filming&&duo.result==0;
            if(r.enabled&&c.op=="march"&&r.mapPath)r.walked=TwinWalk(r.goal);
            if(r.enabled&&c.op=="stride"&&Mathf.Abs(r.goal.y-Here.y)<.16f&&r.metres<=9f)
            {
                Vector3 delta=r.goal-Here;delta.y=0;
                int n=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.09f));
                for(int i=0;i<n;i++){playerBody.Move(delta/n-Vector3.up*.02f);++twinWalkSteps;}
                r.walked=(r.goal-Here).magnitude<.19f;
            }
            if(r.walked&&socket)TwinFace(r.point);
            Physics.SyncTransforms();
            r.finish=Here;
            r.steps=twinWalkSteps-steps;
            r.fixtures=twinFixtures-fixtures;
            r.error=(r.goal-r.finish).magnitude;
            r.clear=TwinClear(r.goal);
            r.reachable=socket&&Reach(guard,(CoopId)c.id);
            if(duo.result==0)
            {
                r.near=CoopNearby();
                r.next=(int)NextStop();
                r.objective=CoopObjective();
                r.prompt=r.near>=0?CoopPrompt(r.near):"";
                r.pin=LocalPin(out r.label);
                r.approach=LocalApproach(r.pin);
                var end=r.approach;
                end.y=end.y>2.75f?4f:end.y< -3f?-6f:0f;
                path.Clear();
                r.guidePath=GhostPursuit.TryMapRoute(Here,end,path);
                r.guideNodes=path.Count;
                if(path.Count>0)r.guideEnd=path[path.Count-1];
            }
            Debug.Log("TWIN_QA WINGPATH "+JsonUtility.ToJson(r));
        }
        [Preserve]
        public void TwinCommand(string json)
        {
            if(!TwinAllowed || duo==null || !CoopNetClient.Active || string.IsNullOrEmpty(json) || json.Length>400)return;
            var c=JsonUtility.FromJson<TwinInput>(json);
            if(c==null || c.seq<=twinAck || c.seed!=duo.seed)return;
            twinAck=c.seq;
            switch(c.op)
            {
                case "probe":case "march":case "stride":TwinWing(c);break;
                case "frame":StartCoroutine(TwinFrame(c.id));break;
                case "face":TwinFace(new Vector3(c.x,c.y,c.z));break;
                case "cross":TwinCross(c.id);break;
                case "raw":Request("use",c.id);break;
                case "knock":Request("rescue");break;
                case "map":SetMap(c.id==1);break;
                case "pause":Pause(c.id==1);break;
                case "at":TwinAt(c.x,c.y,c.z);break;
                case "door":TwinDoor(c.id,false);break;
                case "enter":TwinDoor(c.id,true);break;
                case "ride":
                    TwinAt(c.id>0?-5:5,c.id>0?0:4,c.id>0?19.65f:30.25f);
                    twinRideDirection=c.id;break;
                case "near":TwinApproach(c.id);break;
                case "use":
                    if(CoopNearby()==c.id || (c.id==17&&cctv.Viewing)) CoopUse(c.id);
                    else Debug.Log("TWIN_QA missed expected use "+c.id+" got "+CoopNearby());
                    break;
                case "attempt":CoopUse(c.id);break;
                case "hold":twinHeld=c.id!=0;break;
                case "cycle":if(cctv.Viewing)cctv.Cycle(1);break;
                case "digit":CoopDigit(c.id);break;
                case "ping":CoopPing();break;
                case "lure":CoopLure();break;
                case "skip":CoopSkip();break;
                case "meet":TwinMeetShopper();break;
                case "rematch":CoopNetClient.Rematch();break;
                case "leave":CoopNetClient.Leave();break;
                default:throw new InvalidOperationException("TWIN_QA FAIL: unsupported operation "+c.op);
            }
        }
    }
}
#endif
