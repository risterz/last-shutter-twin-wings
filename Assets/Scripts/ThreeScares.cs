// Cosmetic one-shot director. The original reducer never reads cue fields.
using System;
#if !TWIN_WINGS_PROOF
using UnityEngine;
#endif

namespace LastShutter
{
    internal sealed partial class CoopSessionState
    {
        public int scareKind, scareMask, scareTarget = -1, scareArg = -1;
        public float scareAt = -1f, scareX, scareY, scareZ;

        internal bool ScareFrameValid()
        {
            if (scareKind == 0) return scareMask == 0 && scareTarget == -1 && scareArg == -1 && scareAt == -1f;
            if ((uint)(scareKind-1) >= 3u || (uint)scareMask > 7u || (uint)scareTarget >= 2u ||
                (scareMask & (1 << (scareKind-1))) == 0 || !(scareAt >= 0f && scareAt <= clock) ||
                !(Math.Abs(scareX) <= 100f && scareY >= -8f && scareY <= 9f && Math.Abs(scareZ) <= 140f))
                return false;
            return scareKind == 1 ? scareArg == 0 : scareKind == 2 ? (uint)scareArg < 12u : (uint)scareArg < 6u;
        }
    }

    internal static class ScareCadence
    {
        internal const int Lift = 1, Monitor = 2, Locker = 3;
        internal const float First = 6f, Spacing = 11f;

        internal static float Duration(int cue) =>
            cue == Lift ? 5.8f : cue == Monitor ? 2.68f : cue == Locker ? 4.35f : 0f;

        internal static bool InSampleWindow(float age) => age>=0f && age<=1.11f;
        internal const float ScrapeDelay = .92f, ScrapeLimit = 1.20f;
        internal static bool AfterSample(bool acknowledged, bool soundOff, float sinceAck) =>
            acknowledged && !soundOff && sinceAck>=ScrapeDelay && sinceAck<=ScrapeLimit;

        internal static float LockerPresentation(float elapsed,ref float turn,ref float peak)
        {
            // Rattle promptly at the first frame; then let real elapsed time
            // drive motion. If the browser hitches, render a peak before
            // winding the far handle back, rather than skipping the turn.
            const float turnAt=.85f, travel=.39f, peakAt=1.24f;
            if (!(elapsed>=0f)) return -.1f;
            if (elapsed<turnAt) return Math.Max(.034f,elapsed);
            if (turn<0f) turn=elapsed-Math.Min(.22f,elapsed-turnAt);
            float turning=elapsed-turn;
            if (turning<travel) return turnAt+turning;
            if (peak<0f) peak=elapsed;
            return peakAt+Math.Max(0f,elapsed-peak-.10f);
        }

        internal static bool CanArm(int mask, int cue, float now, float previous) =>
            (uint)(cue-1) < 3u && (uint)mask <= 7u && now >= First &&
            (previous < 0f || now-previous >= Spacing) && (mask & (1 << (cue-1))) == 0;
    }

#if !TWIN_WINGS_PROOF
    public sealed partial class SliceDemo
    {
        const int CueWalls = 1 << 8;
        static readonly Vector3 LiftFace = new Vector3(11f, 1.63f, 12.92f);
        Lift04Scare liftScare;
        int soloCue, soloMask, soloArg;
        Vector3 soloAnchor;
        float soloCueAt = -1f;
        float nextCueProbe = -1f, nextWatchAt = -1f, peerWatchAt = -1f;
        int sentWatch = -1, peerWatch = -1, localCue = 0, seenCues;
        bool liftChimed, monitorChimed, monitorAckSent;
        float localMonitorAckTime=-1f, localLockerStart=-1f, localLockerTurn=-1f, localLockerPeak=-1f;
        AudioSource liftScareSpeaker;
        AudioClip liftScareTone;

        bool ScareLocalReady => player && view && hud != null && cctv != null && Playing &&
            !paused && !mapOpen && !reloading && !Filming && !ReadingRecord && !player.Hidden &&
            !opening.Active && !InBasement && (duo == null ||
                OnDuty && CoopNetClient.Active && duo.Free(guard) && duo.down == 0);

