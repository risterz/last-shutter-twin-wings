using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Installed only in Assets/Editor. All cues are started by the game:
// these checks never call Play, arm a pursuer, or force a state or hit.
namespace LastShutter.EditorTools
{
    public static partial class FullMallSmoke
    {
        sealed class FilmSample
        {
            internal bool hunt, reduced, skip, crossed, opened, grounded, pausedOnce, comfortProof;
            internal int frames, still, jpg, pauseTicks, shot, shots;
            internal float duration, time, clock, cooldown, radio, shutter, alarm, fov, near, maxTravel, maxPan;
            internal string id, stage;
            internal Vector3 player, actor, previous, local, cameraAt, lastFocus;
            internal Quaternion playerFacing, localAim, cameraAim;
            internal Transform mounting;
            internal float[] stills;
            internal double started;
            internal readonly HashSet<int> covered = new HashSet<int>();
        }
        static int filmRun,filmReveals,filmChases,fullReveals,fullChases,naturalChases,pausedFilms,comfortFilms;
        static bool skipReveal,skipChase,filmedOnMonitor,waitingMonitor;
        static FilmSample review;
        static string FilmPath => Path.Combine(Dir,"ShopperFilm");
        static ShopperFilm Film => (ShopperFilm)Field(director,"film");
        static ShopperAlcove Alcove => (ShopperAlcove)Field(director,"alcove");
        static readonly StringBuilder cinemaLog = new StringBuilder(
            "clip,index,seconds,shot,image,camera_x,camera_y,camera_z,fov,focus_x,focus_y,focus_z\n");

        static void ResetFilmChecks()
        {
            Need(review==null && !director.Filming && !Film.Active && !director.RevealSeen &&
                !director.ChaseSeen && Alcove.OpenFraction<.001f,"Story cut, door or seen flags survived scene load.");
            if (filmRun!=0)
                Need(filmReveals==1 && filmChases<=1,"Missing, repeated or out-of-order story clip.");
            filmRun++; filmReveals=filmChases=0; waitingMonitor=false;
            if(filmRun==1) Directory.CreateDirectory(FilmPath);
            if(filmRun<=5) Invoke(director,"SetComfort",filmRun==3);
            Need(director.Practice==(filmRun==4),"Checkpoint ticket carried into another test run.");
            Debug.Log($"FILM_RESET PASS: run {filmRun}, no retained flags or door pose.");
        }
        static void RequireFilmCoverage()
        {
            Need(filmRun==6 && review==null && !director.Filming && !director.RevealSeen && !director.ChaseSeen &&
                fullReveals>=2 && fullChases>=1 && skipReveal && skipChase && naturalChases>0 &&
                pausedFilms>=2 && comfortFilms==2 && filmedOnMonitor,
                $"Missing cinematic coverage: runs={filmRun}, full={fullReveals}/{fullChases}, skips={skipReveal}/{skipChase}, " +
                $"natural={naturalChases}, pause={pausedFilms}, reduced={comfortFilms}, CCTV={filmedOnMonitor}");
            Debug.Log($"SHOPPER_FILMS PASS: both live one-shots; {naturalChases} real route chases, " +
                "both skips, focus, reduced motion, monitor release, camera restore, fresh runs.");
        }

