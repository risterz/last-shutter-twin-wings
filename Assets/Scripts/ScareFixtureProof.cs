#if TWINS_QA && UNITY_WEBGL && !UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        [Serializable]
        sealed class ScareFixtureInput
        {
            public int seq;
            public string op;
            public float x,y,z;
        }

        [Serializable]
        sealed class ScareFrameProbe
        {
            public int cue,rendering,mask,arg,ack,seed;
            public float age,clock,nearAngle,farAngle;
            public Vector3 feet,look;
            public bool safe,muted,rattle,liftAudio,cctv,held,paused,film;
        }

        int qaScareAck;
        float qaNextCueSample;

        [Preserve]
        public void TwinScareCommand(string json)
        {
            if (!TwinTestUrl("scaresolo") || duo!=null || !Playing || reloading ||
                string.IsNullOrEmpty(json) || json.Length>200) return;
            var c=JsonUtility.FromJson<ScareFixtureInput>(json);
            if (c==null || c.seq<=qaScareAck || !(Math.Abs(c.x)<43f && Math.Abs(c.y)<6.1f && Math.Abs(c.z)<57f))
                return;
            if (c.op=="at" && (Math.Abs(c.y)<.3f || Math.Abs(c.y-4f)<.05f)) TwinAt(c.x,c.y,c.z);
            else if (c.op=="face") TwinFace(new Vector3(c.x,c.y,c.z));
            else return;
            // This fixture only moves and points the controller. No objective,
            // flag, cue seed, interpolation, film, save or clock is altered.
            qaScareAck=c.seq;
        }

        void ScareQaSample()
        {
            if ((!TwinTestUrl("scaresolo") && !TwinAllowed) || !player || !view || hud==null ||
                Time.realtimeSinceStartup<qaNextCueSample) return;
            qaNextCueSample=Time.realtimeSinceStartup+.10f;
            float stamp=duo==null?elapsed:CoopClock;
            var row=new ScareFrameProbe
            {
                cue=duo==null?soloCue:duo.scareKind,rendering=localCue,mask=duo==null?soloMask:duo.scareMask,
                arg=duo==null?soloArg:duo.scareArg,ack=qaScareAck,seed=duo==null?0:duo.seed,
                clock=stamp,age=stamp-(duo==null?soloCueAt:duo.scareAt),
                nearAngle=lockerScareNear?Mathf.DeltaAngle(0f,lockerScareNear.localEulerAngles.z):0f,
                farAngle=lockerScareFar?Mathf.DeltaAngle(0f,lockerScareFar.localEulerAngles.z):0f,
                feet=Here,look=view.transform.forward,safe=hud.ReducedMotion,muted=muted,
                rattle=lockerScareSpeaker&&lockerScareSpeaker.isPlaying,
                liftAudio=liftScareSpeaker&&liftScareSpeaker.isPlaying,
                cctv=cctv!=null&&cctv.Viewing,held=CoopNetClient.LinkHeld,paused=paused,film=Filming
            };
            Debug.Log("TWIN_QA SCARE_FRAME "+JsonUtility.ToJson(row));
        }
    }
}
#endif