        Vector3 CueEye(int i) => i == guard || duo == null ?
            view.transform.position : Feet(i) + Vector3.up * SlicePlayer.EyeHeight;

        bool CueVisible(int i, Vector3 target, float cosine)
        {
            Vector3 eye = CueEye(i), toward = target-eye;
            if (toward.sqrMagnitude < .01f) return false;
            Vector3 face = duo == null ? view.transform.forward : FaceFor(i);
            return Vector3.Dot(face, toward.normalized) >= cosine &&
                !Physics.Linecast(eye,target,CueWalls,QueryTriggerInteraction.Ignore);
        }

        bool IsLiftViewer(int i)
        {
            Vector3 eye=CueEye(i);
            if (Mathf.Abs(eye.x-LiftFace.x)>2.35f || eye.y<.7f || eye.y>2.55f ||
                eye.z<13.10f||eye.z>18.90f) return false;
            if ((duo==null||i==guard) && !Lift04Scare.IsApproachVisible(view)) return false;
            return CueVisible(i,LiftFace,.87f);
        }

        bool EligibleScare(int kind, int target, out int arg, out Vector3 anchor)
        {
            arg=-1;anchor=default;
            bool local=duo==null||target==guard;
            if (local && !ScareLocalReady) return false;
            if (!local && (!Present || Partner.Age>.27f || (PeerFlag&20)!=0 ||
                    !duo.Free(target) || duo.Locker(target)>=0)) return false;
            Vector3 feet=local?Here:Feet(target);
            bool monitor=local?cctv.Viewing:(PeerFlag&8)!=0;
            if (ghost.CanSeePlayer || danger>.60f || lockerMotion>.03f) return false;
            switch (kind)
            {
                case ScareCadence.Lift:
                    if (monitor || RevealSeen || (duo==null ? FuseRecovered : duo.fuses!=0) || !IsLiftViewer(target))
                        return false;
                    anchor=LiftFace;arg=0;return true;
                case ScareCadence.Monitor:
                    if (!monitor || (duo!=null && (duo.FeedCut||!Reach(target,CoopId.Cctv)))) return false;
                    arg=local?cctv.ChannelIndex:Time.realtimeSinceStartup-peerWatchAt<=.82f?peerWatch:-1;
                    if (arg<0) return false;
                    // Only co-op can provide a legitimate other guard.
                    if (duo==null) return false;
                    int subject=1-target;
                    bool localSubject=subject==guard;
                    if (!duo.Free(subject)||duo.Locker(subject)>=0 ||
                        (localSubject?player.Hidden||cctv.Viewing:!Present || Partner.Age>.27f || (PeerFlag&28)!=0)) return false;
                    float yaw=localSubject?player.transform.eulerAngles.y:Partner.Yaw;
                    return cctv.TryPremonition(arg,Feet(subject),yaw,out anchor);
                case ScareCadence.Locker:
                    if (monitor || !LockerScareEligible(feet,out arg)) return false;
                    Transform cabinet=props.LockerDoorAt(arg/2).parent;
                    anchor=cabinet.position-cabinet.forward*.58f+Vector3.up*1.1f;
                    return CueVisible(target,anchor,.78f);
                default: return false;
            }
        }

        void HostScareSchedule()
        {
            if (!IsHost || !OnDuty || duo.down!=0 || opening.Active || duo.clock<nextCueProbe) return;
            nextCueProbe=duo.clock+.11f;
            for (int kind=ScareCadence.Lift;kind<=ScareCadence.Locker;kind++)
            {
                if (!ScareCadence.CanArm(duo.scareMask,kind,duo.clock,duo.scareAt)) continue;
                for (int i=0;i<2;i++)
                {
                    if (!EligibleScare(kind,i,out int arg,out Vector3 at)) continue;
                    duo.scareMask|=1<<(kind-1);
                    duo.scareKind=kind;duo.scareTarget=i;duo.scareArg=arg;duo.scareAt=duo.clock;
                    duo.scareX=at.x;duo.scareY=at.y;duo.scareZ=at.z;
                    needsSend=true;
                    return;
                }
            }
        }