        // Sample the existing live URP camera at its untouched pose including
        // any cinematic roll. No external camera, actor replacement or re-aim.
        static void RecordFilmFrame(FilmSample a, bool still, bool comfort, bool motion)
        {
            int w=motion?854:1280, h=motion?480:720;
            var previous=RenderTexture.active;
            var destination=camera.targetTexture;
            float ratio=camera.aspect;
            var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Texture2D frame=null;
            try
            {
                camera.aspect=(float)w/h;
                var request=new RenderPipeline.StandardRequest{destination=target};
                Need(RenderPipeline.SupportsRenderRequest(camera,request),"Game camera cannot render proof.");
                RenderPipeline.SubmitRenderRequest(camera,request);
                RenderTexture.active=target;
                frame=new Texture2D(w,h,TextureFormat.RGB24,false);
                frame.ReadPixels(new Rect(0,0,w,h),0,0);
                frame.Apply(false,false);
                if(still || comfort)
                {
                    string name=comfort ? a.id+"-Comfort.png" : a.id+"-Still-"+(++a.still)+".png";
                    ArtObserve(Path.GetFileNameWithoutExtension(name),frame.width,frame.height,true);
                    Save(frame,Path.Combine("ShopperFilm",name));
                    a.comfortProof|=comfort;
                }
                if(motion)
                {
                    string name=a.id+"-"+a.jpg.ToString("D3",CultureInfo.InvariantCulture)+".jpg";
                    File.WriteAllBytes(Path.Combine(FilmPath,name),frame.EncodeToJPG(92));
                    Vector3 p=camera.transform.position,q=Film.Focus;
                    cinemaLog.AppendLine(FormattableString.Invariant(
                        $"{a.id},{a.jpg},{Film.Seconds:F6},{Film.Shot},{name},{p.x:F4},{p.y:F4},{p.z:F4},{camera.fieldOfView:F4},{q.x:F4},{q.y:F4},{q.z:F4}"));
                    a.jpg++;
                }
            }
            finally
            {
                camera.targetTexture=destination; camera.aspect=ratio;
                RenderTexture.active=previous;
                if(frame) Object.DestroyImmediate(frame);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        static void BeginFilmCheck()
        {
            var f=Film;
            bool hunt=f.Chase;
            var a=review=new FilmSample{
                hunt=hunt, reduced=hero.ReducedMotion,
                skip=filmRun==2 || filmRun==4 || (filmRun==5 && hunt && !skipChase),
                id=hunt ? "Chase":"Reveal", clock=RunTime,
                duration=hunt ? 2.70f : 5.80f,
                stills=hunt ? new[]{.58f,1.71f,2.22f}:new[]{1.34f,2.58f,3.57f,5.06f},
                stage=Stage, player=Here, playerFacing=hero.transform.rotation,
                actor=ghost.transform.position, previous=ghost.transform.position,
                fov=f.SavedFov, near=f.SavedNear, local=f.SavedLocalPosition,
                localAim=f.SavedLocalRotation,mounting=f.SavedParent,
                cooldown=Cooldown, radio=(float)Field(director,"lureTime"),
                shutter=Bay.Progress,alarm=(float)Field(director,"bayAlarm"),
                started=Time.realtimeSinceStartupAsDouble
            };
            var mixer=Field(director,"effects");
            var track=(AudioSource)Field(mixer,"ending");
            Need((bool)Field(mixer,"onFilm") && track && track.clip && track.clip.name==
                 (hunt?"ShopperPursuit":"ShopperArrival") && track.clip.channels==2 &&
                 track.clip.frequency==48000 && track.clip.samples==(hunt?129600:278400) &&
                 Mathf.Abs(track.pitch-1f)<.005f && Mathf.Abs(track.volume-.87f)<.005f,
                 "Missing, wrong or unsynchronized cinematic audio source.");
            Need(f.Seconds>=0f && f.Seconds<.20f && f.Reduced==a.reduced &&
                a.reduced==(filmRun==3) && a.mounting==hero.transform && Mathf.Abs(a.fov-66)<.02f &&
                Mathf.Abs(a.near-.022f)<.0003f,"Late cut, stale camera mount, FOV, near plane or comfort preference.");
            if(!hunt)
            {
                Need(++filmReveals==1 && filmChases==0 && Stage=="Breaker" && !director.ChaseSeen &&
                    !spare.gameObject.activeInHierarchy && (a.actor-Alcove.Start).magnitude<.25f &&
                    Alcove.OpenFraction<.005f && Here.y>3.6f,"Reveal not caused by upstairs pickup inside the closed lift.");
            }
            else
            {
                Need(++filmChases==1 && filmReveals==1 && director.ChaseSeen && !hero.Hidden &&
                    Mathf.Abs(a.player.y-a.actor.y)<.28f && !Escalator.InLane(Here) &&
                    ghost.CanSeePlayer && ghost.StateLabel=="CHASE",
                    "Chase film was not triggered by real detection on the same floor.");
                if(filmRun==2 || filmRun==5) naturalChases++;
                if(filmRun==3)
                {
                    Need(waitingMonitor && !Cctv.Viewing && (!Cctv.Surface || !Cctv.Surface.IsCreated()),
                        "Monitor kept its feed or lost priority to an earlier false detection.");
                    filmedOnMonitor=true;
                }
            }
            Debug.Log($"FILM_CHECK run={filmRun} clip={a.id} reduced={a.reduced} skip={a.skip} player={Here} actor={a.actor}");
        }

        static void InspectPose(FilmSample a)
        {
            var f=Film;
            var at=camera.transform.position;
            var aim=camera.transform.rotation;
            float t=f.Seconds;
            Need(f.Active && f.Chase==a.hunt && director.RevealSeen && director.ChaseSeen==a.hunt &&
                 Stage==a.stage && !hero.Hidden && !Cctv.Viewing && !Cctv.Lens.enabled &&
                 capsule.enabled && hero.Paused && ghost.Paused && (Here-a.player).sqrMagnitude<.00001f &&
                 Quaternion.Angle(hero.transform.rotation,a.playerFacing)<.15f,"Gameplay input or capture leaked into a cut.");
            Need(Mathf.Abs(RunTime-a.clock)<.0002f && Mathf.Abs(a.cooldown-Cooldown)<.0002f &&
                 Mathf.Abs((float)Field(director,"lureTime")-a.radio)<.0002f &&
                 Mathf.Abs((float)Field(director,"bayAlarm")-a.alarm)<.0002f &&
                 Mathf.Abs(a.shutter-Bay.Progress)<.0002f,"A held objective, radio, alarm or clock advanced during a film.");
            Need(Mathf.Abs(f.Duration-a.duration)<.0002f && t>=a.time-.0001f && t<=a.duration &&
                 Time.realtimeSinceStartupAsDouble-a.started<42,"Cut moved backward, stalled or ran too long.");
            Need(camera && Camera.main==camera && camera.enabled && camera.GetComponent<AudioListener>().enabled &&
                 !camera.targetTexture && f.CinematicCamera==camera && !((Light)Field(hero,"flash")).enabled &&
                 Mathf.Abs(camera.fieldOfView-f.Lens)<.003f && f.Lens>=22f && f.Lens<90f &&
                 camera.nearClipPlane>.005f && camera.nearClipPlane<.1f,"Invalid lens, listener, output or torch.");
            Vector3 center=camera.WorldToViewportPoint(f.Focus);
            Need(center.z>camera.nearClipPlane && center.z<camera.farClipPlane &&
                 Mathf.Abs(center.x-.5f)<.04f && Mathf.Abs(center.y-.5f)<.04f &&
                 !Physics.CheckSphere(at,.055f,World,QueryTriggerInteraction.Ignore) && f.ClearSight,
                 $"Occluded or invalid {a.id} shot {f.Shot}: eye {at}, aim {f.Focus}, frame={center}, t={t:F3}.");
            // The interior of the lift is deliberately sealed for gameplay.
            // Once out of it, even the regular physical LOS must be clear.
            if(a.hunt || f.Focus.z>=12.86f)
                Need(!Physics.Linecast(at,f.Focus,World,QueryTriggerInteraction.Ignore),
                    "Physical occlusion after leaving the lift or in a live encounter.");
            Vector3 p=ghost.transform.position;
            if(a.hunt)
            {
                Need((p-a.actor).sqrMagnitude<.00001f && Alcove.OpenFraction<.001f,"Pursuer advanced during chase insert.");
            }
            else
            {
                float opening=Alcove.OpenFraction;
                Need(opening>=0 && opening<=1 && p.y>-.15f && p.y<.15f,"Lift or floor state invalid.");
                if(opening>.98f) a.opened=true;
                if(p.z>12.28f && p.z<12.89f)
                {
                    Need(opening>.90f && Mathf.Abs(p.x-11)<.72f,"Shopper walked through a shut door.");
                    a.crossed=true;
                }
                if(t>5.35f) Need(opening<.003f,"Lift did not close.");
                if(p.z>=13.5f) Need(Free(p),"Emergence stepped into a world object at "+p);
                if(p.z>=14.12f) a.grounded=true;
                float delta=t-a.time;
                Need((p-a.previous).magnitude<.09f+delta*5.9f,"Visible teleport in lift choreography.");
                a.previous=p;
            }
            if(a.shot==f.Shot)
            {
                float d=(at-a.cameraAt).magnitude;
                float turn=Quaternion.Angle(aim,a.cameraAim);
                a.maxTravel=Mathf.Max(a.maxTravel,d);
                a.maxPan=Mathf.Max(a.maxPan,turn);
                if(a.reduced) Need(d<.001f && turn<.12f && (f.Focus-a.lastFocus).sqrMagnitude<.00001f,
                     "Reduced-motion tripod moved between cuts.");
            }
            else
            {
                Need(f.Shot==a.shot+1,"Skipped, reordered or repeated shot.");
                a.shots++;
            }
            a.shot=f.Shot; a.cameraAt=at; a.cameraAim=aim; a.lastFocus=f.Focus; a.time=t; a.frames++;
            var eye=camera.WorldToViewportPoint(rig.EyeLine.position);
            if(eye.z>camera.nearClipPlane && eye.x>.02f && eye.x<.98f && eye.y>.05f && eye.y<.95f &&
               !Physics.Linecast(at,rig.EyeLine.position,World,QueryTriggerInteraction.Ignore))
                a.covered.Add(f.Shot);
        }

        static void EndFilmCheck(FilmSample a)
        {
            Need(!director.Filming && !Film.Active && !hero.Paused && !ghost.Paused && !hero.Hidden &&
                 !Cctv.Viewing && capsule.enabled && Stage==a.stage && camera && Camera.main==camera &&
                 camera.enabled && !camera.targetTexture && camera.transform.parent==a.mounting &&
                 (camera.transform.localPosition-a.local).magnitude<.004f &&
                 Quaternion.Angle(camera.transform.localRotation,a.localAim)<.15f &&
                 Mathf.Abs(camera.fieldOfView-a.fov)<.005f && Mathf.Abs(camera.nearClipPlane-a.near)<.0002f &&
                 ((Light)Field(hero,"flash")).enabled==Film.SavedTorch,
                 "Cut did not restore controls, stage, torch, lens, mount or orientation.");
            var mixer=Field(director,"effects");
            Need(!(bool)Field(mixer,"onFilm") && !((AudioSource)Field(mixer,"ending")).clip &&
                 !Alcove.Lighting && !((GameObject)Field(Film,"lamps")).activeSelf &&
                 (bool)Field(hero,"skipLook"),"Cinematic lights, audio or look delta leaked into gameplay.");
            Need((Here-a.player).sqrMagnitude<.001f && Mathf.Abs(RunTime-a.clock)<.001f &&
                !(bool)Field(director,"paused") && !(bool)Field(director,"mapOpen") &&
                Alcove.OpenFraction<.001f,"Release displaced the player, lost time, or leaked a menu or door.");
            if(a.hunt)
                Need((float)Field(ghost,"grace")>=2.6f && (ghost.transform.position-a.actor).magnitude<.03f,
                    "Pursuer gained ground or skipped the safe reaction window.");
            else
                Need((ghost.transform.position-Alcove.End).magnitude<.03f &&
                    (ghost.transform.position-park).magnitude<.03f,"Reveal failed to restore the original patrol point.");
            if(a.skip)
            {
                Need(a.time<1.3f && a.time>=.54f,"First allowed skip ignored or delayed.");
                if(a.hunt) skipChase=true; else skipReveal=true;
            }
            else
            {
                Need(a.frames>=12 && a.shots==(a.hunt?2:3) && a.time>=a.duration-.19f &&
                    a.covered.Count>=1,"Truncated shot list, missing live ghost or wrong duration.");
                if(!a.hunt) Need(a.opened && a.crossed && a.grounded,"No continuous reveal through the open lift.");
                if(a.reduced)
                {
                    Need(a.comfortProof,"Missing comfort-mode render.");
                    comfortFilms++;
                }
                else
                {
                    if(a.hunt) fullChases++; else fullReveals++;
                    if(filmRun==1)
                    {
                        Need(a.pausedOnce && a.still==a.stills.Length && a.jpg>=a.duration*9 &&
                            a.maxTravel>.0001f,"Failed focus test, motion or actual camera samples.");
                        File.WriteAllText(Path.Combine(FilmPath,"Frames.csv"),cinemaLog.ToString());
                    }
                }
            }
            Debug.Log($"FILM_{a.id.ToUpperInvariant()} PASS run={filmRun} t={a.time:F3} shots={a.shots} sampled={a.frames} " +
                $"skip={a.skip} reduced={a.reduced} photos={a.still} jpg={a.jpg} actorShots={a.covered.Count}");
            review=null;
        }

        static bool CheckFilmFrame()
        {
            if(!director.Filming)
            {
                if(review!=null) EndFilmCheck(review);
                return false;
            }
            if(review==null) BeginFilmCheck();
            var a=review;
            if(a.pauseTicks>0)
            {
                Need((bool)Field(director,"paused") && Mathf.Abs(Film.Seconds-a.time)<.00001f &&
                    (camera.transform.position-a.cameraAt).sqrMagnitude<.00001f &&
                    Quaternion.Angle(camera.transform.rotation,a.cameraAim)<.12f &&
                    Mathf.Abs(RunTime-a.clock)<.0002f,"Film advanced in the pause overlay.");
                Invoke(director,"SkipFilm");
                Need(director.Filming,"Accidental skip while paused.");
                if(--a.pauseTicks==0)
                {
                    if(!a.hunt) Invoke(director,"OnApplicationFocus",true);
                    Invoke(director,"Pause",false);
                    Need(hero.Paused && ghost.Paused && !(bool)Field(director,"paused"),
                        "Focus/menu resume dropped the film lock.");
                    pausedFilms++;
                }
                return true;
            }
            InspectPose(a);
            if(a.frames==1)
            {
                Invoke(director,"SetMap",true);
                Need(!(bool)Field(director,"mapOpen") && Nearby().ToString()=="None",
                    "Directory or E prompts were available during a cut.");
                Reject("Cartridge","Switch","Card","Gate","Cctv","Lift","Locker","Crank");
                Crank(.05f,true);
                Monitor(1,true,true);
            }
            bool motion=filmRun==1 && a.time+.000001f>=a.jpg/12f;
            bool still=filmRun==1 && a.still<a.stills.Length && a.time>=a.stills[a.still];
            bool comfort=a.reduced && !a.comfortProof && a.time>=(a.hunt?1.65f:3.05f);
            if(motion || still || comfort) RecordFilmFrame(a,still,comfort,motion);
            if(filmRun==1 && !a.pausedOnce && a.time>.28f)
            {
                a.pausedOnce=true; a.pauseTicks=4;
                if(a.hunt) Invoke(director,"Pause",true);
                else Invoke(director,"OnApplicationFocus",false);
            }
            if(a.skip && a.time>=.55f)
            {
                Invoke(director,"SkipFilm");
                Need(!director.Filming,"Space skip did not release the film.");
                EndFilmCheck(a);
                return false; // Resume assertions on the very frame SkipFilm returned.
            }
            return true;
        }
    }
}

