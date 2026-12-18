#if TWINS_QA
using System;
using UnityEngine;
namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        [Serializable] sealed class Optional17Observation
        {
            public bool paired;
            public int actor,guardCase,guardReader,film17Phase,target;
            public float film17Seconds,x,y,z;
            public string lang,prompt,guardLead,filmLead;
        }
        float optional17ProbeAt;
        string optional17Last;
        void Optional17Probe()
        {
            // Diagnostic event only. There are no quest setters or state-changing QA commands.
            if(Time.unscaledTime<optional17ProbeAt)return;
            optional17ProbeAt=Time.unscaledTime+.25f;
            int t=Guard17Target();if(t<0)t=Screening17Target();
            string tag=Guard17State.guardCase+":"+Guard17State.guardReader+":"+Film17State.film17Phase+":"+Mathf.FloorToInt(Film17State.film17Seconds)+":"+t+":"+Mathf.RoundToInt(Here.x)+":"+Mathf.RoundToInt(Here.z);
            if(tag==optional17Last)return;
            optional17Last=tag;
            var e=new Optional17Observation{paired=duo!=null,actor=duo==null?0:guard,guardCase=Guard17State.guardCase, guardReader=Guard17State.guardReader,
                film17Phase=Film17State.film17Phase,film17Seconds=Film17State.film17Seconds, x=Here.x,y=Here.y,z=Here.z,
                lang=L10n.BM?"ms":"en",target=t,prompt=Guard17Prompt()??Screening17Prompt()??"",guardLead=Guard17Lead(),filmLead=Screening17Lead()};
            Debug.Log("TWIN17_OPTIONAL "+JsonUtility.ToJson(e));
        }
    }
}
#endif