        void SoloScareSchedule()
        {
            if (!CoopNetClient.AllowGameplay || !ScareLocalReady || elapsed<nextCueProbe) return;
            nextCueProbe=elapsed+.11f;
            for (int kind=ScareCadence.Lift;kind<=ScareCadence.Locker;kind++)
            {
                if (!ScareCadence.CanArm(soloMask,kind,elapsed,soloCueAt) ||
                    !EligibleScare(kind,0,out int arg,out Vector3 at)) continue;
                soloMask|=1<<(kind-1);soloCue=kind;soloArg=arg;soloAnchor=at;soloCueAt=elapsed;
                return;
            }
        }

        void PublishScareWatch()
        {
            if (IsHost || !OnDuty) return;
            int channel=ScareLocalReady && cctv.Viewing && !duo.FeedCut ? cctv.ChannelIndex : -1;
            float now=Time.realtimeSinceStartup;
            if (channel == sentWatch && (channel<0 || now<nextWatchAt)) return;
            sentWatch=channel;nextWatchAt=now+.37f;
            Request("watch",(int)CoopId.Cctv,channel);
        }

        void AcceptScareWatch(int i,int id,int channel)
        {
            if (id!=(int)CoopId.Cctv) return;
            if (channel>=6)
            {
                int camera=channel-6;
                float age=duo.clock-duo.scareAt;
                bool watcher=i==guard?cctv.Viewing&&cctv.PremonitionSampleSeen(camera):
                    Present&&Partner.Age<.40f&&(PeerFlag&8)!=0&&(PeerFlag&20)==0&&peerWatch==camera&&
                    Time.realtimeSinceStartup-peerWatchAt<=.90f;
                // Viewer acknowledgment can only certify this exact present
                // camera, target and active cue. It cannot start a cue.
                if ((uint)camera<6u && duo.scareKind==ScareCadence.Monitor && duo.scareTarget==i &&
                    duo.scareArg==camera && ScareCadence.InSampleWindow(age) && watcher && Reach(i,CoopId.Cctv))
                {
                    duo.scareArg+=6;
                    needsSend=true;
                }
                return;
            }
            if (i==guard) return;
            if (channel<0)
            {
                peerWatch=-1;peerWatchAt=-1f;
                return;
            }
            peerWatch=duo.Free(i)&&duo.Locker(i)<0&&!duo.FeedCut&&Present&&
                Partner.Age<.28f&&(PeerFlag&8)!=0&&(PeerFlag&20)==0&&Reach(i,CoopId.Cctv)&&
                cctv.SignalAnchor(channel,out _) ? channel : -1;
            peerWatchAt=Time.realtimeSinceStartup;
        }

        void CancelScarePresentation()
        {
            if (localCue==ScareCadence.Lift)
            {
                liftScare?.End(!RevealSeen && !Filming);
                if (liftScareSpeaker && liftScareSpeaker.isPlaying) liftScareSpeaker.Stop();
            }
            else if (localCue==ScareCadence.Monitor) cctv.CancelPremonition();
            else if (localCue==ScareCadence.Locker) TickLockerScare(-1,-1f);
            localCue=0;
        }

