#if UNITY_EDITOR
// Unity -batchmode -nographics -quit -executeMethod LastShutter.GhostPursuit.VerifyTwinPursuit
// An empty, temporary editor scene with real PhysX bodies, production escalator,
// controller and grids. There is no network/debug-entry code in the player.
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

namespace LastShutter
{
    public sealed partial class GhostPursuit
    {
        public static void VerifyTwinPursuit()
        {
            if (!Application.isBatchMode || Application.isPlaying || Escalator.Current ||
                UnityEngine.Object.FindAnyObjectByType<UpperMall>())
                throw new InvalidOperationException("Run the Twin Wings proof from an idle batch editor.");
            Scene original = SceneManager.GetActiveScene();
            // Unity's batch editor boots to an untitled scene. Unity 6.7 will not
            // allow an additive scene until the original has been saved.
            bool blank = !original.IsValid() || string.IsNullOrEmpty(original.path);
            if (blank && ((original.IsValid() && original.isDirty) || SceneManager.sceneCount > 1))
                throw new InvalidOperationException("Unsaved editor work; use an isolated batch project.");
            Scene temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                blank ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                if (SceneManager.GetActiveScene()!=temp) SceneManager.SetActiveScene(temp);
                if (!temp.IsValid() || !temp.isLoaded || SceneManager.GetActiveScene()!=temp)
                    throw new InvalidOperationException("Cannot isolate pursuit test. Valid="+temp.IsValid()+" loaded="+temp.isLoaded);
                new TwinProof().Run();
            }
            finally
            {
                if (blank) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                else
                {
                    if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
                    if (temp.IsValid() && temp.isLoaded) EditorSceneManager.CloseScene(temp,true);
                }
                Physics.SyncTransforms();
            }
        }

        sealed class TwinProof
        {
            const float Dt = .04f;
            GhostPursuit ai;
            int ticks, captured, who, checks;
            float opened;
            Transform root;
            static Vector3 P(float x,float z,float y=0f) => new Vector3(x,y,z);
            static GuardTarget Seen(Vector3 p) => new GuardTarget { Feet=p, Live=true };
            void Need(bool ok,string name)
            {
                ++checks;
                if (!ok) throw new InvalidOperationException("TWIN_PURSUIT_FAIL "+name+" @"+
                    ai.transform.position+" "+ai.StateLabel+" last="+ai.lastSeen+" target="+ai.TargetGuard+
                    " flight="+ai.flight+" ticks="+ticks+" grace="+ai.grace);
            }
            GameObject Child(string label)
            {
                var go = new GameObject(label);
                go.transform.SetParent(root,false);
                return go;
            }
            void Solid(string label,Vector3 at, Vector3 size,Transform owner=null)
            {
                var go=Child(label);
                go.layer=8;
                if (owner) go.transform.SetParent(owner,false);
                go.transform.position=at;
                go.AddComponent<BoxCollider>().size=size;
            }

            internal void Run()
            {
                root=new GameObject("Twin Wings / pursuit QA only").transform;
                Solid("Ground",P(0,14,-.1f),new Vector3(78f,.2f,55f));
                var storey=Child("Upper").AddComponent<UpperMall>();
                Solid("L2 / load-bearing floor",P(0,43,3.9f),new Vector3(14f,.2f,28f),storey.transform);
                Solid("Low counter",P(0,2,.55f),new Vector3(3.8f,1.10f,.96f));
                Solid("Blind wall",P(0,12,1.48f),new Vector3(6f,2.96f,.18f));
                Solid("Locker 0",P(5,-3.5f,1.105f),new Vector3(.86f,2.21f,2.12f));
                Escalator.Build(root);
                var avatar=Child("Test guard").AddComponent<SlicePlayer>();
                avatar.GetComponent<CharacterController>().enabled=false;
                ai=Child("Shopper").AddComponent<GhostPursuit>();
                ai.enabled=false;
                ai.Configure(avatar,null,SliceProps.Approach,()=>{
                    Need(ai.CaptureSurface,"capture requires clear surface");
                    who=ai.TargetGuard; ++captured;
                });
                ai.LockerDoorProgress=v=>opened=Mathf.Max(opened,v);
                ai.Pair(true,1);
                ai.RefreshBasement();
                detour();
                memoryTest();
                locker(true);
                locker(false);
                flightTest(-1);
                flightTest(1);
                blindLanding(false);
                blindLanding(true);
                beltCatch();
                staleContact();
                radio();
                replica();
                Debug.Log("TWIN_PURSUIT_PASS checks="+checks+" ticks="+ticks+
                    " counter=clear memory=visual locker=seen+heard stair=up+down+missing-sample+inferred"+
                    " moving-contact=deferred-film stale-contact=held radio=11/6/2.5/recovery replica=passive");
            }