        void ScaresAfterWorld()
        {
            if (duo==null) SoloScareSchedule();
            else PublishScareWatch();
            int cue=duo==null?soloCue:duo.scareKind;
            if (cue==0) { CancelScarePresentation(); return; }
            int target=duo==null?0:duo.scareTarget;
            int arg=duo==null?soloArg:duo.scareArg;
            float age=(duo==null?elapsed:CoopClock)-(duo==null?soloCueAt:duo.scareAt);
            Vector3 at=duo==null?soloAnchor:new Vector3(duo.scareX,duo.scareY,duo.scareZ);
            int me=duo==null?0:guard;
            bool monitor=cue==ScareCadence.Monitor, viewer=monitor&&me==target;
            int channel=monitor?arg%6:-1;
            bool pictured=monitor&&duo!=null&&me==1-target&&Vector3.Distance(Here,at)<3.25f;
            bool presentation=ScareLocalReady &&
                (monitor ?
                    duo!=null && !duo.FeedCut&&(viewer?cctv.Viewing&&channel==cctv.ChannelIndex:pictured&&!cctv.Viewing) :
                    target==me&&!cctv.Viewing&&(cue!=ScareCadence.Lift||!RevealSeen));
            if (localCue!=0 && localCue!=cue) CancelScarePresentation();
            if (!presentation || !(age>=0f&&age<ScareCadence.Duration(cue)))
            {
                // A snapshot may arrive one frame ahead of the interpolated
                // guest clock; do not discard its onset until age is positive.
                if (age>=0f) seenCues|=1<<(cue-1);
                CancelScarePresentation();
                return;
            }
            if (localCue==0)
            {
                int bit=1<<(cue-1);
                if ((seenCues&bit)!=0) return;
                seenCues|=bit;
                if (age>.68f) return; // never make an old scare replay on rejoin
                localCue=cue;liftChimed=false;monitorChimed=false;monitorAckSent=false;
                localMonitorAckTime=-1f;
                localLockerStart=Time.realtimeSinceStartup;
                localLockerTurn=-1f;localLockerPeak=-1f;
#if TWINS_QA
                Debug.Log("TWIN_QA SCARE_PRESENT "+cue+" target="+target+" arg="+arg+" mask="+
                    (duo==null?soloMask:duo.scareMask)+" reduced="+hud.ReducedMotion+" muted="+muted);
#endif
            }
            if (cue==ScareCadence.Lift)
            {
                liftScare ??= new Lift04Scare(transform,view,alcove);
                if (muted && liftScareSpeaker && liftScareSpeaker.isPlaying) liftScareSpeaker.Stop();
                liftScare.Tick(age,hud.ReducedMotion);
                float doorAge=liftScare.PresentationAge;
                if (!liftChimed && doorAge>=.46f)
                {
                    liftChimed=true;
                    if (!muted && IsLiftViewer(duo==null?0:guard) && doorAge<.8f) PlayLiftScareChime(at);
                }
            }
            else if (cue==ScareCadence.Monitor)
            {
                if (viewer)
                {
                    cctv.StagePremonition(channel,at,age,hud.ReducedMotion,muted);
                    if (!monitorAckSent && arg<6 && age<1.0f && cctv.PremonitionSampleSeen(channel))
                    {
                        monitorAckSent=true;
                        Request("watch",(int)CoopId.Cctv,channel+6);
                    }
                }
                else
                {
                    if (muted) cctv.StagePremonition(-1,default,0f,hud.ReducedMotion,true);
                    // Start after the first confirmed render reaches this
                    // seat. Local monotonic time avoids guest clock prediction
                    // compressing the gap between a real image and the sound.
                    if (arg>=6 && localMonitorAckTime<0f)
                        localMonitorAckTime=Time.realtimeSinceStartup;
                    float sinceAck=localMonitorAckTime<0f?-1f:Time.realtimeSinceStartup-localMonitorAckTime;
                    if (!monitorChimed && sinceAck>=ScareCadence.ScrapeDelay)
                    {
                        monitorChimed=true;
                        if (ScareCadence.AfterSample(arg>=6,muted,sinceAck) && TryTeammateFootCue(out Vector3 nearby))
                        {
                            cctv.PlayPremonitionCue(nearby,muted);
#if TWINS_QA
                            Debug.Log(FormattableString.Invariant($"TWIN_QA SCARE_CCTV_LOCAL age={age:F3} sinceAck={sinceAck:F3} near={Vector3.Distance(Here,nearby):F3} feedDist={Vector3.Distance(at,nearby):F3} viewer={target} speaker={me}"));
#endif
                        }
                    }
                }
            }
            else if (cue==ScareCadence.Locker)
            {
                float local=ScareCadence.LockerPresentation(Time.realtimeSinceStartup-localLockerStart,
                    ref localLockerTurn,ref localLockerPeak);
                if (local>=2.45f) CancelScarePresentation();
                else TickLockerScare(arg,local);
            }
        }

        bool TryTeammateFootCue(out Vector3 at)
        {
            at=default;
            Vector3 heading=Vector3.ProjectOnPlane(view.transform.forward,Vector3.up);
            if (heading.sqrMagnitude<.01f) heading=player.transform.forward;
            heading.Normalize();
            Vector3 right=Vector3.Cross(Vector3.up,heading);
            for (int i=0;i<3;i++)
            {
                Vector3 p=Here-heading*(i==0?.88f:.61f)+right*(i==0?0f:i==1?.51f:-.51f);
                // Keep the scrape in the actual walkable room, off the console
                // and never through a wall or in the distant feed's corridor.
                if (!Physics.Raycast(p+Vector3.up*.55f,Vector3.down,out RaycastHit floor,.92f,
                    CueWalls,QueryTriggerInteraction.Ignore) || floor.normal.y<.6f ||
                    Mathf.Abs(floor.point.y-Here.y)>.25f) continue;
                p=floor.point+Vector3.up*.11f;
                if (!Physics.CheckSphere(p,.064f,CueWalls,QueryTriggerInteraction.Ignore)&&
                    !Physics.Linecast(view.transform.position,p,CueWalls,QueryTriggerInteraction.Ignore))
                {
                    at=p;
                    return true;
                }
            }
            return false;
        }

        void PlayLiftScareChime(Vector3 at)
        {
            if (!liftScareTone)
            {
                const int rate=24000;
                var pcm=new float[11520];
                for (int i=0;i<pcm.Length;i++)
                {
                    float sec=i/(float)rate, second=sec-.104f;
                    float a=Mathf.Exp(-10f*sec)*Mathf.SmoothStep(0f,1f,sec/.012f);
                    float b=second<0f?0f:Mathf.Exp(-12f*second)*Mathf.SmoothStep(0f,1f,second/.013f);
                    float bell=(.36f*Mathf.Sin(2f*Mathf.PI*688f*sec)+.075f*Mathf.Sin(2f*Mathf.PI*1379f*sec))*a;
                    float lower=(.29f*Mathf.Sin(2f*Mathf.PI*572f*second)+.058f*Mathf.Sin(2f*Mathf.PI*1146f*second))*b;
                    pcm[i]=(bell+lower)*Mathf.SmoothStep(0f,1f,(.48f-sec)/.09f);
                }
                liftScareTone=AudioClip.Create("Lift 04 | two soft relay tones",pcm.Length,1,rate,false);
                if (!liftScareTone.SetData(pcm,0)) { Destroy(liftScareTone); liftScareTone=null;return; }
            }
            if (!liftScareSpeaker)
            {
                var obj=new GameObject("Lift 04 | cabinet chime");obj.transform.SetParent(transform,false);
                liftScareSpeaker=obj.AddComponent<AudioSource>();
                liftScareSpeaker.playOnAwake=false;liftScareSpeaker.spatialBlend=1f;
                liftScareSpeaker.rolloffMode=AudioRolloffMode.Linear;liftScareSpeaker.minDistance=1.3f;
                liftScareSpeaker.maxDistance=9.5f;liftScareSpeaker.volume=.34f;liftScareSpeaker.dopplerLevel=0f;
            }
            liftScareSpeaker.transform.position=at;
            liftScareSpeaker.clip=liftScareTone;liftScareSpeaker.Play();
        }

        void StopScares()
        {
            CancelScarePresentation();
            liftScare?.Dispose();liftScare=null;
            DisposeLockerScare();
            if (liftScareTone) Destroy(liftScareTone);
        }
    }
#endif
}