            void Reset(Vector3 from,Vector3 forward,GuardTarget first,GuardTarget second=default)
            {
                ai.SetArmed(false);
                ai.FirstPursuit=null;
                ai.transform.SetPositionAndRotation(from,Quaternion.LookRotation(forward));
                ai.SyncGrid();
                ai.TargetGuard=0;
                ai.FeedGuards(first,second,3);
                ai.SetArmed(true);
                captured=0; opened=0f; who=-1;
                Physics.SyncTransforms();
            }
            void Step()
            {
                var p=ai.transform.position;
                ai.TickPursuit(Dt);
                ++ticks;
                var q=ai.transform.position;
                Need((q-p).magnitude<.21f && PursuitGrid.CanWalk(p,q),"clipped or warped");
            }
            void detour()
            {
                var target=Seen(P(0,5.2f));
                Reset(P(0,-1.25f),Vector3.forward,default,target);
                bool routed=false;
                float side=0f;
                for(int f=0;f<220 && captured==0;++f)
                {
                    Step();
                    routed|=ai.CanSeePlayer && ai.Detouring;
                    side=Mathf.Max(side,Mathf.Abs(ai.transform.position.x));
                }
                Need(routed && side>2.10f && captured==1 && who==1 &&
                    (ai.transform.position-target.Feet).magnitude<=.961f, "counter pursuit");
            }
            void memoryTest()
            {
                var a=Seen(P(0f,9f));
                Reset(P(0,-10),Vector3.forward,a);
                for(int f=0;f<81;f++) Step();
                Need(ai.CanSeePlayer && ai.grace<=0f && captured==0,"initial observation");
                Vector3 p=ai.transform.position;
                var b=Seen(p - ai.transform.forward*2.25f);
                b.Sprinting=true; b.Speed=5.3f;
                ai.FeedGuards(Seen(P(0,13.4f)),b,3);
                Need(!ai.DirectSight(ai.guards[0]) && !ai.DirectSight(b),"blind wall / rear");
                Need(ai.grid.Sound(p,b.Feet,14.2f,false,out _),"audible competing guard");
                for(int f=0;f<8;++f)
                {
                    Step();
                    ai.InvestigateNoise(P(4,8),50f);
                    ai.HearRadio(P(-4,8),80f);
                    Need(!ai.CanSeePlayer && ai.TargetGuard==0 && ai.evidence==Evidence.Sighting &&
                        (ai.lastSeen-a.Feet).sqrMagnitude<.0001f,"lost visual to a weak sound");
                }
            }
            void locker(bool visible)
            {
                var front=SliceProps.Approach;
                var center=SliceProps.Locker;
                var away=Seen(P(0,20,-6));
                Reset(P(0,-3.5f),visible ? Vector3.right : Vector3.left,away,Seen(front));
                ai.GuardHides(1,front,center);
                Need(ai.witnessed==visible && (visible ? ai.approach==front && ai.TargetGuard==1 :
                    ai.evidence==Evidence.Footfall),"wrong locker evidence");
                var hidden=Seen(center);
                hidden.Hidden=true;
                for(int f=0;f<220 && captured==0;++f)
                {
                    hidden.Live=f<5 || f>15; // stale remote transform, not a departure
                    ai.FeedGuards(away,hidden,3);
                    if (visible && f==9)
                        Need(!ai.EnterBay(P(1,20,-6),P(1,27,-6)),"alarm stole observed door");
                    Step();
                    if (!visible) Need(!ai.witnessed && opened==0f && captured==0,"opened unseen locker");
                }
                if (visible) Need(opened>.97f && captured==1 && who==1,"witnessed opening/capture");
            }
            void flightTest(int lane)
            {
                bool up=lane<0;
                float x=lane*Escalator.LaneX;
                float z=24.7f;
                var person=Seen(P(x,z,Escalator.Profile(z)+.021f));
                Reset(P(x,up?18.7f:30.3f,up?0:4),up?Vector3.forward:Vector3.back,person);
                bool crossing=false, landed=false;
                int trend = up ? 1 : -1;
                for(int f=0;f<165 && !landed;++f)
                {
                    z=Mathf.MoveTowards(z,up?32.5f:17.1f,Dt*2.6f);
                    person.Feet=P(x,z,Escalator.Profile(z)+.021f);
                    ai.FeedGuards(person,default,2);
                    var prior=ai.transform.position;
                    Step();
                    var current=ai.transform.position;
                    if (ai.OnFlight)
                    {
                        crossing=true;
                        Need((current.z-prior.z)*trend>=-.005f &&
                            Mathf.Abs(current.y-Escalator.Profile(current.z))<.032f &&
                            Mathf.Abs(current.x-x)<.035f,"flight reversal or support");
                    }
                    landed=crossing && !ai.OnFlight && (up?current.z>=30f:current.z<=19.7f);
                }
                Need(landed && ai.CanSeePlayer && ai.SameFloor && ai.mood==Mood.Chase &&
                    captured==0, "landing handoff "+lane);
            }
            void blindLanding(bool inference)
            {
                float z=inference?19.89f:24.6f;
                var p=Seen(P(-5,z,Escalator.Profile(z)));
                Reset(P(-5,17.5f),Vector3.forward,p);
                for(int n=0;n<4;++n)
                {
                    p.Feet.z+=.11f;
                    p.Feet.y=Escalator.Profile(p.Feet.z);
                    ai.FeedGuards(p,default,1); Step();
                }
                Need(ai.CanSeePlayer && ai.SeesRider!=inference,"boarding evidence");
                var observation=ai.lastSeen;
                ai.FeedGuards(default,default,1);
                bool rose=false;
                for(int n=0;n<180 && !ai.Listening; ++n)
                {
                    Step();
                    rose|=ai.OnFlight && ai.transform.position.y>2f;
                    Need(!ai.CanSeePlayer && (ai.lastSeen-observation).sqrMagnitude<.0001f,
                         "unseen live position leak");
                }
                Need(rose && ai.Listening && !ai.OnFlight && ai.transform.position.y>=3.98f,
                    "lost sight: missing search at upper landing");
                for(int n=0;n<60;++n)
                {
                    Step();
                    Need(!ai.OnFlight && Mathf.Abs(ai.transform.position.y-4f)<.01f,
                        "slope velocity escaped landing plane");
                }
            }
            void beltCatch()
            {
                var p=Seen(P(5,24.7f,Escalator.Profile(24.7f)));
                Reset(P(5,18.7f),Vector3.forward,default,p);
                int attempts=0;
                ai.FirstPursuit=()=>{++attempts;}; // director defers while on steps
                for(int n=0;n<185 && captured==0;n++) Step();
                Need(captured==1 && who==1 && attempts>0 && ai.OnFlight &&
                    (ai.transform.position-p.Feet).magnitude<=.96f,"indefinite moving-belt immunity");
                ai.FirstPursuit=null;
            }
            void staleContact()
            {
                var p=Seen(P(0,-3.2f));
                Reset(P(0,-6),Vector3.forward,default,p);
                for(int n=0;n<70;++n) Step();
                p.Stale=true;
                ai.FeedGuards(default,p,2);
                for(int n=0;n<14;++n) Step();
                Need(ai.CanSeePlayer && ai.TargetGuard==1 && captured==0 && ai.grace<=0f,
                    "stale sample caused grab or abandoned chase");
                p.Stale=false;
                ai.FeedGuards(default,p,2);
                Step();
                Need(captured==1 && who==1,"fresh reachable contact not confirmed");
            }
            void radio()
            {
                Reset(P(0,-5),Vector3.back,default);
                float[] times={0f,25f,50f,130f};
                float[] spans={11f,6f,2.5f,11f};
                for(int i=0;i<times.Length;++i)
                {
                    float t=times[i];
                    ai.InvestigateNoise(P(0,-4),30f);
                    Need(ai.RadioDistracts(t+11f,t),"broadcast missed");
                    ai.HearRadio(P(0,-7),86f);
                    Need(ai.SearchingRadio && ai.RadioBayWait==spans[i]+1f, "radio response");
                    for(int j=1;j<111;++j)
                        Need(ai.RadioDistracts(t+11f,t+j*.1f)==(j<spans[i]*10f),"pulse vs activation");
                }
            }
            void replica()
            {
                ai.SetArmed(false);
                ai.Pair(false,2);
                Reset(P(0,-3.5f),Vector3.right,Seen(SliceProps.Approach));
                ai.Paused=false;
                Vector3 here=ai.transform.position;
                ai.GuardHides(0,SliceProps.Approach,SliceProps.Locker);
                for(int f=0;f<100;f++) Step();
                Need(ai.transform.position==here && captured==0 && opened==0f &&
                    !ai.witnessed && !ai.CanSeePlayer,"guest ran host perception");
            }
        }
    }
}
#endif
